# Palworld Breeding Mechanics

This page explains the breeding rules that matter when planning a Pal, along with
PalCalc's approximations. Read the [solver overview](PalCalc.Solver/README.md) to see
how those mechanics are used to search for breeding paths.

For farm-bred eggs, the child's species, gender, IVs, passives and inherited
attacks are determined when the egg is produced. See the
[generation-to-hatch evidence](docres/research/palworld-breeding/assessments/1.1.0.106683/evidence.md#normal-farm-world-egg-through-saved-contents)
and the separate [world-egg pickup effects](#world-egg-pickup-effects) for the
collection-time exceptions.

Choose a topic:

- [Child species](#pal-species)
- [Passive inheritance](#passive-skills), including [Special Cakes](#special-cakes)
- [Attack inheritance](#activeattack-skills)
- [IV inheritance](#ivs)
- [Mutation](#mutation), including [special mutation and Gold Chikipi](#mutation-species)
- [Egg pickup bonuses](#world-egg-pickup-effects) and [egg-production time](#egg-production-time)
- [Gender](#gender) and [wild Pals](#wild-pals)
- [Which versions and mechanics have been checked](#assessment-coverage)
- [PalCalc's limitations and search tradeoffs](LIMITATIONS.md)

Each topic covers the high-level details of a breeding mechanic, with links to more
detailed pseudocode and other reverse-engineered assessments when available.

We investigate the game's behavior for specific builds using AI and
[Reverse Engineer Anything (REA)](https://github.com/morluto/rea). The
[research introduction](docres/research/palworld-breeding/README.md) explains the
process, how to run it yourself, and where published evidence is kept. GenDB
extracts the game data used by these rules; see the
[data-generation guide](PalCalc.GenDB/README.md).

## Assessment coverage

The breeding and wild-Pal rules below have been checked against Palworld
**1.1.0.106683** on Windows Steam, using the unmodified game. Chances are calculated
from the game's rules rather than measured by repeatedly breeding or catching
Pals. The [current assessment](docres/research/palworld-breeding/assessments/1.1.0.106683/assessment.md)
explains what was checked and its limits. [Egg-production timing](#egg-production-time)
has only been partly checked.

The [research checklist](docres/research/palworld-breeding/README.md#current-verification-status)
records the last checked game version and date for each mechanic, with links to
its conclusions and evidence. The [research changelog](docres/research/palworld-breeding/CHANGELOG.md)
records changes to checked versions, game mechanics and assessment scope.

## Pal Species

Each species has a breeding power (`CombiRank` in `DT_PalMonsterParameter`).
Unless the parents match a special recipe, the game looks for a species
whose power is close to the parents' average.

For ordinary breeding, the steps are:

> 1. Check special recipes (`DT_PalCombiUnique`) in table order, including
>    parent-gender requirements. For the first match,
>    use its child species and skip steps 2–4.
> 2. Average the parents' breeding powers, round up, and add any item power adjustment.
> 3. Exclude special-recipe children, bosses and other ineligible species from the candidates.
> 4. Select the nearest breeding power. Break distance ties by higher breeding
>    priority (`CombiDuplicatePriority` in `DT_PalMonsterParameter`), then use
>    the first entry in table order if priorities also tie.
> 5. Roll for Alpha conversion. If it succeeds and the selected species has an
>    Alpha form, use that form.

For species that can currently breed, two parents of the same species produce
that species, with a chance of an Alpha child. This applies to nonmutated eggs
using the game's current breeding items.
[Selection details](docres/research/palworld-breeding/assessments/1.1.0.106683/evidence.md#changed-recipe-and-character-inputs).

_Note: Some special recipes have gender requirements. In particular, the child of
Katress + Wixen may change depending on parent genders._

The [solver overview](PalCalc.Solver/README.md#species-database) explains how
PalCalc builds its list of breeding pairs.

## Passive Skills

A child can have up to four passives. In ordinary breeding, the game rolls
twice, first for how many passives to inherit from the parents, then for how
many random additions to try. Each roll uses the same default weights
(`[4, 3, 2, 1]` for `Combi_PassiveInheritNum` and `Combi_PassiveRandomAddNum`
in `BP_PalGameSetting`).

| Requested parental count | Chance | Random-add attempts | Chance |
| --- | ---: | --- | ---: |
| 1 passive | 40% | 0 passives | 40% |
| 2 passives | 30% | 1 passive | 30% |
| 3 passives | 20% | 2 passives | 20% |
| 4 passives | 10% | 3 passives | 10% |

The ordinary process is:

> 1. Combine the passive lists from both parents and remove duplicates
> 2. Roll the number of passives to inherit
> 3. Choose that many distinct passives at random, or take all of them if
>    fewer are available
> 4. Roll the number of random passives to add
> 5. Attempt those random additions, up to the four-passive limit

For example, if the game rolls three inherited passives but the parents have
only two distinct passives, the child inherits both. That leaves room for
up to two random additions.

PalCalc's original model came from
[/u/mgxts's reverse engineering](https://www.reddit.com/r/Palworld/comments/1af9in7/passive_skill_inheritance_mechanics_in_breeding/).
Our [current assessment](docres/research/palworld-breeding/assessments/1.1.0.106683/assessment.md#child-passives)
confirms the two rolls and explains the exceptions below.

### Special Cakes

Special Cakes (`Cake05`, with `PassiveInheritCountOverride=4` in
`DA_BreedingItemEffectData`) replace both passive-count rolls with a target of
four passives.
Other breeding items have different effects; see the
[item-effect table](docres/research/palworld-breeding/assessments/1.1.0.106683/evidence.md#shared-serialized-inputs).

When using Special Cakes:

- If the parents have at least four unique passives between them, the child
  inherits four of those passives.
- If the parents have fewer than four, the child inherits all of them and the
  game tries to fill the remaining slots with random passives.

For example, if the parents only have Lucky and Runner between them, the child
inherits both and the game attempts to add two random passives.

The [random-selection bug](#random-passive-selection-bug) can leave the child
short of four passives when random filling is needed. [Mutation](#mutation-passives)
can also displace inherited passives.

For the calculations and how cakes are used in solver search, see the
[solver overview](PalCalc.Solver/README.md#choosing-the-breeding-method) and
[Special Cake probability example](PalCalc.Solver/README-BREED-ESTIMATE.md#special-cake-override).

### Random-passive selection bug

An apparent bug in the game can cause it to skip a random passive it tried to add,
leaving the child with fewer passives. It can also change which random passives
are more likely to be chosen. The
[passive assessment](docres/research/palworld-breeding/assessments/1.1.0.106683/assessment.md#child-passives)
explains the bug and gives an example using the current game data.

For nonmutated eggs, the table below shows the **calculated chance per egg that
at least one random addition fails**:

| Unique passives between the parents | Ordinary breeding | Special Cake |
| --- | ---: | ---: |
| Zero | ~0.0053% | ~0.0323% |
| Four | ~0.0013% - ~1.36%, depending on the passives | 0%: no random filling |

Allowing other combinations of parental passives raises the highest calculated
chances to about **1.6% for ordinary breeding** (roughly 1 in 60 eggs) and
**3.9% with Special Cakes** (roughly 1 in 26). Both cases use parents with two
unique passives between them. Which passives the parents have matters as well
as how many random additions the game tries.

These calculations use the default game data, treat the random rolls as
independent, and assume each possible lottery number is equally likely.
The [current assessment](docres/research/palworld-breeding/assessments/1.1.0.106683/assessment.md#child-passives)
confirms that the random passive list and weights still match those used in the
[earlier calculation](docres/research/palworld-breeding/assessments/1.0.5.102999/evidence.md#nominal-per-egg-fill-failure-probabilities).
How much this affects PalCalc's breeding-time estimates remains unknown. See the
[limitations page](LIMITATIONS.md#random-passive-selection-bug).

### Choosing parents

Only the combined set of distinct passives matters for ordinary inheritance.

- Splitting the same four passives between parents as `2 + 2`, `3 + 1` or `4 + 0` gives the same odds.
- Having the same passive on both parents doesn't make it more likely to be inherited.
- Extra unwanted passives can reduce the chance of inheriting the ones you want.
- To breed a child with no passives, both parents must have none.

Wild Pals can start with species-specific passives, such as Gorirat's
Conceited, before random additions. These aren't automatically added to bred
children; they affect inheritance when actually present on a parent. Special spawn
and capture paths have their own inputs; see [wild Pals](#wild-pals).

For a full walkthrough of the probability calculations, see
[Estimating Breeding Time for Inheriting Passives](PalCalc.Solver/README-BREED-ESTIMATE.md).

## Active/Attack Skills

Only the parents' equipped attacks are considered for inheritance. Non-inheritable
attacks (`IgnoreRandomInherit` in `DT_WazaDataTable`), including Pal-exclusive
attacks, are left out of the selection entirely.

For ordinary breeding, the game uses this process:

> 1. Combine the parents' equipped attacks and remove duplicates
> 2. Remove non-inheritable attacks
> 3. Select one remaining attack at random, if any are available
> 4. Add all attacks the child species learns at level one
> 5. Remove duplicates from the final list

Having the same attack equipped on both parents doesn't make it more likely to
be inherited. The selected attack can also be one the child naturally learns at
level one, in which case inheritance is still possible but adds no new attack to
its final available moves.

With a Special Cake (`bInheritAllActiveSkills=true` in `DA_BreedingItemEffectData`),
the child inherits all eligible equipped attacks from both parents, rather than
just one. Since only three attacks can be equipped by any Pal, each parent can
contribute at most three equipped attacks.

For example, in ordinary breeding, if each parent equips one distinct
inheritable attack, each attack has a 50% chance of passing down. If one
parent switches to a non-inheritable attack, the other parent's attack is
guaranteed to pass down.

Available attacks include inherited moves and the species' natural moves
(`DT_WazaMasterLevel`) through the Pal's current level.
See the [attack assessment](docres/research/palworld-breeding/assessments/1.1.0.106683/assessment.md#child-attacks)
for the inheritance rules and checked hatch routes.

## IVs

IVs are the underlying HP, Attack, and Defense values, called talents in the game
data. The [IV assessment](docres/research/palworld-breeding/assessments/1.1.0.106683/assessment.md#child-ivs)
establishes the inheritance process below.

### IV source selection

The game doesn't simply roll how many IVs to inherit and then choose that many
stats. It chooses between three groups of inheritance patterns. In the middle
group, HP always comes from a parent, and in another group, all three stats are inherited.
That means asking for HP can give different odds from asking for Attack or Defense.

The default weights `[3, 2, 1]` (`Combi_TalentInheritNum` in `BP_PalGameSetting`)
choose between these groups, giving the calculated chances below.
See the
[recorded game inputs](docres/research/palworld-breeding/assessments/1.1.0.106683/evidence.md#shared-serialized-inputs).

| Selection group | Calculated chance | Possible stats taken from parents |
| --- | ---: | --- |
| First | 50% | HP **or** Attack **or** Defense |
| Second | 33⅓% | HP+Attack+Defense **or** HP+Defense **or** HP+Attack |
| Third | 16⅔% | HP+Attack+Defense |

The first two groups have multiple sub-options, which Palworld chooses at random.
Each inherited stat has a separate 50/50 choice between
the parents' values. Stats not taken from parents get fresh random values from 0–100.

Current verification of the exact selection process is tracked in the
[research checklist](docres/research/palworld-breeding/README.md#current-verification-status).
The [solver's IV calculations](PalCalc.Solver/README.md#iv-probabilities) explain
how those rules become probability and effort estimates.

### IV bonuses

In ordinary breeding, Mushroom Cake (`Cake02`) and Extravagant Vegetable Cake
(`Cake04`) add 1–5 points to each IV after the game selects its value, up to
a maximum of 100.
See the [item effects](docres/research/palworld-breeding/assessments/1.1.0.106683/evidence.md#shared-serialized-inputs)
in `DA_BreedingItemEffectData`. PalCalc omits these bonuses from its estimates.

## Mutation

Mutation changes how the game chooses the child's species and passives.
It also replaces IV inheritance and item bonuses with fresh rolls from 90 to 100
(`Combi_MutationMinTalent=90` in the native game settings). The game tries to
add an extra attack of the child's primary element, which may duplicate one
the child already has. PalCalc's estimates omit mutation.

### Mutation species

Mutation skips special recipes and uses a randomized breeding-power calculation:

1. Calculate a target power using the lower parental breeding power, the
   difference between the parents' powers, and a random adjustment.
2. Select the nearest eligible species, using the same priority and table-order
   tie breakers as ordinary selection. Special-recipe children are allowed in
   this pool; bosses and other ineligible species are still excluded.
3. Use the selected species' Alpha form if one is available. This replaces the
   ordinary Alpha-conversion roll.

The [mutation species model](docres/research/palworld-breeding/assessments/1.1.0.106683/evidence.md#child-species)
gives the exact arithmetic and settings behind the target power.

The combined breeding/incubation facility has an additional **special mutation**
chance. If an egg is already mutating and the species initially chosen has a
breeding power of 140 or less, there is a 60% chance of choosing from a special
set of species instead. This set includes Gold Chikipi, and a successful special
mutation gives the child perfect IVs (100 in every stat).

This extra chance isn't available at the ordinary breeding farm, and it isn't
the chance of an egg mutating in the first place. See the
[special-mutation rules](docres/research/palworld-breeding/assessments/1.1.0.106683/evidence.md#conditional-special-mutation-selection)
for the eligible species and their chances of selection.

### Mutation passives

Without a Special Cake, the game:

1. Draws one mutation passive and one high-rank random passive, removing duplicates.
2. Randomly selects distinct parental passives not already present until the
   child has four passives or the parental pool is exhausted.
3. Attempts ordinary random filling for any remaining slots. The usual
   [selection bug](#random-passive-selection-bug) can leave a shortfall.

The mutation pool uses `AddMutationPal`; the high-rank random pool uses
`AddPal=true` and `Rank>3` (both in `DT_PassiveSkill_Main`). These draws use the
pool's selection weights (`LotteryWeight`).

With a Special Cake, the game first builds the ordinary cake outcome. It then
draws a high-rank passive absent from that outcome, followed by a mutation passive
absent from both the outcome and the new high-rank choice. Any successful mutation
draw goes first, followed by any successful high-rank draw and then the cake
outcome; the list is trimmed to four. A draw with no eligible candidate adds
nothing. These new entries can therefore displace parental passives.
See the [full passive model](docres/research/palworld-breeding/assessments/1.1.0.106683/evidence.md#child-passives)
for the selection and exclusion rules.

## World-egg pickup effects

How you collect an egg determines whether partner bonuses can apply.

- **Pick up a newly laid egg at the normal Breeding Farm.** Eligible active
  companions can turn it into an Alpha egg (`EggAlphaConversion`) or give you
  an extra egg (`EggObtainExtraEgg` in `DT_PassiveSkill_Main`).
- **Hatch directly or collect from the facility's container.** The child keeps
  its generated traits and you skip the extra-egg roll.
- **Drop an egg from your inventory and pick it up again.** The egg keeps its
  saved traits and you don't get another chance at an extra egg.

Alpha conversion keeps the original child's saved traits. An extra egg can
have different IVs and, for mutation eggs, different passives. Its gender and
attacks stay the same. The original child is unaffected.

See the [pickup rules](docres/research/palworld-breeding/assessments/1.1.0.106683/evidence.md#legacy-egg-pickup-transformations)
and [partner bonus conditions](docres/research/palworld-breeding/assessments/1.1.0.106683/evidence.md#partner-effect-definitions-and-contributing-record-boundary).

## Gender

Each species has gender probabilities in the game data (`MaleProbability` in
`DT_PalMonsterParameter`).

Ordinary and mutated children use the selected species' gender ratio. Fixed or
absent genders occur on special encounter forms: for example, raid Bellanoir
variants are configured female-only, tower Shadowbeak forms male-only, and police
Rayhound/Nitewing forms genderless. These settings belong to those special forms,
not their ordinary species. The [earlier encounter examples from 1.0.5.102999](docres/research/palworld-breeding/assessments/1.0.5.102999/evidence.md#special-encounter-gender-rows)
illustrate how the game sets gender separately for each form.

See the [gender assessment](docres/research/palworld-breeding/assessments/1.1.0.106683/assessment.md#child-gender)
for the game rules, and [gender handling](PalCalc.Solver/README.md#gender) for
PalCalc's estimates.

## Wild Pals

A wild Pal's skills can depend on what it receives when spawned, what it learns
with levels, and any changes made during capture.

- **Passives:** Wild Pals normally receive species-specific passives before random
  additions. Special spawns can supply other traits; World Tree aura spawns, for
  example, can add one World Tree passive if a slot remains.
- **Capture bonuses:** Effects such as Yakumo's passive sharing (`GuardianDog` in
  `DT_PartnerSkillParameter`) can add passives during capture. An empty slot alone
  doesn't guarantee a bonus: the target and active companion must meet the
  effect's conditions.
- **Attacks:** Available moves include learned attacks and natural moves through
  the Pal's current level.
  Seeing a boss use an attack in combat doesn't guarantee it will be available
  after capture; Panthalus has special handling covered in the report.
- **Gender:** Wild Pals normally use their species' ratio, though special spawns
  can supply a different gender. The checked capture routes preserve the assigned
  gender.

### Random passives on wild Pals

When ordinary wild random filling is enabled, the game starts with species and
spawn-supplied passives, then rolls how many random additions to attempt. This
uses different count weights from breeding (`PassiveSkillAppendNumWeights` in
the native game settings):

| Random-add attempts | Calculated chance |
| --- | ---: |
| 0 | 10% |
| 1 | 76% |
| 2 | 10% |
| 3 | 3% |
| 4 | 1% |

These chances normalize the default weights `[10, 76, 10, 3, 1]`. Attempts are
capped by the remaining slots, so this isn't a table of final passive counts.
Special spawns and rare additions have their own rules.

The count roll differs, but wild generation uses the same ordinary random-passive
pool and selection helper as breeding (`AddPal` in `DT_PassiveSkill_Main`). The
[selection bug](#random-passive-selection-bug) therefore applies here too: an
attempt can fail to add a passive.

These weights come from the game code and are not visible in the game's assets.
See the [initialization evidence](docres/research/palworld-breeding/assessments/1.1.0.106683/evidence.md#wild-pal-passives)
for their source and the conditions which control random filling. PalCalc uses
these weights and the remaining slots to estimate capture effort, with the
[assumption that random filling succeeds](LIMITATIONS.md#wild-random-passive-counts).

### Yakumo passive order

**Yakumo's passive order can matter when slots are limited.** The game checks
eligible passives in stored order, using the same per-check rate for each, and
stops when the captured Pal reaches four passives. For example, if the captured
Pal already has three passives, the first successful Yakumo passive fills its
last slot; later passives aren't checked. Earlier passives get priority for the
remaining space, rather than a larger per-roll bonus. With enough room for every
eligible passive, this slot competition disappears.
See the [current capture rules](docres/research/palworld-breeding/assessments/1.1.0.106683/evidence.md#shared-capture-calculation-and-storage-boundary)
and the [original walkthrough of passive order](docres/research/palworld-breeding/assessments/1.0.5.102999/evidence.md#capture-source-traversal-order).

The version report covers [wild passives and capture conditions](docres/research/palworld-breeding/assessments/1.1.0.106683/assessment.md#wild-pal-passives),
[available attacks and special encounters](docres/research/palworld-breeding/assessments/1.1.0.106683/assessment.md#wild-pal-attacks),
and [gender](docres/research/palworld-breeding/assessments/1.1.0.106683/assessment.md#wild-pal-gender).
See the
[solver overview](PalCalc.Solver/README.md#2-build-the-starting-candidates) for
how PalCalc represents available wild Pals.

## Egg-production time

At the normal Breeding Farm, producing one egg takes **five minutes** of
uninterrupted breeding at the base rate (`BreedRequiredRealTime=300` seconds
in `BP_BuildObject_BreedFarm`). Incubation takes additional time.

The parents' breeding-speed bonuses add together, then the camp bonus
multiplies that rate. For example, with no parent bonuses and a 50% camp
bonus, one egg takes **3 minutes 20 seconds**.

The [timing assessment](docres/research/palworld-breeding/assessments/1.1.0.106683/assessment.md#egg-production-time)
only partly establishes when camp bonuses apply, how they combine and how the
combined breeding/incubation facility sets its timer. PalCalc uses a
[configurable time estimate](PalCalc.Solver/README.md#egg-production-time).

## Further reading

- [Solver implementation and calculations](PalCalc.Solver/README.md)
- [Worked passive probability examples](PalCalc.Solver/README-BREED-ESTIMATE.md)
- [PalCalc limitations](LIMITATIONS.md)
- [Research workflow and published evidence](docres/research/palworld-breeding/README.md)
