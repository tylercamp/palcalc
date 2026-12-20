# Mechanics changelog

This log tracks which game versions we've checked, what changed in the game
and which questions the assessments cover. See the
[research hub](README.md#current-verification-status) for current coverage.

## 1.1.0.106683 - 2026-12-19: all eight required mechanics verified

- **Verified version** — [1.1.0.106683](assessments/1.1.0.106683/assessment.md)
  supersedes [1.0.5.102999](assessments/1.0.5.102999/assessment.md) for all eight
  required mechanics on Windows Steam.
- **Game changes** — The update added [eight special breeding recipes](assessments/1.1.0.106683/evidence.md#changed-recipe-and-character-inputs)
  and a [camp breeding-speed bonus](assessments/1.1.0.106683/assessment.md#egg-production-time).
  Removing some species variants from consideration didn't change which species
  won the nearest-power comparisons we checked.
- **Expanded coverage** — We established how [special mutation](assessments/1.1.0.106683/evidence.md#conditional-special-mutation-selection)
  can produce Gold Chikipi and traced which traits the game saves after
  [egg collection, hatching and capture](assessments/1.1.0.106683/assessment.md#saved-output-boundaries-and-completion).
- **Egg-production time** — The [timing review](assessments/1.1.0.106683/assessment.md#egg-production-time)
  confirmed the normal farm's five-minute base time and rate calculation.
  Bonus activation, stacking and the combined facility's timer remain partly verified.

## 1.0.5.102999 — 2026-11-23: normal Breeding Farm timing

- **Assessment scope:** established the normal Breeding Farm's base time and
  identified what affects the timer and egg production in the shipped Windows
  Steam build. Detailed effect modeling is deferred.
  [Conclusions and coverage](assessments/1.0.5.102999/assessment.md#egg-production-time).

## 1.0.5.102999 — 2026-11-22: world-map coordinates

- **Assessment scope:** checked the shipped `MainMap` coordinate labels and pin
  projection. [Conclusions and evidence](assessments/1.0.5.102999/assessment.md#world-map-coordinates).

## 1.0.5.102999 — 2026-10-29: first verified baseline

- **Latest checked version:** 1.0.5.102999 for all eight required mechanics:
  child species, gender, passives, attacks and IVs, plus wild-Pal passives,
  attacks and gender. This baseline covers the shipped Windows Steam
  configuration. Per-mechanic dates, modes and conditions are in the
  [assessment](assessments/1.0.5.102999/assessment.md#review-summary).
- **Observed game changes:** none established against an earlier verified
  version; there is no earlier complete baseline.

## Recording changes

Add a short dated entry when one of these changes:

1. **Latest checked version:** name the affected mechanics and the previous/new
   game versions, with a link to their assessment. Keep partial coverage explicit;
   checking a newer release does not automatically advance its last-verified version.
2. **Observed game mechanics:** state the supported difference between checked
   versions and link the evidence. Label newly recovered behavior or a corrected
   interpretation accurately when it explains a changed summary; neither alone
   proves the game changed.
3. **Assessment scope:** state which questions, mechanics, modes or output
   boundaries were added, removed or clarified, and why.

Keep detailed findings, evidence corrections and verification-grade explanations
in the version report. Research checkpoints, session activity, publication edits
and solver changes do not need entries here. If a published entry misstates a
checked version, mechanics change or assessment scope, add a dated correction
referencing that entry.
