# Palworld 1.1.0.106683: mechanics assessment

- Game version and source: packaged `ProjectVersion=1.1.0.106683` in
  `Pal/Config/DefaultGame.ini`.
- Platform/configuration: Windows x86-64, Steam; shipped executable and base
  archive. Effective mods, live world settings and player saves are outside the
  assessment. Only the base archive is mounted for data extraction.
- Supporting identity: Steam build 27199634; executable SHA-256
  `034664f448e5f425a3bc6418e333dfae04671a861b9dfb699bb87e4bdb3ae1c2`.
  [Data identities and methods](evidence.md#identity-and-methods).
- Review dates: 2026-12-14-19.
- Required coverage: the eight questions in the research hub at
  `b9ecc3536eda5a1e8779c2190caf09ce2edf7817`, including relevant ordinary,
  item, mutation, spawn and capture modes through saved outputs.
- Previous accepted game-version report: [1.0.5.102999](../1.0.5.102999/assessment.md),
  with its companion evidence at `b9ecc3536eda5a1e8779c2190caf09ce2edf7817`.
- Compared PalCalc baseline: mechanics documentation at that same revision;
  documentation/model comparison is in scope. Solver implementation changes
  and a general code audit are outside this task.
- Investigation state: **Finished, 2026-12-19: all eight required mechanics verified**. Generation, selected shipped inputs,
  ordinary actor installation and direct hatch/capture storage paths are
  connected. Ordinary isolated companion activation and completed reset regrant
  and their isolated consumer calculations are also connected. The remaining transfer and notification questions
  are resolved at the declared saved-output boundaries. Storage EXP initialization
  preserves the saved level/learned set under the checked base inputs. The normal
  farm's generated save is connected through world-egg creation and pickup/hatch.
  The successful configured common-drop route now preserves additional egg items
  through inventory pickup.
- Verification coverage: **Verified for all eight required mechanics**.
  Matching serialized settings do not establish
  unchanged mechanics.

## Review summary

| Mechanic | Status | Checked date | Modes / output boundary under investigation | Change from previous version | Conclusions | Evidence |
| --- | --- | --- | --- | --- | --- | --- |
| Child species | Verified | 2026-12-19 | Recipe/rank/item selection, ordinary and special mutation, replacements, primary/additional saved children | Eight new recipes; compared fallback/rare mappings agree; special gate/slots recovered. Normal-farm creation now joins the saved pickup/hatch output | [Conclusions](#child-species) | [Evidence](evidence.md#child-species) |
| Child gender | Verified | 2026-12-19 | Selected species/ratios, mode overrides and final saved gender | Assignment agrees with baseline; traced pickup/hatch/storage preserves gender. Normal-farm creation and saved delivery are connected | [Conclusions](#child-gender) | [Evidence](evidence.md#child-gender) |
| Child passives | Verified | 2026-12-19 | Ordinary/item/mutation selection, achieved counts and later saved changes | Generation, first-load pools and extra-egg transforms recovered; baseline filler mismatch persists. Normal-farm creation and saved delivery are connected | [Conclusions](#child-passives) | [Evidence](evidence.md#child-passives) |
| Child attacks | Verified | 2026-12-19 | Parent/natural/item/mutation contents through final learned availability | Generation, learning inputs and successful pickup/hatch/storage are connected. Normal-farm creation and saved delivery are connected | [Conclusions](#child-attacks) | [Evidence](evidence.md#child-attacks) |
| Child IVs | Verified | 2026-12-19 | Sources/counts/items/mutation, per-offspring decisions and final talent writes | Ordinary source asymmetry, mutation and extra-egg transforms recovered. Normal-farm creation and saved delivery are connected | [Conclusions](#child-ivs) | [Evidence](evidence.md#child-ivs) |
| Wild-Pal passives | Verified | 2026-12-19 | Spawn inputs, random/guaranteed pools and capture transformations through storage | Initialization, conditional augmentation and isolated companion contribution recovered; dungeon, sequencer and oil-rig capture boundaries preserve the subject's saved passives | [Conclusions](#wild-pal-passives) | [Evidence](evidence.md#wild-pal-passives) |
| Wild-Pal attacks | Verified | 2026-12-19 | Spawn/level/natural inputs, special sources and capture through stored availability | Initialization and equipment-cache separation recovered; capture completion and storage EXP preserve saved Level/mastered contents | [Conclusions](#wild-pal-attacks) | [Evidence](evidence.md#wild-pal-attacks) |
| Wild-Pal gender | Verified | 2026-12-19 | Resolved forms, supplied overrides, initialization and capture through stored gender | Assignment before NPC species mapping and direct storage copies established; dungeon, sequencer and oil-rig capture boundaries preserve the subject's saved gender | [Conclusions](#wild-pal-gender) | [Evidence](evidence.md#wild-pal-gender) |

The latest fully verified version is **1.1.0.106683** for the declared Windows
Steam base configuration. The previous accepted baseline is **1.0.5.102999**. Supporting mechanics
do not contribute to the eight-mechanic verification requirement.

For all five child mechanics, the normal farm's generated save now reaches the
same established pickup/hatch output as the combined facility's dynamic egg.
[Normal-farm transfer and selected classes](evidence.md#normal-farm-world-egg-through-saved-contents).
Verification covers the declared supplied inputs and conditional selection
rules, rather than an unconditional activation or gameplay-frequency claim.

The shared saved-output trace now connects single/bulk hatch completion to
ownership, same-handle container installation and successful configured
dropped-Pal fallback pickup. Additional egg items retain their prepared dynamic
identity through the selected common-drop model and successful inventory pickup,
without repeating the legacy egg transformations.
[Common-drop model and limits](evidence.md#additional-egg-items-through-common-world-drop-pickup).
Hatched children bypass capture's synchronization/relic augmentation;
fresh level-one saves also skip storage's positive-experience initialization.
Native actor binding and the checked ordinary MonsterBase/PinkCat Blueprint
initialization preserve the scoped trait fields. These boundaries are established
separately from additional runtime listeners, species-specific overrides and
successful delivery under arbitrary inventory/world state.
[Saved-output model](evidence.md#shared-generated-save-copy-boundary).

### Supporting mechanics

| Mechanic | Status | Checked date | Findings |
| --- | --- | --- | --- |
| Egg-production time | Partial; normal timer and conditional camp factor established | 2026-12-15 | [Conclusions](#egg-production-time) / [Evidence](evidence.md#egg-production-time) |

The timer check was added because current data introduces a new
`BreedSpeed_InBaseCamp` source. Map conversion has not been checked for this version.

## Child species

Question: which child ID reaches the saved output for supplied parent species,
Tribes/genders, recipe/rank data, item effects and mutation mode, including later
replacements and additional eggs?

**Verified for the declared inputs, modes and successful saved outputs.** The special-mutation routine requires mutation mode, a separate
permission flag and a provisional mutation child's rank at or below a threshold
before its special-rate draw. The threshold's native default is `140`. The
serialized `Combi_SpecialMutationRate=0.6` is an inner conditional rate, not an
unconditional breeding mutation chance. Its candidate collector initially uses
distinct non-boss, non-ignored, positive-rank rows, then raises each lookup-valid
configured extra to its specified total slot count. The current
`(ChickenPal_Gold, Weight=5)` input therefore supplies five total candidate slots
when fewer than five exist, rather than five additional tickets.
[Conditional model and native support](evidence.md#conditional-special-mutation-selection).

The ordinary recipe/rank calculation is recovered, including recipe-child
exclusion, priority ties and item rank clamping. Current inputs add eight unique
recipes. The normal farm disables the special permission; the combined
breeding/incubation model enables it. Removed aliases do not change nearest-rank
winners at the367 ordinary and521 mutation decisive integer targets; the315
first-match Tribe-based rare mappings are also unchanged. This does not establish
complete live breeding-graph equivalence. Shipped first-load table order and the four
ambiguous Tribe-based rare-form winners are now established. Generic hatch,
container installation and successful fallback pickup are connected. The normal
farm's initial world-egg creation now joins those paths through a preserving save copy. Four synthetic slot checks,
20,000 nearest-candidate comparisons and
19,999 ordinary rank-sum checks passed. No gameplay-frequency test was performed.
The baseline/model comparison below records the established algorithm and input
agreements across the recovered generation and saved-delivery models.

For the260 current eligible parent rows, a same-ID shortcut gives the same base
result as the recovered ordinary selector when the supplied rank bonus is zero,
as in the four shipped item-effect rows. The older alias counterexamples are now
ignored. This is a scoped equivalence: larger supplied bonuses, mutation and the
later rare conversion still require their actual branches.

PalCalc disposition: no new ordinary recipe/rank algorithm change is established.
The recovered special-mutation mode needs its separately gated model described
below; it is not an ordinary-mode solver error. Implementation is outside this
documentation task. Verification of the eight required mechanics is complete
for the declared inputs, modes and successful saved outputs.

## Child gender

Question: how do selected species data, ratios, supplied modes and overrides
determine the final saved child's gender?

**Verified for the declared inputs, modes and successful saved outputs.** Ordinary generation and mutation's inline assignment match the
accepted baseline calculation: missing rows or negative `MaleProbability` give
None, 100 gives Male, 0 gives Female, and other values use the recovered percent
threshold draw. Current field and enum identities and the generated-save write
are established. Hatch completion, storage copies and the recovered legacy
transform bodies preserve the generated gender. The normal farm's world-egg
creation helper preserves that save and joins the same pickup/hatch model.
[Calculation and scope](evidence.md#child-gender).
PalCalc's ratio model agrees through this saved-output boundary; no
implementation change is established or made.

## Child passives

Question: which passive identities and achieved counts reach primary/additional
child saves under ordinary, item and mutation modes, including failures and later
changes?

**Verified for the declared inputs, modes and successful saved outputs.** Ordinary, positive-item-override and mutation generation branches
have been recovered. The ordinary random filler retains the accepted baseline's
filtered/original-weight mismatch, so requested fills are not guaranteed achieved
counts. Four synthetic ticket-mapping checks passed, including the accepted
counterexample. Mutation/rank selectors use a separate original-index algorithm;
that mismatch must not be assigned to them. Mutation-pool construction has no
rank restriction, so the changed mutation-row ranks do not exclude those rows
at this stage. Shipped first-load pool order and key/weight alignment match the
accepted ordinary snapshot. A shipped-pool single-attempt check reproduces95
fall-through tickets out of7,355 when only CraftSpeed_up3 is excluded; this is
not an unconditional gameplay rate. Hatch/storage and legacy inventory-save
application and additional-egg common-drop pickup are connected. The normal
farm's initial world-egg creation preserves the prepared save. [Model and support](evidence.md#child-passives).
PalCalc should retain attempted filling and achieved-count shortfall in this
mode. The comparison establishes no new ordinary-generation fix. No solver changes were made.

## Child attacks

Question: which parental and natural attacks remain available after item and
mutation handling, equipment limits, hatch and subsequent saved transfer?

**Verified for the declared inputs, modes and successful saved outputs.** The current generation calculation matches the accepted baseline:
one eligible equipped-parent attack ordinarily, the all-inheritance item branch,
natural level-one starting attacks and mutation's extra Strong/element draw.
Stored mastered attacks plus level-appropriate learning entries determine overall
availability; three equipment slots do not truncate that derived learned set.
Selected learning/replacement inputs, first-load table order and hatch/storage
preservation of mastered contents are connected. The ordered103 named eligible
parental attacks and Strong/element mutation pools agree with the accepted
baseline inputs. Successful additional-egg world-drop pickup is connected; the
normal farm's initial world-egg creation preserves the prepared save.
[Model and support](evidence.md#child-attacks). PalCalc should retain
overall availability independently of equipment truncation; no new ordinary
inheritance discrepancy or solver change is established.

## Child IVs

Question: which parental/random values supply HP, Shot, Defense and Melee, and
how do item bonuses, mutation and per-offspring decisions affect saved talents?

**Verified for the declared inputs, modes and successful saved outputs.** Ordinary generation retains the accepted source-selection asymmetry:
the middle weighted category always inherits HP, and one of its three branches
inherits all three parent sources. Current `[3,2,1]` weights give nominal
inherited-source count probabilities `1/2`, `2/9`, `5/18`, under the stated
uniform/independence assumptions. Item talent bonuses follow selection and are
clamped to 0..100. Nine synthetic source-branch comparisons passed.

Regular mutation bypasses ordinary talent inheritance and item bonuses, using
fresh values from the configured minimum through 100 (native minimum default
90). The successful special-mutation branch writes 100 to all four talent bytes.
Saved field bindings, generation writes and direct hatch/save-install copies
are established. Legacy extra-egg transforms are also recovered: ordinary extras
use a distinct one-child source rule, while mutation extras reroll talents and
can replace special passive slots. Both inventory construction routes apply that
prepared save before slot commit, including successful additional-egg common-drop
pickup. The normal farm's initial world-egg creation preserves the prepared save.
[Model and evidence](evidence.md#child-ivs).
No new ordinary-IV game change is established. A PalCalc model including special
mutation must keep its all-100 branch and extra eggs' separate source/reroll
rules. Ordinary-only estimates cannot be generalized to those modes; no solver
implementation was changed.

## Wild-Pal passives

Question: which passives reach storage for supplied species/spawn inputs and
capture effects, including guaranteed inputs, random pools and special modes?

**Verified for the declared spawn/capture inputs and successful saved outputs.** Initialization appends assignment-species PassiveSkill1..4, then
caller passives, a conditional rare draw and attempted ordinary random additions.
Caller additions do not deduplicate; the rare append has no four-entry guard.
PassiveSkillAppendNumWeights retains native defaults [10,76,10,3,1], selecting
attempt counts0..4. Filling shares the child-path weight mismatch and can fall
short. A later NPC species mapping does not repeat this assignment stage.
Capture's conditional synchronization append and relic high-rank draw are also
recovered, with their source/target guards. The standard spawner supplies the
ordinary/aura flags; its aura branch requests one World Tree passive before
random filling. That selector has seven current equal-weight candidates and
does not share the ordinary filler defect. Aura removal rebuilds temporary
component effects without directly changing saved passives; shipped first-load
pool order is established. Selected capture callbacks and successful stored transfer are connected below. [Calculation and boundary](evidence.md#initialization-calculation-and-boundary).
The retained attempted-count model still applies conditionally. PalCalc must
keep capture augmentation separate from spawn assignment and accept the actual
source/target state at that query. An unconditional party-effect probability still requires the actual contributing
source state; the supplied-effect selection calculation is established. No solver change was made.

For an isolated ordinary companion with valid distinct trainer identity, the
required nonzero-count unlock item and no active component disable entry, the
selected default filters permit the trainer record. NaughtyCat uses InOtomo;
GuardianDog needs the actual ActiveOtomo transition, which clears its initial
handler guard. A completed reset with those inputs unchanged removes exhausted
state and regrants the same selected record. The two required unlock items have
no static passive effect of their own. Rank values remain50..75 for extra eggs
and15..30 for synchronization. Capture reads synchronization records directly:
with a sole accepted rank1 GuardianDog source and the capture/passive guards
passing, each eligible passive attempt uses nominal15%, subject to the shared
capacity. The sole rank1 NaughtyCat record also passes the scalar filters:
legacy pickup evaluates150 at baseline100 and uses the resulting50 for its
conditional percent roll. Other contributors, changed inputs and later
notifications still limit a full gameplay claim.
[Source definitions and grant boundary](evidence.md#partner-effect-definitions-and-contributing-record-boundary).

KingWhale's shared-capture branch copies the prepared save before the original
captor's synchronization/relic augmentation and sends recipient creations directly
to storage. The copies therefore do not acquire those later additions through
this branch. Recipient membership, proximity and successful creation/storage
remain conditions. [Shared-award model](evidence.md#species-specific-capture-callback-kingwhale).

The three selected Viking quest spawners inherit the ordinary initializer with
NPC key None, empty caller trait lists, RarePalAble=false and no World Tree aura.
Their current rows supply Nocturnal and MaleProbability50; quest eligibility and
later callbacks remain conditions. All three selected actor classes serialize
IsUncapturable=true, so the native capture-check path fails while those flags remain set.
[Selected inputs and boundaries](evidence.md#selected-viking-quest-spawner-inputs).
The separate Viking companion-reward nodes use the server grant producer with
skipRandom=true. For their selected defaults, GYM_SnowTigerBeastman_otomo receives
Gender=None and its one fixed passive, without an ordinary random fill or capture
augmentation. The level65 and80 learning inputs differ by the level70
DoubleIcicleThrow entry. Quest and recipient conditions remain inputs.
[Reward model and storage boundary](evidence.md#quest-companion-reward-producer).

The selected direct-reward model also covers seven added gym companions and
awakened ElecPanda. World Tree uses a separate configured quest egg: both its
initial and repeat rewards specify BOSS_WorldTreeDragon_otomo at level1,
Gender=None, the fixed WorldTreeDragon passive and level-one natural attack
Unique_WorldTreeDragon_PaldiumShot under the common initializer. Its prepared
save uses the same egg-copy/delivery model, then the generic hatch path; ordinary
random filling and capture synchronization/relic augmentation are bypassed.
Quest eligibility and successful delivery remain conditions.
[Quest-egg inputs and output boundary](evidence.md#world-tree-companion-quest-egg).

## Wild-Pal attacks

Question: what overall learned attack set results from supplied species/forms,
levels and other spawn sources, and how can capture change stored availability?

**Verified for the declared spawn/capture inputs and successful saved outputs.** A nonempty caller attack list is copied to mastered and equipped
arrays through common initialization. The empty-list path delegates to natural
initialization, with possible NPC species substitution. The natural helper
includes level-qualified learning, a conditional rare egg-pool draw and
human/weapon fallbacks. Overall availability also includes derived natural
learning for the saved species/level. Current learning and egg-pool inputs and
their replacement consumer and first-load row order are identified. NPC mastered
setup preserves the nonempty saved attack arrays for current Weapon=None Pal
rows; combat-action loading alone does not grant a learned attack. Storage's EXP initialization preserves saved Level/mastered contents under the
checked inputs and consumer contracts. The
standard-spawner and form model distinguishes the original level used by attack
setup from the modified level used by saved natural availability.
[Assignment and limits](evidence.md#wild-pal-attacks). No new gameplay loss or
solver discrepancy follows from equipment alone. Retain the distinct
initialization and saved-level learning inputs and the conditional KingWhale
replacement. The direct EXP setter and checked notification consumers preserve that saved
availability; no implementation change was made.
The selected KingWhale shared awards copy the same prepared mastered contents,
rather than rerolling attacks for each recipient.

The identified Blueprint EXP subscription and its five statically referenced
widget consumers read level/thresholds and update display state, including their
checked timer and animation callbacks. Their direct writes do not grant learned
attacks or set the individual's level. The native receiver/layout review distinguishes other offset matches from the
individual's EXP delegate; no further subject-level/learning dependency remains
identified for the declared inputs. [Storage-learning boundary](evidence.md#storage-exp-and-learned-availability-boundary).
[Blueprint subscriber boundary](evidence.md#selected-blueprint-exp-subscribers).

## Wild-Pal gender

Question: how do resolved species/forms and supplied spawn overrides determine
saved gender, and can initialization or capture change it?

**Verified for the declared spawn/capture inputs and successful saved outputs.** Initialization rolls the assignment species' MaleProbability before
a later possible NPC substitution of saved species; the common finalizer
preserves the gender byte. This sequencing matches the accepted baseline.
The rare/Predator prefix and standard-spawner arguments are now connected.
Rare forms add five levels by inherited default and use their level ranges
before the maximum-level clamp. The changed quest-form ratios remain conditional
helper inputs, not new measured encounter frequencies. Specified saved-gender overrides remain separate inputs; the recovered
installation/capture/storage paths preserve the assigned gender.
[Assignment and limits](evidence.md#wild-pal-gender). PalCalc should retain the
assignment/resolved-species distinction when using such forms. The assignment-species distinction and explicit supplied overrides prevent
deriving every encounter's stored ratio from its final ID; no solver implementation changed.

## Egg-production time

Question: does the normal farm retain its base timer and rate calculation, and
how can the new `GYM_BlackGriffon_otomo_BreedSpeed` row affect production under
its activation, grouping and supplied source conditions?

**Partial.** The normal farm retains a 300-second base threshold and the accepted
rate formula: additive parent bonuses multiplied by the effective camp factor.
Current setup, tick, progress and completion consumers are connected. The new
grouped passive supplies value50 to the build-object target when eligible and
invoked in camp. Its selected condition is highest-only and percentage based:
accepted primary-registry values20,30,50 yield factor1.5, before any separate
supplemental contribution. With neutral parents that condition gives a nominal
200-second cycle. It does not change the base timer.

Complete source activation, contextual stacking and later effects remain partial;
the combined facility's separate timer setup is not fully verified. PalCalc's
accepted normal-farm formula still matches the traced calculation. It should
use an effective camp factor rather than summing raw passive rows.
[Inputs, consumers and limits](evidence.md#egg-production-time).
No solver implementation changed.

## PalCalc model comparison

This compares recovered game rules with the mechanics reference at
`b9ecc3536eda5a1e8779c2190caf09ce2edf7817`; it is not an implementation audit.
The proposed reductions below apply only where the stated input and output
boundaries are established. Unverified delivery or activation does not become
an assumed guarantee.

### Differences relevant to the documented model

- **Special mutation needs a separate conditional branch.** The baseline
  reference's mutation-species description proceeds from a provisional ranked
  child to its rare form. The current generator also accepts a caller permission,
  rank threshold and inner special-rate test, with a repeated-slot candidate
  pool and all-100 talents on success. A model including this mode must retain
  those gates and weights. This is an omission from that description of current
  behavior, not yet proof of when the game introduced it or an ordinary-mode
  solver error. [Species model](evidence.md#conditional-special-mutation-selection)
  and [farm permissions](evidence.md#farm-selection-progress-and-completion).
- **Species inputs require a version update even where the algorithm agrees.**
  Eight added recipe rows change the conditional result for their matching
  parent inputs. Three removed aliases leave compared nearest-rank winners
  unchanged, and first-match Tribe-based rare mappings agree. Reusing an older
  recipe/roster snapshot is not justified by the
  unchanged average calculation. Concrete current-data examples and exclusions
  are retained in [the input comparison](evidence.md#changed-recipe-and-character-inputs).
  This establishes the conditional selector under the recorded inputs, not
  universal live acquisition or breeding-graph equivalence across encounter
  setups, nor agreement with the current solver implementation.

### Retained reductions and scope limits

| Topic | Proposed scoped PalCalc model | Agreement and limits |
| --- | --- | --- |
| Ordinary species | Recipe precedence, then ceil of the average plus clamped item adjustment, eligible nearest rank and priority | Matches baseline calculation. A same-ID shortcut agrees for current eligible zero-bonus ordinary inputs before rare conversion, but cannot replace the general item/mutation rules. Use current recipes and first-load rare mappings; final replacements remain relevant. |
| Child gender | Apply the selected species' ratio, including fixed and absent genders | Matches the recovered baseline helper. Recipe parent-gender requirements are separate. Copy/install and pickup transforms preserve the assigned byte; normal-farm world-egg creation joins that same preserving transfer. |
| Child passives | Distinct parent union, requested inheritance and attempted random filling; separate item and mutation branches | Baseline already accounts for the ordinary filler defect. Current first-load pools are established; preserve identities/order when estimating achieved counts. A requested four is not a universal guarantee. |
| Child attacks | Eligible equipped-parent union plus species/level learning; all-inheritance item and mutation extras are separate modes | Baseline matches recovered generation and derived availability. Equipment order or a three-slot limit alone does not remove learned availability. Current data/replacement consumers are recovered; normal-farm world-egg creation and saved delivery are connected. |
| Child IVs | Track source patterns for HP, Shot and Defense, then ordinary item bonuses; separate mutation and pickup-extra rules | Retain the baseline's asymmetric middle category. A numerical match is not evidence of inheritance. Extra eggs use a different one-child source pattern; special mutation writes100. |
| Wild passives | Species/caller additions, rare selection, attempted filling, then conditional capture transformations | Baseline's separation of initialization and capture remains necessary. Caller duplicates and rare additions mean a distinct-four invariant is unsafe. Standard World Tree selection is connected; coverage is conditional on the recorded spawn inputs, rather than every spawn producer and world state. |
| Wild attacks | Supplied/learned initialization and derived natural availability, followed by species-specific capture handling | Current KingWhale replacement preserves existing mastered contents and can add configured entries; selected defaults leave that new list empty. Combat-only actions are not automatically learned attacks. |
| Wild gender | Preserve assignment species/form separately from a later saved-ID substitution | Matches baseline sequencing. Assignment species/form and producer overrides are supplied inputs; encounter-population ratios across different spawn setups are not established by the final saved ID. |
| Normal farm timing | `requiredTime / (parentFactor * effectiveCampFactor)` for a fixed positive rate | Current normal threshold300 and rate consumers agree with baseline. The new camp source changes possible supplied factors, not the formula. Highest-only and supplemental evaluation prevent summing every raw row. |

These reductions do not establish current solver implementation accuracy. The
storage-learning result completes verification of all eight required mechanics
for their declared inputs and output boundaries. The selected seven added gym companions and awakened ElecPanda
inputs are connected to the shared server grant model. The World Tree companion's
configured quest egg is also connected through reward execution, prepared-save
delivery and the checked hatch/storage path; live quest eligibility remains a
condition of receiving that separately generated reward.
[Quest-egg evidence](evidence.md#world-tree-companion-quest-egg).
The ordinary component timer preserves saved
levels/attacks, and the selected quest-enemy capture restriction is connected to
its native failure guard.

KingWhale's shared awards are an additional capture mode, outside ordinary
breeding estimates. A future model including them must retain the common prepared
snapshot and the pre-augmentation boundary: the recipients' copied traits are
not independent generation attempts. This is a scoped game-behavior finding,
not a demonstrated discrepancy in the current solver.

### Saved-output boundaries and completion

The eight original questions are supported for the declared shipped-base
ordinary, item, mutation, spawn and capture inputs through successful saved
outputs. The normal farm and combined facility preserve their generated saves;
pickup extras retain their separate transforms. Capture's species-specific
replacement, passive augmentation, equipment handling and saved transfer are
connected to the resulting trait/availability model.

Higher-level storage initializes Exp without a saved-Level calculation; the
checked actual consumers and receiver/layout review establish preservation of
the saved learned set. The later capture-parameter-change handlers update model
counts/state, rather than the individual's traits.
[Storage learning](evidence.md#storage-exp-and-learned-availability-boundary) /
[Post-storage event](evidence.md#post-storage-capture-parameter-change-event).

Player-only rewards, matching-roster recovery/runtime flags, quest progress and
delayed despawn are distinct from the subject's requested saved contents.
[Dungeon completion](evidence.md#dungeon-model-boss-capture-completion) /
[Sequencer recipients](evidence.md#boss-sequencer-completion-recipients) /
[Delayed despawn](evidence.md#delayed-oil-rig-despawn-boundary).
These bounded results do not require a universal claim that no unrelated game
system could ever change a Pal later in its lifetime.

Verification establishes static rules and nominal calculations under supplied
valid inputs. It does not establish live activation frequencies, joint RNG
independence, arbitrary mod/callback behavior, or a general solver-code audit.
PalCalc's current ordinary-model agreements and the separately modeled special
mutation omission are stated above; solver implementation changes remain
outside this documentation comparison. Research coverage is complete, while
implementation or deliberately unsupported-mode decisions remain separate from
preparing those changes for merge.

The supporting timer assessment also finishes with gaps: the requested normal-
farm base/rate and conditional camp factor are established, while full source
activation and the separate combined-facility timer are not certified. Those
limits do not alter the recovered normal-farm formula.
