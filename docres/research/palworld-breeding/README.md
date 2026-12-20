# Palworld mechanics research

This is the record of which mechanics we've checked, against which game versions,
and where to find the conclusions and evidence. For a player-facing explanation
of the rules, start with [Palworld Breeding Mechanics](../../../PALWORLD-BREEDING-MECHANICS.md).

We use [Reverse Engineer Anything (REA)](https://github.com/morluto/rea) to recover
the game's logic. [GenDB](../../../PalCalc.GenDB/README.md) supplies game-data
values such as species ranks, recipes, and skill weights. Together they explain how the
game applies its rules to the current data.

## Current verification status

**Last fully verified game version — [1.1.0.106683](assessments/1.1.0.106683/assessment.md), December 19, 2026.**

The latest review is complete. We verified all eight required mechanics in
the unmodified Windows Steam release, including which traits reach the saved Pal
after successful hatching or capture. The [assessment](assessments/1.1.0.106683/assessment.md)
lists the inputs and modes checked. Probabilities are calculated from the
game's rules under the stated assumptions. We didn't measure live frequencies.

A standard update review covers all eight questions in this table. A targeted review can
update individual rows without verifying an entire version. See the
[coverage definitions](ASSESSMENT-WORKFLOW.md#investigation-state-and-verification-coverage)
and [changes since the previous version](CHANGELOG.md).

| Required mechanic | Question for the inputs and modes checked | Last checked game version / date | Status | Conclusions / evidence |
| --- | --- | --- | --- | --- |
| Child species | Which child ID results from the given parents, recipe/rank inputs and mode, including item effects and later replacements? | 1.1.0.106683 / 2026-12-19 | Verified | [Conclusions](assessments/1.1.0.106683/assessment.md#child-species) / [Evidence](assessments/1.1.0.106683/evidence.md#child-species) |
| Child gender | How is the selected child's saved gender assigned, including ratios, fixed genders and overrides? | 1.1.0.106683 / 2026-12-19 | Verified | [Conclusions](assessments/1.1.0.106683/assessment.md#child-gender) / [Evidence](assessments/1.1.0.106683/evidence.md#child-gender) |
| Child passives | Which passives can reach the child and with what selection/count rules, including items, mutation, failures and later changes? | 1.1.0.106683 / 2026-12-19 | Verified | [Conclusions](assessments/1.1.0.106683/assessment.md#child-passives) / [Evidence](assessments/1.1.0.106683/evidence.md#child-passives) |
| Child attacks | Which parental and natural attacks are available to the child, and how do item/mutation effects and equipment limits affect them? | 1.1.0.106683 / 2026-12-19 | Verified | [Conclusions](assessments/1.1.0.106683/assessment.md#child-attacks) / [Evidence](assessments/1.1.0.106683/evidence.md#child-attacks) |
| Child IVs | Which values supply each saved IV, including source selection, random ranges, items, mutation and later changes? | 1.1.0.106683 / 2026-12-19 | Verified | [Conclusions](assessments/1.1.0.106683/assessment.md#child-ivs) / [Evidence](assessments/1.1.0.106683/evidence.md#child-ivs) |
| Wild-Pal passives | Which passives result from the specified spawn inputs, and how can capture effects change the saved list? | 1.1.0.106683 / 2026-12-19 | Verified | [Conclusions](assessments/1.1.0.106683/assessment.md#wild-pal-passives) / [Evidence](assessments/1.1.0.106683/evidence.md#wild-pal-passives) |
| Wild-Pal attacks | Which attacks are available overall for the specified spawn/level inputs, and how can capture change that set? | 1.1.0.106683 / 2026-12-19 | Verified | [Conclusions](assessments/1.1.0.106683/assessment.md#wild-pal-attacks) / [Evidence](assessments/1.1.0.106683/evidence.md#wild-pal-attacks) |
| Wild-Pal gender | How do the resolved species and spawn overrides determine saved gender, and does capture change it? | 1.1.0.106683 / 2026-12-19 | Verified | [Conclusions](assessments/1.1.0.106683/assessment.md#wild-pal-gender) / [Evidence](assessments/1.1.0.106683/evidence.md#wild-pal-gender) |

### Supporting mechanics

| Mechanic | Research question and current explanation | Last checked game version / date | Status |
| --- | --- | --- | --- |
| World-map coordinates | How do world positions become displayed X/Y coordinates and map pins? [Conclusions](assessments/1.0.5.102999/assessment.md#world-map-coordinates) / [Evidence](assessments/1.0.5.102999/evidence.md#world-map-coordinates) | 1.0.5.102999 / 2026-11-22 | Verified for MainMap labels and pin projection |
| Egg-production time | What is the normal Breeding Farm's base time, and which mechanics affect the timer or egg production? [Conclusions](assessments/1.1.0.106683/assessment.md#egg-production-time) / [Evidence](assessments/1.1.0.106683/evidence.md#egg-production-time) | 1.1.0.106683 / 2026-12-15 | Partial (last verified for base time and timing inputs in [1.0.5.102999](assessments/1.0.5.102999/assessment.md#egg-production-time)) |

We review these topics separately when a change, issue or request calls for it.
They don't affect full verification of the eight required mechanics.

The [timing review](assessments/1.1.0.106683/assessment.md#egg-production-time)
finished with gaps. We confirmed the normal farm's five-minute base time,
how breeding speed affects it and when the strongest bonus in the checked
group takes precedence. We only partly verified bonus activation, how bonuses
combine and how the combined breeding/incubation facility sets its timer.

## Choose a starting point

| Task | Start here |
| --- | --- |
| Understand the game rules or see whether they're current | [Mechanics explanation](../../../PALWORLD-BREEDING-MECHANICS.md), then the [status table](#current-verification-status) |
| Verify a committed finding | [Review existing findings](#review-existing-findings) |
| Investigate a new mechanic or fill a gap | [Run an assessment yourself](#run-an-assessment-yourself) |
| Check a new game version | [Check a game update](#check-a-game-update) |
| Read detailed game models | Follow a mechanic's evidence link in the status table; [report layout](#published-reports) |
| Maintain these docs | [Where information lives](#where-information-lives) and [update dependencies](#when-updating-these-docs) |
| Perform an analysis as an agent | Read the [workflow](ASSESSMENT-WORKFLOW.md), then the relevant [REA guide](REA-GUIDE.md) sections; the [review skill](palworld-breeding-review/SKILL.md) applies after evidence recovery |

## Review existing findings

Open the mechanic's conclusions in `assessment.md`, then its full scoped game model
and selected observations in `evidence.md`. Both belong to one game-version report.

1. Check the game version, platform, executable and asset identities, review date,
   covered modes, and compared PalCalc revision. A conclusion about ordinary
   breeding doesn't automatically cover mutation, spawning, or capture.
2. Check the reasoning against the cited evidence. The repository's
   [review skill](palworld-breeding-review/SKILL.md) and its
   [notes](palworld-breeding-review/references/review-notes.md) explain the comparison
   and distinctions worth preserving. Those notes aren't current-version proof.
3. Reproduce calculations using the recorded inputs and assumptions. Synthetic
   checks test the reconstructed calculation; PalCalc tests check its implementation.
   Neither independently verifies the recovered instructions or runs the game.

Reviewing published findings uses retained evidence. To inspect the game
executable independently, [start an investigation](#run-an-assessment-yourself).

## Run an assessment yourself

Use the [workflow](ASSESSMENT-WORKFLOW.md) and [report template](ASSESSMENT-TEMPLATE.md).
You'll need the relevant game files and a writable checkout. Native analysis also
requires REA's native-analysis tools and a compatible Ghidra/Java installation;
see the [setup instructions](REA-GUIDE.md#ghidra-prerequisite-gate).
Asset-extraction prerequisites are needed only for the relevant data checks.

A targeted investigation can cover one mechanic. Add its conclusions and evidence
to the report for that game version, preserving other mechanics' coverage and
review dates. If it introduces a new mechanic, add it to the checklist and say
whether future update reviews must cover it or it belongs with supporting topics.

For example:

```text
Follow docres/research/palworld-breeding/ASSESSMENT-WORKFLOW.md to investigate
child gender in the installed Palworld version. Record the game version and
supporting executable/data identities. Update that mechanic in the version's
assessment and evidence. Preserve other mechanics' established coverage and dates;
in a new report, mark uninvestigated entries as not checked. State this
investigation's scope separately. Compare with the mechanics reference and report gaps.
Do not implement solver changes.
```

## Check a game update

Follow [Reviewing a game update](ASSESSMENT-WORKFLOW.md#reviewing-a-game-update).
Use the previous accepted version report as a baseline and account for every required
mechanic. An unchanged dependency can justify **verified unchanged** without
reconstructing it from scratch, provided the report records what was compared and
why that covers the mechanic. An unchanged executable alone doesn't prove unchanged
assets; relocated code alone doesn't prove a behavior change.

Publish a report for the new game version and update the status table and changelog.
Keep the previous version's conclusions intact. A partial review is useful, but
mustn't be presented as full verification of the update. Before another native
pass, apply the workflow's [further-tracing rule](ASSESSMENT-WORKFLOW.md#deciding-what-to-investigate-next)
to the remaining gaps using retained evidence first.

## Published reports

Each version has an assessment with conclusions and a PalCalc comparison,
plus an evidence file with the game rules, inputs and supporting observations.

| Game version | Windows Steam build | Required mechanics reviewed | Report |
| --- | --- | --- | --- |
| 1.1.0.106683 | 27199634 | Dec 14–19, 2026 | [Assessment](assessments/1.1.0.106683/assessment.md) / [Evidence](assessments/1.1.0.106683/evidence.md) |
| 1.0.5.102999 | 25246127 | Oct 21–29, 2026 | [Assessment](assessments/1.0.5.102999/assessment.md) / [Evidence](assessments/1.0.5.102999/evidence.md) |

## Where information lives

Agents editing these docs must follow the workflow's
[audience and detail guidance](ASSESSMENT-WORKFLOW.md#writing-for-each-audience).

| Location | Main responsibility |
| --- | --- |
| This README | Current mechanic checklist, verification status, and routes into conclusions/evidence |
| [Changelog](CHANGELOG.md) | Changes to checked versions, observed game mechanics and assessment scope |
| `assessments/<game-version>/assessment.md` | Authoritative conclusions for that version and comparison with a named PalCalc baseline |
| `assessments/<game-version>/evidence.md` | Consolidated scoped game model, input provenance, and decisive support for assessment conclusions and material limitations |
| [Mechanics explanation](../../../PALWORLD-BREEDING-MECHANICS.md) | Player-facing game rules, derived from the research, with links back to status and detail |
| [Limitations](../../../LIMITATIONS.md) | Current modeling omissions, search tradeoffs, and their practical effects |
| [Solver overview](../../../PalCalc.Solver/README.md) | Current implementation and its estimates |
| [Worked calculations](../../../PalCalc.Solver/README-BREED-ESTIMATE.md) | Passive-inheritance probabilities and effort estimates for one child |
| [Workflow](ASSESSMENT-WORKFLOW.md) | Scope, further-tracing decisions, probability claims, completion, and publication rules |
| [Template](ASSESSMENT-TEMPLATE.md) | Report structure, following the workflow's boundaries |
| [REA guide](REA-GUIDE.md) | Technical investigation methods, following the workflow's boundaries |
| [Historical discovery references](HISTORICAL-DISCOVERY-REFERENCES.md) | Search anchors, layout clues, and constants for exploration; not mechanics conclusions or verification coverage |
| [Review skill](palworld-breeding-review/SKILL.md) and its [notes](palworld-breeding-review/references/review-notes.md) | Comparing completed findings with PalCalc |
| [Supporting mechanics](../palworld-misc/README.md) | Explanations of supporting calculations and links to their verification status |
| [Data-generation guide](../../../PalCalc.GenDB/README.md) | How game data becomes PalCalc's database |
| `tools/` | Reusable helpers and tests; see the [PE helper instructions](REA-GUIDE.md#bundled-offline-pe-helper) |
| `_REA-ANALYSIS/runs/<timestamp>-<id>/` at the repo root | Ignored scripts, raw responses, generated output, exports, logs, and snapshots |
| `_REA-ANALYSIS/txt/<investigation-id>/` at the repo root | Ignored temporary documentation: topic investigations, hypotheses, draft models, and continuation notes |

## When updating these docs

- **Research findings** — Update the version report and the affected checklist
  rows. Preserve earlier dates and grades for questions the evidence doesn't
  cover. Review the mechanics explanation and limitations for affected summaries.
- **Version, game or scope changes** — Follow the [changelog rules](CHANGELOG.md#recording-changes).
  For a [correction](ASSESSMENT-WORKFLOW.md#conflicting-evidence-and-corrections),
  identify the earlier conclusion and the evidence that changed it.
- **Solver changes** — Review the solver overview, worked calculations and
  limitations. Keep the version report's comparison tied to the revision it checked.

Follow the workflow for [publication](ASSESSMENT-WORKFLOW.md#5-publish-and-update-the-references)
and [review close-out and PR readiness](ASSESSMENT-WORKFLOW.md#review-close-out-and-pr-readiness).
