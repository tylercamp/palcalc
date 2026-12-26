# How C# and the Rust solver talk

Everything crosses as JSON text (UTF-8, NUL-terminated) through a few plain C functions. Rust code: `crates/palcalc-solver/src/lib.rs`, `game_data.rs`, `protocol.rs`. C# code: `PalCalc.Solver.Rust/`.

Both sides reject JSON fields they don't know, so a mismatch shows up as an error instead of a wrong answer. When you change a format here, change both sides and this file together.

## Functions

| Function | What it does |
|---|---|
| `pcs_pathwork_abi_version()` | Pathwork ABI ID, currently 1; required before any other native entry point. |
| `pcs_version()` | Library version, e.g. `0.1.0`. Static: don't free it. |
| `pcs_load_game_data(json)` | Keeps game data in Rust. Replies `{"handle":N}`. |
| `pcs_unload_game_data(handle)` | Forgets that game data. 1 if it was loaded, else 0. |
| `pcs_solve(request, on_status, check_control, user)` | Runs one search and blocks until it ends. |
| `pcs_echo_json(json)` | Sends JSON back unchanged (bridge test). |
| `pcs_check_math(json)` | Test-only: evaluates single formulas so C# tests can compare them (see below). |
| `pcs_start_candidates(json)` | Test-only: takes a search request and returns the Pals the search would start from (see below). |
| `pcs_free_string(text)` | Frees any reply string above. |

Every reply string is an envelope: `{"ok":true,"value":...}` or `{"ok":false,"error":"readable message"}`. A Rust panic becomes an error reply, never a crash.

## Indexes

Game data is a set of lists. Everything else points into them by position (0-based):

- `pals[i]`, `passives[i]`, `attacks[i]`.
- C# builds the lists and keeps the index maps (`RustGameData`). Rust checks every index when the data is loaded and when a search starts.
- Owned Pals in a search are numbered by their position in the request's `ownedPals`. Results point back to them that way.

Genders are `"male"`, `"female"`, `"wildcard"` (either), and `"oppositeWildcard"` (search-only).

## Game data (`pcs_load_game_data`)

PalCalc sends the current database for each native search and unloads its handle on exit, including failures. This avoids stale custom game data (the breeding table alone is ~10 MB).

```json
{
  "mechanics": {
    "ivInheritanceWeights": [w0, w1, w2],
    "passiveInheritanceWeights": [[count, weight], ...],
    "passiveRandomWeights": [[count, weight], ...]
  },
  "pals": [
    { "internalName": "Anubis", "name": "Anubis", "dexNo": 100,
      "attackLeveling": [[attackIndex, level], ...],
      "guaranteedPassives": [passiveIndex, ...],
      "minWildLevel": 1,
      "price": 4000, "isVariant": false, "eggSize": "huge",
      "maleProbability": 0.5, "femaleProbability": 0.5 }
  ],
  "passives": [ { "internalName": "MoveSpeed_up_2", "name": "Swift", "supportsSurgery": true, "surgeryCost": 10000, "effects": [] } ],
  "attacks":  [ { "internalName": "FireBall", "name": "Fire Ball", "canInherit": true } ],
  "breeding": [ { "parent1": 1, "parent1Gender": "wildcard", "parent2": 2, "parent2Gender": "wildcard", "child": 0 } ],
  "minBreedingSteps": [[0, 1, ...], ...]
}
```

- `mechanics` holds the game's inheritance weights (C# `BreedingMechanics`); Rust derives the odds tables from them when the data loads.
- `minWildLevel` is `null` for Pals that can't be caught wild.
- `eggSize` is `"none"`, `"normal"`, `"large"`, or `"huge"`. `price` and `isVariant` set the catch time.
- `maleProbability` and `femaleProbability` are the chances of hatching each gender.
- `effects` lists passive effects the solver tracks, e.g. `"BreedSpeed"` (Philanthropist).
- `minBreedingSteps[a][b]` is the fewest breedings from Pal `a` to Pal `b` (C# `PalBreedingDB.MinBreedingSteps`), 10000 when unreachable. It's one row per Pal, one column per Pal.
- A Pal can name an attack or passive the C# database doesn't list. C# turns those into "unrecognized" placeholders, so they're added to `attacks`/`passives` after the listed ones (an unrecognized attack has `canInherit: false`).
- Floats are written shortest-round-trip, so Rust reads back the same `f32` C# had.

## Search request (`pcs_solve`)

```json
{
  "gameData": 1,
  "target": {
    "pal": 0, "gender": "wildcard",
    "requiredPassives": [0], "optionalPassives": [1], "requiredAttacks": [],
    "ivHp": 0, "ivAttack": 0, "ivDefense": 0
  },
  "settings": {
    "gameSettings": { "breedingTimeTicks": 3000000000, "multipleBreedingFarms": false,
                      "massiveEggIncubationTimeTicks": 72000000000, "multipleIncubators": true },
    "maxBreedingSteps": 6, "maxSolverIterations": 20, "maxWildPals": 0,
    "allowedWildPals": [], "bannedBredPals": [],
    "maxInputIrrelevantPassives": 2, "maxBredIrrelevantPassives": 1,
    "maxEffortTicks": 6048000000000, "maxThreads": 0, "maxSurgeryCost": 0,
    "surgeryPassives": [], "skipSurgeryPassivesDuringSearch": false,
    "useGenderReversers": false, "specialCakePolicy": "attackInheritanceOnly", "trainPals": true
  },
  "ownedPals": [
    { "pal": 0, "gender": "male", "passives": [0, null], "activeSkills": [],
      "hasUnlistedAttack": false, "location": "palbox", "owner": "player-id",
      "unknownPassives": ["SomeNewPassive"], "level": 12, "ivHp": 50, "ivAttack": 30, "ivDefense": 70 }
  ],
  "statusIntervalMs": 100
}
```

- Times are .NET ticks (100 ns), so they arrive exactly as C#'s `TimeSpan` holds them.
- The target is already normalized by C#: no duplicates, and optional passives exclude required ones. An IV of 0 means "any".
- In `ownedPals[].passives`, `null` is a passive the game data doesn't know. It can't match the target, but it still counts toward `maxInputIrrelevantPassives`.
- `hasUnlistedAttack` is true when the Pal knows an attack the game data doesn't list. Like C#, it counts as an attack that can't be passed on.
- `owner` is the owning player's id; paths that borrow Pals from fewer players are preferred.
- `unknownPassives` names the `null` passives, in order. Two Pals with the same unknown passive pass it on as one, as in C# (which compares passives by name).
- `location` is `"playerParty"`, `"palbox"`, `"base"`, `"viewingCage"`, `"custom"`, `"dimensionalPalStorage"`, or `"globalPalStorage"`. Of several look-alike Pals, the search keeps the one that's easiest to get to.
- `specialCakePolicy` is `"never"`, `"attackInheritanceOnly"`, or `"attacksAndPassives"`.
- Settings mirror C# `BreedingSolverSettings`. Result pruning always uses the C# default policy.

## Progress and Pause/Cancel

`pcs_solve` takes two callbacks and a `user` pointer that it passes back unchanged:

- `on_status(user, *Status)` reports progress. Phase changes always report; otherwise at most once per `statusIntervalMs`. `Status` is a C struct (`#[repr(C)]` in `solve.rs`, `NativeStatus` in C#):

  | Field | Type | Meaning |
  |---|---|---|
  | `phase` | i32 | 0 Initializing, 1 Breeding, 2 Finalizing, 3 Finished |
  | `step_index` | i32 | Current breeding step |
  | `target_steps` | i32 | `maxSolverIterations` |
  | `is_paused` | i32 | 1 while paused |
  | `is_canceled` | i32 | 1 once canceled |
  | `reserved` | i32 | Always 0 (keeps the next fields aligned) |
  | `work_size` | i64 | Work items in this step |
  | `work_processed` | i64 | Done so far in this step |
  | `total_work_processed` | i64 | Done in the whole search |

- `check_control(user) -> i32` is asked between batches of work: 0 keep going, 1 pause, 2 cancel. While paused, Rust asks again every 10 ms.
- Callbacks run on the thread that called `pcs_solve` and must not throw. The C# side catches handler exceptions, cancels, and rethrows them after the call.

## Search reply

```json
{ "nodes": [ { "kind": "owned", "owned": 3 }, { "kind": "owned", "owned": 5 },
             { "kind": "bred", "pal": 0, "parent1": 0, "parent2": 1, ... } ],
  "results": [ 2, 0 ], "isCanceled": false }
```

A canceled search returns no results, like the C# solver.

Paths share most of their Pals (a big search can return tens of thousands of paths built from the same few parents), so each Pal is sent once. `nodes` lists every Pal of every path, parents before children; a `bred` node's `parent1`/`parent2` are indexes into `nodes`, always earlier than itself. `results` lists the paths, best first, as the index of each path's last Pal. C# rebuilds `nodes` in order into the matching `IPalReference` types (`RustResultReader`), so each Pal is built once and shared between paths, as in the C# solver:

| `kind` | Fields | C# type | Phase |
|---|---|---|---|
| `owned` | `owned`: index into `ownedPals`; `attacks`, `training`, `gender` | `OwnedPalReference` | 2, 3.2, 3.5a |
| `compositeOwned` | `male`, `female`: two `owned` nodes (without `kind`); `gender` | `CompositeOwnedPalReference` | 3.2, 3.3 |
| `wild` | `pal`, `randomPassives`; `attacks`, `training`, `gender` | `WildPalReference` | 3.2, 3.3 |
| `bred` | `pal`, `gender`, `parent1`, `parent2` (indexes into `nodes`), `passives`, `ivs`, `passivesProbability`, `ivsProbability`, `avgRequiredBreedings`, `method`, `attacks`, `inheritance`, `effortTicks`, `expectedCakes` | `BredPalReference` | 3.3, 3.4 |
| `surgery` | `input` (index into `nodes`), `operations`, `passives`, `gold` | `SurgeryTablePalReference` | 3.5b |

- `attacks` (C# `AttackProfile`) is left out when the target has no required attacks. `masks` lists which sets of the required attacks the Pal can pass on (bit N = the target's Nth required attack); `noop` is true when it also knows an attack that can't be passed on.
- `training` (C# `LevelRequirements`) is `{ "from": 10, "to": 30 }` for a Pal that must be leveled up to learn a required attack; left out otherwise.
- On an `owned` node, `gender` is only there when a Gender Reverser changes it (it can be `"wildcard"` or `"oppositeWildcard"` too); C# calls `WithGuaranteedGender` with the reverser. On other nodes `gender` is left out for "either gender"; when it is there, C# rebuilds the either-gender Pal and calls `WithGuaranteedGender`, so it works out the extra eggs or catches itself. A pair's gender is only ever `"oppositeWildcard"`.
- In `bred`, `passives` lists the child's wanted passives, `null` for a random one; `ivs` is HP, ATK, DEF as `[relevant (0/1), min, max]`; `avgRequiredBreedings` is the egg count for either gender. `method` is `"ordinary"` or `"specialCake"` (one Special Cake per egg). `effortTicks` and `expectedCakes` are Rust's total time and Special Cake count for the node; C# doesn't use them, but `SearchParityTests` checks C#'s own numbers for the rebuilt Pal equal them.
- `inheritance` (C# `MaterializedAttackInheritance`) is on bred Pals of a search with required attacks, once their loadouts are picked: `mode` (`"baseline"`, `"normal"`, `"inheritAll"`), `parent1Loadout`/`parent2Loadout` (attack indexes, `"any"` for any attack, or `"noop"` for one the parent knows that can't be passed on; C# picks which, like its own solver), `inherited` and `childLearned` (attack indexes), and `attackProbability`. Such a node already has its own `gender` and its exact `avgRequiredBreedings` for that gender, so C# builds it with them instead of calling `WithGuaranteedGender`.
- In `surgery`, C# builds `new SurgeryTablePalReference(input, operations)`. The input may itself be a surgery node (C# merges the two, as its own solver does). Each operation is `{ "add": 3 }` (a passive index) or `{ "replace": 1, "add": 3 }`, which takes off the passive at that place in the input's `ActualPassives` first. The input already has the gender the path needs. `passives` (as in `bred`) and `gold` are Rust's effective passives and gold for the node; C# doesn't use them, but `SearchParityTests` checks C# gets the same.

## Formula checks (`pcs_check_math`, test-only)

The bridge tests (`MathParityTests`) use this to compare each ported formula with the C# original over thousands of inputs. The search never calls it.

```json
{ "gameData": 1, "gameSettings": { ... },
  "calls": [ { "fn": "passives", "parentCount": 3, "desiredCount": 2, "numFinal": 4 }, ... ] }
```

The reply is one value per call: a float's raw bits (`f32::to_bits`), a time in ticks, or an integer, and `null` where C# would reject the input. The call kinds are the `Call` enum in `math_check.rs`.

## Starting Pals (`pcs_start_candidates`, test-only)

Takes the same JSON as `pcs_solve` and returns `{ "candidates": [ ... ] }`, the Pals a search starts from, in the C# solver's order (`InitialPalBuilder.Build`). Each entry is `{ "node": <result node>, "effortTicks", "passives", "ivs" }`. `node` is what C# rebuilds; the other fields are values Rust worked out (catch time; passives with `null` for a random slot; HP/ATK/DEF as `[relevant, min, max]`). `StartCandidatesParityTests` checks both against C#.

## Time and number details

Rust matches C# to the bit: `f32` math in the same order as C#, LINQ float sums added in `double`, and `TimeSpan` multiply/divide rounded half to even (`ticks.rs`). One difference: where .NET would throw because a time is too long for a `TimeSpan` (billions of eggs), Rust caps the time at the maximum. The C# solver's effort limit removes such paths before that point.

## What the search does so far

`pcs_solve` runs the C# solver's breeding search (`search.rs`, `prune.rs`): it starts from the starting list (`candidates.rs`), breeds each new pair of kept Pals step by step, keeps the best few per kind of Pal with the C# trimming rules, and finishes with the C# final selection.

With required attacks (`attacks.rs`), each Pal also tracks which sets of them it could pass on, with or without Special Cakes, and for each kind of Pal the fastest and the fewest-cakes options are kept. At the end (`search/finalize.rs`) each path gets its actual loadouts, its egg count and time with the attack odds, and its cake count; slower paths that need fewer cakes are kept next to the fastest. "Special Cakes for attacks and passives" with no wanted passives works like cakes for attacks only, as in C#.

With Special Cakes for passives ("attacks and passives" with wanted passives), every pair also tries a Special Cake child, which inherits four passives and so has its own passive odds, and the fastest and fewest-cakes options are kept as with required attacks. At the end, paths alike in everything but time and cakes are trimmed to their best tradeoffs before the final selection.

With Gender Reversers, any two Pals can pair (never a Pal with itself): for each breeding recipe each parent is given the gender it needs, and the faster arrangement is kept. An owned Pal can take any gender, a wild Pal of a set gender needs one catch, and a bred Pal of a set gender needs no extra eggs.

With surgery (a wanted passive that supports it is in `surgeryPassives`), the search also keeps aside every Pal that would meet the target after surgery: right species, IVs, attacks, and the required passives surgery can't add, a fixable gender, at least one passive surgery can add still missing, and the required ones within `maxSurgeryCost`. Once breeding is done, those Pals and the kept target Pals get the required passives surgery can add (if affordable), then each affordable set of missing optional ones, into empty slots or over random, then unwanted passives (`search/surgery.rs`). A pair's two copies each get surgery. With `skipSurgeryPassivesDuringSearch`, required passives surgery can add aren't bred for at all if surgery can afford them all, except passives that speed up breeding. Gold then counts in the final trimming, as in C#. One C# quirk is kept: adding optional passives to a Pal that already had surgery for required ones counts the first surgery's gold twice.

Where C# breaks a tie by hash code (which changes each time a program starts), Rust uses the order Pals were created in, so the same search always gives the same list. Work is split into chunks as if on a 16-core machine, whatever the real machine, for the same reason.

`maxThreads` worker threads (0 = every core) share the work, and the list doesn't depend on how many there are: they try parent pairs and drop children that are over the time limit, no better than a Pal already kept, or slower than an earlier child of the same kind in their own piece of work (one thread would drop those too). The calling thread then checks what's left against every earlier child and records it, in pair order, exactly as one thread would. Each kind of Pal's trimming also runs on the workers. Progress and Pause/Cancel callbacks only ever run on the thread that called `pcs_solve`.

How it's checked (`SearchParityTests`): the C# solver's own result list changes between launches, and its best path can change with its thread count. So Rust is checked on its best path (time, fewest Special Cakes, and least surgery gold) against one-thread C#, on every bred Pal's time and cake count being the ones C# works out for it, on every surgery Pal's passives and gold, on attack loadouts using attacks the parent knows and giving the odds used, on giving the same list twice, and on giving the same list on 1, 2, 4, and every core. Searches with and without required attacks are checked separately. With required attacks C# can tie two Pals that only turn out different once loadouts are picked, and which one it keeps changes per launch; a best path that one of C#'s other thread counts gives is counted as C# varying, and only a few are allowed.

## Additive Pathwork capability extensions (ABI 1)

Optional export pcs_pathwork_accuracy_capabilities() returns a bitmask:
bit 0 corrected IVs, bit 1 corrected passives. Only if advertised, send the
optional top-level request field accuracy containing boolean correctedIvs
and correctedPassives. Explicit false disables each correction. Omitting the
field preserves old caller behavior. An old DLL without the export supports
only Legacy-compatible in this UI.

Optional pcs_load_bundled_game_data() returns the standard JSON success
envelope with handle, version, fingerprint (hexadecimal FNV-1a over the raw
db.json bytes, zero separator, and breeding.json bytes), and the ordered
pals, passives, attacks internal name arrays. The handle uses the existing
pcs_unload_game_data. C# checks the two embedded resources and database
revision, then uses the arrays to map request and result IDs. The native
bundle is authoritative. Legacy pcs_load_game_data remains for older
libraries/testing. A corrected legacy-upload request provides sourceVersion
to bind the verified ordered passive pool.

The response remains a fixed-plan result. Adaptive policies are not a
supported capability and must not be represented as a simple fixed tree.
