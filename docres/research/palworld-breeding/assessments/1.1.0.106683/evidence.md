# Palworld 1.1.0.106683: mechanics evidence

## Identity and methods

Review dates: 2026-12-14-19. The shipped base archive's
`Pal/Config/DefaultGame.ini`, section
`/Script/EngineSettings.GeneralProjectSettings`, contains:

```ini
ProjectName=Pal
ProjectVersion=1.1.0.106683
```

This identifies the packaged project version; no title-screen version was observed.

| Input | Identity |
| --- | --- |
| Steam app / installed build | Palworld, 1623730 / 27199634 |
| Installed depot manifest | 1623731 / 2829373939657242572 |
| Executable | `Pal/Binaries/Win64/Palworld-Win64-Shipping.exe`, 158,141,000 bytes |
| Executable SHA-256 | `034664f448e5f425a3bc6418e333dfae04671a861b9dfb699bb87e4bdb3ae1c2` |
| Architecture / preferred base | x86-64 PE32+ / `0x140000000` |
| Base archive | `Pal/Content/Paks/Pal-Windows.pak`, 41,640,263,673 bytes |
| Archive SHA-256 | `9a283ee2bbedee0b89044414773b6fd05aa7be64d38b16c0ba8419344ba7b793` |
| Operator-regenerated `Mappings.usmap` SHA-256 | `c48319ed8ccc182c03f0de85645f1e880acfadf8926a0697d8574ead0c6748e4` |
| CUE4Parse DLL SHA-256 | `98154fafa9ba4f2d0ae9ffe9e18de9fc1242bd4507ed711bbf86234cd46947ef` |
| Oodle DLL SHA-256 | `cba19529d0a3b5ec9c630e95652af01e123ae29a34a8a5f7507f5bcf23d9e82b` |

Asset extraction uses CUE4Parse with `EGame.GAME_UE5_1`, the current mappings and
Oodle. The mount asserts that `Pal-Windows.pak` is the only top-level `.pak` and
excludes subdirectories. This assessment targets shipped-base behavior; it does
not establish effective mod precedence, live world configuration or player-save
contents. The packaged `.ini` extraction does not require type mappings.

The following snapshots record serialized asset inputs. The mechanic sections
establish selected native consumers and defaults; complete effective table
binding/order and saved-output coverage are stated per mechanic. No mechanic is verified merely
by a successful decode or agreement with an older setting value.

### Serialized database selections

The packaged `DefaultEngine.ini` selects
`/Game/Pal/Blueprint/System/BP_PalGameInstance.BP_PalGameInstance_C` as
`GameInstanceClass`. Its decoded class defaults name the character, attack,
passive-manager and master-table Blueprint classes below. These selected
defaults in turn name the extracted tables:

| Class default | Property | Selected object |
| --- | --- | --- |
| BP_PalDatabaseCharacterParameter_C | MonsterParameterDataTable | DT_PalMonsterParameter |
| BP_PalDatabaseCharacterParameter_C | PalCombiUniqueDataTable | DT_PalCombiUnique |
| BP_PalWazaDatabase_C | WazaDataTable | DT_WazaDataTable |
| BP_PalWazaDatabase_C | WazaMasterLevel_DataTable | DT_WazaMasterLevel |
| BP_PalWazaDatabase_C | WazaMasterTamago_DataTable | DT_WazaMasterTamago |
| BP_PalPassiveSkillManager_C | PassiveSkillDataTable | DT_PassiveSkill_Main |
| BP_PalPassiveSkillManager_C | PassiveSkillConditionDataTable | DT_PassiveSkillEffectCondition |
| BP_PalMasterDataTables_C | PartnerSkillParameterDataTable | DT_PartnerSkillParameter |

Current construction `142f93610` validates the configured classes and creates
objects through `142f88f80` (a supplied-class NewObject path), then stores them
in the game instance. Reflected class/object pairs are GameSetting
`+0x490/+0x498`, WazaDatabase `+0x530/+0x538`, character database
`+0x598/+0x5a0` and passive manager `+0x5c8/+0x5d0`. The passive manager is
explicitly initialized through `143200290`. Settings accessor `1433d2630`
returns the game-instance object or a native class-default fallback.

The post-construction settings call `142fc5190` selects an entry from the map
at `+0x2160` and copies its payload into settings `+0x1768` through
`142fc15f0`. That copier's bounded destination ends before the breeding inputs
at `+0x1d70` and later; this call does not overwrite those inputs. These
connections support the selected Blueprint inputs on this construction path.
Complete initialization order, all fallback/override paths and individual table
enumeration contracts still require their own checks.

## Shared serialized inputs

`Pal/Content/Pal/Blueprint/System/BP_PalGameSetting`, export
`Default__BP_PalGameSetting_C`:

```text
Combi_TalentInheritNum = [3,2,1]
Combi_PassiveInheritNum = [4,3,2,1]
Combi_PassiveRandomAddNum = [4,3,2,1]
Combi_BossPalRate = 0.05
Combi_SpecialMutationRate = 0.6
Combi_SpecialMutationExtraCandidates = [
    {CharacterID=ChickenPal_Gold, Weight=5}
]
```

`Pal/Content/Pal/DataAsset/MapObject/Breeding/DA_BreedingItemEffectData`,
`ItemEffectMap`:

| Item | TalentBonusMin..Max | MutationRateBonusPercent | CombiRankBonus | BreedCount | bInheritAllActiveSkills | PassiveInheritCountOverride |
| --- | --- | ---: | ---: | ---: | --- | ---: |
| Cake02 | 1..5 | 0 | 0 | 1 | false | 0 |
| Cake03 | 0..0 | 0 | 0 | 2 | false | 0 |
| Cake04 | 1..5 | 2 | 0 | 1 | false | 0 |
| Cake05 | 0..0 | 0 | 0 | 1 | true | 4 |

These inheritance arrays, boss-rate input and item-effect values match the
[accepted 1.0.5.102999 snapshot](../1.0.5.102999/evidence.md#shared-inputs-and-arithmetic)
at `b9ecc3536eda5a1e8779c2190caf09ce2edf7817`. The special-mutation settings are
additional serialized inputs absent from that snapshot. Neither comparison
establishes unchanged native behavior or an unconditional gameplay probability.

## Child species

### Recipe and rank calculation

The ordinary selector `142ef2910` retains the accepted baseline's recipe-first
calculation. Parent Tribe getter `143008090` resolves saved CharacterID`+0x3e0`
through `142f007e0`, which returns row uint16`+0x2a`; current Tribe descriptor
`147006c70` corroborates that field. Parent gender getter `1430038c0` reads
individual`+0x3f0`, matching saved Gender`+0x10`.

```text
matching = recipe rows whose Tribe pair matches the parents in either order
for row in matching, in enumeration order:
    match each required side's gender to its parent Tribe
    if both pass (None accepts any gender): return row.ChildCharacterID
    # The native unrestricted-row fallback is also retained.
rankA, rankB = looked-up parent ranks, or zero for a missing parent row
bonus = clamp(suppliedItem.CombiRankBonus or 0, 0, 10)
sum = signed_int32(rankA + rankB)
target = bonus - (CVTSS2SI(float32(-0.5 - float32(sum))) >> 1)
return Nearest(target, excludeAllRecipeChildren=true)

Nearest(target, excludeAllRecipeChildren):
    result = None; bestDistance = 999999; ties = []
    for (id,row) in character-table order:
        skip IsBoss or IgnoreCombi
        if excludeAllRecipeChildren: skip any ID used as a child by any recipe
        distance = signed_abs(row.CombiRank - target)
        if distance < bestDistance: result=id; bestDistance=distance; ties=[id]
        else if distance == bestDistance: ties.append(id)
    if ties.count > 1:
        bestPriority = -999
        for id in ties:
            priority = lookup(id).CombiDuplicatePriority, or zero
            if priority > bestPriority: result=id; bestPriority=priority
    return result if nonempty else SheepBall
```

Nearest routine `142ef3770` is independently named by
`UPalDatabaseCharacterParameter::FindNearestCombiRank`. It reads character
table`+0xd8`, IsBoss`+0xcc`, IgnoreCombi`+0x108`, CombiRank`+0x100` and
CombiDuplicatePriority`+0x104` (priority descriptor `147008460`). Its strict
priority comparison retains the first winner at equal priority. Recipe-child
membership `142eed130`, named ContainChildCharacterID_InUniqueTable, walks the
recipe table`+0x150` and compares ChildCharacterID`+0x10`. No positive-rank
filter or same-ID self-pair shortcut appears in nearest/ordinary selection.
The positive-rank filter belongs to special-mutation candidate collection.

The ordinary rank instructions at `142ef2dbf..142ef2dd8` perform ADD,
CVTDQ2PS, load -0.5f, SUBSS, CVTSS2SI and SAR1; bytes`000000bf` at `146862e68`
confirm that literal. The item clamp is at `142ef2de9..142ef2dfb`, before the
nearest call at `142ef2e11`. Under default round-to-nearest-even and normal
nonoverflowing table inputs this reduces to `ceil((rankA+rankB)/2)+bonus`.
All 19,999 nonnegative sums through twice the largest decoded rank agree with
that reduction; five supplied item-boundary cases also passed. Altered rounding
or arbitrary int32 overflow is not covered by that friendly expression.

The recovered branch rules agree with accepted baseline `142e70570` /
`142e713c0` / `142e6b2b0` at the pinned revision. Current effective database
construction and lookup/enumeration are connected in the shipped first-load
section below. Final special overrides and delivery retain their separate
boundaries; matching rank arithmetic alone would not establish those results.

For valid parent objects, manager `142ef5ee0` next draws against settings
float`+0x1d90` (serialized Combi_BossPalRate above). On success it asks
`142ef42d0` for a matching rare form and keeps the ordinary ID if that lookup
returns None. This happens before talents, attacks, passives and gender are
generated for the chosen ID. The helper scans the same character table for
matching Tribe, IsBoss true, IsTowerBoss/IsRaidBoss false and BattleBGM other
than Predator, returning its first qualifying row. It does not require
IgnoreCombi=false. Its effective first-match winners are established under the
shipped first-load order below.

Mutation's provisional rank calculation in `142ef5250` also matches the
accepted baseline calculation, before the separate special branch:

```text
m = min(parentRankA,parentRankB); d = abs(parentRankA-parentRankB)
Q(x) = CVTSS2SI(float32(x + 0.5)) >> 1
n = max(Q(float32(float32(m)+float32(m)) * MutationRandomCoefficient),1)
target = max(Index(n)
           + Q(float32(float32(m)+float32(m)) * MutationRankCoefficient)
           + Q(float32(float32(d)+float32(d)) * MutationRankDiffPenalty) + 1,1)
provisional = Nearest(target,excludeAllRecipeChildren=false)
```

Each multiplication/addition above uses binary32, and CVTSS2SI obeys the
processor rounding state. The index draw is the clamped rand15-based array
index; it is not assumed an exact independent continuous uniform variable.
Instructions at `142ef534d`, `142ef5388`, `142ef53e2` confirm CVTSS2SI followed
by SAR1 for the three Q terms. Native setting defaults and current descriptors
are MutationRankCoefficient`+0x1e04`=0.5 (`1470a3c10`),
MutationRankDiffPenalty`+0x1e08`=0.4 (`1470a3c50`), and
MutationRandomCoefficient`+0x1e0c`=0.1 (`1470a3c90`); the names have the
Combi_ prefix. The decoded direct-parent settings CDO does not serialize
overrides for these. Ordinary item CombiRankBonus is not added by this branch.
The regular mutation path then attempts the same first-matching rare-form
replacement; the special branch below uses its different candidate conversion.

### Conditional special-mutation selection

Current native tracing establishes this part of child selection. It does not
yet establish the complete parent-to-saved-child result or an unconditional
mutation probability.

The diagnostic `UPalBreedingUtility::GenerateChildSaveParameter` at
`147506330` has code references in `142e4ae70`, which calls generation manager
`142ef5ee0`. The wrapper's assembly at `142e4af89..142e4afaa` forwards its two
byte flags separately. The manager checks its mutation flag at `142ef5f9e`;
when set, it forwards the second flag to mutation routine `142ef5250` at
`142ef5fb2..142ef5fd1`. That second flag permits special mutation; it does not
itself force the special draw to succeed.

Within `142ef5250`, after selecting a provisional mutation child:

```text
special = false
if allowSpecial and provisionalChild.CombiRank <= threshold:
    special = rand15 / 32767 < specialRate

if special:
    pool = collectSpecialCandidates(characterDatabase, extraCandidates)
    if pool is nonempty:
        candidate = pool[clampIndex(rand15, pool.count)]
    # The existing provisional ID remains the candidate when the pool is empty.
    # Non-boss candidates then go through the BOSS_-name conversion helper.
else:
    # Continue through the regular mutation species path.
```

The rate is a conditional draw inside mutation generation. It is not the outer
mutation probability. Outer helper `142e62080` separately draws against
`clamp(settings[0x1e00] + suppliedBonus, 0, 1)`; the item and camp MutationRate
inputs are connected under the farm model, while source activation remains
conditional. Two recovered production callers,
`1430ad8e0` and `14314a350`, pass special permission `0` and `1` respectively.
Their normal/combined farm roles are established below. The child
normal-farm world-egg transfer is established under the
[shared copy boundary](#shared-generated-save-copy-boundary).

The current settings bindings and native default have distinct provenance:

| Setting | Current native field / binding | Value provenance |
| --- | --- | --- |
| Combi_SpecialMutationRate | float `+0x1e1c`; name at `1470ac380`, descriptor at `1470a3dc0` | Serialized Blueprint value `0.6`, recorded above; native constructor initially writes float bits `0x3dcccccd` (approximately `0.1`) |
| Combi_SpecialMutationCombiRankThreshold | int32 `+0x1e20`; name at `1470ac3a0`, descriptor at `1470a3e00` | Native default `140`; no serialized override identified in the decoded settings export |
| Combi_SpecialMutationExtraCandidates | array `+0x1e28`; name at `1470ac3c8`, outer array descriptor name pointer at `1470a3e90` | Serialized `(ChickenPal_Gold, 5)` input recorded above |

The threshold's constructor connection is independently recoverable:
`PalGameSetting` registration `1429356b0` supplies constructor wrapper
`142935990`; its conditional tail jump at `142935996` targets `142fbe0f0`.
At `142fc04bf`, bytes `c787201e00008c000000` decode to
`MOV dword ptr [RDI + 0x1e20],0x8c`. This establishes the native default, not a
universal guarantee against settings overrides. The wrapper's on-the-fly
decompilation spans the constructor through that jump; it is not a single
analyzed function body.

Collector `142eeb460`, independently identified by the diagnostic
`UPalDatabaseCharacterParameter::CollectSpecialMutationCandidateCharacterIDs`,
uses the active character table as follows:

1. Append each distinct row ID whose `IsBoss` is false, `IgnoreCombi` is false,
   and `CombiRank` is positive.
2. For each configured extra whose character lookup succeeds, count that ID's
   existing occurrences. Append `max(0, Weight - existingCount)` copies. These
   extra records do not repeat the initial eligibility filter.

Thus weight `5` means five total slots when fewer than five exist, rather than
five additional slots. With one existing slot, four are appended. A configured
extra can also introduce an ID excluded from the initial pool if its lookup
succeeds. Duplicate configuration records do not reduce existing counts.
The mutation routine draws an index into this repeated-slot array; nominal
uniform-index probabilities are proportional to slot counts. Actual eligible
row identities, enumeration order and finite-grid draw effects have not yet
been reconciled into a current-version species probability.

Field bindings supporting the filter are:

| Character field | Native support |
| --- | --- |
| CombiRank, int32 `+0x100` | Name `14700a6e8`; descriptor `147008420` contains offset `0x100`, matching collector and mutation accesses |
| IsBoss, byte `+0xcc` | Name `14700a428`; descriptor `147007c50` points to setter `140f200d0`, whose full body bytes are `c681cc00000001c3`: `MOV byte [RCX+0xcc],1; RET` |
| IgnoreCombi, byte `+0x108` | Name `14700a750`; descriptor `147008530` points to setter `140e6c340`; its instruction is `MOV byte [RCX+0x108],1` |

After a special candidate is chosen, `142ef2720` constructs `BOSS_` plus the ID
and validates the looked-up row. Its additional predicates are
`IsTowerBoss==false`, `IsRaidBoss==false` and `BattleBGM!=Predator`.
Descriptors `147007d50` / `147007dd0` name the bools and point at setters
`14160f870` / `14160f880`. Full body bytes `c681cd00000001c3` /
`c681ce00000001c3` write 1 at `+0xcd` / `+0xce` and return. BattleBGM descriptor
`147007ec0` binds `+0xd0`; enum entry `1473f15f0` pairs name pointer
`1473f1848` (`EPalBattleBGMType::Predator`) with int64 value11. These bindings
come from the hash-identified PE's preferred-image bytes, not a running process.
A missing conversion can fall back through `142ef42d0` using the provisional
mutation child. Final replacements, saved-output preservation and the effective
database/settings bindings still require checking. These observations therefore
do not establish a final species distribution or full child-species coverage.

Four synthetic reconstruction checks passed for an already-present extra, an
extra absent from the initial pool, repeated/lower weights, and missing or
nonpositive extras. They were executed as JavaScript calculations, not against
the game. They distinguish total-slot weighting from an additive bonus; they
do not measure gameplay rates or verify the decompiler independently.

Current decoded source tables:

| Package under `Pal/Content/Pal/DataTable/Character/` | Decoded contents |
| --- | --- |
| `DT_PalMonsterParameter` | Composite naming sole parent `DT_PalMonsterParameter_Common`; 773 rows in decoded merged export |
| `DT_PalMonsterParameter_Common` | 773 rows |
| `DT_PalCombiUnique` | Plain DataTable, 266 rows |

Counts describe decoded rows, not playable species, runtime eligibility or
reachable pairings. The current special-mutation settings are retained in
[shared inputs](#shared-serialized-inputs). The current native models above
establish recipe matching, rank arithmetic, tie-breaking and conditional
special-mutation weighting. First-match order and later saved-ID transformations
are connected below. Selection results remain conditional on the supplied
activation/effect state rather than an unconditional gameplay-frequency claim.

### Changed recipe and character inputs

Compared with the accepted 1.0.5.102999 Common character snapshot
(`c17fe9072a640eea2461c5aa4933ba778c38a0514e5cad5c1a2ecfa117f4a2db`)
and recipe snapshot
(`60798f86e4ce614f90202cce13f6d1f92c9116175a88ee16dc7bb0d72c429993`),
there are 20 added character rows and eight added recipe rows, with no removed
rows in either table. All pre-existing recipe rows are unchanged. The added
recipe rows serialize `ParentGenderA=None` and `ParentGenderB=None`:

| Row | ParentTribeA | ParentTribeB | ChildCharacterID |
| --- | --- | --- | --- |
| 260 | ThunderBird | GrassPanda | ElecPanda |
| 261 | FlowerDoll | LeafPrincess | LilyQueen |
| 262 | RedArmorBird | SnowPeafowl | Horus |
| 263 | SkyDragon | BlueThunderHorse | ThunderDragonMan |
| 264 | GhostBeast | WhiteShieldDragon | BlackGriffon |
| 265 | MoonChild | GrimGirl | MoonQueen |
| 266 | SleeveRabbit | WhiteTiger | SnowTigerBeastman |
| 267 | LotusDragon | GhostDragon | BlueSkyDragon |

None of these added rows has the same unordered parent-Tribe pair as an
accepted-baseline row. Every added `ChildCharacterID` already occurs as a child
in that baseline's recipe table. These are data relationships; whether any
particular saved outcome changes still depends on the current native selector.

The following existing character-row inputs changed:

| Row | Field | 1.0.5.102999 | 1.1.0.106683 |
| --- | --- | --- | --- |
| BOSS_PlantSlime_Flower | IgnoreCombi | false | true |
| PlantSlime_Flower | IgnoreCombi | false | true |
| Quest_Farmer03_SheepBall | IgnoreCombi | false | true |
| Quest_Farmer03_PinkCat | IgnoreCombi | false | true |
| GYM_ElecPanda_Otomo | PassiveSkill1 | None | GYM_ElecPanda_Otomo |
| AmaterasuWolf_Dark_Quest_Friend | MaleProbability | 50 | 100 |
| AmaterasuWolf_Dark_Quest_Enemy | MaleProbability | 50 | 100 |

These are serialized-input comparisons connected to the native exclusion and
recipe-precedence models above. Spawn assignment and the selected delivery
contracts are established below. Added character rows include
`ChickenPal_Gold` and `BOSS_ChickenPal_Gold`; their presence alone does not prove
acquisition. The conditional special collector separately establishes the
configured Gold candidate slots.

Applying the recovered eligibility predicates to the decoded current inputs
gives 183 ordinary candidates and 260 mutation candidates, compared with the
accepted baseline's 186 and 263. No current eligible rows share both CombiRank
and CombiDuplicatePriority. Across current recipe Tribe pairs, both orientations
and None/Male/Female inputs, no valid matches overlap with different child IDs.
An independent `(distance,-priority,index)` minimization agrees with the
reconstructed current nearest-rank loop for targets1..10,000 in both modes
(20,000 checks). A separate complete tie test covers each distinct rank and
every integer midpoint of adjacent distinct ranks:365 decisive ordinary targets
and519 mutation targets. No nearest-distance tie survives the priority test in
either current eligible set. Because a nearest-distance tie can occur only at
such a midpoint or within a same-rank group, the selected base species is
independent of enumeration order for integer targets in the normal nonoverflowing
rank domain under these decoded inputs.
This conclusion does not establish the later first-match rare form.

Comparing the selected-table nearest-rank models with the pinned accepted
1.0.5.102999 inputs gives no changed winner at367 ordinary and521 mutation
decisive integer targets, including the rank/midpoint checks and outer bounds.
The three removed candidates are same-rank, same-priority aliases of retained
rows: PlantSlime_Flower/PlantSlime, Quest_Farmer03_PinkCat/PinkCat and
Quest_Farmer03_SheepBall/SheepBall. Each retained base row already precedes its
alias in the accepted first-load order and wins that tie. Common surviving
candidate ranks/priorities and the recipe-child ID set are unchanged. Removing
those aliases therefore reduces the candidate counts without changing nearest
selection in the normal nonoverflowing rank domain. This is a comparison of
the reconstructed selectors and identified tables, not a live parent-acquisition
or complete breeding-graph test. The eight new recipe pairs still change their
matching ordinary selection because recipe precedence applies before nearest.

Rare-form filtering still leaves multiple candidates for four current Tribes:
ChickenPal (BOSS_ChickenPal/BOSS_ChickenPal_Gold), PlantSlime
(BOSS_PlantSlime/BOSS_PlantSlime_Flower), WhiteAlienDragon
(BOSS_WhiteAlienDragon/SUMMON_WhiteAlienDragon_MAX), and WorldTreeDragon
(BOSS_WorldTreeDragon/BOSS_WorldTreeDragon_otomo). Under the unmodified shipped
[first-load order](#shipped-composite-first-load-order), the first qualifying
rows are BOSS_ChickenPal, BOSS_PlantSlime, BOSS_WhiteAlienDragon and
BOSS_WorldTreeDragon respectively. The ordinary Tribe-based first-match lookup
therefore does not choose Gold, Flower, SUMMON or otomo merely because those
additional candidates exist. This differs from the special collector's explicit
candidate-ID conversion and does not remove its configured Gold slots.

Applying that rare-form predicate in established first-load order to both
identified character snapshots gives315 Tribe mappings in each and no changed
first-match ID. This comparison concerns Tribe-based rare replacement; it does
not substitute that lookup for special mutation's explicit BOSS_-prefix conversion.

The absence of a native same-ID shortcut is distinct from its equivalence under
specific inputs. Every one of the260 current eligible non-boss/non-ignored rows
returns its own ID for supplied opposite-gender self-pairs with CombiRankBonus=0,
before the later rare-form draw:77 use a self-Tribe recipe and183 use nearest
selection. Each row has a MaleProbability strictly between0 and100. The three
accepted-baseline alias counterexamples named above are now ignored inputs and
are outside this eligible-parent set. Thus a same-ID shortcut agrees with this
current, zero-bonus ordinary selection domain; it is not a separate native rule.

Checking both opposite-gender orders for all260 rows and supplied bonuses0..10
gives5,720 conditional cases. Bonuses0..4 preserve every self-result; bonuses5..9
change132 rows, and bonus10 changes163. For example, Anubis has rank480;
supplied bonus5 gives target485, where BlackMetalDragon wins the nearest-distance
priority comparison. All four shipped item-effect rows listed above have bonus0,
so this is a distinguishing supplied-input example, not a shipped cake effect.
Mutation, rare conversion, explicit parent overrides and final delivery retain
their own branches. No acquisition or complete live breeding-graph claim follows.

The current Common character JSON has SHA-256
`1216ea2cff9af86221ace08e9e1ea54e4de60d458b4411cfa484edb00ed7f31a`;
the recipe JSON has SHA-256
`efd81ae473846d5b5ddd94c0f610ee8b1907b3e9571678db25bd48ac54c553b0`.
Both Gold rows have rank3080, priority308000 and IgnoreCombi=true;
ChickenPal_Gold has IsBoss=false, while BOSS_ChickenPal_Gold has IsBoss=true,
both boss exclusions false, and BattleBGM FieldBoss_Tier_5. Gold is absent from
the 260 initial special candidates, and its configured extra contributes five
slots, yielding265. Nominal uniform selection assigns those slots5/265, or1/53,
before conversion, conditional on special-branch entry and the supplied table/
settings binding. This is not an unconditional breeding rate or measured frequency.

The current provisional mutation candidates at or below the native rank140
threshold are exactly GhostDragon_Fire (140) and DomeArmorDragon (30).
A concrete rank-gate example uses two valid supplied DomeArmorDragon parents
of opposite saved genders; their row has MaleProbability50 and rank30. With the
recovered default coefficients and nearest-even float32 operations, the mutation
index count is3 and the possible targets are16,17,18. All three select provisional
DomeArmorDragon, whose rank30 passes the threshold. This confirms that the
rank gate is reachable under those supplied inputs; it does not establish how
players acquire the parents or that a facility is active. The normal farm still
passes special permission0. With permission1, successful special entry and the
configured slot draw, selecting ChickenPal_Gold converts to the existing
BOSS_ChickenPal_Gold row. Gold is neither an ordinary recipe child nor a normal
nearest candidate. No unconditional Gold frequency or RNG-independence claim
follows from this finite rank/index reconstruction.

## Child gender

### Generation assignment

Current helper `142f0cf60` reads the selected character row's signed int32
`MaleProbability` at `+0xfc`. Mutation routine `142ef5250` contains the same
branch sequence inline. For the generation inputs traced here:

```text
if row is missing or MaleProbability < 0: gender = None
else if MaleProbability == 100: gender = Male
else if MaleProbability == 0: gender = Female
else:
    x = float32(rand() & 32767) * nativeFloat32Constant
    gender = Female if MaleProbability <= x else Male
    # The constant is approximately 0.003051851 (percent scale).
```

Ordinary manager `142ef5ee0` stores the helper's result at child byte `+0x10`;
mutation writes that byte after its species selection. Common initializer
`142ef6160` does not overwrite it in the recovered body. This matches the
generation calculation in the accepted 1.0.5.102999 report at
`b9ecc3536eda5a1e8779c2190caf09ce2edf7817`; route preservation is established
under the shared copy/pickup/hatch model. Parent genders used in recipe matching are separate
inputs from this child's draw.

Current field and enum support:

- `MaleProbability` name `14700a6d8`, descriptor `1470083e0`, offset `0xfc`,
  matching the helper's int32 load and comparisons.
- Saved `Gender` name `14710b1f8`, descriptor `147108b90`, offset `0x10`.
  Its enum getter `142b4bc10` uses registration block `148c16078`, which names
  `EPalGenderType` and enumerator array `1473f1f50`. That array contains the
  current name/value pairs `None=0`, `Male=1`, `Female=2`, with names at
  `1473f1f80`, `1473f1f98`, `1473f1fb0`.

The [shared save-transfer model](#shared-generated-save-copy-boundary) connects
dynamic eggs, hatch installation and successful storage/pickup. The normal farm's
initial world-egg creation joins that same model. No
gameplay-frequency measurement or exact finite-grid probability comparison was performed.

The decoded character table is identified under [child species](#child-species).
The native type/layout, threshold and fixed/absent cases are established above;
direct copy/install and legacy pickup transformations are established below.
The normal-farm creation join preserves the generated gender through that
saved-output model.
The two changed `MaleProbability` inputs are retained in the
[character comparison](#changed-recipe-and-character-inputs); no current-version
assignment probability is inferred solely from those values.

## Child passives

### Recovered generation branches

Current helper `142f136d0` writes `PassiveSkillList` at child `+0x90` from
the distinct union of parent lists (individual `+0x470`, save-relative `+0x90`).
Outer array descriptor `147109500` binds `PassiveSkillList`, name `146f15030`,
to that saved offset. The ordinary and positive-item-override branches match
the accepted 1.0.5.102999 generation model:

```text
pool = ordered_unique(parentA.passives + parentB.passives)
if item.PassiveInheritCountOverride > 0:
    target = min(override, 4)
    inherit up to target distinct entries by index draw and removal
    append RandomFill(existing, target - achievedCount)
else:
    target = WeightedIndex(Combi_PassiveInheritNum) + 1
    inherit up to target distinct entries by index draw and removal
    if achievedCount < 4:
        k = WeightedIndex(Combi_PassiveRandomAddNum)
        if k >= 0: append RandomFill(existing, min(k, 4-achievedCount))
```

The two float-array descriptors `1470a38c0` and `1470a3940` bind settings
`Combi_PassiveInheritNum` and `Combi_PassiveRandomAddNum` to `+0x1d70` and
`+0x1d80`. Item descriptor `146f62760` binds `PassiveInheritCountOverride`
to int32 `+0x18`. Current serialized values are in
[shared inputs](#shared-serialized-inputs).

Random filler `1431fd000` retains the baseline's post-removal vector mismatch:

```text
keys = current ordinary-pool keys
local = copy(manager.weights_at_0x418)
total = manager.total_at_0x410
remove exclusions from keys and local; subtract their weights from total
repeat requestedAttempts times:
    if keys are empty: stop
    ticket = rand() % total
    for i in local indices:
        if ticket < local[i]:
            append selected key if absent
            subtract local[i] from total; remove keys[i] and local[i]
            break
        ticket -= manager.originalWeights[i]  # not the compacted local vector
    # A fall-through still consumes this attempt.
```

For synthetic original weights `[1,3,5]`, removing the first key leaves local
`[3,5]`; ticket 7 falls through in the recovered loop but selects the second
remaining key with conventional local subtraction. Four reconstruction checks
passed: initial alignment, first-key removal, last-key removal and that accepted
baseline witness. Exhaustively mapping synthetic `[5,100,100]` after first-key
removal gives 100 tickets for the first remaining key, 5 for the second and 95
fall-throughs. This is a counterexample under supplied synthetic inputs, not
the current shipped pool's failure rate or a gameplay measurement.

The established [shipped first-load pool](#shipped-composite-first-load-order)
also supplies a current-data witness. With only its first key, CraftSpeed_up3
(weight5), excluded before one fill attempt, all7,355 integer tickets were
enumerated through the reconstructed loop:95 fall through without adding a
passive. A conventional aligned-vector selector succeeds for all7,355. With
no exclusions, all7,360 tickets match the row weights; excluding only the last
key, ReloadSpeedUp_Passive, gives no fall-through. These are exhaustive ticket
maps for the stated inputs, not independent in-game trials. The ratio95/7,355
is a nominal uniform-ticket share for that single state, not an unconditional
egg/spawn failure rate or a claim about subsequent draws after more removals.

Manager initializer `143200290`, identified by
`UPalPassiveSkillManager::Initialize`, reads its configured table at `+0x28`.
It appends ordinary-pool keys/weights when `AddPal` is true, builds the separate
high-rank pool when `AddPal && Rank>3`, and builds the mutation pool when
`AddMutationPal` is true. Mutation-pool construction has no rank filter.
The `AddWorldTreePal && Rank==5` branch belongs to the separate World Tree
pool and matches the accepted baseline; it must not be applied to mutation rows.

Current boolean descriptor/setter bindings are `AddPal`: `1472c7700` ->
`140e6d230`, bytes `c6414201c3`; `AddMutationPal`: `1472c77f0` -> `141790a80`,
bytes `c6414501c3`; `AddRarePal`: `1472c7750` -> `140f57cd0`, bytes
`c6414301c3`; `AddWorldTreePal`: `1472c77a0` -> `140b9ea80`, bytes
`c6414401c3`. These bind row bytes `0x42`, `0x45`, `0x43`, `0x44` respectively.
The changed ranks on the five serialized mutation rows do not exclude those
rows at this initializer branch. This is not a statement about every consumer
of their ranks or effects.

Mutation routine `142ef5250` composes passives as follows. Without a positive
item override, it takes nonempty mutation/high-rank draws, removes those names
from the distinct parent union, fills from parents up to four, then requests
ordinary random filling for any shortage. With a positive override, it first
runs `142f136d0`, draws a high-rank name excluding the result, draws a mutation
name excluding the result and that high-rank choice, prepends the choices and
truncates to four. The current selector wrappers are `1431fce10` (high-rank
pool) and `1431fcdd0` (mutation pool), both using `1431fcea0`. That selector
skips exclusions in the original key/weight index space and subtracts the same
weight vector it compares; the ordinary filler's mismatch does not apply to it.

The selected manager construction is connected under shared inputs. Its shipped
first-load key/weight alignment is established below. The normal farm's initial
world-egg creation join is established; nominal ticket calculations are
separate from measured gameplay frequencies. The
calculation observations do not establish unchanged overall passive behavior
or a new version-specific failure rate.

Inheritance/random-addition arrays and item overrides are retained in
[shared inputs](#shared-serialized-inputs). The passive composite
`Pal/Content/Pal/DataTable/PassiveSkill/DT_PassiveSkill_Main` names the sole
parent `DT_PassiveSkill_Main_Common`; its decoded merged export has 1,942 rows. The Common table has
85 rows with `AddPal=true` and five with `AddMutationPal=true`.

The native models establish pool predicates, count interpretation, parent-source
handling and item/mutation composition. Decoded flags alone would not establish
them. The native first-load contract below supplies their effective order;
later saved-list changes remain separate dependencies.

The ordered `(row name, LotteryWeight, Rank)` projection of `AddPal=true` rows
matches the accepted 1.0.5.102999 snapshot
(`a405785eae0c0e246f248dc9c246db024213bab48c1e87053f873af6dcf7cb91`).
The five `AddMutationPal=true` rows retain their identities, relative order and
weight 100, but each changes `Rank` from 4 to 6:

```text
MutationPal_Babysitter
MutationPal_Mutant
MutationPal_Immortal
MutationPal_ExplosionResist
RideJumpCount_Increase2
```

The current initializer includes all five mutation rows despite Rank6, and the
original-index mutation selector uses those entries without a further rank test.
This establishes their selection-pool membership, not every effect of the rank
change in other consumers.

### Shipped composite first-load order

For the selected, unmodified shipped tables at first load, native row enumeration
preserves first-seen serialized key order. This is a static load-path and input
reconstruction, not a runtime snapshot or a claim about later table edits.

Current CompositeDataTable getter `1452b17f0` and constructor `1452b4310`
install vtable `147d32738`; DataTable getter `1452e3070` and constructor
`1452dc880` install `1469add98`. Composite serialization at slot`+0xd0`,
`1452d2540`, sets the loading flag, delegates to DataTable `1452f4440`, loads
parents and rebuilds through `1452d7cf0`. Its empty-table override `1452c32d0`
retains the parent list during loading and clears row storage through
`1452e2280`. The checked noncyclic rebuild uses the parent array at`+0xb0`.

DataTable's loading branch empties row storage and calls `1452e4d60`:

```text
read serialized row count
reserve row map at table+0x30
for each serialized row:
    read FName; allocate, initialize and deserialize row
    insert key and row pointer through 1412d7630
```

Reservation `140eb5050` pushes new free slots from highest to lowest; a fresh
reservation is consumed as slots0,1,...,N-1. Insertion `1412d7630` consumes the
free head or appends. A repeated key replaces its existing slot and frees the
temporary slot; rehash `140c97540` changes bucket/link fields without moving
entries. Row-map getter `140ead6e0` has bytes`48 8d 41 30 c3`, returning table`+0x30`.

Rebuild `1452d7cf0` clears the composite's rows, visits parents in array order,
and for each matching row struct copies non-null rows in occupied-slot order.
Copy helper `1452ded40` removes an existing destination key through `1452f0840`,
allocates/copies the supplied payload and adds through
`1452dee90` -> `1412d7630`. Removal of an absent key makes no mutation.
Assembly at`1452d865f` loads the row pointer into R8, `1452d8669` the key into
RDX and `1452d866d` the destination into RCX before the call at`1452d8670`;
the decompiler's omitted row argument is not treated as a missing payload.
The iterator `140b92cb0` selects the lowest remaining set bit before advancing
to the next allocation word. Row-name enumeration
`1452e3360` -> `1412d7e50` consequently walks occupied slots in ascending order.

The following decoded composites each name exactly one `_Common` parent with
the same row struct. Main and Common exports have equal keys, values and key
order; none has case-fold-colliding row names. Clearing and copying that sole
parent therefore yields the same order as the composite's own serialized rows.
General multiparent duplicate precedence is outside this configuration.

| Selected table | Equal ordered main/Common rows | Row struct |
| --- | ---: | --- |
| DT_PassiveSkill_Main | 1,942 | PalPassiveSkillDatabaseRow |
| DT_PalMonsterParameter | 773 | PalCharacterParameterDatabaseRow |
| DT_WazaDataTable | 398 | PalWazaDatabaseRaw |
| DT_WazaMasterLevel | 5,962 | PalWazaMasterLevelDataRow |

The selected DT_PalCombiUnique and DT_WazaMasterTamago are plain DataTables,
containing266 and7,120 rows with row structs PalCombiUniqueDatabaseRow and
PalWazaMasterTamagoDataRow respectively. Their row names also have no case-fold
collisions. They use the same first-seen DataTable load/enumeration contract,
without a composite-parent rebuild. Tamago JSON SHA-256 is
`c14d6e1d79329d4b9caea99dd4ac4fec2d75e081a9c0dc8cd0c9d96d74c6c5fe`;
the recipe identity is recorded under child species. Repeated PalId/WazaID
values in distinct Tamago rows remain separate slots through its append callback.

The decoder bridge is supported by the identical CUE4Parse DLL identified in
[methods](#identity-and-methods), also used by the accepted 1.0.5.102999 report
at`b9ecc3536eda5a1e8779c2190caf09ce2edf7817`. Its checked UDataTable.Deserialize
token`0x0600158e` has IL SHA-256
`f071d3624ee0781b65e7871270e110c7cfe18631f0b5a2f15c152de9c8fcb57d`.
The supplied GAME_UE5_1 path reads each FName/payload into the dictionary in
archive order; WriteJson token`0x0600158f` serializes RowMap without sorting.
The accepted [decoder excerpt](../1.0.5.102999/evidence.md#shipped-composite-first-load-order)
records the loop and excluded special-game branches for that identical DLL.

A fresh fixture on .NET10.0.12 inserted the actual 1,942 CUE4Parse FName keys,
using their actual dictionary comparer, and serialized them through the exact
Newtonsoft assembly. Replacing every seventh key (278 replacements) preserved
both dictionary and JSON-property order for each current passive export.
The newline-joined key sequence has SHA-256
`8fed24615a57aecf67f41eb98cb105360cc20afd1ae1f48ba2b3affae650b026`.
Newtonsoft.Json.dll SHA-256 is
`a28c251dfe36d881e9e2462e171441b8b0ec156fe3f452602c9149b1b9efe05b`.
The re-extracted passive main/Common JSON hashes are respectively
`2372911ba3bc2196f49783ae9bd3edf2056e698911338ac304140200c06af2b2` and
`210839ff501adf86f18d6218648cf66d10ba09a4eb70ab41017305d0e02e5a4d`.
This fixture checks decoding/output order; native preservation is established
separately above.

Fresh passive-manager construction `142a814f0` starts with empty pools.
Initializer `143200290` enumerates the selected table and, in that same iteration,
inserts each accepted row and appends its LotteryWeight. Pool insertion
`1431eae00` takes a free slot or appends; copy `1431e8ff0` preserves the FName,
rank and weight. The duplicate-key replacement in `14321d530` is not reached
for these distinct first-load keys. Rehash `1431aa7e0` changes links/buckets,
not entry positions. Thus fresh candidate keys and weight vectors are aligned.

| Pool predicate | Manager pool / weights / total offsets | Count | Total weight |
| --- | --- | ---: | ---: |
| AddPal | 130 / 418 / 410 | 85 | 7,360 |
| AddPal and Rank>3 | 310 / 448 / 440 | 12 | 60 |
| AddRarePal | 180 / 430 / 428 | 1 | 100 |
| AddWorldTreePal and Rank==5 | 360 / 460 / 458 | 7 | 35 |
| AddMutationPal | 3b0 / 478 / 470 | 5 | 500 |

Offsets are hexadecimal. The complete ordinary ordered key/weight snapshot is
identical to the accepted [85-row snapshot](../1.0.5.102999/evidence.md#shipped-composite-first-load-order)
at`b9ecc3536eda5a1e8779c2190caf09ce2edf7817`; its twelve weight-5 rows are exactly
the Rank4 high-rank subpool in that relative order. The five mutation keys and
their current Rank6/weight100 values are listed above. This establishes the
initial vectors only. The ordinary filler's later compacted/original-weight
mismatch remains present after removals; initial alignment does not repair it.

## Child attacks

### Generation and learned availability

Current generation helper `142f15030` constructs an ordered distinct union of
the two parent equipped-getter results, retaining only attacks accepted by
`143415430`. That predicate blocks missing rows or `IgnoreRandomInherit` at row
byte `+0xb`; descriptor `1474a8000` and setter `141613600`, bytes
`c6410b01c3`, bind the named field. It does not separately check `DisabledData`.
Parent getter `143003340` uses saved `EquipWaza` at individual `+0x438`, unless
its override/cache fields `+0x768`, `+0x770`, `+0x778` select the alternate list.
It is not the parent's overall learned-availability query.

```text
mastered = []; starting = []
if eligible parent union is nonempty:
    choose one index; add that attack to mastered and starting
for (attack, level) in child's learning map:
    if level == 1 and attack != None: add_unique(starting, attack)
if supplied item.bInheritAllActiveSkills:
    for eligible attacks in parent A then parent B getter order:
        add_unique(mastered, attack); add_unique(starting, attack)
child.MasteredWaza = mastered
child.EquipWaza = first three starting entries
```

Item descriptor `146f626f0` points to setter `140d25780`, bytes `c6411401c3`,
binding `bInheritAllActiveSkills` to byte `+0x14`. Saved array descriptors
`147109090` and `147109170` bind `EquipWaza`/`MasteredWaza` to `+0x58`/`+0x68`.

Mutation extra-attack helper `142ee8260` requests the selected species'
element and strength value 3. `143412120`, named by
`UPalWazaDatabase::GetWazaListByElementAndStrength`, invokes predicate
`1434096d0`: matching element byte `+0xa`, strength byte `+0x72`, clear
`IgnoreRandomInherit` and clear `DisabledData` byte `+0x71`. Disabled descriptor
`1474a8930` and setter `14160f7f0`, bytes `c6417101c3`, bind that last flag.
Enumerator record `147400f50` pairs name `EPalWazaStrength::Strong` at
`147400fb0` with value 3. A selected extra is added uniquely to MasteredWaza
and equipped if absent, appending below three slots or replacing the last slot.

Current learned availability is established independently of starting equipment.
The `HasMasteredWaza` native registration pair at `147110690` reaches exec
`1429770d0`, native `1430095c0`, then availability routine `1430033e0`:

```text
result = ordered_unique(saved.MasteredWaza)
for (attack, learnLevel) in GetLearningMap(saved.CharacterID):
    if signed_int32(learnLevel) <= unsigned_byte(saved.Level):
        result.add_unique(attack)
return result
```

That routine reads individual `+0x448`, `+0x3e0`, `+0x400`, not EquipWaza.
`HasMasteredWaza(None)` separately returns false. Default save constructor
`14284cb40` writes qword `0x101` at save `+0x20`, giving initial level byte 1;
the generation initializer forwards that level. Natural level-one attacks can
therefore remain available even when only stored in starting equipment or
truncated from it. The recovered calculation matches the accepted baseline;
equipment truncation alone is not evidence of lost inherited availability.

The character ElementType1 descriptor `147007020`, name `146fc2d98`, binds
row byte`+0x50`, matching the extra-attack helper's character input. A different
owner has another descriptor with the same name at offset`+0xd8`; that offset
is not substituted for this row layout.

Selected learning-table/replacement-map contracts are connected below, with
first-load table order under child passives. The shared saved-output section
connects hatch, same-handle installation and legacy inventory-save application.
Species-specific overrides, notification recipients and subsequent world-drop
pickup remain outside those bounded preservation results. These calculations
do not yet verify the whole mechanic for this version.
`Pal/Content/Pal/DataTable/Waza/DT_WazaDataTable` and `DT_WazaMasterLevel` each name
their corresponding sole `_Common` parent. Their decoded merged exports and
Common tables contain 398 attack rows and 5,962 learning rows. These are data
counts, not counts of inheritable attacks or learned contents for a specified Pal.

Comparing Common-table row keys and decoded field values with the retained
1.0.5.102999 exports gives 13 added attack rows, no removed rows, and six changed
existing rows; the learning table has 190 added rows, no removed rows and no
changed existing rows. All added learning rows have `PalId` values absent from
the old learning table. All 13 added attack rows serialize
`IgnoreRandomInherit=true`, `DisabledData=false` and `Strength=None`. The recovered
parent-inheritance and mutation Strong/element selectors therefore exclude them.

Across the identified old/current table snapshots, the ordered named-ID
projection of IgnoreRandomInherit=false rows is identical:103 distinct attack
IDs, with no None or MAX entry. This is an eligibility projection, not a global
uniform draw; inheritance still selects from the supplied parents' equipped
union. Adding the mutation selector's DisabledData=false and Strength=Strong
filters also gives identical ordered named-ID lists for every element:

| Element | Strong candidates |
| --- | ---: |
| Water | 2 |
| Normal | 3 |
| Leaf | 3 |
| Ice | 2 |
| Fire | 3 |
| Electricity | 7 |
| Earth | 2 |
| Dragon | 4 |
| Dark | 4 |

None of these element lists has duplicate named IDs. These comparisons preserve
the selector inputs rather than treating changed damage/display fields as
changed inheritance odds. They do not establish numeric-enum migration or final
delivery by themselves.

| Common export | Previous snapshot SHA-256 | Current snapshot SHA-256 |
| --- | --- | --- |
| DT_WazaDataTable_Common | `bb2f645af212077d59906af9a24363345e2e65ca6947deed8b44f915616e0ac5` | `3e27a82cebe7634de07e2762833bad165e233266ddc7ad11e667f7104fe08f7d` |
| DT_WazaMasterLevel_Common | `797ace5d2192ff0bf3b8464c3786a5d614a97b8a0fa87567e5f3efec2d79d9ae` | `0897d51ac1691c60c97001b85d58d7a51a114ae689b09d81ed5c6ad5284586f9` |

The changed attack fields include power/display values, execution conditions,
explosion-damage classification and one decoded enum identity. In row
`NewRow_390`, the old `WazaType=EPalWazaID::MAX` becomes
`EPalWazaID::WorldTreeDragon_PartnerSkill`. That decoding difference alone does
not establish a gameplay rename or changed attack: the old decoder's enum
coverage has not been reconciled with the current named value.

Cake05's serialized all-inheritance flag is in [shared inputs](#shared-serialized-inputs).
The native generation/availability model above establishes equipped/mastered
sources, eligibility and item/mutation handling. The following learning-input
model connects selected tables. The normal farm's initial world-egg creation
join is established under the shared copy boundary.

### Learning inputs and replacement

Current GetMasterableWaza_Level `143410720` reads database member`+0x80` and
dispatches callback `143409520`. For each visited row, that callback resolves
PalId`+0x8` through `1433ceba0`, compares it with the requested species, then
inserts WazaID`+0x10` and Level`+0x14` into the result map. Tamago getter
`143410830` reads member`+0x88` and callback `1434095a0`: matching resolved
PalId rows append WazaID directly, without deduplication or a level filter.
Descriptors `1474a7510` / `1474a7560` bind those members to
WazaMasterLevel_DataTable / WazaMasterTamago_DataTable.

The replacement helper obtains the PalReplaceSetting class default through
`142ae5c90`, checks its map`+0x28`, and returns the input unchanged on no match.
The class getter registers PalReplaceSetting with config name Game.
CharacterIDReplacer descriptor `14734e0d0` binds the map and carries property
flags`0x0010000000004001`, including Config. The current packaged DefaultGame.ini
(41,613 bytes, SHA-256
`329187fffeade60737afb9122e0666814ce1a33f647a182fee9b52e12055b164`) contains:

```ini
[/Script/Pal.PalReplaceSetting]
CharacterIDReplacer=((Gorrila,Gorilla))
ItemIDReplacer=()
```

Current constructor`14329b570`, reached through registered wrapper`142ae7c50`,
initializes the CharacterIDReplacer map empty; it does not supply additional
native alias entries. A scan of all89 `.ini` files in the asserted shipped-base
archive finds CharacterIDReplacer only in that DefaultGame.ini line145, with
the hash above. This establishes the packaged alias input without assuming an
external configured installation has the same map.

The decoded learning input contains5,962 rows across739 PalIds, no duplicate
(PalId,WazaID) pairs, no None attack entries, and a level-one entry for every
PalId. It has no Gorrila and eight Gorilla rows. Tamago contains7,120 rows across
284 PalIds, no None attack entries and32 repeated (PalId,WazaID) pairs; for
example BOSS_Umihebi repeats SandTornado. It also has no Gorrila. Under that
shipped alias input, neither table gains an alias-induced collision. Tamago
duplicates remain separate candidate slots, rather than a uniform distinct set.
The selected table load/visitation contract is established under
[first-load order](#shipped-composite-first-load-order). External configuration,
runtime map mutations and their precedence are outside this shipped-base input
claim; the replacement helper still consumes the actual map at its call.

## Child IVs

### Generation calculation

Current ordinary helper `142f147e0` reproduces the accepted 1.0.5.102999
generation source-selection model at `b9ecc3536eda5a1e8779c2190caf09ce2edf7817`:

```text
draw fresh random HP, Shot and Defense in inclusive 0..100
choose a parental source separately for each of those three stats
category = WeightedIndex(Combi_TalentInheritNum)
if category == 2:
    take all three parental sources
else:
    branch = Index(3)
    if category == 1:
        branch 0: parental HP, Shot, Defense
        branch 1: parental HP, Defense; random Shot
        branch 2: parental HP, Shot; random Defense
    else:
        branch 0: parental HP only
        branch 1: parental Shot only
        branch 2: parental Defense only
if an item effect exists and TalentBonusMax > 0:
    add a separate inclusive Min..Max draw to each selected value
    clamp each result to 0..100
write HP, Shot, Defense; copy Shot into Melee
```

The final `else` also covers a failed selector; the shipped positive weights
do not require that failure case. Current weighted selector `142cc6830` collects
positive weights with their original indices, draws against their sum and
returns an index, or `-1` when it cannot select. Callback `142ccc020` reads a
float32 weight directly (`MOVSS XMM0,dword ptr [RDX]`).
`Combi_TalentInheritNum` name `1470ac1d8` and outer array descriptor
`1470a3840` bind the consumed settings array to `+0x1d60`; its float element
descriptor is `1470a3800`. The current `[3,2,1]` values are recorded in
[shared inputs](#shared-serialized-inputs).

These categories are not literal inherited-count labels. Under nominal
independent uniform draws, the inherited-source count probabilities are:

| Parental sources used | Nominal probability |
| --- | --- |
| One | `1/2` |
| Two | `2/9` |
| Three | `5/18` |

Source labels are distinct from numerical matches: a fresh random value can
equal a parent. Nine synthetic `(category, branch)` comparisons against the
accepted baseline source table passed, including all three middle-category
branches. The nominal mixture was also checked. These are reconstruction
checks, not game execution, measured RNG independence or exact finite-grid rates.

Mutation routine `142ef5250` bypasses ordinary inheritance and its item-talent
bonus branch. For regular mutation it draws fresh talents from the configured
minimum through 100; the native minimum default is 90. On its successful
special-mutation branch it writes 100 to all four talent bytes. Settings name
`Combi_MutationMinTalent` at `1470ac348` and byte descriptor `1470a3d20` bind
that minimum to `+0x1e18`; constructor `142fbe0f0` initializes the adjacent
minimum/rank bytes with word `0x035a` (instruction `142fc04ac`, bytes
`66c787181e00005a03`). The selected `BP_PalGameSetting` directly derives from
PalGameSetting and supplies no serialized `Combi_MutationMinTalent` override.
The [settings construction path](#serialized-database-selections) instantiates
that class; its post-construction preset copy targets `+0x1768` through a payload
ending before the breeding inputs. Copier `142fc15f0` and its container-copy
helper `14105c1c0` therefore do not overwrite `+0x1e18`. Under this selected
initialization path, the regular mutation minimum remains90. A complete decoded
`MOV`-operand query over `142c00000..1434e0000` found that constructor as the only
site explicitly using displacement `0x1e18`. This corroborates that default;
it is not an exhaustive indirect-writer inventory or a claim about modified
settings and arbitrary later runtime overrides.

Current saved-talent bindings distinguish these byte fields from similarly named
int32 fields in another structure:

| Saved field | Descriptor | Byte offset |
| --- | --- | --- |
| Talent_HP | `147109200` | `0x80` |
| Talent_Melee | `147109250` | `0x81` |
| Talent_Shot | `1471092a0` | `0x82` |
| Talent_Defense | `1471092f0` | `0x83` |

Their names are at `147015ae8`, `14710b4d0`, `147015b10`, `147015b20`
respectively. Parent CharacterID getter `143002140` reads at individual `+0x3e0`;
the inheritance routine's source loads at `+0x460`, `+0x462`, `+0x463` are the
corresponding save-relative HP, Shot and Defense bytes. Its terminal stores are
child `+0x80`, `+0x82`, a Shot copy at `+0x81`, and `+0x83`.

Special helper `142f01630` writes a separate array at child `+0x2e0`; common
initializer `142ef6160` reads talents to initialize derived values. Their
recovered writes do not replace these talent bytes. The shared save and pickup
models below establish direct hatch/install and extra-egg transformations.
The normal farm's initial world-egg creation join is established; the
additional-egg common-drop route is established below. No new
ordinary-IV behavior change is established by the generation comparison alone.

## Shared generated-save copy boundary

One output branch in `1431359d0` applies setter `142f6a120` after obtaining an
item's dynamic data and checking it against class getter `14290f230`, which
names `PalDynamicPalEggItemDataBase`. The setter forwards to save assignment
`1428cb900` at the egg object's `+0x78` member. That assignment copies
CharacterID `+0`, Gender `+0x10`, all four talent bytes `+0x80..83`, the attack
arrays at `+0x58`/`+0x68` and the FName array at `+0x90`. Array helpers
`140b8ba10` and `140d3d7f0` copy the source count and respectively `count*2`
and `count*8` bytes, preserving order and duplicates without a new draw.

This is a bounded preserving assignment, reached when creation wrapper
`143045a30` returns zero and the resulting slot/dynamic-data guards succeed.
That wrapper forwards to `143045a80`, which performs item validation and creation
and returns its operation result. The connected hatch/install path below extends
this result. The normal farm's separate world-egg route below reaches the same
dynamic-save boundary. Delivery failures remain distinct from successful saved outputs.

### Normal-farm world egg through saved contents

Normal producer `1430ad8e0` passes its generated save to `1430adae0`. The latter
creates typed initialization objects, including
PalMapObjectModelInitializeExtraParameterInitialCharacter (`1429f49c0`). Its
assembly retains the generated-save argument R8 in the first callback's capture
at `1430adb26`; the callback address is installed at `1430adb35` and invoked at
`1430adbaf`. Callback `14308be00` is the following preserving assignment:

```text
InitialCharacter.save_at_0x28 = CopySave(capturedGeneratedSave)  # 1428cb900
```

The other three callbacks copy the farm's two-word metadata at `+0xb0/+0xb8` (`14308bc70`),
write a separate initialization boolean false (`14308bc20`), and supply a
one-byte initialization list containing4 (`14308bbd0`). None writes the child
save. The created-model completion `14309b570` only records the returned
two-word map-object identity in the farm's array at `+0x238`, under its result
guard; it does not rewrite the egg's contents.

Creation `1431800d0` selects the element's configured map-object ID, with item
mode1/2 selecting the World Tree/mutation IDs instead. Native property bindings
are `PalEggMapObjectIdMap` at settings `+0x1da8` (descriptor `1470a3b40`),
`PalEggMapObjectId_WorldTree` at `+0x1df8` (`1470a3b80`) and
`PalEggMapObjectId_Mutation` at `+0x1e10` (`1470a3cd0`). Their name pointers
are `1470ac258`, `1470ac290` and `1470ac328`; the descriptors' offset words
match those reads. The selected Blueprint supplies these IDs:

| Mode | Map-object IDs |
| --- | --- |
| Element map | PalEgg, PalEgg_Fire, PalEgg_Water, PalEgg_Leaf, PalEgg_Electricity, PalEgg_Ice, PalEgg_Earth, PalEgg_Dark, PalEgg_Dragon |
| World Tree | PalEgg_WorldTree |
| Mutation | PalEgg_MutationPal |

The shipped map-object table maps those eleven IDs to the corresponding
`BP_MapObject_PickupItem_PalEgg` classes, using the same suffixes. All eleven
decoded defaults inherit `BP_MapObject_PickupItem_PalEgg_Base` without a
ConcreteModelClass override. The base directly inherits native PalMapObjectPalEgg
and selects native PalMapObjectPalEggModel. Its raw `.uasset` SHA-256 is
`9a14a0e945da71761332554cd5eec9b89f795c10b66d6e8dcc43fbc6e9848409`;
the decoded base default JSON SHA-256 is
`a133369b22a7f10b92b591f1041318640e8456e099d8a8f7dd280d583db00e2b`.
These exports use the matching archive, mappings and decoder identified above.

Creation joins the established map-object loader through `14312a9c0` ->
`14312a390`, retaining the initialization objects. The selected native model's
vtable `1471fd3d0` resolves initialization slot `+0x3a8` to `1431431c0` and
item-building slot `+0x478` (entry `1471fd848`) to `14313b0f0`.
The initializer invokes that item-building slot with the same extra objects.
The builder creates the metadata-selected dynamic egg, finds the typed
InitialCharacter extra (kind10), checks PalDynamicPalEggItemDataBase, then
calls `142f6a120(dynamicEgg, extra+0x28)`. That setter copies the generated save
into dynamic data `+0x78`; a successful item therefore retains species, gender,
talents, mastered/equipped attacks and passive order/duplicates from generation.
`14313a310` carries the resulting item records into the container initialization
parameters; the existing slot/identity model applies.

This joins the recovered legacy egg pickup and generic hatch/storage models.
Alpha conversion can change egg metadata while copying its nonempty saved child;
additional eggs use their separately documented transforms. The primary saved
child is not regenerated merely because the metadata egg type changes. The
result concerns successful creation, pickup and hatch under the declared base
inputs, not a guarantee of delivery after construction/inventory failures or
arbitrary injected callbacks. No live-frequency measurement follows from this
copy trace.

### Direct hatch and live installation

The combined facility's deposit path `1431359d0` creates a dynamic egg through
`143045a30` / `143045a80`, validates its `PalDynamicPalEggItemDataBase` type,
then calls `142f6a120`. The assignment helper `1428cb900` stores the generated
save at dynamic data `+0x78`. Its array-copy helpers preserve element counts,
order and duplicates; they do not normalize the trait arrays.

Hatch core `1430ef4f0` uses pending records at model `+0x378`, stride `0x3b0`;
each record holds dynamic data at `+0x18` and a save at `+0x20`. An empty saved
CharacterID causes `1430e9790` to obtain an egg save and `142f23a50` to move it
into the pending record. It does not grant a child on that iteration. A later
matching, nonempty record can reach single grant `143241600` or bulk grant
`143241750`. Assembly confirms the single-grant source is record `+0x20`
(`1430efdde` / `1430efde6`); bulk construction copies the same source through
`1428ae270` (`1430efe26` / `1430efe2a`).

`1430e9790` copies dynamic data `+0x78`; its fresh-generation fallback is
conditional on an empty copied CharacterID. The normal nonempty generated egg
therefore is not rerolled in that helper. Save copy/move helpers `1428ae270`
and `142f23a50` preserve CharacterID, Gender, all four talent bytes, equipped,
mastered and passive arrays, level and IsPlayer.

Both grant modes reach `142ecec70` -> `142ecee60` -> guarded creation request
`142ca0ce0` -> `142ca08a0`. Save installation `14300a470` copies the save into
the individual at `+0x3e0`, followed by registration `142ecc140`. Its visible
post-copy work updates names, health/resources, derived stats and progression.
These direct writes are separate from the core trait fields. Notification
callbacks and all actor initialization paths have not been exhaustively
compared, so this establishes the copy/install path rather than universal
preservation under every later callback or special pickup transformation.

Both hatch grant wrappers pass a typed player completion callback, rather than
requesting the full capture-success calculation. Creation completion
`142ecdd40` ->`142ecbd40` retains the installed handle, registers its identity
and dispatches that supplied callback through`142ed0110`. The single callback
name OnCreatedGrantedIndividualHandle_ServerInternal is registered at`1473172a0`
to exec`142ac14b0`, then`1432486d0`. The bulk callback at`1473172e0` selects
exec`142ac16f0` ->`143248f80`, which invokes the same single-child handler for
each completed handle and accumulates a completion list.

`1432486d0` resolves the installed individual by its returned identity, runs
`14301ffd0`, and calls shared storage handler`1433f2370` directly.
`14301ffd0` only rebuilds equipment from its first three saved entries when the
saved equipment count exceeds three, through`142ff9c70`; it does not replace
MasteredWaza. Generation already limits starting equipment to three, so that
trim branch is inactive for ordinary generated saves. This route does not call
capture augmentation`1433f1a80`: synchronization/relic additions aren't reapplied
to hatched children. Ownership, slot installation and explicit fallback snapshot
then use the [shared storage model](#shared-capture-calculation-and-storage-boundary).

Storage also initializes missing experience before ownership/insertion. In
`1433f2370`, an individual whose saved Exp is zero receives the selected level's
PalTotalEXP when that amount is positive. Getter`143003780` reads individual
`+0x408`, corresponding to saved Exp`+0x28` (descriptor`147108e50`). Helper
`142f5c1f0` looks up the clamped level through`142f58680`, named
UPalExpDatabase::FindRow, and with its supplied false flag reads row`+0x28`.
Descriptor`147066110` binds that field to PalTotalEXP. Add-exp helper`142ff9d00`
writes Exp and conditionally broadcasts the add-exp event; it is not a direct
Level, mastered, gender or passive setter.

The selected game-instance ExpDatabaseClass is BP_PalExpDatabase_C; construction
`142f93610` stores its created database at`+0x590` from class`+0x588`.
Its ExpDataTable`+0x28` (descriptor`147063ca0`) selects
`Pal/Content/Pal/DataTable/Exp/DT_PalExpTable`, whose level1 row has PalTotalEXP=0.
The exported table JSON SHA-256 is
`42303f747f4ea7ffdf8d964e4b5271d1183383e8280e77359f432d016b6a6415`;
BP_PalExpDatabase `.uasset` SHA-256 is
`37f17e21207f679e093d8dd158ad25902570ba2e541bfde5566d861074efa5e8`.
Freshly generated level-one children therefore skip that positive-exp branch.
For supplied higher-level or overridden saves, its experience/event handling
remains separate from the level-one preservation result.

For the selected CharacterMaxLevel=80, the current table's PalTotalEXP is
nonnegative at all levels1..80 and strictly increases over all79 adjacent
level pairs. Its level80 value is144829235; the smallest adjacent increase is25.
Thus initializing zero Exp to the current level's table value does not itself
cross the next level's threshold. These are checked numeric input properties,
not proof of what a subscriber does with the notification or a second award.

The direct storage call passes broadcast=true to`142ff9d00`. That function
adds the amount to Exp`+0x408`, writes LastExpUpdateType`+0xd98` and broadcasts
individual delegate`+0x58`; it does not calculate a level increase. The normal
experience-award path`142f4a880` ->`142f49600` separately calculates gained
levels and calls level setter`142ffa240` and its follow-up`142f1c0c0` before
calling this same add-exp function. Those level-award operations are not part
of storage's direct call.

One concrete add-exp subscriber is the item-use UI handler. Setup`14337b400`
binds OnWatchedPalExpChanged to individual`+0x58` in its item-use watch branch;
registration`147434170` -> exec`142b6ce40` ->`143398d80` reaches handler
completion`143374420` under its guard. Its direct writes target handler state
and its completion/error notifications, rather than saved Level or mastered
attacks. Teardown`1433a70a0` removes that subscription. This is an identified UI
observer, not evidence of a server-side level-learning subscriber.

The ordinary character-parameter component's initialization binding body
`142c3f550` registers OnInitialize_AfterSetIndividualParameter and
OnInitializedCharacter at actor initialization stages1 and2. Their bodies
`142c50690/142c506c0` respectively reapply the current sickness value and cache
a parameter-derived value; neither binds the add-exp delegate or writes saved
Level/mastered attacks. Its helper`142c5f080` registers a timer callback rather
than an individual add-exp listener. Together with the checked NPC/MonsterBase
bindings, these observations distinguish storage initialization from ordinary
experience awards. They do not enumerate every possible server or species-
specific subscriber under arbitrary dynamic injection. The scoped storage-learning
result below combines the actual consumers with the recovered initialization path.

The registered recurring component timer is also bounded. Registration helper
`142c5f080` installs callback`142c3f180`, which calls`142c3f1f0` for parameter
types3..10 and14. That helper looks up existing records in the component's
map`+0x1f0` and updates their floating-point/counter fields using settings
`+0x510/+0x514/+0x518`. Its only called dependency is the established settings
getter. It does not access the saved EXP/Level/mastered arrays, invoke the
experience-award path, or broadcast a learning/level event. This identified
recurring timer therefore does not turn storage's EXP baseline initialization
into an additional saved-level or learned-attack change. Other consequential
subscribers remain outside that specific result.

IsPlayer descriptor `1471095d0` and setter `14115d360`
(`c681b000000001c3`) bind saved byte `+0xb0`; fresh constructor `14284cb40`
clears it. The nonplayer guard used by initialization is therefore identified,
not an unnamed unexplained byte.

### Selected Blueprint EXP subscribers

A shipped-header name inventory covered the 11,188 `.uasset` packages under
`Pal/Content/Pal/Blueprint`, searching exact null-terminated ASCII and UTF-16
names. Its only `OnAddExpDelegate` match was `WBP_IndividualParameterBindWidget`;
`OnUpdateRankUpExpDelegate` had no literal match in this scope. This is a bounded
name-reference result, not proof that native, dynamically named or differently
organized subscribers are absent.

The decoded widget provides an actual subscription: `Bind Event`, under
`IsBindExp`, binds its `OnUpdateExp_Internal` function to the supplied
`PalIndividualCharacterParameter.OnAddExpDelegate`. `UnbindEvent` removes the
same binding. The handler reads the bound individual's level and EXP database
thresholds, calculates display values, and broadcasts its own
`OnUpdateExp(addExp, displayExp, fraction)`. Its direct assignments are local
calculation values, not writes to the individual's saved level or attack arrays.

A second inventory for exact `OnUpdateExp` references found that base widget
and the following five consumers, all derived from it. Their decoded delegate
bindings select these callbacks:

| Widget | Callback | Checked output |
| --- | --- | --- |
| WBP_PLLvExp | UpdateExp | Progress bars, accumulated display EXP, text and open-animation state |
| WBP_PalLvExp | On Update Exp Binded | Progress bars, queued display EXP, animation timers and cached notification state |
| WBP_IngameMenu_PalBox_PalDetail | UpdateExp_Binded | EXP fraction and numeric text from the bound handle's level |
| WBP_Menu_CharacterExpGauge | UpdateExp | EXP fraction and numeric text from the bound handle's level |
| WBP_MainMenu_Pal_00 | UpdateExp_Binded | EXP fraction and numeric text from the bound handle's level |

The selected callback traces include their local helpers, fixed ubergraph
entrypoints, and explicitly bound timer/animation completions. Branch predicates
were treated as supplied inputs, retaining both outcomes. Their assignments
update widget fields or local formatting values; their game-parameter operations
read the bound handle/level and thresholds. The Pal EXP widget's delayed
new-move notification reads its cached `NewWazaIDArray` and obtains display names
through `PalUIUtility.GetWazaName`; it does not call a saved mastered-skill setter.
Progress-bar, text and animation operations are UI outputs. These checked
Blueprint branches therefore supply no direct saved-level or learned-attack
change from storage's EXP notification. Native subscription coverage, dynamic
bindings and effects outside these selected widget implementations remain
separate questions; this does not establish universal notification preservation.

| Shipped widget asset | Raw uasset SHA-256 |
| --- | --- |
| WBP_IndividualParameterBindWidget | `6571817b1f8d11089eb607f890b946f1838bb34282d67461f2bc7f450398abd8` |
| WBP_PLLvExp | `5df33653b25c16113ad51596b565fc916ae8abc4b7f473102327802ce395040b` |
| WBP_PalLvExp | `a2141cb77bce1627756cbfbb2e7762bdf081b8a94663b4cb3d09d5944de51aa5` |
| WBP_IngameMenu_PalBox_PalDetail | `47ab048612b800318c3330f756cb30a58e1f9d82fc519d6398acda50cf2efac6` |
| WBP_Menu_CharacterExpGauge | `9dab8cb5533e1b10bd6738a345dd4a7c0c031bd464575bb956a7bc111e09d084` |
| WBP_MainMenu_Pal_00 | `6b39d902845246f23416410b8ee030bb6360be1d468b5fa7a91cc118f1d1a96f` |

### Selected native EXP receiver identities

Several checked native bindings at object offset `+0x58` belong to animation
instances, rather than `PalIndividualCharacterParameter.OnAddExpDelegate`.
For example, `142c54aa0` and `142d38c80` obtain a mesh through `142eb47f0`,
then its animation instance through `14524f270`, before accessing `+0x58`.
The mesh getter checks actor field `+0x318` against PalSkeletalMeshComponent
(`142b114b0`), whose parent is SkeletalMeshComponent (`145250d10`).

The instance getter reads mesh field `+0x8b0`. Descriptor `147d033d0` names
that field `AnimScriptInstance`, records offset `0x8b0`, and supplies class
getter thunk `14504f730`. Its bytes `e9abb9e5fc` jump to `141eab0e0`, which
registers `/Script/Engine.AnimInstance`. Helper `1433cbed0` additionally checks
the returned instance against PalAnimInstance (`142830fc0`); the Tackle binding
in `143305ad0` uses this checked result. These are distinct receivers from the
saved individual parameter, even though the delegate offset coincides.

Other offset matches can be container counts instead of delegates. In
`14302f2d0`, the OnUpdateContainer teardown reads the array at `+0x50` and
its count at `+0x58`, removes a 16-byte entry, then decrements that count.
Likewise, an `ADD RSP,0x58` instruction restores stack space; it does not
address an individual's event. These distinctions exclude the identified
sites as evidence of an individual EXP subscription. They do not establish
that every native or dynamically bound subscriber has been enumerated.

### Storage EXP and learned-availability boundary

For the declared shipped spawn/capture inputs, storage's missing-EXP
initialization preserves saved Level and MasteredWaza. It sets Exp to the current
level's PalTotalEXP through `142ff9d00`; this path does not call level setter
`142ffa240` or the normal award path's level calculation `142f49600`.
The current table value does not cross the next level's threshold. Overall
attack availability remains the recovered union of saved mastered entries and
natural learning for saved species/Level; that query does not use Exp as an
independent learning input.

The identified item-use EXP observer and the five Blueprint widget consumers
above update their handler/display state, rather than saved Level/mastered
contents. The recovered ordinary parameter/NPC initialization callbacks and
recurring timer likewise do not introduce a level-learning write. Potential
native offset matches must be distinguished from those actual subscriptions:

| Representative observation | Why it is not another subject EXP listener |
| --- | --- |
| `142c3f310`, `142d38c80`, `143305ad0` | Their `+0x58` receiver is the mesh's AnimInstance, with the getter/class identity established above; these are montage/damage-motion subscriptions. |
| `142d95310`, `142de9360`, `1430f3da0`, `14324fa40` | `+0x58` is an array count paired with a pointer at `+0x50`; it is not the individual's EXP delegate. |
| `143352940`, `1433a42e0` | The access stores a weak object identity through `1437791b0`, rather than registering an EXP callback. |
| `142de49e0`, `142f55590` | The retained `0x58` match concerns a stack/local value; the actual operations concern map-object effect removal or fishing, with no subject EXP subscription. |
| `142de8d70`, `142e17b00`, `142e5bed0`, `14324f790`, `143476e40` | The receivers and operations are worker-container notifications, boss HP state, item-slot durability or the Discord client, rather than the stored individual's add-EXP delegate. |

These observations eliminate the concrete remaining discovery candidates;
they are not a universal absence claim about arbitrary dynamic/injected
callbacks. Together with the connected direct setter, selected initialization
and actual consumers, they establish the requested stored attack set under the
declared base inputs. The separately recovered capture-completion and
post-storage hooks below do not rewrite that subject's saved Level or mastered
contents. Later gameplay EXP awards and leveling use their own award path and
are outside the initial capture-output boundary.

### Standard spawn to the same installed save

The standard-spawner SpawnNewCharacter call also reaches the installed parameter
used above. Native registration pair `146fb1920` maps name `146faaef0` to exec
`1428b2aa0`, distinct from UFunction getter `1428ada40`. That exec copies the
reflected save through `1428ae270` and calls `142ed84e0` -> `142ed8710`.
Assembly at `142ed8507..142ed851b` confirms RDX still holds the supplied save
when the first copy executes; the missing source argument in pseudocode is not
an empty-save construction.

Under its valid manager/context/species guards, `142ed8710` constructs a handle
and submits that save to `142ca0ce0`. It therefore joins the same guarded
creation, `14300a470` embedded-save installation and registration path described
above. Its storage completion `142ecdb40` -> `142ecbae0` retains the handle and
installed identity, then requests actor creation through `142cc0480`.
The latter registers its completion by request GUID and forwards the same
individual record rather than running trait generation again.

The standard wrapper supplies empty optional parameter and pending
actor-initialization delegates. Actor request `142cc0480` registers the latter
only when its weak object/function resolves; these empty standard inputs do
not take that branch. The Blueprint Spawn Delegate is a separate completion
input. Other APIs can supply pending callbacks, and type-specific native actor
initialization is checked for the ordinary MonsterBase/PinkCat chain below.
A successful object handle alone is not evidence that every species-specific
callback preserves saved contents.

### Installed actor identity and native initialization

The creation completion instantiated in`142cc07f0` has vtable`1474f8fb0`.
Its virtual`+0x50` at`1474f9000` selects`142ca2e10` ->`142c908d0`, which calls
the binder`142cacb20` before readiness`142cabdb0`. The binder resolves the
installed identity through`142ed2550` and writes the same handle and parameter
to the actor's parameter component`+0x170/+0x178`. Capture's parameter getter
uses those fields, connecting generation/spawn to the actual captured individual.

The binder's explicit helper contracts are:

| Helper | Scoped write or effect |
| --- | --- |
| 143017590 | Actor back-reference`+0x328`; clears alternate equipped cache`+0x768/+0x770/+0x778`, then notifies. Saved equipped/mastered arrays remain separate. |
| 143017650 / 143017570 | Location`+0x5a8..0x5bf` and state byte`+0x749`. |
| 14301b720 | Actor-value cache`+0x3f8`, outside saved Gender at`+0x3f0`. |
| 142c5d4a0 | Numeric caches on the actor's parameter component, separate from the embedded individual save. |
| 143015440 | Guarded arena/status snapshot restoration; returns if individual byte`+0x668` is false. Fresh save constructor14284cb40 clears the corresponding saved byte`+0x288`. |

Pending initialization is an explicit API input. Binder`142cacb20` transfers
any supplied callback into the actor stage map`+0x950` through`142e9efb0`.
Dispatch`142e9f050` copies that map, sorts its byte stage keys ascending through
`142e98ef0`, broadcasts each stage and then calls virtual`+0xa40`. The selected
standard creation wrapper supplies no extra pending callback; that does not
remove the actor class's own native stages.

Current PalMonsterCharacter getter`142a21460`, constructor wrapper`142a22970`
and constructor`1431879f0` bind primary vtable`14723b220`. Its initialization
entry at`14723b5a0` is`14318f820`, which registers stage1 MasterWazaSetup
(`1431a2ed0`) and SetElementTypeFromDatabase, and stage2 OnCompletedInitParam
(`1431a3b40`). The mastered/equipped behavior of stage1 is modeled under
[NPC setup](#npc-mastered-attack-setup). Stage2 calls guarded health handling
`1431acdf0`, collision refresh`1431b5a20`, status/action-component work and
parameter refresh`142c5b0f0`. The latter updates component element bytes`+0xd8/
+0xd9` and damage-component species flags, rather than the saved trait arrays.
Its RemoveEnemyFromBattleManager step registers a later listener.

Monster virtual`+0xa40` at`14723bc60` is`1431a51e0`, calling base`142eb8c40`
and state notification`14301f8e0`. The base can restore status effects through
`143015530` when individual array count`+0x608` is positive; fresh save
construction leaves the corresponding status array empty. This is distinct from
the native mastered/passive arrays. Nonempty supplied status snapshots, extra
stage listeners and Blueprint callbacks retain their own contracts; this native
binding observation does not certify every caller or actor override.

The current ordinary actor example is BP_PinkCat_C -> BP_MonsterBase_C -> native
PalMonsterCharacter. The PinkCat class has no function children; its character-
parameter, passive and status component templates have no serialized property
overrides. Its static-parameter template supplies animation/action declarations
and physical/visual settings, rather than saved mastered/passive lists.

Current MonsterBase bytecode provides these bounded initialization contracts:

| Entry | Checked bytecode behavior |
| --- | --- |
| ReceiveBeginPlay -> event graph1368 | Parent BeginPlay, folder/controller/material/visual work, and BindOnCompleteInitializeParameterDelegate for OnInitialized. The reachable assignments target local temporaries; it does not write the saved traits. |
| OnInitialized ->4125 | Checks IndividualParameter, binds OnUpdateLevelDelegate_イベント_0, then calls RegisterSwimEvent. |
| RegisterSwimEvent ->4499 | Registers OnEnterWater, OnExitWater and OnUpdateAboveWater callbacks; registration is separate from invocation. |
| OnUpdateLevelDelegate_イベント_0 ->4293 | Tests the level override, active-actor and dedicated-server guards and starts an asset load for OnLoaded_4AE31D724846BFB2E85A948698F32C16. It is not an immediate saved-level assignment during registration. |

The entry offsets come from the actual decoded expressions' StatementIndex,
not an assumed JSON position. Control-flow checks followed jump targets and
execution-flow push/pop stacks from each selected entry through Return; the
OnInitialized and BeginPlay branches reach9 and27 top-level expressions,
respectively. Complete graphs and callback bodies remain distinct dependencies.
The current `.uasset` SHA-256 identities are:

| Asset | SHA-256 |
| --- | --- |
| BP_MonsterBase | `ad70376dff6e49db8e5ad69d9787599fc0efae4364ae5afd1e97c173a55f6443` |
| BP_PinkCat | `77696318ad19d36823d6fa0447d5cc24142285abc0d96c6f2e6f1d70eb46920a` |
| BP_MonsterAIController_Wild | `7164094804e3ccf9a4561f1700068ffeaeb6ba00fb2282cf01d588f2bd36f6a8` |

This closes the checked native/ordinary-Blueprint binding steps. It is not a
claim that every species-specific Blueprint, future level change or arbitrary
injected stage listener preserves all traits.

### Legacy egg-pickup transformations

Native PalMapObjectPalEggModel class getter `1429ff810` selects constructor
`142a00860`, which installs vtable `1471fd3d0`. Generic item pickup
`14314e660` calls pre/post hooks at `+0x458/+0x460` around transfer; the egg
table resolves these slots to `14313ea40` and `14313e6f0`. The pre-hook
clears caches, invokes alpha conversion `143157e50`, then extra-egg cache
setup `143136aa0`. The post-hook emits any conversion notification, grants
cached extra eggs and clears those caches. The normal-farm map-object selection
and successful fallback delivery are connected in the shared transfer models;
failed delivery is a distinct outcome.

Alpha conversion requires active EggAlphaConversion (`0xf5`), a positive
evaluated value minus100 and a strict comparison against
`float32(rand15)*0.003051851`. It examines the first occupied slot, requires
valid non-boss egg metadata and a rare-form candidate, then creates the
candidate's egg item while retaining the old WorldTree/mutation item mode.
When the old saved child ID is nonempty, it deep-copies that save into the
replacement dynamic egg through `142f6a120`. The metadata species can change
while the saved child's species and other traits remain copied. This boundary
is not itself a new saved-species roll or proof of a live species discrepancy.

Extra-cache setup requires active EggObtainExtraEgg (`0xf6`) and a positive
evaluated value minus100 passed to float-percent helper `1433ee670`.
For each valid occupied dynamic egg, it caches metadata species, item ID,
the entire saved child and whether the item matches mutation mode2.
The post-hook calls grant `142e658e0` once per cached record. Its transform is:

```text
TransformExtraSave(source, mutationItem):                 # 142e4b300
    out = deepCopy(source)
    if not mutationItem:                                # 142f14c80
        draw fresh HP, Shot, Defense in 0..100
        category = WeightedIndex(Combi_TalentInheritNum)
        choose j in 0..2 unless category == 2
        retain source values at:
            category0: j0={HP}, j1={Shot}, j2={Defense}
            category1: j0={Shot,Defense}, j1={HP,Defense}, j2={HP,Shot}
            category2: {HP,Shot,Defense}
        other stats use fresh candidates; Melee = Shot
    else:
        fresh HP, Shot, Defense from configured mutation minimum through100
        Melee = Shot
        find first mutation-pool and first rank-pool passive slots
        mutation test has priority when both predicates match an entry
        in that order, draw replacement excluding the other current passives
        replace a found slot only for a non-None result
    return out
```

The mutation branch uses settings byte `+0x1e18`, and predicates
`143203150/143203480` test manager pools `+0x3b0/+0x310`; replacements use
`1431fcdd0/1431fce10`, respectively. The ordinary source subsets are the
one-child-copy rule from the accepted baseline, not the asymmetric ordinary
two-parent breeding rule. These branches preserve copied species, gender and
attack arrays while changing talents and, conditionally, mutation passive slots.

Grant registers a scoped creation hook through `142e36fd0`, capturing the
prepared save at delegate `+0x18`. Vtable `1475072b8`, slot `+0x50`, selects
`142e49ea0`, which checks PalDynamicPalEggItemDataBase and calls the preserving
egg-save setter. Item grant`1432299d0` selects normal container insertion or a
fallback/drop route while this hook is registered. Normal insertion
`143045fa0` calls dynamic-item construction`142f64e00`; the fallback route in
`1432299d0` calls that same constructor before assembling its drop packet.
The alternate insertion wrapper`143045a30` delegates to`143045a80`, which also
copies the supplied creation parameters and calls`142f64e00` before planning
its slot transaction. It therefore reaches the same scoped creation callback.

For a static item with a valid dynamic-data class, `142f64e00` calls batch
creation`142f53cc0`, which invokes`142f53610` for each requested item. The latter
creates/initializes the dynamic object, then visits the registered hooks at
subsystem`+0x80` and calls their virtual`+0x50` synchronously. This reaches the
egg-specific callback above before the grant unregisters its scoped hook.
Dynamic item identity fields are copied into the insertion/drop record, so both
traced construction branches apply the prepared save before delivery is attempted.
Successful inventory transaction commit`14303f0c0` resolves the destination slot
and calls`143051a60` (UPalItemSlot::UpdateItem_ServerInternal) with the planned
item identity and count. The setter copies static/dynamic identity fields,
resolves the dynamic object through`142f58b70`, caches that object weakly and
registers item-change listeners. It does not rerun the breeding transform or
replace the egg's saved parameter. Thus the committed slot refers to the dynamic
egg object to which the scoped hook applied the prepared save. A failed plan
can discard its first constructed objects and enter fallback construction while
the same prepared-save hook is still registered; this copies the same prepared
traits rather than rerolling them per delivery retry. Invalid item/class guards,
insertion failures and other registered callbacks still limit a successful-delivery
claim; construction alone does not guarantee an additional egg reached inventory.
The selected successful world-drop route is connected below.
The selector/transform calculations agree with the accepted baseline under the
same supplied active effects. Activation and pickup frequencies remain inputs,
not measured probabilities.

### Additional egg items through common world-drop pickup

For the configured manager/table contract described under
[dropped-Pal fallback](#fallback-dropped-pal-storage-and-pickup), the separate
additional-egg item route preserves an already-created dynamic egg identity
through successful common-drop construction and inventory transfer. It does not
reapply the legacy egg model's alpha conversion or extra-egg roll. This is a
successful-transfer result, not a guarantee that spawning or insertion succeeds.

```text
prepared extra save -> scoped dynamic-item creation callback
  -> full item-identity/count packet
  -> temporary item container -> queued common-drop request
  -> common drop model transfers contents into its own container
  -> request completion removes the temporary container
  -> item pickup transfers the existing identity into the recipient's inventory
```

Fallback grant`1432299d0` calls`143059890` with the constructed 44-byte slot
records. Normalizer`143059580` groups by static ID and dynamic identity and
splits counts according to stack limits while copying the identity fields.
Temporary-container builder`143041750` uses`142f65240`: a nonzero dynamic GUID
copies the complete record; only an empty GUID queues fresh construction through
`142f64e00`. Thus this route uses the egg object whose save was already installed
by the scoped hook, rather than generating another child.

Spawn request`143059c30` queues the temporary container's GUID on
PalItemThrottledSpawnUtilitySubsystem. Its tick`1430736b0` calls`143064b70` for
a valid queued world. The latter supplies typed DropItem extra data containing
that container GUID and requests manager StaticData.DropItem3DMapObjectId.
Descriptor`1471d5260` binds that member to relative`+0x8`, so manager
StaticData`+0x538` gives the observed`+0x540` read. The shipped Blueprint value
is CommonDropItem3D. Its selected row resolves BP_MapObject_CommonDropItem3D,
whose ConcreteModelClass is PalMapObjectDropItemModel. Its raw uasset SHA-256 is
`58dff260b28aa4e4cde395ca1eb3d8b278db3b54df612cc5ff6033dc18eb0548`.

Constructor`1429d6e40` installs primary vtable`1471b9c00`. Initializer
`1430c7100` disables the container component's ordinary creation mode, creates
its one-slot container and moves the supplied temporary container's contents
through`143044570` ->`1430446f0`. The transfer captures the full source item
identity, plans slot changes through`14304b6a0`, then commits accepted plans
with`14303f0c0`. The latter calls UpdateItem_ServerInternal`143051a60`, which
copies static ID, dynamic identity and count into the destination slot, resolves
the existing dynamic object and registers its change listeners. A zero-count
source slot is cleared. These direct writes do not replace the egg save.

After-initializer`1430c9220` caches the first slot's identity for visuals and
binds OnUpdateItemContainerContentInServer. Native registration`1471ba0e0`
selects exec`1429d9380` ->`1430cdd20`; this callback requests model removal when
the container's empty predicate succeeds. It does not regenerate item contents.
The decoded Blueprint's instance assignments set VisualActorClass and
bObtainableByProgress; its calls handle visual assets, interaction, ticking,
physics and static item display data. They do not assign the dynamic egg save.

Successful loader`14310ecc0` initializes the concrete model before invoking its
completion callback. Wrapper`1431141e0` ->`14310c9d0` marks the request complete
and invokes its registered delegates. The captured cleanup delegate
`143053b70`, vtable`14751e768`, invokes`143065ff0` ->`1430465c0` with the
temporary container GUID. Thus cleanup follows the model's initial content
transfer; it is not an earlier replacement of the incoming identity.

Generic pickup`14314e660` calls`143246aa0` ->`143246b60`, which passes occupied
source slots to the same transfer`1430446f0` and commit/setter pair. Unlike the
legacy egg model, this common model's pre/post slots`+0x458/+0x460` both select
the empty return stub`140b878c0` (bytes`c20000`). They do not repeat either
legacy transformation. On successful insertion the recipient's slot therefore
retains the dynamic identity carrying the prepared extra save. Invalid worlds,
request/model failures, expiration, full destinations and arbitrary additional
subscribers remain outside this delivery guarantee; a pickup attempt alone is
not evidence of successful insertion.

## Wild-Pal passives

The current passive Common table has one `AddRarePal=true` row and seven
`AddWorldTreePal=true` rows, in addition to the flags recorded under
[child passives](#child-passives).
Their ordered `(row name, LotteryWeight, Rank)` projections match the accepted
1.0.5.102999 passive snapshot identified under [child passives](#child-passives).
This comparison establishes those data inputs, not unchanged native consumption
or overall wild-Pal behavior.

### Initialization calculation and boundary

Initializer `1433d3760` consumes a species, Unique NPC key, level, explicit
passive/attack arrays, skip-random flag, form-selection permission and other
initialization inputs. The form-selection model below establishes its assignment
species and resulting rare flag. Permission alone is not a resulting rare flag.
Given those outputs:

```text
start from an initialized save
append non-None assignment-species PassiveSkill1..4, in field order
append caller passives while count < 4
    # This step doesn't deduplicate or reject None entries.
if resultingRare:
    draw = RarePoolDraw()
    if draw != None and absent: append draw  # No four-entry guard here.
if not skipRandom and not assignmentSpecies.IsTowerBoss
                  and not assignmentSpecies.IsRaidBoss:
    if save.IsPlayer: return failure
    k = WeightedIndex(settings.PassiveSkillAppendNumWeights)
    attempts = 0 if k < 0 else min(k,4-count)
    if attempts > 0: append OrdinaryRandomFill(existing,attempts)
continue attack/species/common initialization on the successful path
```

The body calls `142efec90` before the caller-list loop. That helper appends
every nonempty FName at row`+0x168`, `+0x170`, `+0x178`, `+0x180`, without
deduplication. Current descriptors `147008a40`, `147008a80`, `147008ac0`,
`147008b00` bind PassiveSkill1..4 there. Explicit passives are parameter10,
attacks are parameter9; parameter12's other eight-byte records are neither.
The rare branch calls `1431fce50`, which passes an empty exclusion list to
original-index selector `1431fcea0`, using manager pool `+0x180`, weights
`+0x430` and total `+0x428`. The initializer obtains that manager from game
instance `+0x5d0`. AddRarePal pool construction is the byte `+0x43` branch of
`143200290`, bound under child passives. This is separate from ordinary filling.

Predicates `142efc8d0` / `142efc8a0` read IsTowerBoss / IsRaidBoss bytes`+0xcd` /
`+0xce`, bound under child species. Random filling reads settings`+0x1400`;
descriptor `1470a1130`, name `1470ab080`, binds PassiveSkillAppendNumWeights.
The retained constructor `142fbe0f0`, reached through wrapper `142935990`,
sets this five-float array as follows:

```text
array = settings + 0x1400; array.count = 5; allocate(array,5)
array.data[0..3] bits = 41200000 42980000 41200000 40400000
array.data[4] bits = 3f800000
# float32 [10,76,10,3,1]
```

BP_PalGameSetting directly derives from the native class and has no serialized
override for this array in the current export. These are inherited defaults,
not observed spawn frequencies or live world settings. The count selector has
no +1 adjustment, agreeing with the accepted baseline's attempted-addition model.
The shared `1431fd000` filler retains the child-path vector mismatch and possible
shortfall. IsPlayer descriptor `1471095d0` points to setter `14115d360`, whose
bytes`c681b000000001c3` bind byte`+0xb0`. Constructor `14284cb40` clears it;
assignment `142f23a50` preserves that zero at this initializer's start. This
failure guard mustn't be generalized into a successful skip-fill mode.

A later Unique NPC lookup may replace the saved CharacterID without rerunning
this passive stage. Finalizer `142ef6160` writes that resolved species and
derived values; its recovered body does not replace the passive list. This
reaches initialization, not actor installation, capture augmentation or storage.
Shipped first-load order is established under child passives. The shared actor
installation, capture completion and storage models connect preservation of the
saved passive list for the declared inputs. The
standard-spawner, World Tree and capture models below extend this boundary.
GYM_ElecPanda_Otomo's new PassiveSkill1 and Gorilla's unchanged
PAL_rude are consequently appended when those IDs supply the assignment row;
their gameplay spawn/capture eligibility is not inferred from this helper.

### Standard-spawner and World Tree inputs

Fresh BP_PalSpawner_Standard bytecode connects these initializer inputs.
Its `.uasset` SHA-256 is
`a423a065729b02628d4d1fde910ea4182841d68f4a652ac27501ce3dcdd56505`.
Spawn has130 decoded expressions. Expression118 invokes
GetInitializedCharacterSaveParemter with Self, selected species, None NPC key,
requested level, generated GUID, output save, skip-random=false and RarePalAble.
The selected default RarePalAble is true. Registration `14749e330` binds the
native exec `142bac030` to wrapper `1433d3520`. Its assembly supplies empty
attack/passive arrays, rank1, no NPC-level override, and forwards the two
booleans to general initialization. The pseudocode's argument-free wrapper
rendering is incomplete; assembly establishes the argument handoff.

When HasWorldTreeAura selects the other branch, expression54 obtains a caller
passive list and expression55 invokes GetInitializedCharacterSaveParemter_PassiveSkillList
with skip-random=false and rare/forms=false. Registration `14749e360` binds
exec `142bacad0` -> `1433d4560` -> general initialization. Expressions56/119
assign the respective successful output to InitPalIndividualParam, which
expression76 supplies to PalCharacterManager.SpawnNewCharacter.

Decoded-expression comparison with the retained accepted baseline preserves all
operators, constants, branch offsets, named references and property types,
excluding only package ObjectPath coordinates. GetRandomWorldTreePassiveSkill,
EnableWorldTreeAura and OnCapturedWorldTreeAuraPal match. Spawn has seven
differences, all saved-parameter ElementSize metadata changing928->944. Its
initializer arguments and described control flow match; this comparison does
not establish that the native save layout or all invoked callees are unchanged.

GetRandomWorldTreePassiveSkill has11 expressions. With a valid manager it
calls GetRandomWorldTreePalSkill and returns a one-element Name array; the
invalid-manager branch returns an empty array. The successful branch does not
filter None. Native selector `1431fd3d0` passes an empty exclusion list to
`1431fcea0`, using manager pool `+0x360`, weights `+0x460`, total `+0x458`.
Initialize `143200290` inserts only AddWorldTreePal rows with Rank5, appending
LotteryWeight and its total in the same iteration. Current AddWorldTreePal
setter `140b9ea80` writes row byte `+0x44` (`c6414401c3`).

The current main/Common inputs agree on seven eligible rows, each weight5:
WorldTree_ATK, WorldTree_DEF, WorldTree_CraftSpeed, WorldTree_FullStomach,
WorldTree_Sanity, WorldTree_MoveSpeed and WorldTree_ATK_DEF. Total weight35;
all have AddPal=false. Under a uniform ticket assumption and these aligned
inputs, the initial World Tree draw is nominally1/7 per row. It does not use
the ordinary filler's compacted/original-weight mismatch. Common initialization
appends this caller input only while the saved count is below4, before its
ordinary filling stage. This does not establish how often an encounter selects
the aura branch or a guaranteed extra passive when the list is already full.

The separate WorldTreeAura default is passed to runtime AddSkillFromSpawner
by EnableWorldTreeAura expression20. OnCapturedWorldTreeAuraPal expression6
calls ClearSkill(Self) and then removes its delegate. Current PalPassiveSkillComponent
class getter `142a7c910` identifies the owner; registration pairs
`1472c88f0/1472c8910` bind those methods to execs `142a7e990/142a7eb80`.
They reach `142cca100` -> `142cec300` -> grouped grant `142cec550`, and
`142ccd980`, respectively. Assembly confirms the add wrapper forwards the
source and supplied names with additional flags1,0,1.

The grant constructs runtime effect records in the component's source map
`+0xf0`. Clear converts the supplied spawner object into the same weak source
identity and removes its entries from component maps `+0xf0/+0x1c8` through
`142ce5710/142ce55b0`. Rebuild `142ccf010` reconstructs component cache
`+0x140`; `142ce4050` copies the resulting effect records into the locked
evaluation array `+0x168`. Difference notification `142ccdfb0` compares
16-bit effect types, emitting removed/changed-effect events and rebuilding
again as needed. These bodies operate on source-keyed component effects,
not the saved passive FName array at individual `+0x470`.

The selected WorldTreeAura row has MaxHP=30, ShotAttack=30, Defense=30 and
WorldTreeDecayImmunity=0, InvokeAlways=true, GroupPassiveId=None,
AddPal=false and AddWorldTreePal=false. Its removal is consequently a
separate effect-layer operation from the saved random World Tree passive.
The direct add/remove/cache path does not reroll saved gender or attacks or
remove the selected saved passive. Complete actor-specific notification and
stored-transfer coverage remains a separate boundary.

### Selected Viking quest-spawner inputs

The selected BP_PalSpawner_Quest_VikingBoss_Capture01_Enemy, Capture02_Enemy and
Capture03_Enemy classes directly inherit BP_PalSpawner_Standard_Quest. They have
no function children, and each supplies one weight1 spawn group containing one
Pal, with Level=Level_Max=60, Num=Num_Max=1, NPCID=None and
bHasWorldTreeAura=false. Their selected input rows are:

| Spawner suffix | PalId | MaleProbability | PassiveSkill1..4 | Learning-map entries at level60 or below |
| --- | --- | --- | --- | --- |
| Capture01_Enemy | PREDATOR_Manticore_Dark_Quest_VikingBoss_Capture01 | 50 | Nocturnal, None, None, None | 10 |
| Capture02_Enemy | PREDATOR_MysteryMask_Quest_VikingBoss_Capture02 | 50 | Nocturnal, None, None, None | 8 |
| Capture03_Enemy | PREDATOR_WhiteTiger_Ground_Quest_VikingBoss_Capture03 | 50 | Nocturnal, None, None, None | 11 |

These are current source/default and learning-table inputs, not measured spawned
or captured contents. All three character rows have IsBoss=true and
IgnoreCombi=true. Their learning lists each have a level-one entry; entries at
level70 are excluded from the counts above. The packaged alias map does not
replace these IDs. The separate added Horus_Water quest row is not selected by
these three defaults; a row's presence alone does not establish an encounter.

BP_PalSpawner_Standard_Quest directly inherits the already-traced standard
spawner and sets RarePalAble=false. It does not override Spawn. Its Spawn Delegate
calls the standard parent's delegate and then OnSpawnedEvent. Its nine function
graphs handle quest/overlap checks, death counts, forced battle targets, timers
and despawning. They do not directly assign saved gender, passive arrays or
attack arrays. The inherited standard Spawn therefore supplies the
selected species/requested level with empty caller attack/passive arrays and
NPC key None through the established ordinary branch. This connects the row's
guaranteed passive, ratio and natural-learning inputs to that initializer;
it does not certify every later actor callback or successful delivery.

Their data-only rule classes use quest Sub_BossCapture_VikingBoss with blocks
002/006/010 respectively and Spawn=true. Actual quest/rule eligibility remains
an input. No unconditional spawn frequency is inferred from these defaults.

The selected character database's BPClassDataTable is DT_PalBPClass, whose
current composite contains958 rows and one Common parent. It maps the three
BPClass keys to BP_Manticore_Dark_BOSS_Predator, BP_MysteryMask_BOSS_Predator and
BP_WhiteTiger_Ground_BOSS_Predator. Each is a data-only child of its corresponding
regular boss actor and sets StaticCharacterParameterComponent.IsUncapturable=true.
Their character-parameter, passive and status component exports have no property
overrides. Static-component descriptor`1473b7b60` selects setter`142b2abf0`,
whose bytes`c6811006000001c3` bind IsUncapturable to component byte`+0x610`.
This is distinct from the similarly named character-row property descriptor
`147008c10` and the individual's runtime bIsUncapturable flag.

The native consumer is JudgePalCapture_TryAllPhase: registration`14749f6b0`
-> exec`142bbb4a0` ->`1433ec9c0`. It resolves the actor and requires its static
component's`+0x610` flag to be clear before entering phase RNG. A set flag
appends false to the supplied result array and returns before those draws.
It also tests the individual's IsUncapturable query`14300c320`, which returns
true for runtime byte`+0xda9` or the same flag on its associated actor.
SetUncapturable`1430185a0` changes that runtime byte; clearing it alone does
not remove the static-component condition. The separate IsForceCapturable
getter`14300b690` reads`+0xdaa`; this guard does not read that field.

Thus, while these selected actor defaults remain set, this native capture-check
path fails rather than producing a normally captured Pal with the listed source
traits. This is not a proof against every scripted grant, direct capture-success
invocation or runtime override. Quest-completion rewards are a separate producer
contract, and the word Capture in an enemy's quest ID does not establish one.

Current raw uasset identities:

| Asset | SHA-256 |
| --- | --- |
| BP_PalSpawner_Standard_Quest | `84b76f8d6e9978b8368e3a7d6558164bd713487797a0d53a7169f423967a5664` |
| BP_PalSpawner_Quest_VikingBoss_Capture01_Enemy | `620633902bbd22c0dea2a942e28986cd91d99dd397e3722d76634fe2cc3f86a8` |
| BP_PalSpawner_Quest_VikingBoss_Capture02_Enemy | `2bebb47e25c6a5c4cdeb2b4b89e1afb60b180abe51b2df6c2e2dd39b81b35aca` |
| BP_PalSpawner_Quest_VikingBoss_Capture03_Enemy | `f368a34925aac1f297e85c37d64a7ea43586278a64258db4ef6ee4f1460c2aa5` |
| DT_PalBPClass | `db3048eb2776a7fb0328ccbba8f1420e2980c77f9b7f7fb7435757b2412f75bd` |
| BP_Manticore_Dark_BOSS_Predator | `14fbf5ed0fbb991fcfa6b6d16810245611682448e9d5f19e4207dae7b00d4420` |
| BP_MysteryMask_BOSS_Predator | `4e2364435c30539e3e1eccf0665e53f4de5abe1681a2a60596a4a9dcd29556bc` |
| BP_WhiteTiger_Ground_BOSS_Predator | `325ca7952de08d921f926d55633d67b001f1b47542600120a33e2112f7b803ee` |

The additional row `PREDATOR_Horus_Water_Quest_VikingBoss_Capture01` is not
selected by the three enemy-spawner defaults above. Its row selects BPClass
`PREDATOR_Horus_Water`, and the same shipped `DT_PalBPClass` maps that key to
`BP_Horus_Water_BOSS_Predator`. That data-only child of `BP_Horus_Water_BOSS`
also supplies `StaticCharacterParameterComponent.IsUncapturable=true`. Under the
established native capture guard, an actor using that class fails while the
flag remains set. Its character row supplies MaleProbability50, Nocturnal and
three None passive slots, with IsBoss/IgnoreCombi true. No requested encounter
level or actual spawning contract is inferred from that row alone.

An exact-name header query over the same 11,188 shipped Blueprint packages
found no reference to this Horus quest-row name; the known Manticore quest-row
control matched its enemy spawner, ally spawner and quest block. This bounded
negative result does not establish that Horus is unused or unobtainable through
indirect/data-driven/native sources. The Horus actor `.uasset` SHA-256 is
`4221ae2867aa8ef831ae1ab35929767e84ed719058ab351a5cb14849e4ee6fa4`.

### Quest companion-reward producer

The enemy-spawner inputs above are separate from the companion reward.
FABP_Quest_BossCapture_VikingBoss_Stage_012 contains six FNBP_GetCharacter node
instances: three NPCID=VikingBoss requests and three Pal requests naming
GYM_SnowTigerBeastman_otomo. All37 declared nodes are reachable from the start
when branch conditions are treated as supplied inputs, including these six
requests. This is graph connectivity, not proof that every quest state permits
every reward. The selected Pal-node inputs are:

| Node | Level | Raw Rank input | bIsAwakening | WorkSuitabilityRank |
| --- | --- | --- | --- | --- |
| FNBP_GetCharacter_C_1 | 65 | inherited1 | inherited false | inherited empty |
| FNBP_GetCharacter_C_5 | 80 | 3 | true | Deforest1, Mining1, Cool1 |
| FNBP_GetCharacter_C_7 | 80 | 3 | true | Deforest1, Mining1, Cool1 |

The latter two have different NetworkInvokeName values; their identical Pal
inputs do not establish that one conversation creates both rewards or updates
an existing Pal. Quest branches, network invocation eligibility and a valid
recipient remain conditions.

FNBP_GetCharacter directly inherits native PalFlowNode_GetCharacter. Its
Blueprint graph requests RequestInvokeInServer. Native class getter`14291f580`
selects constructor`142920b30`, primary vtable`14707de08`; virtual`+0x310` binds
producer`142f948f0`. OtomoPalInfo descriptor`147076b50` binds that property to
node`+0xf8` and struct PalOtomoPalSpawnInfo. Its reflected fields bind PalName,
Level, Rank, TalentLevel, WazaList, PassiveSkill, StatusRank, WorkSuitabilityRank
and FriendshipRank to relative`0/8/c/10/18/28/38/48/58`. The struct's
bIsAwakening setter`14156f390` (`c6415c01c3`) binds relative`+0x5c`.

The native defaults are Level1, Rank1, TalentLevel=-1, empty WazaList,
PassiveSkill, StatusRank and WorkSuitabilityRank arrays, FriendshipRank0 and
bIsAwakening=false. The selected Blueprint CDO does not override those inputs.
The three Pal nodes override only the fields shown above and PalName.

On valid server execution, the producer calls common initializer`1433d3760`
with skipRandom=true and form-selection permission=false. The selected Pal
requests have NPCID=None, empty caller attacks/passives/status ranks and the
inherited TalentLevel=-1 input. Consequently they use the named species' natural
learning and guaranteed passives, bypassing ordinary random-passive filling and
the optional rare-form draw. Awakening is applied after common initialization;
its refresh uses query`142efc480` and fixed-point setter`143467910`, which writes
only the eight-byte saved slot`+0x78`. It does not rerun gender/passive/attack
selection. Nonzero work-suitability records are appended separately.

The selected character row has MaleProbability=-1, PassiveSkill1=
SnowTigerBeastman_otomo and PassiveSkill2..4=None; its boss/tower/raid flags
are false. For these default arrays the initialized saved gender is therefore
None and the passive list contains that one fixed passive. It is not an
ordinary wild random-passive draw. Its learning map supplies ThrowRock,
BlizzardLance, FrostBreath, Unique_SnowTigerBeastman_TrampleSlash, Tremor,
RockBeat, DiamondFall and Unique_SnowTigerBeastman_SnowImpact by level65;
DoubleIcicleThrow at level70 is additionally available at level80.

Creation copies the prepared save through`142ecec70` ->`142ecee60`, joining the
established installer. OnCreatedIndividual registration`14707e138` selects
exec`142922940` ->`142f9bbf0`. The completion resolves the returned handle,
applies the known equipment trim`14301ffd0` and resolves its stored recipient
identity before calling storage`1433f2370`. The trim limits equipment to three
without clearing mastered contents; derived natural availability still uses
the saved species/level. This route does not call capture augmentation
`1433f1a80`, so it does not add synchronization/relic passives as an extra step.
Higher-level storage's EXP initialization and its scoped preservation contract
apply. Creation, recipient resolution and storage failure are not successful
delivery guarantees, and subsequent summoned-actor behavior is a separate scope.

This connects a concrete additional-Pal source through its saved-output handoff,
without treating the quest enemies as catchable or the reward as a captured copy
of an enemy. The reward row has IgnoreCombi=true and is outside the260-row set
used for the ordinary self-pair comparison; this finding alone is not a solver
implementation discrepancy.

Raw uasset SHA-256 identities:

| Asset | SHA-256 |
| --- | --- |
| FABP_Quest_BossCapture_VikingBoss_Stage_012 | `a366430183c5efe94820a4e84410b34291cb8b54bfec8d137d28edd653cfa235` |
| FNBP_GetCharacter | `d3001d008ab67e21fe64dcdbe0dce0758e2c4574b0c1b44835a06e4dffe3a7cc` |

#### Other selected companion-reward inputs

The same producer and defaults cover the following selected quest inputs. The
input check enumerated79 FABP_ flow packages under the shipped
Pal/Content/Pal/Blueprint/Quest directory, matched the exact targeted Pal names
in package name data (ASCII or UTF-16), and decoded the matching37 packages.
Their52 matching FNBP_GetCharacter nodes are registered in their flow roots
and graph-reachable from a start node when branch predicates are supplied inputs.
This checks declared connectivity, not live quest eligibility or reward frequency.

All52 have NPCID=None, empty WazaList, PassiveSkill and StatusRank arrays,
FriendshipRank0 and inherited TalentLevel=-1. Each selected character row has
MaleProbability=-1, one non-None guaranteed passive and clear boss/tower/raid
flags. Thus the checked grant model supplies Gender=None and that fixed passive,
without ordinary random filling or capture augmentation. The base inputs have
raw Rank1 and bIsAwakening=false; awakened inputs use Level80, raw Rank3 and
bIsAwakening=true, with their separate work-suitability rank records.

| PalId | Base requested level | Learning entries at base level | Learning entries at awakened level80 | Fixed passive |
| --- | --- | --- | --- | --- |
| GYM_LilyQueen_otomo | 25 | 4 | 9 | GYM_LilyQueen_otomo |
| GYM_ThunderDragonMan_otomo | 35 | 5 | 9 | GYM_ThunderDragonMan_otomo |
| GYM_Horus_otomo | 45 | 6 | 9 | GYM_Horus_otomo |
| GYM_BlackGriffon_otomo | 55 | 8 | 9 | GYM_BlackGriffon_otomo |
| GYM_MoonQueen_otomo | 60 | 8 | 9 | GYM_MoonQueen_otomo |
| GYM_SnowTigerBeastman_otomo | 65 | 8 | 9 | SnowTigerBeastman_otomo |
| GYM_BlueSkyDragon_otomo | 75 | 8 | 8 | GYM_BlueSkyDragon_otomo |
| GYM_ElecPanda_Otomo | not matched in this query | — | 12 | GYM_ElecPanda_Otomo |

The counts are selected learning-table entries, not a three-slot equipment
limit or measured final contents after arbitrary later events. They use the
current learning inputs and availability model identified above. The same
creation/trim/storage handoff applies to these typed nodes. No normal ElecPanda
reward is inferred absent from the limited query. BOSS_WorldTreeDragon_otomo
had no matching direct GetCharacter node in this query; its separate
[quest-egg configuration](#world-tree-companion-quest-egg) is identified below.

Representative flow assets below each contain the displayed base/awakened input
variants for their Pal (the selected ElecPanda asset contains its awakened input).
Their scope is the node configuration and common producer, not every condition
of completing the associated quest.

| Representative flow asset | Raw uasset SHA-256 |
| --- | --- |
| FABP_Quest_BossCapture_Lily | `562c3f013f8f889be2fcc6e587f2864e5894c6b5b9b4d3de98c3a457d9c523dd` |
| FABP_Quest_BossCapture_ElectricBoss_020_CliffFirst | `bcde045c4550ec6e408a9c60901e436b087a6ad711feb57d25da15a0fba79a11` |
| FABP_Quest_BossCapture_DesertBoss_030_Investigation | `0e806b8c18d11dce13d49f2877b5418aed448d9010913edcb90c3955d35ad1d8` |
| FABP_Quest_BossCapture_SnowBoss_Dialogue | `a37694a217fc416f7f49a7e2e93bdd6b193b2453eb88efdd7353fdae90a4631f` |
| FABP_Quest_SakurajimaBoss_NPC | `1f7094819a5afe2ae9e13684382be8efd777f0abea599b6f8eb7b412f050dafa` |
| FABP_Quest_BossCapture_VikingBoss_Stage_012 | `a366430183c5efe94820a4e84410b34291cb8b54bfec8d137d28edd653cfa235` |
| FABP_Quest_BossCapture_SorajimaBoss_NPC | `f45e54969cf80e6843fb2a0af067512c94a4acda797231ef91f6a837f660ff1a` |
| FABP_Quest_TowerBossAwaken_GrassBoss | `2d1784c5b1de66fa97e26369fc2b9c136de5202119aa7a78e7e24705c620984f` |

### World Tree companion quest egg

The World Tree companion has a dedicated quest-egg input contract, rather than
one of the direct GetCharacter nodes above. DT_PalQuestData selects
BP_SubQuest_BossCapture_WorldTreeDragon for Sub_BossCapture_WorldTreeDragon and
BP_SubQuest_BossRejoin_WorldTreeDragon for Sub_BossRejoin_WorldTreeDragon.
The first row is not reorderable; the second is reorderable. Both class defaults
supply the same CommonRewardData.Eggs entry:

| Input | Shipped value |
| --- | --- |
| ItemId | PalEgg_WorldTreeDragon_01 |
| OtomoSpawnInfo.PalName | BOSS_WorldTreeDragon_otomo |
| Level / raw Rank / TalentLevel | 1 / 1 / -1 |
| WazaList / PassiveSkill / StatusRank / WorkSuitabilityRank | empty |
| FriendshipRank / bIsAwakening | 0 / false |

The dedicated static item selects PalDynamicPalEggItemDataBase. It is separate
from PalEgg_WorldTree_01 through _05; those aura-egg identifiers do not establish
this companion's source. Each reward also contains one
Blueprint_Furniture_PalEgg_WorldTreeDragon item. These are configured reward
contents, not proof that a given player satisfies the quest prerequisites.

The native quest manager creates PalCommonQuestRewardGiver in `143279730`
and, on its server initialization path, `14327a270`, storing it at `+0x338`.
For a valid selected quest object, `14326ea30` calls `143289cd0` before its quest
bookkeeping. That helper copies quest `CommonRewardData` at `+0xc0` into giver
`+0x28` using `143266b20`, then calls the giver's virtual `+0x2b0` with the
manager's recipient identity at `+0x2c0`. Getter `143275c90` independently uses
the same quest field, bound by descriptor `14732b740`. Egg-array copies retain
each item ID and use `142935f80` for its OtomoSpawnInfo; that helper copies the
species, numeric fields, all four arrays, friendship and awakening without a draw.

Class construction `142ad5b80` binds PalCommonQuestRewardGiver to constructor
`142ad7d40`, which installs vtable `147336aa0`. Its TakeReward slot at `+0x2b0`
(pointer `147336d50`) selects `1432894b0`. Thus the configured quest entry reaches
the following egg loop for a valid server reward execution. The loop passes the
OtomoSpawnInfo values to `1433d3760` with skip-random=true and
form-permission=false.
It applies awakening and any nonzero work-rank records after initialization;
these selected inputs supply neither. It then registers the prepared save
through `142e36fd0`, grants one configured egg through `1432299d0`, and unregisters
the hook. The same typed `142e49ea0` callback copies that prepared save into the
new dynamic egg. Normal insertion and the successful configured common-drop
fallback therefore use the established [prepared-save delivery model](#additional-egg-items-through-common-world-drop-pickup).
They do not rerun ordinary random generation for each delivery attempt.

Under these inputs the selected character row supplies Gender=None
(MaleProbability=-1) and its sole guaranteed passive WorldTreeDragon. Empty
supplied passive lists do not remove that guaranteed passive, and the skip-random
flag prevents ordinary random filling. The level-one natural learning input is
Unique_WorldTreeDragon_PaldiumShot. The preserving egg setter and generic hatch
handoff retain those prepared species/gender/passive/attack inputs through the
checked storage path; level-one saves skip positive-experience initialization.
No capture synchronization/relic augmentation is called by this egg reward.
This establishes the selected successful reward/hatch path, not live quest
eligibility, every registered notification or arbitrary inventory failure.

The companion row has IsPal=true, IsBoss=true and IgnoreCombi=true. Those flags
and a reward source do not by themselves prove that every breeding/capture API
rejects it, nor do they establish a discrepancy in the current solver.

| Shipped asset | Raw uasset SHA-256 |
| --- | --- |
| DT_PalQuestData | `8fcba5be4d76151a5f998c5340f96962b6ca1bd6e561e82469dcc8ebdf84dca4` |
| BP_PalQuestDataBase | `a7ef863c43d2684273131cc08c1e8899b8f5fca84d7e7507b5c13c87de00aa5b` |
| BP_SubQuest_BossCapture_WorldTreeDragon | `8be675cb75232726e5b07a302a9ddbf99e0ee2c59605b83ff5e0f9fb75d7f30e` |
| BP_SubQuest_BossRejoin_WorldTreeDragon | `c93d5ffeedebd657357265279325702d9e49ab019419ea1a44a86ab9338d27fe` |
| DA_StaticItemDataAsset | `df9ebf2dc792acd47acfef9040e9ead8fb47b7cdea5b222a0cfe11196e762a86` |

### Spawn forms and saved-level handoff

The recovered prefix of `1433d3760` implements the following model for valid
context/database, normal game-level inputs and successful initialization. Keep assignment species S
separate from the later saved species R, and original requested level separate
from the modified saved level.

```text
requested = requestedLevel
level = requested
S = suppliedSpecies
rare = false
inputPal = character(suppliedSpecies).IsPal       # missing row -> true
inputBoss = character(suppliedSpecies).IsBoss     # missing row -> false
if enableForms and inputPal and not inputBoss:
    if Scalar15() <= float32(settings.RarePal_AppearanceProbability * 0.01):
        replacement = FirstRareRowForTribe(suppliedSpecies)
        if replacement != None:
            S = replacement; rare = true; save.IsRarePal = true
if rare:
    level = requested + settings.RarePal_LevelAdd
    if level == requested: level += 1
    first matching RarePalSettings range at level supplies rank/awakening chance
    # Without a range match, retain caller rank.
if not rare and enableForms and inputPal and not inputBoss:
    if PredatorPositionAllowed(context) and options.EnablePredatorBossPal:
        if Scalar15() <= float32(settings.PredatorPal_AppearanceProbability * 0.01):
            replacement = FindPredatorPalNameByNormalName(suppliedSpecies)
            if replacement != None: S = replacement
level = min(level, settings.CharacterMaxLevel)
assign gender and passives from S and resulting rare flag
if supplied attacks are empty:
    moveSpecies = ResolveUniqueNPC(S, key) when applicable, else S
    SetupAttacks(moveSpecies, requested, collectAll=true, rare)
else: copy supplied attacks
R = ResolveUniqueNPC(S, key) when applicable, else S
CommonInitialize(R, level, save)
available = unique(mastered union NaturalMoves(R, savedLevel))
```

Scalar15 is the recovered `float32(rand15) * 3.051851e-05`. The raw rare and
Predator branches use <=, so a zero threshold can still accept ticket0; it is
not a nonpositive short-circuit. The separate awakening percent helper does
short-circuit nonpositive values. No unconditional encounter frequency or
joint RNG independence follows from this static model.

Current field bindings are RarePal_AppearanceProbability `+0xe0`
(descriptor `1470b0560`), PredatorPal_AppearanceProbability `+0xe4`
(`1470b05a0`), RarePal_LevelAdd `+0xe8` (`1470b05e0`), RarePalSettings
`+0x118` (`147098f30`) and CharacterMaxLevel `+0x28` (`1470afd70`).
The selected Blueprint specifies0.1 and4.0 percent, maximum80, and these ranges:

| Modified level range | Rank | AwakeningProbability |
| --- | ---: | ---: |
| 1..25 inclusive | 2 | 0 |
| 26..50 inclusive | 2 | 5 |
| 51 and above | 4 | 10 |

The inherited native RarePal_LevelAdd default is5. The retained constructor
through `142935990` writes uint32 value5 at `puVar1+0x1d`, byte offset `+0xe8`;
the selected Blueprint has no override. Rank/range selection occurs before
the maximum-level clamp. Thus requested21 can use modified26 for rank/awakening
and the save, while attack initialization receives21. Requested78 can use83
for range choice and then save80. Derived natural availability uses the saved
species/level rather than merely the initial equipment list.

IsPal getter `142efc840` reads row `+0x28` or returns true if absent; IsBoss
getter `142efc7c0` reads `+0xcc` or returns false. Current IsPal descriptor
`147006b90` and setter `140d26ef0` bind that byte (`c6412801c3`). Rare-form
lookup uses the previously recovered first eligible boss row for the supplied
Tribe, not a suffix-preserving string substitution.

Predator helper `142ef4100` explicitly constructs PREDATOR_ plus the original
name and accepts a found row only when BattleBGM `+0xd0` equals11 (Predator).
It adds no Tribe or IsBoss filter and does not set the rare flag or add levels.
The position predicate is neutral unless a valid spawner/stage context applies;
the prefix tests `143320490` on the subsystem from `143320e60`. Full bounding
record/overlap behavior remains a supplied position-context condition here.
EnablePredatorBossPal setter `14152ba60` binds options byte `+0x188`.

The standard-spawner wrappers above establish the ordinary and aura boolean
inputs. Other scripted callers and supplied-save overrides remain separate
contracts. A missing row still does not acquire a valid saved-character guarantee
merely because the helper returned a nonzero result.

## Wild-Pal attacks

Current attack/learning table inputs are identified under [child attacks](#child-attacks).
In `1433d3760`, a nonempty supplied attack array (parameter9) is copied by
`140b8ba10` to saved MasteredWaza`+0x68` and EquipWaza`+0x58`, preserving its
count/order/duplicates at this assignment. Otherwise `1433d91d0` receives the
assignment species, original supplied level, a natural-learning flag, resulting
rare flag and those two outputs. A valid Unique NPC key can replace the species
supplied to that natural branch through `14319dfe0`. The natural helper and
selected learning/replacement inputs are established below and under child
attacks. The storage EXP/learning boundary is established under the shared output model.

The [derived availability query](#generation-and-learned-availability) combines
saved mastered attacks with learning entries for the saved species/level.
Copied equipment alone is therefore not final availability. The supplied-array
branch is established through common initialization, whose body preserves both
arrays. The shared installation/capture/storage traces and selected KingWhale callback
extend this boundary below. Higher-level storage's EXP
notification preserves the saved Level/mastered set for the checked inputs; arbitrary supplied or combat-only boss attacks
are not guaranteed available from this assignment result.

### Natural initialization

Helper `1433d91d0` establishes this conditional calculation. The initialized
arrays are caller outputs; the helper itself does not clear or deduplicate them.
The general initializer passes collectAll=true.

```text
if context, game instance or attack database is invalid: return
map = GetMasterableWaza_Level(speciesForMoves)
if map is empty:
    weapon = character weapon lookup(speciesForMoves)
    fallback = Human_Punch if weapon in {None,MeleeWeapon,Katana,GiantClub}
               else Weapon_Use
    append fallback to mastered and equip; return
reorder map and rebuild its hashes
if any attack key is zero or no map entry has learnLevel == 1:
    append Human_Punch to mastered and equip; return
appended = 0
if resultingRare:
    pool = GetMasterableWaza_Tamago(speciesForMoves)
    if pool nonempty:
        extra = pool[Index(pool.count)]
        if extra == None: append Human_Punch to both outputs; return
        append extra to mastered and equip; appended = 1
    # Empty rare pool logs and continues.
reorder map and rebuild its hashes
for (attack,learnLevel) in that iteration order:
    if learnLevel <= requestedLevel:
        equip.append(attack); appended += 1
        if not collectAll and appended > 2: break
```

The empty-map weapon mask is `0x50081`, accepting values0,7,16,18. Current enum
pairs bind those values to None, MeleeWeapon, Katana and GiantClub respectively
at `1473fe9d0`, `1473fea40`, `1473fead0`, `1473feaf0`. Human_Punch remains1
(record `1474a9080`); Weapon_Use is now`0x174` (record `1474aa7b0`, name pointer
`1474aea60`), compared with`0x16a` in the accepted baseline. This numeric change
does not change the named fallback. Character Weapon descriptor `1470072a0`
binds row`+0x54`; getter `142f00e20` independently reads it, or returns None for
a missing row.

The retained body establishes ordinary natural entries only in equipment,
and rare extras/fallbacks in both arrays, matching the baseline's relevant
branches. The [derived availability query](#generation-and-learned-availability)
independently includes natural moves through the final saved species/level.
With collectAll=true, equipment iteration order cannot change that set. Current
sort direction and equal-level equipment priority are not claimed here; this
does not substitute an equipment-order guarantee for the requested available set.
Rare duplicates, activation of special producer contracts, capture callbacks and
final saved transfer remain separate dependencies. Selected table/replacement
inputs are connected under child attacks; first-load row order is established
under child passives.

### NPC mastered-attack setup

The current MasterWazaSetup registration at`1472712d0`, name`14726d620`,
reaches exec`142a51820` and native body`1431a2ed0`. For an authority actor
(role byte`+0x150==3`) with a valid individual parameter, this body tests stored
mastered attacks and the equipped getter separately. Mastered getter`1430049b0`
copies individual`+0x448`/count`+0x450`; equipped getter`143003340` can use the
alternate equipment cache described under child attacks.

```text
M = copy(saved.MasteredWaza)
E = equippedGetter(individual)
if M or E is nonempty:
    weapon = lookup(saved.CharacterID).Weapon
    if weapon in {None,MeleeWeapon,Katana,GiantClub}:
        if Human_Punch in E or M: request its combat action
        # This branch does not learn or replace the saved attack arrays.
    else:
        if Human_Punch in E: remove it from equipment
        if Weapon_Use not in E and
           (Human_Punch was in E or Weapon_Use not in derivedAvailable):
            Learn(Weapon_Use, false)
            if equipped count < 3: Equip(Weapon_Use)
else:
    (newM,newE) = naturalSetup(savedSpecies,savedLevel,currentPolicy,savedRare)
    for attack in newM: Learn(attack,false)
    for attack in newE: Equip(attack)
request combat actions for the resulting equipment
bind later action-load and level-up callbacks
```

Weapon getter`143004fa0` delegates to the character weapon lookup`142f00e20`;
predicate`1433e9d30` uses mask`0x50081`, the same four-category test as natural
setup. Learn`142ffa2f0` with its third argument zero adds uniquely to saved
mastered array`+0x448` through`142ff3db0`. Equip`142ff9c70` writes equipment
or its active override and notifies; it does not add to mastered attacks.
The body explicitly supplies zero to both Learn call sites.

The earlier optional actor-component branch and the subsequent forced-action
fields request `142d37e10` on the static component. That routine checks action
cache`+0x3a8`, looks up action descriptions`+0x358`, and registers/loads action
classes, including an asynchronous completion. These are distinct from the
explicit Learn and Equip writes above; the mere presence of a combat action
is not evidence that it was added to saved MasteredWaza. This scoped observation
does not establish all asynchronous callbacks as trait-preserving.

All773 current PalMonsterParameter rows have Weapon=None, so the nonempty-array
weapon-normalization branch does not grant Weapon_Use for those row lookups.
Every species represented in the current ordinary learning input has a level-one
entry and no None attack. Ordinary initialized Pals with nonempty equipment
therefore avoid the empty-array regeneration branch at this setup call. Supplied
empty/corrupt saves, alternate equipment caches and other actor classes retain
the conditional behavior above. The shared actor section establishes same-save
binding and the ordinary MonsterBase/PinkCat initialization chain. Later callbacks,
higher-level storage's experience event and species-specific capture remain
separate conditions, rather than a universal preservation claim.

## Wild-Pal gender

Current character-table identity is retained under [child species](#child-species).
After form selection, `1433d3760` calls `142f0cf60` with the assignment species
and writes saved Gender`+0x10`, using the [ratio/enum model](#generation-assignment)
also used for children. A later Unique NPC mapping may change saved species
before `142ef6160` without rerolling gender. The finalizer preserves that byte;
saved species alone does not identify the assignment ratio.

This agrees with the accepted baseline's assignment/resolved-species distinction.
The two quest-form MaleProbability changes50->100 recorded under child species
conditionally make this helper return Male when those IDs supply the ratio.
The shared installed-save and storage traces preserve the assigned byte in
their writes and the recovered selected capture-completion paths. Explicit
saved-gender overrides remain inputs, rather than being inferred from the final
species ID. This establishes the saved-gender rules under those inputs, not
changed gameplay encounter frequencies.

## Shared capture calculation and storage boundary

PalCaptureSuccess registration `14749f7c0` reaches exec `142bbd1d0`, then core
`1433f1a80`. For valid supplied captor/actor inputs its order is:

```text
NPC capture hook may trim equipment
broadcast actor OnCaptured(captor)
resolve the actor's current individual/parameter
if target predicate and captor effect-component guards pass:
    pending = synchronization additions(existingPassives,suppliedActiveSources)
    append pending through the passive-write helper
    if fewer than4 passives and no qualifying high-rank ordinary passive:
        on a successful supplied RainbowPassiveRate draw:
            draw and append a high-rank ordinary passive
perform ownership/transfer handling, then later capture notifications
```

NPC hook `1431b6550` copies equipment and, only when it exceeds three, clears it
and re-adds the first three through `142ff9c70`. It doesn't directly clear
mastered attacks. OnCaptured precedes augmentation; the current KingWhale
callback is established below. Other material actor callbacks remain separate
dependencies.

Current `142ff9c70` appends to saved equipment `+0x438` when its temporary
override is inactive, or override equipment `+0x768` otherwise, then emits
equipment notifications. It does not append to mastered `+0x448`. Consequently
the NPC trim is an equipment operation, not a conversion of arbitrary
combat-only equipment into learned attacks in this helper.

The count guard cannot be excluded merely because the Pal is fresh. Current
ordinary initialization collects all level-qualified natural entries; for
PinkCat the first four occur at levels1,7,15,22. A fresh unchanged level22
example can therefore reach the trim. Its remaining overall availability is
still mastered contents plus learning entries for saved species/level.

The identified add-equipment listener is bound in NPC setup`1431a2ed0`:
individual delegate`+0x788` -> the actor's StaticCharacterParameterComponent,
LoadWazaActionClass. Registration pair`1473bb0b0` selects exec`142b2c3b0`
and body`142d37e10`. That body installs a combat-action class or fallback in
component cache`+0x3a8`; its deferred completion`142d2b510` ->`142d261e0`
resolves the same weak component and fills the same cache. These are distinct
from the individual's saved mastered/equipment fields. This concrete listener
does not turn the trimmed equipment list into a reduced learned set.

The separate change-equipment slot initializer`142d33ef0` binds
OnChangeEquipWaza to individual delegate`+0x798`. Creator`142d19820` constructs
that slot on its supplied riding component; transition`142d16080` reaches
creation and its SyncActiveSkill binding on the nonzero riding-mode branch.
Its zero-mode path returns before that creation. Thus the generic slot class
does not establish a subscriber on every fresh wild target. Actual riding
state and the exposed creation method determine whether these subscribers exist.
Their concrete bodies also have a bounded preserving contract:

- OnChangeEquipWaza registration`146ebfbf0` -> exec`14281ccd0` ->`142d3a9c0`
  reads equipped attacks through`143003340`, then adds/replaces/removes entries
  in PalActiveSkillSlot's runtime index map. It does not rewrite the individual's
  mastered/equipped arrays.
- SyncActiveSkill registration`147355c50` -> exec`142aebfb0` ->`142d19820`
  only builds the slot collection when missing/invalid. It constructs
  PalActiveSkillSlot (class`14281a2e0`), binds the slot callback and fills runtime
  entries from that same equipped-list getter.
- Both use`142d43680`, which creates or reuses PalActiveSkill objects
  (class`1428162e0`), assigns their attack ID and cooldown settings, and inserts
  them into slot maps. Reuse helper`142d41ff0` updates runtime cooldown/timestamp
  fields and cooldown notifications. These writes are separate from saved
  mastered attacks.

Thus these two listeners do not turn the capture equipment trim into a loss of
the saved learned set, whether or not the riding conditions activate them.
Other actor-specific subscribers and arbitrary supplied overrides remain
separate boundaries; this is not a guarantee about every nested notification.

Synchronization helper `142cf04d0` calls collector `142cd9520` for effect`0x55`.
Enum record `1472c12f0` pairs that value with
EPalPassiveSkillEffectType::SyncroPassiveWhenCapture at `1472c2f88`.
The collector traverses occupied source-map slots and takes the first matching
effect within each source. Accepted source membership/activation is separate.

```text
pending = []
for source in collected order, while existing.count+pending.count < 4:
    require source actor resolves to the required Pal class
    for passive in its saved list, under that same combined cap:
        require row lookup, AddPal, and EffectType1 != SyncroPassiveWhenCapture
        skip names in the captured Pal's existing list
        if IntegerPercentRoll(trunc(sourceEffectValue)): pending.append(passive)
```

There is no pending-list duplicate test. Current EffectType1 descriptor
`1472c6e10` binds row`+0x1a`, read as a short; AddPal is byte`+0x42` as bound
under child passives. Only effect slot1 is excluded. Percent helper `1433ee6d0`
tests `min(trunc(float32(rand15)*0.003051851),99) < integerPercent`; no live
frequency or joint RNG independence follows from this static calculation.
Write helper `142ffa320` validates the row and appends at individual`+0x470`,
then emits its change notification. Its count check uses a copy with the supplied
replacement name removed (None in these calls); the outer combined cap also
applies. This isn't a universal distinct-four guarantee for arbitrary callers.

The relic branch reads effect ID`0xb` through `14323fad0`. Current enum record
`147025310` pairs name `1470254a8` (RainbowPassiveRate) with int64 value11;
raw-file and native byte reads agree. Helper `1433ee670`
rejects <=0, accepts >=100, otherwise tests `float32(rand15)*0.003051851 <= rate`.
The float handoff is confirmed: `1433f1e95` receives the result in XMM0,
tests it and calls `1433ee670` at `1433f1ea0` with that value. The actual
supplied relic effect value remains an input to the conditional calculation;
no unconditional relic frequency is claimed. Its high-rank draw uses `1431fce10`;
the ordinary filler mismatch mustn't be assigned to that separate selector.

Target predicate `1433ec5d0` rejects a live trainer and requires a valid group
manager. Group predicate `142fd5610` blocks a valid live entry for the target's
nonzero group key in its GuildBase map at`+0xf8`, nonempty owner history or
IsPlayer. A nonzero Neutral group ID alone is insufficient, as established below.
Component getter
`142c4a120` resolves the current parameter through handle member`+0x170` and
virtual`+0x2b0`; missing-individual fallback remains in the actual predicate.
OldOwnerPlayerUIds descriptor `147109710` binds saved array`+0xd0`, matching
individual`+0x4b0`/count`+0x4b8`; IsPlayer binds saved`+0xb0`, matching
individual`+0x490`. Having fewer than four passives alone doesn't prove a
concrete ordinary target meets its group/trainer guards.

Storage handler `1433f2370` reaches `142ed4140`. On the guarded ownership path,
`142ed5b30` invokes owner setter `14300f100` before insertion `1432549d0`.
That setter writes timestamp/current-owner/history fields, including owner
history, without directly replacing species, gender, talents or skill arrays.
The normal container branch forwards through `142ebdcb0` to `142e9cac0`.
It keeps the same handle, asks an eligible slot's interface setter to install
it and returns0. Invalid handle/container return6/4; no suitable slot returns10.
Nonzero results use separate fallback handling; treating this as a success
boolean would reverse the normal path.

The concrete ordinary slot is created by `142fff5c0` through class getter
`142979500` (PalIndividualCharacterSlot). Constructor wrapper`14297b920`
calls`14297ba20`, which installs primary vtable`14711a060` and the secondary
interface vtable`14711a340` at object`+0x28`. The reference-slot subclass
`1429795f0`/constructor`14297b8b0` installs primary`14711a358` but retains that
same secondary interface. Ordinary primary slot`+0x2c8` points to
`14297cbb0`, bytes`33 d2 48 8d 41 28 48 85 c9 48 0f 44 c2 c3`, returning
object`+0x28` or null. Secondary entry zero is `143052350`:

```text
if interface.handle == suppliedHandle: return
oldHandle = interface.handle
interface.handle = suppliedHandle              # slot+0x60
if suppliedHandle is valid:
    copy handle identity metadata into slot cache
    parameter = suppliedHandle.GetParameter()
    if parameter is valid:
        parameter.containerID_and_index = interface.containerID_and_index
        optionally cache parameter in slot
else:
    clear slot identity caches and parameter pointer
notify owning container and slot listeners with oldHandle
```

Container setter`1430182c0` writes only individual`+0x538..0x54b`, the container
identity/index. It does not replace saved species`+0x3e0`, gender`+0x3f0`,
equipment`+0x438`, mastered attacks`+0x448`, talents`+0x460..463` or
passives`+0x470`. Container notifier`14300d820` copies old/new handle metadata
into its event payload and broadcasts registered listeners at container`+0x98`;
slot listeners are broadcast from the secondary interface`+8`. Thus the explicit
slot installation retains the same individual's traits; this is separate from
the behavior of its registered notifications.

On nonzero insertion status, `142ed4140` calls fallback`1433c6a90`. It resolves
the same individual, calls snapshot`142ffe5d0` on its save at`+0x3e0`, and moves
the result through`142f23a50` into the InitialCharacter extra-parameter object
at`+0x28`. Class getter`1429f49c0` names that object
PalMapObjectModelInitializeExtraParameterInitialCharacter. Snapshot`142ffe5d0`
deep-copies through`1428ae270` and resets only save`+0x158..0x16b`, the container
identity/index. The copied species, gender, talents and skill arrays are outside
that reset. The fallback forwards the object to map-object creation`14312a390`;
position tracing and later removal of the old live handle do not replace those
copied trait fields. The following connects that snapshot through a successful
configured dropped-Pal route. Delivery failure, deletion and still-full storage
remain distinct outcomes.

### Selected actor-capture Blueprint subscribers

An exact null-terminated ASCII/UTF-16 header search for `OnCapturedDelegate`
covered the 11,188 shipped `.uasset` packages under `/Blueprint/` (82,100,094
header bytes). Ten packages matched. Decoding those packages identifies thirteen
`EX_AddMulticastDelegate` bindings whose property path is `OnCapturedDelegate`
and whose resolved owner is `Class'PalCharacter'`. The callback is taken from
the preceding `EX_BindDelegate` writing the same delegate variable. This is the
actor capture event; similarly named cage events are different interfaces.

The following table records the reached calls, rather than treating a callback
name as evidence that it preserves the captured Pal:

| Asset(s) | Bound callback | Reached behavior and native contract |
| --- | --- | --- |
| `BP_MonoNPCSpawner`, `BP_QuestTargetNPCSpawner_Breeder03`, `BP_QuestTargetNPCSpawner_Ranger02` | `On Capture` | Local `SetSaveData` tests the static boss flag, then calls `ProcessBossDefeatInfo_ServerInternal` and `SetDisableBossSpawner_ToSaveData`; Mono also writes its respawn timer. Their native player/manager effects are established below. |
| `BP_PalSpawner_Standard`, `BP_PalSpawner_DesertBoss_AllyBase`, `BP_PalSpawner_ElectricBoss_AllyBase` | `OnCaptured` | Checks spawned-character type/server conditions and reaches the same boss-record and spawner-disable methods. |
| The same three spawners | `OnCapturedWorldTreeAuraPal` | Gets the actor's passive component, calls `ClearSkill`, and unbinds this callback. The established runtime-clear model applies; this call alone does not clear the saved passive list. |
| `BP_OilrigNPCSpawner_Infinite` | `On Captured` | Replaces a timer with `RespawnNextNPC`. Its delayed branch calls inherited `Despawn` and `RequestSpawn`, changes spawner count/handle state, and reaches native character despawn, fresh generation/spawn, and oil-rig state methods. Their effects must be distinguished from writes to the captured individual's save. |
| `BP_OilrigNPCSpawner_Mono` | `On Captured` | Calls native `PalOilrigNPCSpawnerBase.NotifyWipedOut`; the selected native path records a spawner identifier in the oil-rig manager rather than rewriting captured traits. [Native model](#selected-oil-rig-wiped-out-record). |
| `BP_SubQuestBlock_BossCapture_SnowBoss_002` | `CaptureObserved` | Enters its ubergraph at bytecode offset `1443`, tests the captured character ID and quest/player conditions, changes block flags, clears a timer and reaches `PalQuestBlock.SetCanComplete`. |
| `PalBossBattleSequence_Combat` | `OnCapturedBoss` | Enters its ubergraph at offset `15`, sets `IsClear` and calls `CheckCombatFinish`. Reached methods include `RemoveDyingStatus`, `SetMutekiAllPlayer` and `OnCombatFinish` on the outer sequencer. The matching-roster recipient/runtime-state contract is established below. |

Traversal follows both predicate outcomes, explicit jumps, execution-flow stacks,
fixed ubergraph entry arguments, local calls and explicit self-bound delayed
callbacks. The oil-rig parent is
`Pal/Content/Pal/Blueprint/OilRig/BP_OilrigNPCSpawnerBase`, raw header SHA-256
`dc601509627f52f5982aac10c5fc83e78becce91e0eb558f228a6684e353deea`.
Its selected class derives from native `PalOilrigNPCSpawnerBase`.
The SnowBoss block is
`Pal/Content/Pal/Blueprint/Quest/SnowBoss/Quest/Blocks/BP_SubQuestBlock_BossCapture_SnowBoss_002`,
SHA-256 `3fb237627c405418914d89d893ee566b3ad93178a644ee1a9f7d00f3184ef439`;
the combat sequence is
`Pal/Content/Pal/Blueprint/BossBattle/Logic/PalBossBattleSequence_Combat`,
SHA-256 `1fd4bacf17d99e1ac45b3377015334645cace6438bdb1a72482f7e494a18e43c`.

The checked Blueprint bodies do not directly assign the captured individual's
species, gender, talents, saved passive list or mastered attacks. That bounded
observation does **not** establish preservation through their native calls,
virtual overrides, completion notifications or other subscriptions. The header
inventory also excludes native subscriptions and differently organized/dynamic
bindings. These are concrete capture-output dependencies, not evidence that
every gameplay event can change inherited contents.

### Selected native spawner capture completion

For valid supplied actor/component inputs, the spawner's boss-record call includes a recipient award path, separate from
the captured individual's save. Native pair `147278da0` associates
ProcessBossDefeatInfo_ServerInternal (`147273b00`) with exec `142a55430`;
that exec reads two reflected arguments and calls `1431a8860`.
The latter obtains the supplied actor's PalCharacterParameterComponent through
virtual `+0x6b0` with class getter `1428bdd50`. It enumerates that component's
participant records at `+0x690`, deduplicates their identities, resolves actors,
and accepts recipients of class PalPlayerCharacter (`142a84680`).

Each accepted recipient reaches `1431b68c0`. The fourth argument missing from
the caller's pseudocode is established by these instructions:

```text
1431a8c3d  CALL 142d35d50
1431a8c42  MOVZX R9D, AL
1431a8c46  MOV R8, RBX
1431a8c49  MOV RDX, RDI
1431a8c4c  MOV RCX, RSI
1431a8c4f  CALL 1431b68c0
```

Getter `142d35d50` reads static-character-component byte `+0x9bb`; its property
name is not established here. With this flag set, the recipient helper increments
a recipient-associated counter. With it clear, the helper checks/writes a boss-defeat
record and can award configured bonus EXP. The record and recipient guards
remain conditions; this is not an unconditional reward or frequency claim.

The EXP call is `142f4a730(expDatabase, amount, recipientPlayer, 1)`.
It selects the recipient player's component at `+0x638`, then its individual
handle at `+0x170`, before calling the established level/EXP award helper
`142f49600`. The separate `1433d3390(recipientPlayer)` lookup also resolves
that player's parameter component and returns its individual parameter through
`142c4a120`; it supplies the subsequent `142f1c0c0` call. Thus these direct
award/recalculation targets are the participating player's individual, not the
captured Pal's individual. The recipient's subsequent reward/client notifications
are separate from the captured-trait question; this trace establishes no path
from them back to those traits.

The accompanying SetDisableBossSpawner_ToSaveData pair `147278e80` selects
exec `142a55e90`, which calls `1431ad150`. Getter `1433d6cc0` selects the game
instance's NPC manager at `+0x650`; construction `142f93610` creates that object
from a class checked against PalNPCManager (`142a4e1e0`). The setter inserts its
supplied spawner key and boolean true into the manager's map at `+0xe0` through
`1412f9450`. The insertion stores the eight-byte key and one-byte value and
maintains the map's allocation/hash chains. It does not write the captured
individual's species, gender, talents, passive list or mastered attacks.

These results settle the selected spawner's player-reward and disabled-record
dependencies for captured traits. The separate oil-rig despawn/replacement and
sequencer recipient/status boundaries remain concrete checks; they are not
implied by this recipient/manager result.

### Dungeon-model boss capture completion

The native actor subscription in `142f35870` binds its owner to
OnCapturedBoss_ServerInternal after the spawned boss's dungeon identity matches
the owner's identity. Native registration name `14704d150` pairs with exec
`14290d240` at `14704f910`. The exec extracts the actor and captor arguments,
then calls `142f32540`; that wrapper casts the captor to PalPlayerCharacter
and invokes owner virtual `+0x2f8`.

The owner is PalDungeonInstanceModel, rather than an unspecified character
component. Class getter `142908230` names that class and selects construction
wrapper `142909df0` -> `14290a1a0`, installing vtable `14704f3b8`.
Its `+0x2f8` entry `14704f6b0` selects `142f33130`. This implementation ignores
the captured actor argument and calls `142f2a000` on the dungeon model.
That helper sets the model's completion byte `+0x230`, emits model update/
completion delegates at `+0x50/+0x60`, and conditionally updates its expiry
timestamp at `+0x320`. Its final `142f51920` uses the dungeon identity at
model `+0xc0` to find associated instance/player records and increments counters
at recipient component `+0x3148/+0x314c`. It does not supply a captured save to
a trait setter.

The native fixed-dungeon implementation is also distinct and checked.
Getter `142909ad0` names PalDungeonInstanceModelFixedDungeon, identifies
PalDungeonInstanceModel as its parent, and selects `142909e10`. That constructor
installs vtable `14704fa28`; its `+0x2f8` entry `14704fd20` selects `142f33140`.
The override performs the same completion helper, then `142f380f0` updates the
model's timestamp `+0x468` from the selected instance/configured duration.
It also ignores the captured actor argument. These native implementations
change dungeon state and recipient counters, preserving the captured Pal's
gender, saved passives and learned-attack contents. Their model notifications
do not introduce a further captured-trait dependency without an observed
connection back to that individual's saved fields.

### Boss sequencer completion recipients

PalBossBattleSequencer class getter `142883a70` names the native class. Setup
`142e62b50` copies its supplied participant array into sequencer `+0x118`,
through `140bb6770`; it does not populate that array from the captured boss.
Manager startup `142e62690` supplies a copy of its matching roster, reached
through `142c9c540` / `142cb23c0`. The selected matching-start producer
`142e41120` obtains that roster through `142e4e440`, which copies instance
array `+0x370`. Admission `142e40b30` deduplicates the requested member and
requires a nonnull `1433dd7c0(member)` before appending it.

That guard resolves an associated live PalPlayerState, identified by class
getter `142ab2110`. It checks the player state's controlled actor or the
member's individual identity against that player's identity, with a separate
possession normalization branch. This is a player-state-associated matching
roster, not an arbitrary list of the encounter's wild enemies. A freshly
generated wild capture subject with its distinct individual identity does not
become one of these recipients merely by being the boss in the same encounter.

The completion helpers are bounded accordingly:

| Native path | Target and writes |
| --- | --- |
| `142e5d980` RemoveDyingStatus | Iterates sequencer `+0x118`; removes status15 on each participant's status component, then `142c59fd0` restores its health-related state. Its individual helper `1430019b0` reaches HP setter `142ff9fd0` / `143017210`, rather than a gender, passive or mastered-attack setter. |
| `142e60ef0` SetMutekiAllPlayer | Uses the same roster and calls `142c5c0e0`, `142c5b080`, `142c5af30`. These set tagged boolean records in parameter-component maps `+0x798/+0x7e8/+0x838` and recompute bytes `+0xa2/+0xa3/+0xa4`; they do not write the captured individual's save. |
| `142e58280` OnCombatFinish | Updates sequencer outcome/combat flags and instance state. Its selected boolean outcome does not enter `142e609a0`'s separate outcome4 branch. Client completion consumers use `142e502d0`, a copy of that participant roster with an optional local player, and `142e43610`'s selected mode5; its mode3 branch is not selected. |

Thus the selected completion's player recovery, tagged runtime flags and client
notifications are separate from the captured wild Pal's saved contents. Their
subsequent player/status/UI lifecycles are not additional captured-trait checks.

### Delayed oil-rig despawn boundary

The selected BP_OilrigNPCSpawner_Infinite On Captured graph clears its old
timer and schedules RespawnNextNPC through K2_SetTimerDelegate; it does not
call Despawn synchronously in that capture graph. RespawnNextNPC later passes
cached SpawnedNPCHandle to its parent's Despawn. The parent calls
PalCharacterManager.DespawnCharacterByHandle with an empty Despawn Delegate,
then clears its cached handle; a separate valid-actor fallback resolves a
handle and uses the same native method. The pending replacement spawn is a
new output, rather than another generation pass on the captured save.

Native pair `146fb1870` selects exec `1428b0e70` -> `142ecf160`.
The method either records the handle in its pending-despawn list, or forwards
its identity through `142ca1760` -> `142ca1970`. The latter resolves the
registered individual, records its actor class with `14301b720`, destroys the
live actor, and calls `143017590(individual,0)` only if the registered
individual/actor identity still matches. `14301b720` writes the actor's class
to individual `+0x3f8` (save-relative `+0x18`), not CharacterID or Gender.
`143017590` clears the actor binding at `+0x328` and temporary equipment override
state at `+0x768/+0x770/+0x778`; the saved mastered array and trait fields are
separate. The associated equipment-change consumers have the runtime-cache
contract established above.

Capture's synchronous augmentation and storage therefore precede this scheduled
respawn/despawn work. These observations settle the original captured-save
identity/timing question. They do not promise continued actor existence,
successful replacement spawning or preservation through every later lifetime
event; none is part of the successful initial storage boundary.

### Post-storage capture parameter-change event

After storage, `1433f1a80` broadcasts actor
OnCapturedCharacterParameterChangedDelegate at `+0x7b0`, separately from the
earlier OnCapturedDelegate at `+0x7a0`. Descriptor `146f9ea20` binds the later
name `146f9fd80` to offset `0x7b0`. The checked native registrations have these
contracts:

- `142f33240` subscribes OnCapturedCharacter_ServerInternal. Native pair
  `147045770` selects exec `142906f30` -> `142f292d0`. It clears two model
  counters at `+0x2b0/+0x2b4`, obtains its associated group, and enumerates
  members through `142fce430`. Callback `142f28e10` reads each member's live
  actor, a status predicate and owner-identity words, then increments only the
  subscribing model's counters. A changed comparison updates model boolean
  `+0x2b8` and emits a reflected model notification. The captured actor/captor
  arguments are not used to write saved traits.
- `143070260` subscribes OnPalCaptured on a completed map-object character
  binding. Native pair `147163120` selects exec `1429a2ac0` -> `14306fbf0`.
  This writes model flag `+0x3fc` and calls `14305fc40`, which counts status/
  owner-identity predicates across its model handle list, updates model count
  `+0x300` and can request model state2 through `143064e20`. It does not set
  the individual's gender, passives, Level or mastered attacks.

Teardown `143063a80` removes matching/invalid subscriptions; constructing or
removing a delegate does not invoke it. Other same-offset candidates resolve
to stack space, a movement vector or game-instance construction fields. An
exact ASCII/UTF-16 name scan over the 11,188 shipped Blueprint package headers
(82,100,094 bytes) found no literal reference to this later delegate name.
That bounded discovery result does not prove absence of arbitrary dynamic
bindings; the native contracts above establish the reached model/count effects.
Further model-progress/UI notifications need no captured-trait trace without
a connection back to that individual's requested fields.

### Raid completion recipient boundary

The retained raid completion path separates captured actors from its player
notification recipients. Collector `142cd2f60` traverses the captured-handle
array at owner `+0xc0`, resolves each actor, obtains its
PalCharacterParameterComponent through virtual `+0x6b0` with class getter
`1428bdd50`, and reads that component's participant records at `+0x690`.
It resolves those participant identities through `142ed2440`, requires saved
IsPlayer at individual `+0x490`, obtains the associated actor through
`143003e10`, and checks PalPlayerCharacter (`142a84680`). Its result is a
deduplicated list of those player actors. The captured Pal's component is a
source of participant identities, rather than a trait-write destination.

Completion `142cdebf0` moves the owner's pending array at `+0xa0` into a local
payload. When its count exceeds one, it calls that collector, resolves each
returned player's controller through `1433d7720`, and sends the payload through
`142a44210` on controller member `+0x300`. The collector has no scoped trait
setter, and this consumer targets player notification objects. No connection
from that notification back to the captured individual's gender, passives,
saved level or mastered attacks is established. The player notification's
further lifecycle is therefore not a missing captured-trait observation.
This result does not settle the separate boss-owner virtual capture dispatch.

### Selected SnowBoss quest-block completion

The decoded BP_SubQuestBlock_BossCapture_SnowBoss_002 class directly derives
from native PalQuestBlock. Its SetCanComplete exec `142ace3a0` calls
`143287a40`, which writes byte `+0x5a`. When the existing byte `+0x58` guard
and the supplied completion flag are set, it calls virtual `+0x2c0`, invokes
`142accbe0`, then broadcasts the block itself through delegate `+0x38`.

The selected native parent has an empty `+0x2c0` implementation. PalQuestBlock
class getter `142aca590` supplies construction wrapper `142acbc60` ->
`142acc1c0`; the constructor installs vtable `147324890`. Its `+0x2c0` entry
at `147324b50` is `140b878c0`, whose bytes `c20000` return without a body.
The shared exported symbol associated with that empty address does not change
this instruction-level observation.

The separate reflected call is not an unspecified hook. `142accbe0` dispatches
the name cached at `149069d50`. The tiny initializer at `1409b0e50` contains
these bytes and operands:

```text
41b801000000          MOV R8D,1
488d15b30e9706        LEA RDX,[147321d10]   ; UTF-16 OnComplete_ServerInternal_ForBP
488d0dec8e6b08        LEA RCX,[149069d50]
e927c0c102            JMP 1435cce90
```

That selected Blueprint event calls its ubergraph at offset `3900`, then
StopCaptureBindings at offset `3635`. The reached branches iterate the cached
actor array, remove the typed PalCharacter.OnCapturedDelegate binding for
CaptureObserved from valid actors, clear the array and timer, and update local
loop variables and block flag bStopping. Constructing the CaptureObserved
delegate supplies the removal key; it does not invoke that callback. There are
no direct assignments to a captured individual's saved traits in this completion
event or its reached helper.

The native multicast after this event remains a distinct boundary. Stage setup
completion `14327fed0` binds block delegate `+0x38` to the quest-data listener
OnCompletedQuestBlock_ServerInternal through `141aa7ec0`. Its exec is `142ad4f10`
and body `14327e770`. It tests its block list and completion flags, advances its
progress index when appropriate, and broadcasts quest update/completion or
requests its next block stage. These writes concern quest progress, with no
captured-save replacement or trait-write argument in this listener. The quest
manager's further progress/reward lifecycle is not a captured-trait dependency
without a concrete connection back to that individual. This does not certify
the contents of separately granted quest rewards.

### Selected oil-rig wiped-out record

The selected NotifyWipedOut entry `142a5ea30` calls `1431d4ec0`. That method
obtains the oil-rig manager through `1433d7b80`, using the spawner's world and
PalOilrigManager class getter `142a5af10`. It reads a 16-byte spawner identifier
through the embedded interface at spawner `+0x290` and passes that identifier
and the spawner byte at `+0x2c6` to `1431bdaa0`.

The interface getter is resolved for the selected native parent, not assumed
harmless because it is virtual. PalOilrigNPCSpawnerBase class getter
`142a5bf40` selects construction wrapper `142a5c8c0` -> `1431b9d80`, which
installs interface vtable `14728afb8` at object `+0x290`. Its `+0x10` entry
selects `141e794e0`; bytes `488d410cc3` return the interface address plus12.
The identifier is therefore spawner field `+0x29c`, which parent construction
`143056cf0` initializes separately from any captured individual parameter.

Manager helper `1431bdaa0` loads/copies a record from the manager's map at
`+0x150`, keyed by the supplied byte. It checks the record's identifier array
at `+0x20` for the supplied four-word identifier and appends only if absent,
then stores the record back. Lookup/copy `1431cb730`, map insertion
`1431b8470` and record copier `142af01e0` retain the record's four arrays of
16-byte values and its scalar fields. This checked path updates oil-rig/spawner
records, without a captured-individual trait setter or completion broadcast.
The separate delayed respawn/despawn path still needs its identity/copy timing
checked against the original captured save; its general later lifecycle is not
part of this record-update result.

### Fallback dropped-Pal storage and pickup

For a valid active BP_PalMapObjectManager with the selected shipped table and
default static data, fallback uses DroppedCharacter. The current game-instance
CDO references this manager class. World getter`1433d61d0` resolves a compatible
PalMapObjectManager from its world's subsystem collection; class getter
`1429f0520` names the native type. Native world-subsystem constructor`142852240`
starts bShouldCreate false at byte`+0x40`, while this Blueprint sets it true.
Descriptor`1474ee200` and setter`140d26950` (`c6414001c3`) bind that property.
The manager's creation predicate`143463ea0` also requires a valid compatible
world/StageWorld context. Modified or competing manager configurations are not
covered by this selected-instance contract.

Descriptor`1471daf20` binds manager StaticData to`+0x538`, and`1471d53a0` binds
its MapObjectId_DroppedCharacter to relative`+0x30`. Their sum is the actual
`+0x568` read in fallback`1433c6a90`. The Blueprint specifies DroppedCharacter
there. The selected map-object table's matching row selects
BP_MapObject_DroppedCharacter; its CDO specifies native
PalMapObjectDeathDroppedCharacterModel as ConcreteModelClass. Descriptor
`147184a00` binds that class property to actor CDO`+0x300`, read by the loader.

The preserving successful path is:

```text
InitialCharacter extra contains copied save at +0x28
  -> request retains typed extra-object pointers
  -> load DroppedCharacter Blueprint / construct its concrete model
  -> copy extra's save into character-parameter storage; retain its record key
  -> pickup copies that stored save out
  -> grant using new identity or retained identity, according to stored metadata
  -> OnCreatedGrantedIndividualHandle_ServerInternal
  -> shared storage / container installation
```

Request`14312a390` ->`14312a170` ->`14312a610` schedules the selected row/class
load through`143117e80`. Request/extras copies`14310c830/1430824c0` copy the
pointer array and its metadata without editing the pointed-to save. The
retention helper`143135c10` marks the referenced objects in the engine object
table, rather than writing their embedded payloads. Load callback`143114510`
->`14310ecc0` resolves the actor CDO and constructs its selected model through
`1431181d0`. The model's secondary interface at`+0x28`, vtable`147190bf0`,
dispatches initializer`143096eb0` to primary virtual`+0x3a8`.

Current concrete constructor`1429d06b0` installs primary vtable`1471b05f0`;
its initializer slot selects`1430c68d0` ->`143142d20`. The latter requires the
typed InitialCharacter extra and deep-copies its save to character-parameter
storage through`142ed8f70` /`1428cb900`. That storage retains a record key at
model`+0x220`; it does not regenerate traits from species. Post-initialization
`143145050` subscribes to record removal and copies the stored contents into
model cache`+0x230`. The derived post-initializer`1430c8c30` can prune older
dropped objects under its owner/count rules; this affects continued delivery,
not the copied trait values. The scoped result requires that the selected
drop still exists when picked up.

The character-pickup registration at`1471fead0` selects exec`142a03660`
->`14314e3d0`, distinct from the item-pickup exec at`1471feb70`. For a valid
recipient/context and an unremoved, nonbusy model, it retrieves the stored save
with`142ed9170`, which deep-copies the complete save and associated identity
metadata. It removes the stored record and chooses grant`143241600` when the
optional identity metadata is empty, or`143241310` when it is nonempty.
Both supply OnCreatedGrantedIndividualHandle_ServerInternal. The second path
preserves the supplied identity through`142eceda0` ->`142ecee60` ->`142ca0580`
and joins the already-established save installer`142ca08a0`; the first joins
the hatch grant path directly. Both preserve the supplied traits through that
installer and the recovered direct storage writes. Neither calls capture
augmentation`1433f1a80`, so this route does not introduce a second
synchronization/relic pass. The shared notification limits still apply.

The decoded dropped-object Blueprint provides interaction-widget, guild-change
notification and visibility behavior; its five function graphs contain no
scoped saved-trait setter. The preserving result is for successful delivery
through these selected bindings. It does not promise a Pal when construction,
pickup or later insertion fails, prevent drop pruning, or certify arbitrary
injected callbacks. A still-full destination can select fallback again.

Current raw uasset SHA-256 identities for these bindings:

| Asset | SHA-256 |
| --- | --- |
| BP_PalGameInstance | `489108bbb0f438c77c5164a87b9808997b3e1cbb456a034640e82ea60714ec4a` |
| BP_PalMapObjectManager | `5a25bd977db7344025d2313270b81ffe5d8bd38567a37ad590b0851cd8141352` |
| BP_MapObject_DroppedCharacter | `f28f14a78faf40830c5ad1315f495d556bc8c683673422ac67b87d390c8871c1` |

The selected group, actor-capture and completion effects are established in the
surrounding models. The higher-level EXP/learning boundary is established separately above and
preserves the saved Level/mastered set under the checked inputs. These
rules remain conditional on the supplied valid spawn/source state and
successful delivery.

### Fresh neutral group and ordinary-controller inputs

The standard spawner's Lottery and Spawn Reauest calls RequestCreateGroup,
and its Spawn Delegate calls AddGroupCharacter independently of its later
OnCaptured bindings. For a supplied PinkCat-only request, Organization is None:
getter`142efe400` reads character row`+0x53` and returns0 for a missing row.
Current RequestCreateGroup registration`147278e20` selects exec`142a559b0`
then`1431abbf0`, which derives the request's organization from those species.
Helper`1431abcf0` preserves these distinct modes:

```text
if a supplied nonempty name resolves an existing group: reuse that group ID
else if organization != 0: use the organization's group ID
else if this spawner already created a group: reuse its stored ID
else:
    request a new kind-1 group
    on result0, retain its ID in the spawner and invoke completion
```

Creation`142fdf7f0` -> factory`142fd65e0` maps kind1 to class getter`142951350`,
which names PalGroupNeutral and derives directly from PalGroupBase. Registration
`142fc48e0` first inserts the group into the general map`+0xa0`. Its subsequent
PalGroupOrganization cast (`1429595a0`) fails for this Neutral class and returns
before the PalGroupGuildBase-only (`142947030`) insertion into map`+0xf8`.
That latter map is exactly the one read by target rejection helper`142fd5610`.
A fresh Neutral group's nonzero identifier therefore does not itself trigger
GuildBase-map rejection. Named-group reuse, other organizations and later
reassignment retain their actual group-type/state conditions.

The AddGroupCharacter spawner registration`147278c70` selects exec`1428877b0`
and virtual`+0x6d8`. PalNPCSpawnerBase constructor`142a539d0` installs
vtable`147278450`, whose entry`147278b28` is`14318e010`. The current standard
Blueprint directly inherits that class and has no AddGroupCharacter override.
Its membership helper`14318e120` reaches`142fcbf40`, which resolves the requested
group and dispatches its member interface. Neutral constructor`142956780`
installs primary`1470d5b38` and member-interface`1470c8ef8` at`+0x28`.
The interface entry`142fcc1e0` uses the group's backing individual-ID state;
if that state is missing it skips the membership write. Otherwise setter
`1430171a0` writes the individual GroupId at`+0x720..0x72f` and broadcasts its
group-ID delegates, and`143017200` writes separate group-mode byte`+0x754`.
Those direct stores do not replace saved passives, attacks, gender or talents.

Neutral's member-entry callback`142fd82d0` registers the group's
OnUpdateIndividualActor handler only when group byte`+0x88` is true. Fresh
construction clears it; the checked initialization`142fd46b0` and
after-registration`142fd7b20` create backing state/copy its name without setting
that flag. If the handler is registered, the GroupBase native pair`1470c90c0`
selects exec`141ac2690`, dispatching virtual`+0x320`. Neutral's entry there is
`140b878c0`, bytes`c2 00 00`: an empty return. This specific handle notification
cannot mutate eligibility or skill fields; the individual's separate group-ID
delegates remain distinct recipients.

The current parameter-component constructor`1428bf060` clears trainer pointer
`+0x148`; the PinkCat template has no override. Ordinary Wild module setup
`142d88760` binds OnBattleFinish_forDelegate and records combat/location state.
KingWhale's separate setup`142d87f00` calls it before adding its own OnCaptured
handler below. The ordinary setup body supplies no such species-replacement
capture binding. These contracts establish the fresh trainer/group inputs and
the Neutral/GuildBase distinction; they do not establish every later listener,
external trainer assignment or supplied active-effect set as unchanged.

The ordinary setup also schedules a one-second callback through`142ff33e0`.
Controller getter`142d77b80` creates/caches its receiver at`+0x440`; class getter
`142950fd0` names PalHate. Timer callback`142feade0` iterates that receiver's
map at`+0x28` and decreases each occupied record's float at entry`+0x30`, clamping
at zero. It reads a parameter-derived scalar, but its direct stores target those
hate records, not saved attacks, passives, gender, talents or capture-gate fields.
The existence of this timer is therefore not a saved-attack reset in the setup
body or the checked callback. Other combat events retain separate contracts.

For the identified individual group-ID subscriber, current binder`1431dde50`
attaches PalOnlineManager.OnUpdateGroupId to its supplied individual's delegate
at`+0x1d8`. Its direct caller`143214d30` obtains that subject through`1431c8850`,
not from the spawner's captured wild handle. Getter`1431c8850` resolves the
PalPlayerManager subsystem (`142aaa040`), looks up the supplied player key through
`143239320` in its map at`+0xc0`, then returns the parameter from the entry's
handle pointer at`+0x110`. Native metadata record`147308990` names the map
PlayerAccountMap and binds offset`+0xc0`. Assembly at`143214d96..143214d99`
passes this resolved parameter as the binder's RDX argument. For distinct
account and fresh-wild individuals this route binds the account individual;
it supplies no subscription on the wild target. Supplied handle aliases and
other subscribers are not covered by that receiver distinction.

### Species-specific capture callback: KingWhale

Fresh `BP_MonsterAIController_Wild_KingWhale` defaults select
`BP_AICombatModule_KingWhale_Wild_C`. The module directly inherits native
PalAICombatModule_KingWhale_Wild and specifies source `BOSS_KingWhale`, target
`BOSS_KingWhale_otomo`. Setup `142d87f00` registers
OnCaptured_ServerInternal on owner actor `+0x7a0`. Current native registration
record `146eda8c0` maps that name to exec `14282aeb0`, which reaches
`142d80930`. This is the actor delegate broadcast before common capture
augmentation, not an unrelated function sharing a name.

```text
OnCaptured(module, pal, captor):
    require server, valid player captor and live saved parameter
    prepend/reorder nonempty CaptureAdditionalMasteredWaza entries into mastered
    if configured source/target are nonempty and saved species == source:
        saved species = target
        for each talent: reroll using BossOrRarePal_TalentMin through 100
        InstallSave(copy(existing save))
        clamp current health; clear equipment
        choose up to three distinct supplied capture attacks
        if that list is empty: obtain natural attacks for current species/level
        equip up to the first three chosen attacks
    if shared-award flag: snapshot for the separate participant-award path
```

Current property descriptor candidates `146ed6010/146ed6050/146ed6120`
bind source/target/additional-mastered inputs to module
`+0x260/+0x268/+0x270`, matching the callback's direct reads. Constructor
`142828320` initializes the additional-mastered array empty; the freshly
decoded module defaults contain no override for it. The new configurable
array branch therefore does not itself establish new extra learned attacks
under these selected defaults. Nonempty runtime overrides would matter.

The saved-copy replacement preserves the existing gender and passive list;
it does not roll the target species' ratio again or reapply its guaranteed
passives. Mastered attacks retain their existing contents plus the configured
additional entries; the natural helper's separate equipped list does not clear
them. This matches the accepted baseline's source/target replacement model
under empty additional inputs. Descriptor`147098f70` binds
BossOrRarePal_TalentMin to settings`+0x128`, matching the callback's read.
Native settings constructor`142fbe0f0` writes50 there (qword pointer index`0x25`).
The selected BP_PalGameSetting directly inherits PalGameSetting and has no
serialized override for this property, so the selected shipped default gives
the inclusive50..100 draw range. This concerns the special capture callback,
not ordinary breeding IV inheritance. The scoped storage-notification contract
is established above; the shared-award branch is connected below.

With bEnableSharedCapture set, the callback snapshots the already-transformed
save before returning to common capture augmentation. Descriptor`146ed5f80`
and setter`142827b20` (`c6815802000001c3`) bind that flag to module`+0x258`;
its native default is true, with no selected module Blueprint override.
Snapshot helper`142ffe5d0` deep-copies the save through`1428ae270` and clears
its container-slot metadata at saved`+0x158/+0x160/+0x168`. It does not reroll
gender, passives, mastered attacks or talents.

The selected shared-award recipient model is:

```text
recipients = distinct PalPlayerCharacter entries in the owning AI controller's list
add distinct world player-character results within SharedCaptureRadius of the Pal
for each recipient other than the original captor:
    queue that recipient weakly
    create an individual from a copy of the same prepared snapshot
on creation completion:
    pop the oldest queued recipient
    if recipient and returned handle resolve: call shared storage directly
```

Collector`142d73c90` obtains its PalAIController through`142d77580` and checks
player type through class getter`142a84680`. Its first list is controller
`+0x3d8`; the distance test applies to its separately collected world-player
results, not to this first list. World collector`1433cb9b0` walks player states
and resolves their controlled player character or the checked alternate
component's associated player character. The collector deduplicates both
sources. Descriptor`146ed5fd0` binds SharedCaptureRadius to`+0x25c`, whose
native default float bits`47435000` give50000 world units; the selected module
has no serialized override. Live controller membership and player positions
remain inputs, not a guarantee that every nearby account receives a Pal.

At call site`142d80fc0` the assembly loads the selected recipient into R9 and
passes it as the fourth argument to`142d79c00` at`142d80fd5`; the decompiler's
three-argument rendering at this call omits that handoff. The callee validates
the recipient, appends its weak identity to module queue`+0x288`, and creates
from a copy through`142ecec70` ->`142ecee60`, joining the preserving installer.
OnIndividualCreated_ServerInternal registration`146eda8d0` -> exec`14282af80`
->`142d814c0` pops the oldest queued recipient, resolves the returned individual
with`142ed2550`, and calls storage`1433f2370` directly when both are valid.
This is the recovered FIFO association; it does not establish an independent
guarantee about arbitrary asynchronous completion order or successful delivery.

These copies share the prepared trait snapshot, including the primary callback's
talent draws; they are not independent repetitions of those draws. Because the
snapshot precedes common capture's synchronization/relic additions and the
recipient callback calls storage directly, this branch does not itself copy
the later additions or rerun capture augmentation for each recipient. The
ordinary higher-level storage notification limits still apply to these saves.

Current module/controller `.uasset` SHA-256, respectively:
`ad56a2274e3cccc96e601c570fb7b868449cd91c0fce5e1ce6348fe6c67d3a01` /
`d63a0911e54db2f50bce3a5c6d03e8b2eee17c14a93b7af78ca397cac114d347`.

## Partner-effect definitions and contributing-record boundary

The selected source definitions still distinguish a configured effect, an invoked
handler and a record accepted by the trainer's component. These are separate
boundaries for synchronization at capture and extra eggs at legacy pickup.
The current DT_PartnerSkillParameter JSON SHA-256 is
`dc0d71ffc3a44f575af4556daacd4c1935653e1b343e973ea26cd9f4f8ab612e`;
the passive-table identity/order is recorded above.

| Source / rank definitions | Required item input | Sole serialized invocation flag | ToTrainer effect values, ranks1..5 |
| --- | --- | --- | --- |
| NaughtyCat / EggObtainExtraEgg_PartnerSkill_NaughtyCat_1..5 | SkillUnlock_NaughtyCat | InvokeInOtomo | EggObtainExtraEgg:50,55,60,65,75 |
| GuardianDog / SyncroPassiveWhenCapture_PartnerSkill_1..5 | SkillUnlock_GuardianDog | InvokeActiveOtomo | SyncroPassiveWhenCapture:15,18,21,24,30 |

Each of the ten selected rank definitions names one passive, with DelayTime=0,
AssignOthers=false and bNotAssignSelf=false. WorkType and element are None;
map-object, item and Tribe filter lists are empty. The corresponding passive rows
have GroupPassiveId=None and both additional trigger types None. This checks
current serialized definitions; it does not establish live item availability,
invocation, contribution or an unconditional percentage.
Across all four effect slots in the selected1,942-row passive table, these are
the only ten slots naming EggObtainExtraEgg or SyncroPassiveWhenCapture, and each
is slot1. No additional passive-table definition of either effect appears in
this identified snapshot; other runtime source/recipient conditions remain separate.

Current loader`142cdd180`, anchored by
UPalPartnerSkillParameterComponent::LoadPartnerSkillParameterFromDataTable,
obtains the owner's saved CharacterID and requests the typed row through
`14316da60` ->`14315c3f0`. The accessor comes from master-data object`+0x378`;
the lookup checks the row struct before querying its table's FName map. A missing
owner/row takes a diagnostic path. Successful loading copies the row collections
at`+0x8/+0x68` into component`+0x160/+0x1d0`, including the restrictions and
rank definitions. Component setup`142cdfb00` invokes this loader, constructs its
handler, binds IsRestrictedByItems and supplies those definitions to`1431cf960`.

The selected table is connected to that accessor. Game-instance setup`142f93610`
constructs its selected master-data object, stores it at`+0x4c8` and calls
`14316f930`. That initializer constructs
PalMasterDataTableAccess_PartnerSkillParameterData (`142a183d0`), stores the
accessor at master-data`+0x378`, and invokes virtual`+0x2b0` with table`+0x370`.
Constructor`142a19660` installs vtable`147231100`; slot`1472313b0` contains
`14176d5a0`, whose body writes the supplied table into accessor`+0x28`, exactly
the lookup field. Native metadata records`14722ceb0/14722cf00` bind
PartnerSkillParameterDataTable/Access_PartnerSkillParameterDataTable to
`+0x370/+0x378`. The current BP_PalMasterDataTables CDO selects
DT_PartnerSkillParameter for the first property; its exported JSON SHA-256 is
`abdd3a9cbcfe07f94296541705047e01f8345dc96091775154dc90e8f931ef88`.
This establishes the shipped selected-table binding, rather than assuming an
empty native accessor is the effective input.

Handler initialization converts definitions through`1431c3f00`, caches the
restriction result through`1431d3050` at handler`+0x39`, and registers source,
disable and effect listeners. `1431d3050` returns false when its bound delegate
cannot resolve; that is distinct from proving the supplied required item exists.
The current component predicate is connected by native pair`1472b6e10` to
exec`142a765b0` ->`142cdcc50`. An empty restriction list returns false. Otherwise
it resolves the owner's trainer, falling back to the supplied actor, and returns
false when those inputs or the required inventory context cannot be resolved.
On its guarded inventory path it returns true if any required item fails
presence test`143244380`. That test searches the selected container for a matching
nonempty static item key with nonzero count; it does not test technology research
or infer that every unresolved inventory is restricted. A valid supplied
SkillUnlock item therefore satisfies this item gate, while invocation and
recipient acceptance remain separate.
Conversion preserves rank order and copies definition parameters, ORing the
selected passive row's invocation flags and additional-trigger bytes into the
request. Current bool descriptors at`1472c7390/1472c7430/1472c74d0` bind
InvokeActiveOtomo/InvokeRiding/InvokeInOtomo to row bytes`+0x39/+0x3b/+0x3d`.
Their setters`140c27ee0/141790a70/1414a91b0` write exactly those bytes;
lookup`1431fdc90` preserves their offsets and conversion`1431c3f00` maps them
to masks1,4,`0x10`, respectively. ActiveOtomo is therefore mask1, while mask4
is Riding. With a live source and zero additional-trigger mask,`1431f55f0`
returns true immediately; the invocation-mode gate still applies.
Initialization directly calls`1431d51e0` before returning. Its authority branch
requests invocation mask`0x10` through`1431bbd30`; setup's separate conditional
call`1431da1a0` requests mask8. The source's own assignment/disable/trigger gates
still apply; registration alone is not evidence of a grant.

Assignability`1431d1660` requires the requested bit. For Active1 it also
requires handler byte`+0x38` to be false and source predicate`1433ea890` to be
true; InOtomo`0x10` uses the latter predicate without the byte38 guard.
`1433ea890` resolves the source parameter component and calls`142c4d4f0`,
which tests its live trainer pointer`+0x148`. This proves the supplied valid
trainer condition, rather than inferring membership from a helper name.
Handler constructor`142a78cf0` starts byte38 true. Actual activation matters:
current BP_OtomoPalHolderComponent.ActivateOtomo expression39 calls
PalPartnerSkillParameterComponent.OnActivatedAsPartner. Native registration
pair`1472b6e80` reaches exec`142a767f0` ->`142cdee10`, which clears that byte,
removes Reserve8 and invokes Active1 through`1431d4fb0`. The holder's separate
expression44 calls a different PassiveSkillInvokerComponent and does not
substitute for this connection. The reverse body`142cdf6f0` sets byte38 true,
removes Active1 and invokes Reserve8.

Invocation`1431bbd30` selects a definition rank from the source parameter, bounds
its index, checks the component's disable predicate`142cdc120`, builds invocation
information and applies assignability`1431d1660` and additional-source predicate
`1431f55f0`. It reaches grant`1431bfe90` only for accepted requests. That grant
preserves the baseline distinction:

```text
require a matching definition and invocation state
if cached item restriction: state = 4; stop
if state != 2 and DelayTime > 0: state = 2; start delay; stop
state = 1
construct request with invocation parameters, source Tribe and partner marker
grant to self unless bNotAssignSelf
if source predicate1433e7690 is false and trainer is valid:
    request trainer contribution
```

Predicate`1433e7690` returns false for a PalPlayerCharacter and immediately
returns false for a source with a live trainer at parameter-component`+0x148`.
Only otherwise does it consult`142fd5610`, whose true cases include a live
GuildBase group entry, nonempty owner history or IsPlayer. Thus the supplied
trained companion reaches the trainer branch independently of those latter
conditions; this helper is not treated as a general IsWild/IsWorker test.
Component disable`142cdc120` calls keyed registry query`14346d360` with None:
it rejects when an occupied entry's boolean is true. An empty registry, or
one containing only false values, does not disable the component.

Trainer resolution`1431fea30` ->`1431fea50` accepts PalPlayerCharacter
(`142a84680`) or resolves it from the source parameter component's trainer
pointer`+0x148`. Trainer wrapper`142cca0c0` supplies grant`142cec550` mode
arguments0,0,1; assembly sets R9D=0, stack argument5 from its supplied false
argument and argument6=1. The final true selects append rather than the
old-record-clear branch. The grant expands groups, applies row conditions and
target/type filters through`1431fbc50` /`1431ee020`, and stores accepted records
under the source actor's weak key in trainer component`+0xf0`. It synchronously
rebuilds through`142ccf010`. Thus handler state1 alone does not guarantee a
contributing synchronization or extra-egg record.

The current ToTrainer filter in`1431ee020`, absent an explicit target override,
requires its three recipient-mode bytes to be zero and rejects effect types in
the supplied exclusion array. Wrapper`142cca0c0` fixes the first two bytes
false. Grant`142cec550` computes the third by comparing the recipient actor
with the actor in its controller holder's selected slot. For a valid ordinary
distinct companion/trainer pair the comparison is false, including a populated
selected companion slot. This does not require treating index-1 as the only
valid state. Accepted records rebuild synchronously into component`+0x140`
and then the locked evaluation array`+0x168` through`142ce4050`.

The exclusion array comes from source PassiveSkillComponent`+0x3f0/count3f8`,
named DisablePassiveTypes by descriptor`1472c0940`. Constructor`142a7d5d0`
initializes it empty; helper`142ce9bd0` populates a different status map.
Current MonsterBase and both companion templates have no exclusion override.
Setter`142cea3b0` copies a supplied ushort array and broadcasts an effect-change
notification. Its three identified code callers are in arena team rule
application`142db2350`. Getter`1433cc1d0` resolves PalArenaWorldSubsystem
(`14284b3f0`). That application uses primary list`+0xd0/countd8`, or its union
with sub-Pal list`+0xe0/counte8`, and supplies an empty list when disabled.
Descriptors`146f13d50/146f13e20` bind the two list names. The selected current
WorldSettings soft ArenaWorldSubsystemClass path names BP_PalArenaWorldSubsystem;
its default primary list is NonKilling, and its sub-Pal list is the eight
elements plus ReloadSpeedUp. Neither list excludes`0xf6` or`0x55`. This covers
the selected defaults, not modified lists or competing subsystem overrides.

Together these observations connect an isolated, fixed-rank ordinary source to
its trainer record: valid distinct trainer/companion identities, the required
nonzero-count unlock item, no active component disable entry, and the selected
source/default exclusion lists. NaughtyCat uses InOtomo`0x10`; GuardianDog
requires the actual Active1 transition above. The resulting record retains the
selected rank's value from the definition table. Other contributing sources,
query filters and later transitions remain explicit inputs. The capture
collector and legacy pickup consumers are described in their respective
sections; record contribution is not an unconditional gameplay frequency.

The two consumers differ materially. Capture collector`142cd9520` reads the
trainer's source map`+0xf0` directly and copies the first matching`0x55` record
from each occupied source. It does not call the scalar evaluator's condition
callback. Consequently, with one accepted rank1 GuardianDog record and capture's
target/source/passive guards passing, `142cf04d0` supplies integer15 to the
percent roll for each eligible source passive while capacity remains. This is
nominally15% per such attempt under a uniform-draw assumption, not a15% chance
of receiving the whole source list. Existing-passive skips, source order, shared
capacity and the absence of pending-list deduplication still apply.

Legacy extra-egg pickup instead calls`142cd7090` with baseline100, effect`0xf6`
and the item-inclusive flag, then uses the evaluated result minus100.
`142cd7d00` copies evaluation array`+0x168`, appends the item records when that
flag is set, and evaluates through`1431fb9b0` with callback`142ccc010` ->
`142ccc590`. That callback checks record byte`+0x88` and the supplied query
conditions through`142cdc700`. The current selected source passes both checks:

- Descriptor`1472b7580` names bAssignPassiveIgnoreCurrentWorkType; its setter
  `1411b0820`, bytes`c6410501c3`, binds parameter byte5. All ten source/rank
  definitions serialize it false. Copy`1431c7a70` preserves that byte from the
  named definition. Dispatcher`1431bbd30` initializes state byte`+0x78` zero
  and supplies a work-type requirement only when this boolean is true.
  Request construction`1431cbad0` and grant`142cec550` copy state78 through
  request78 into effect record88. It is therefore zero for these definitions,
  bypassing the callback's conditional work-type test.
- ItemParam has ItemTypeA/ItemTypeB/WeaponType=None, empty included/excluded item
  and weapon lists, and all three boolean rule flags false. Enum records
  `1471349e0/147135150/1473fe9d0` bind those three None values to zero.
  The unrestricted condition copy accepted by`142cdc700` consequently has
  zero categories, empty restrictions and no melee rule; it returns true for
  this query. These are checked source inputs, not assumed generic defaults.

Presence query`142cdb400` sees the accepted`0xf6` record in cache`+0x140`.
With that sole rank1 value50 and no other contributing item/source effect,
aggregation retains50, whether summed, grouped or highest-only. Evaluator
`1431fb9b0` gives150 at baseline100 in either fixed-value or percentage mode:
`100 + 50` or `(1 + 50 * 0.01) * 100`. Pickup therefore supplies50 to its
percent helper after subtracting100. This is a nominal50% conditional pickup
roll, not a measured frequency. The roll precedes the occupied-egg cache loop;
its success can cache each valid occupied egg, rather than rolling independently
for every slot. Arbitrary additional gear, source mixtures and intervening
transitions are outside this isolated calculation. Synchronization retains its
different direct-collector calculation above.

The two mandatory unlock items do not themselves supply another static passive.
In selected DA_StaticItemDataAsset (raw uasset SHA-256
`df9ebf2dc792acd47acfef9040e9ead8fb47b7cdea5b222a0cfe11196e762a86`),
SkillUnlock_NaughtyCat resolves to PalStaticItemDataBase_2722 and
SkillUnlock_GuardianDog to PalStaticItemDataBase_2704. Neither object serializes
PassiveSkill, PassiveSkill2, PassiveSkill3 or PassiveSkill4. Current descriptors
`1473bc650/1473bc690/1473bc6d0/1473bc710` bind those FNames to offsets
`+0x12c/+0x134/+0x13c/+0x144`. Current class registration`142b2e260` names
PalStaticItemDataBase and its constructor thunk`142b2d740`; body`142b2ad80`
explicitly zeroes all four fields. These selected base-class objects therefore
retain None in each slot. This is a check of the two required inputs, not a
census of arbitrary equipped items or a claim that the item-inclusive query
ignores item records.

Current source-asset uasset SHA-256 identities:

| Asset | SHA-256 |
| --- | --- |
| BP_NaughtyCat | `73a7746a40ce226b321ee5453586e90a552e3514c5dd69d531ca2c7fbfff65fa` |
| BP_GuardianDog | `9c92b81dc334ed8ea936cfe5d65da10502f95053e1fea9bc3daa2ec0548c3a40` |
| BP_OtomoPalHolderComponent | `01a8c841305735b6b62de6227110860e2e5e0947de368d69068b2859ac91a536` |
| BP_PalWorldSettings | `0c7c6824e699377299ccd1faa1313cef807c219bb73fc8b58923a3b63d688970` |
| BP_PalArenaWorldSubsystem | `811815bdd16007042c12f354adbe2f5400adb5d42d5ed981a68f3e38520078c8` |

The identified battle/companion-change reset is scheduled. In`1431d51e0`, the
OnChangeBattleMode bindings select`1431e1000`. Its first call sets pending byte
`+0x3a`, constructs a weak callback to`1431c6290`, and submits it through
timer manager`14591d9d0`; an already-pending call returns. The timer routine
stores the supplied delegate in a timer record and inserts that record into
its manager structures. The registration body does not synchronously call the
reset callback or clear contributing records. With no intervening timer/source
processing, that notification therefore does not itself revoke the effect before
the same synchronous capture query.

The callback entry is decoded at`1431c6290` as
`80 79 3a 00` (CMP byte ptr [RCX+0x3a],0); it is also the tail-jump destination
of reflected stub`142a7b1d0`. Ghidra's decompiled representation includes that
stub's frame bookkeeping, which is not an operation performed on entry through
the weak callback. The callback clears the pending flag and performs removal/
reapply steps. Its final helper`1431bbae0` calls the current mask4 entry
`1431da9e0`, Active1 entry`1431d4fb0` and InOtomo`0x10` entry`1431d51e0`,
among other modes. Active removal`1431d7b50` and reentry use the same flag
global`14907eb38`; Riding's corresponding pair uses`14907eb48`.
Removal`1431cf320` calls`1431cef70` and clears bytes3b/3c, retaining byte38.
Its prepass`1431df200` removes the matching source/trainer record flags through
`142ccdb20`: records with other flags survive, exhausted records are removed,
and caches/differences rebuild. Assembly at`142ccdb5a` confirms that the weak
source identity is preserved into the call. Handler state flags are also
stripped; exhausted state keys are unlinked/freed by`1431de6a0`, allowing a new
grant. Thus a completed reset of the unchanged isolated setup re-enters its
eligible mode and restores its selected record. This does not cover a query
mid-reset, changed rank/items/exclusions, or arbitrary mixtures of sources.

## Egg-production time

The newly added `DT_PassiveSkill_Main_Common` row
`GYM_BlackGriffon_otomo_BreedSpeed` serializes:

```text
EffectType1=no; EffectValue1=0
EffectType2=BreedSpeed_InBaseCamp; EffectValue2=50; TargetType2=ToBuildObject
EffectType3=no; EffectValue3=0
EffectType4=no; EffectValue4=0
InvokeInBaseCamp=true
InvokeActiveOtomo/Worker/Riding/Reserve/InOtomo/Always=false
AddInvokeTriggerType_1=None; AddInvokeTriggerType_2=None
GroupPassiveId=TowerBoss_GYM_BlackGriffon_otomo
IsNotStackableSameRow=true
```

The current character row `GYM_BlackGriffon_otomo` has
`PassiveSkill1=GYM_BlackGriffon_otomo`. That main passive names the same
`GroupPassiveId`. The following current native connections establish a
conditional effect calculation; complete source activation remains partial.

### Farm selection, progress and completion

Fresh `DT_MapObjectMasterDataTable` extraction binds `BreedFarm` to
`BP_BuildObject_BreedFarm`, whose ConcreteModelClass is native
`PalMapObjectBreedFarmModel`. Its `BreedFarmParameter_GEN_VARIABLE` specifies
`BreedRequiredRealTime=300.0`. Current setup `14309fb00` resolves
`PalMapObjectBreedFarmParameterComponent` through class getter `1429baa20`
and copies component `+0xa0/+0xa4` into model timer `+0x24c` and capacity
`+0x248`. Parameter constructor `1429be3b0` supplies native defaults1200
seconds and20 eggs; the cooked300-second value overrides the former.
The decompiler types the destination as wchar_t*: its displayed
indices `+0x126/+0x124` must be multiplied by two. These are byte offsets
`+0x24c/+0x248`, not changed timer fields.

The normal model constructor `1429be320` installs vtable `147195f10`.
Its update slot `+0x408` reaches `1430ae8a0`, which gates on work helper
`142e42ef0` and calls progress `1430a52c0`. The gate requires a valid work
object, its virtual work predicate and both gender values 1 and 2 among the
callback-collected records. Callback `142e427f0` checks `143417330`, requiring
record State `+0x70` and WorkingState `+0x72` to both equal2, then reads the
Pal's actual saved gender through `1430038c0`.

Progress calls rate `142e42310`, then updates binary32 progress:

```text
parentFactor = 1 + sum(evaluatedParentBreedSpeedFactor - 1)
rate = parentFactor * effectiveCampFactor
progress = clamp(progress + deltaSeconds * rate, 0, requiredTime)
if progress >= requiredTime and availableSpace >= max(1, selectedItem.BreedCount):
    if item consumption succeeds:
        attempt each offspring through 1430ad8e0
        progress = 0
```

Parent callback `142e42900` forwards to `142e3d620`, which resolves the Pal's
effect component, tests effect `0x4c` (BreedSpeed), evaluates it at baseline1
and adds the factor minus1. Camp factor uses `0x4d` (BreedSpeed_InBaseCamp).
Missing items or insufficient space retain capped progress. The normal loop
resets after the successful consumption/batch-attempt branch; it does not
check every offspring for successful production before resetting. No direct
day/night multiplier appears in this progress calculation. Scheduling and
source availability can still change which updates reach it.

The normal producer `1430ad8e0` supplies special-mutation permission0 to the
shared generation route. The combined facility is a different model:
`MultiElectricHatchingPalEggWithBreed` ->
`BP_BuildObject_MultiElectricHatchingPalEggWithBreed` ->
`BP_MapObjectMultiHatchingEggWithBreedModel_C`, derived from native
`PalMapObjectMultiHatchingEggWithBreedModel`. Its native vtable `1471f61a0`
slot `+0x408` reaches `143157540` -> `14314a350`, which supplies permission1.
That updater resets progress only after at least one successful generation.
Its outer mutation bonus reads camp effect `0x102`; current enum record
`1472c1dc0` pairs that value258 with MutationRate (`1472c5860`). This bonus
is separate from the inner conditional special-mutation rate.
The combined component serializes `BreedRequiredRealTime=10.0`; its own
setup and Blueprint hooks have not been fully checked, so this is not yet a
claim of a ten-second effective gameplay cycle. The 300-second conclusion
above is specific to the normal farm's connected setup.

Fresh normal farm `.uasset` SHA-256:
`56d8532452bb986686f5d2df2ef3ea78e289c0eaaa3d9471e038b0a4312401a2`;
map table `.uasset` SHA-256:
`274e246f1a19c78f06a6e5989ab4dd3ed6bf3333100f38972a10a482336ca95d`.
These current bytes replace the older report's asset identities.

### Group expansion, camp registration and evaluation

Passive manager initialization `143200290` builds its GroupPassiveId map at
`+0x498`. Lookup `1431f9e90` reads a row's GroupPassiveId at `+0x70` and returns
the other group members. Grant expansion `142cec550` and invocation-info
expansion `1431f0410` carry grouped members into requests. The latter calls
`1431f6110` for each child row, deriving its own trigger mask: InBaseCamp
(`+0x3f`) becomes `0x20`; Always (`+0x3e`) becomes `0x40`. A grouped child
does not simply inherit the main passive's Always flag.

Effect builder `1431fbc50` expands the four effect slots through `1431ee020`.
Its target filtering is distinct from trigger filtering. Current TargetType
enum maps ToSelf=1, ToTrainer=2 and ToBuildObject=5. Already-invoked source
processing `1431f1040` explicitly selects target override5 and registers the
result in the camp through `142dcc530`. That method stores records by source
identity in camp registry `+0x168`, the registry read by `142ddd5c0`.
This bridges eligible invoked records to the farm's camp factor; it does not
prove that every Pal owning the main passive is currently an eligible source.

Current `DT_PassiveSkillEffectCondition` row BreedSpeed_InBaseCamp specifies
`bIsHighestOnly=true`, `bIsFixedValue=false`, and
`bIsStackableEquipAndPartnerSkill=false`. Its extracted JSON SHA-256 is
`bb1be90c25c007e1242c881b2bae89ed1630500de78043c8cbab340205337514`.
Initialize reads these flags from selected table `+0x30`, placing their enum
in manager lists `+0x4e8/+0x4f8/+0x508`, respectively. Current descriptors
`1472c8020/1472c8070/1472c80c0` and tiny setters bind row bytes8/9/10.

Camp helper `142e1da00` has neutral fallback1. Its body `142ddd5c0` passes
registry records to evaluator `1431fb9b0` at baseline1, then can add a separate
supplemental contribution through `142feddf0`. Aggregation
`1431fde60` / `1431fe0b0` honors the highest-only list; the ordinary accepted
record path takes the greatest positive matching value. The factor evaluator
uses the percentage branch for this type: `(1 + value * 0.01) * baseline`.
Consequently, accepted values20,30,50 in this traced primary registry yield
50 and factor1.5, rather than value100. Other context flags and supplemental
sources must still be supplied to determine the complete effective factor.

For a fixed valid rate and no other contribution, the normal farm's nominal
time is `300 / (parentFactor * effectiveCampFactor)` seconds. With neutral
parents and accepted camp value50 alone this is200 seconds; with two active
parent +100% bonuses it is about66.7 seconds. These are conditional arithmetic
examples, not measured encounter or wall-clock timings. The normal timer and
rate calculation agree with the accepted baseline. The new grouped row adds
a source input; its complete activation and pickup/storage effects remain
under investigation.
