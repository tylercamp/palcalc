# Assessing and updating Palworld mechanics

**Starting a review?** Use the [checklist](README.md#current-verification-status)
to identify the questions. This workflow defines scope, evidence and completion.
The [REA guide](REA-GUIDE.md) supplies investigation techniques, the
[template](ASSESSMENT-TEMPLATE.md) organizes findings and the
[review skill](palworld-breeding-review/SKILL.md) compares retained evidence with PalCalc.

**Resuming an investigation?** Revisit [Investigation decisions](#investigation-decisions)
with the private checkpoint before querying the binary.

## Scope and version identity

A baseline or standard game-update review accounts for all required
mechanics in the checklist. A targeted task can investigate one mechanic without
rechecking the others, but doesn't establish full version verification.

Record the required topic/question set or checklist revision defining full
coverage. Classify new topics by whether they determine possible breeding paths,
offspring or captured Pal contents, or the probabilities used to estimate
attempts. These are core questions. Supporting calculations such as converting
attempts to elapsed time or positions to map coordinates get targeted reviews.
Earlier full-coverage claims retain their recorded scope; expanded requirements
need explicit assessment.

Record the **Palworld game version** first, with its source, platform, review date,
and installed configuration. Also record the executable SHA-256, Steam build ID
where applicable, and the identities of relevant assets and decoding inputs.
These identify the actual files checked; they don't replace the game version.
Don't infer a release label from an old report or treat Steam's build ID as the
game's version number.

Declare whether the target is shipped-base behavior or a configured installation.
Identify relevant configuration and asset overrides and their precedence. Reconfirm
relevant artifact identities on resumption and before publication; if they changed,
separate the affected evidence rather than combining observations across targets.
For format questions, also identify the inspected format and relevant producer,
reader or migration versions where established; leave unknown identities explicit.

If the game version can't be established, record it as unknown and use
`assessments/unknown-version-<platform>-<build-or-hash>/` provisionally. Continue
useful investigation, but leave the game-version checklist pending. Once the
version is confirmed, move the report to its version folder and repair links.

Name the previous accepted version report, mechanics-document revision, and code
revision or identified source snapshot being compared. Separately record the source of
numeric inputs; understanding executable logic doesn't establish current asset values.
Identify each accepted baseline by commit or another immutable source snapshot so
later edits leave the compared revision identifiable.

For every mechanic, record ordinary, item, mutation, spawn, capture, or other
relevant modes and the final observable boundary reached. An excluded mode is a
visible limitation. Review supporting mechanics when requested or implicated
by a change or reported problem.

## Investigation decisions

On resumption, recover the agreed questions and pending threads from the private
checkpoint in `_REA-ANALYSIS/txt/<investigation-id>/`. Reconfirm the
[target identity](#scope-and-version-identity). Apply the decisions below to
retained evidence before planning another query.

### Define the questions and boundaries

Before native discovery, turn each selected checklist topic into a small set of
questions. Record these in its assessment section, together with:

- Inputs and modes: for example, specified parents, breeding item, mutation mode,
  or the active effects supplied to a capture calculation.
- The output being explained: selected child ID, saved traits, learned attacks,
  or success probability under those inputs.
- The evidence needed to connect the calculation to that output, including later
  transformations that could change it.
- External conditions left as inputs, and what remains unknown about them.

Use the user's scope and the hub's mechanic questions to choose these boundaries.
Account for relevant ordinary, item, mutation, spawn, and capture behavior; don't
exclude a mode just because PalCalc omits it. A new material branch can require
revising the questions, with the reason recorded. Don't narrow them afterward
merely to turn a partial answer into a verified one.

A calculation given an active-effect set and the gameplay conditions producing
that set are separate questions. Establish the interface and relevant consumers
before treating activation as an external input. State which results are
conditional; an unknown activation rate prevents an unconditional probability
claim. Likewise, unknown pool order can't be dismissed as external when it changes
the probability being claimed.

The output boundary should explain player-relevant contents, not stop at an
arbitrary helper return. It needn't reconstruct unrelated bookkeeping or every
event in an effect's lifecycle once the required answer is supported.
Full verification applies to the declared questions, inputs, modes and output
boundary. Establishing those answers does not require proving that no unrelated
game system could ever change the Pal later in its lifetime.

Choose the model's form to fit the question: pseudocode, schema, decision table
or state transitions. State whether PalCalc model derivation and implementation
comparison are applicable, outside the requested scope, or have no existing
implementation to compare. Apply those stages according to the declared task;
a game-only investigation can deliver its scoped findings without proposing code.

### Deciding what to investigate next

Before extending a trace, record one brief argument per thread in the private
checkpoint. Related helper checks can share it.

1. **Question:** which declared mechanic and unanswered result does this affect?
2. **Connection:** what observed call, input, recipient, saved object or data flow
   connects this dependency to that result? Identify the relevant fields and when
   they can still affect the output.
3. **Consequence:** what different answers remain possible, and what specific
   observation would distinguish them?
4. **Stop:** what evidence will resolve this dependency or establish that it
   cannot affect the declared answer?

An unresolved call receiving the subject's mutable save, an unverified
replacement input or a subscriber that can trigger learning can justify a
bounded check. A name, shared offset, extra caller or hypothetical callback
alone cannot. When the connection is uncertain, first check just enough to
identify the recipient, data flow or timing that would make it material.

### Applying the stopping rule

- **Continue** while a specific observation could distinguish outcomes for the
  declared question. Check unresolved dispatch and shared helpers where the
  applicable behavior could change that answer.
- **Stop** once evidence establishes the effect, preservation or separation for
  the declared configuration and output. Follow another notification only if
  an observed connection, including shared state or a return path, could still
  change the answer. Establishing separation doesn't require enumerating
  hypothetical implementations.
- **Defer** a material unanswered question only with its consequence and missing
  observation recorded. Apply the [completion decision](#when-to-finish) before
  ending the investigation with gaps.

| Dependency | Example of applying the rule |
| --- | --- |
| Trait setter, replacement, mutable-save callback or unresolved virtual call | Identify the target and relevant writes through the declared saved output. Resolve the applicable implementation if the effect is still uncertain. Stop after the remaining transformations affecting that output are accounted for. |
| Storage EXP notification | Determine whether the relevant notification can change the subject's saved level or learned availability. Other objects' delegates at the same offset are discovery false positives, not additional EXP dependencies. |
| Reward or combat-state update for another recipient | Establish the recipient and affected fields. Stop when the effect is confined to that recipient's records or unrelated runtime state, unless an observed connection can affect the subject. |
| Quest progression, UI or client notification | Trace it when it supplies a required generation input or can modify the subject's requested contents. Progress flags, unlocks and display updates don't require their whole downstream lifecycle once their separation from that output is established. |
| Delayed despawn or replacement spawning | Check individual identity and snapshot/copy timing where these are unresolved. A newly generated replacement is a separate output; its later lifecycle is not a dependency of the original captured save merely because the same spawner created it. |

Discovery inventories support these checks; completing an inventory is not itself
a mechanics requirement. A claim about every subscriber needs evidence sufficient
for that claim, but don't expand a bounded output question into a universal
subscriber-absence claim. An empty or exhausted bounded search does not prove
global absence.

On continuation, mark each pending thread resolved, outside the question or
still material. Retire speculative follow-ups and stale caveats. Keep only the
missing observations for material gaps in the work plan. The checkpoint is
private. Don't maintain a second public task log.

### When to finish

- **Ongoing:** further work on the declared questions is planned. A phase, turn,
  token limit or requested pause ends a work period. Save the next check and
  stopping boundary in the checkpoint.
- **Finished:** the answers and remaining gaps have been delivered and no further
  work is planned in this investigation. If gaps remain, say **finished with gaps**.
  Explain why further work is deferred and why stopping fits the user's scope
  after assessing retained evidence. A list of unknowns alone doesn't justify
  stopping. Don't invent a retrospective reason for an earlier stop.

Record this decision separately from coverage. Ending an investigation never
upgrades a grade.

## Verification standards

### Investigation state and verification coverage

Record [investigation state](#when-to-finish) separately. Grade each mechanic
against its agreed questions, inputs, modes and output boundary.

- **Verified:** recovered and checked for this version, with conclusions and evidence.
- **Verified unchanged:** the previous rule still applies, supported by a recorded
  comparison of all relevant code and data dependencies.
- **Partial:** some questions or modes are established, with the remaining gaps named.
- **Unresolved:** the available evidence doesn't establish the rule for this version.
- **Not checked:** the question wasn't investigated, as in a targeted task.

Within a partial mechanic, state which answers are established: for example,
calculation verified, activation partial, probability conditional on the supplied
effect set. Use a short explanation where needed, not a status for every function.
A conditional calculation doesn't verify the broader gameplay claim.

Every Partial or Unresolved grade needs a specific unanswered scoped question,
its consequence and the observation needed to settle it. Generic speculation
about other callbacks is insufficient.
Propagate a shared gap only to mechanics whose answers depend on it: for example,
an unresolved higher-level wild capture notification does not automatically block
level-one child-gender verification. Conversely, a shared unverified generation
input can affect several mechanics; identify that connection for each one.
Reassessing a grade uses the retained evidence and unchanged question set, rather
than requiring another native pass just because other threads remain open.

Explain any grade change using evidence for the claim. A process change alone
doesn't justify an upgrade.

### Probability claims

Distinguish the recovered selection rules, probabilities under stated inputs and
assumptions, exact executable details, and measured gameplay frequencies. Choose
the precision needed for the question instead of treating exact RNG replay as a
default requirement. A nominal uniform-draw calculation must be labelled as such.

Recover numeric inputs when they are needed to establish a claimed probability;
otherwise retain them symbolically with their provenance and limits. Investigate
ordering, finite-grid draws, or shared RNG dependencies when they can materially
change that answer. For example, a mismatched passive-weight array can make pool
order relevant to success, not just replay. Don't simplify that effect away to
finish the review. Static reconstruction alone doesn't establish live frequencies
or RNG independence.

### Reviewing a game update

Create the new version report from the checklist, using the previous accepted report as
the comparison baseline. Compare the same questions, inputs, modes, and output
boundaries; explain any change in scope. Use the coverage dispositions above.

For **verified unchanged**, identify the earlier pseudocode/conclusions and record
what was compared: code bodies and branches, shared helpers/callers/final writes,
relevant tables, defaults, and item inputs. Explain why the comparison covers the
mechanic. Matching an entire dependency's hash can avoid reanalysis; a changed
hash requires determining whether the change affects this mechanic. A matching
top-level function alone doesn't establish unchanged callees or assets. Different
addresses don't establish different behavior. Retain enough comparison evidence
to reproduce the conclusion without ignored caches.

Full version verification requires every required mechanic to be verified or
verified unchanged for the declared platform/configuration and required modes.
An investigation can finish with partial or unresolved coverage under the rules
above. List exclusions prominently; a review limited to ordinary breeding mustn't
appear as full coverage of item or alternate behavior. Supporting mechanics aren't
part of the full-verification requirement.

The first comprehensive baseline has no previous complete report to inherit:
establish its rules and evidence directly. Old hypotheses and maintained summaries
can guide discovery, but aren't substitutes for the missing proof.

Preserve prior accepted version reports. When correcting an accepted conclusion,
state the current result and supporting evidence, and identify the accepted
baseline when explaining the difference. Keep intermediate review history in
private notes. Correct the changelog if its checked-version, game-change or scope
record is affected; don't invent a historical game change.

## Assessment procedure

### 1. Recover game behavior

Use a fresh `_REA-ANALYSIS/runs/<timestamp>-<id>/` under the repository root, or
resume the same run after interruption. Keep script output, raw responses, traces,
logs, exports and snapshots there. Use `_REA-ANALYSIS/txt/<investigation-id>/`
for temporary Markdown documentation: topic investigations, hypotheses, draft
models, rejected leads, and continuation notes. Both locations are ignored by Git.
Working notes should identify the relevant run paths and artifact identities so
another work period can resume without reconstructing the original conversation.

Create these directories as needed. Existing working notes can be migrated when
useful; preserve their contents and update continuation pointers rather than
moving files an active script or session depends on.

Follow the [REA guide](REA-GUIDE.md), establishing behavior before consulting
PalCalc's probability assumptions. GenDB readers provide names and input leads,
not proof of native eligibility or branch semantics. Trace inputs, decisions,
helpers, and final observable writes. Record missing proof rather than guessing.
For a later version, use the [dependency comparison](#reviewing-a-game-update)
to avoid repeating work already justified as unchanged.

### 2. Reconstruct the game model

Develop the model in temporary topic notes under `txt/`. Promote established
parts into `evidence.md` as coherent sections per mechanic or shared process:
a full scoped model, input meanings/types/units, modes, and decisive saved excerpts.
Include branches PalCalc intentionally omits. Full means complete within the
stated scope, not every Palworld system. A partial mechanic can have established
parts worth publishing; keep its unresolved boundaries explicit.

#### What belongs in published evidence

Each section of `evidence.md` should support a current conclusion or material
limitation in `assessment.md`. Keep the game model and the observations needed
to check that reasoning, including evidence for why an answer is conditional.
Shared processes can support several mechanics without repeating their traces.

Keep derivations that explain mechanics decisions. For supporting machinery that
preserves inputs or results, retain the conclusion, its conditions and a few useful
verification landmarks (such as named functions/classes, distinctive fields,
assets or build-specific addresses). Self-contained evidence means readers can
check or revisit the scoped conclusion without private notes; it does not require
deriving every supporting subsystem. Do not turn a bounded preservation result
into a universal guarantee or omit a transformation that can change the answer.

Hypotheses, candidate lists, failed lookups, intermediate reconstructions and
step-by-step discovery history belong in `txt/`. A negative finding can still be
published when it establishes a conclusion or limitation; the search diary behind
it usually isn't needed. Don't wait for an entire mechanic to become Verified
before publishing its established parts, or remove a real uncertainty to shorten
the file. There is no line limit: relevance and sufficient support determine
what stays, rather than the amount of work spent finding it.

Separate native observations, arithmetic reconstruction, synthetic examples, and
live game observations. Keep external data symbolic unless verified or explicitly
assumed. Each material claim needs its target, procedure/address or semantic
anchor, relevant branch, and enough surrounding context to check the reasoning.
Raw decompiler output alone isn't an effective model.

Session-local REA Evidence IDs (`ev_*`) may be retained as supplementary provenance,
but must not substitute for supporting material available in the published report
or committed references. Cite the published section or excerpt supporting the
claim, and identify private Evidence IDs as optional provenance.

Record the code and data dependencies needed to check this mechanic next time.
Include the shared helpers, caller branches, relevant defaults/overrides, input
tables, and later writes that could change the scoped conclusion. Apply the
[stopping rule](#applying-the-stopping-rule) to bound the dependency list.
Old addresses are breadcrumbs, not a dependency comparison.

A symbolic algorithm doesn't verify current item values, species eligibility, or
selection weights. Check the inputs needed to establish the claimed rule or
probability; leave that part of the mechanic partial when its data isn't verified.

### 3. State the conclusions and derive the PalCalc model

In each mechanic's `assessment.md` section, state the game rule, covered modes,
remaining unknowns, and links to the decisive evidence. This is the version's
conclusion even if PalCalc doesn't implement the rule.

When model derivation is in scope, give the reduced model proposed for PalCalc,
separately from both the full game model and the current code. Explain what is
retained, omitted, approximated or unresolved and why. Keep dependencies that
affect possible paths, desired contents, probability or expected attempts.
Ignoring a random passive's identity
doesn't mean failed selections or achieved counts can also be ignored.

For each simplification, state when it gives the same result or label it an
approximation. Don't assume a detail is harmless because PalCalc currently omits it.

### 4. Compare with the recorded baselines

Compare game behavior with the previous accepted version report, where one exists, and
the reduced PalCalc model with the named document/code baseline. These are different
comparisons: a newly discovered error in our model isn't proof that the game changed.
Identify both subjects of each comparison: recovered game behavior, a proposed
PalCalc model, or the current implementation. The mechanics reference summarizes
game findings and approximations; implementation claims need the relevant solver
documentation and identified code revision.

Use the [review skill](palworld-breeding-review/SKILL.md) and its
[notes](palworld-breeding-review/references/review-notes.md). Assess agreements,
discrepancies, deliberate approximations, and unresolved facts. A documentation
discrepancy doesn't prove the code has the same discrepancy; inspect relevant
implementation when requested or needed to settle that distinction.

For a full species comparison, compare recipes and genders, candidate eligibility, self-pairs,
ties/table order, item inputs, and final replacements as well as rank arithmetic.
Don't claim affected live pairings without establishing the current data
conditions. Apply the same discipline to other mechanics, distinguishing
initialization, spawning, capture, and final persisted contents.

#### Conflicting evidence and corrections

When findings appear incompatible:

1. Align game/artifact identities, configuration, inputs and observation boundaries.
2. Find the smallest case distinguishing the explanations. Check extraction,
   decoding and analysis limitations before attributing a difference to the game.
3. Resolve the discrepancy from evidence, or retain a conditional conclusion with
   partial or unresolved coverage as appropriate. An unsupported guarantee must
   not remain current while a replacement explanation is being investigated.
4. Identify dependent conclusions and summaries; carry the correction or uncertainty
   through them, including other mechanics sharing the affected dependency.
5. Identify the exact accepted report revision being corrected and state the current
   supported result. Keep intermediate disagreement history in private notes.

### 5. Publish and update the references

Keep one report per game version, with stable sections for every required
mechanic in both files. Use the [template](ASSESSMENT-TEMPLATE.md).

Put checked supporting topics in the separate Supporting mechanics table below
the required-mechanics summary. The versioned assessment records checked scope
and conclusions. Its companion evidence records the formulas, source inputs,
and observations needed to re-check them. The research hub indexes both, and
the supplementary README provides short explanations and links.

```text
docres/research/palworld-breeding/assessments/<game-version>/
  assessment.md   conclusions, version changes, PalCalc comparison, checks
  evidence.md     scoped game model, input provenance, selected supporting evidence
```

Targeted work updates that version's relevant sections. In a new version report,
topics outside the investigation start as not checked. In an existing report,
preserve other topics' established coverage and dates unless new evidence affects
them. State the current investigation's scope separately from accumulated coverage.
For different platform/build variants within one release, use explicitly scoped
sections or a folder suffix when conclusions would otherwise be ambiguous.
Don't silently combine different executable or asset identities into one verified
target.

Only `assessment.md` and `evidence.md` are published from each assessment folder; other
generated files are ignored. Both files must stand without the original chat, native
session, ignored run directory or another investigation pass. Prior review references
are limited to accepted reports, identified by version and scope. State current
conclusions, evidence and limits directly; omit intermediate or rejected reviews,
acceptance/recheck narratives, editorial history and local repository state (including
staged, unstaged and unrelated changes). Embed small necessary numeric snapshots and
retain semantic discovery anchors alongside decisive excerpts. Reusable helpers belong
in `tools/` with a meaningful check; run-specific scripts stay in the ignored directory.
Don't publish game binaries or toolchains.

After each continuation, consolidate the report around the current understanding:

- `assessment.md` gives current answers, coverage, and remaining gaps per mechanic.
- `evidence.md` gives the current scoped model and the decisive observations that
  support the assessment's conclusions and limitations. Preserve useful excerpts
  when merging earlier sections; it isn't a transcript of the investigation.
- The changelog records changes to checked versions, observed game mechanics and
  assessment scope. Detailed findings stay in the version report; research and
  publication checkpoints do not need changelog entries.
- Temporary topic notes and the private checkpoint under `txt/` hold exploratory
  reasoning, operational history, session state, and next steps, with references
  to generated artifacts under `runs/`.

Replace superseded explanations instead of appending another account of the same
path. Keep investigation and correction history in private notes and Git history;
don't erase decisive evidence or leave superseded conclusions mixed with current
ones. Before a substantial report cleanup, save a local copy under
`txt/` so useful material and correction context aren't lost. Move exploration
notes there and promote the consolidated argument into the published files.
Keep citation anchors where useful or update their incoming links; preserving
every historical heading or evidence ID isn't a publication requirement. Retain
the decisive excerpts and useful provenance IDs supporting published claims.
When correcting an accepted conclusion, identify that accepted baseline and explain
the supported difference.
Published reasoning and citations must stand without either ignored folder.

Update the hub's mechanic rows. Add a short [changelog](CHANGELOG.md) entry when
the latest checked version, an observed game mechanic or assessment scope changes.
Distinguish a supported game change from newly recovered behavior or a correction
to our understanding in the version report. Failed or partial checks belong there
too. Keep an older last-verified version visible when the new version isn't established.

When reference updates are included in the task, review the
[player explanation](../../../PALWORLD-BREEDING-MECHANICS.md) and
[limitations](../../../LIMITATIONS.md) against accepted findings. Keep solver
details in the solver docs, link summaries back to conclusions/evidence, and
don't label an implementation difference fixed merely because docs changed.
See [document responsibilities](README.md#where-information-lives) and the authoring
guidance below when choosing vocabulary and depth for each output.

#### Writing for each audience

These are authoring instructions, primarily for agents editing the docs. Apply
them to the writing; audience announcements don't need to appear in the documents.

| Document | Intended readers and appropriate detail |
| --- | --- |
| [Mechanics explanation](../../../PALWORLD-BREEDING-MECHANICS.md) | Primarily players planning breeding, also technical readers needing a very high-level reference. Start with written explanations, followed by more specific algorithm overviews where useful. Use in-game names, examples, probability tables and brief technical notes to explain rules and practical exceptions. |
| [Limitations](../../../LIMITATIONS.md) | Players interpreting results and choosing settings. Explain practical effects and their causes in plain language; link detailed implementation or research reasoning. |
| [Solver overview](../../../PalCalc.Solver/README.md) | Primarily players who want to understand how results are found and ranked; also developers navigating the implementation. Keep general explanations mostly understandable without programming knowledge. Preserve a separate detailed walkthrough as a direct map of the codebase, with clearly marked optional technical asides. |
| [Worked calculations](../../../PalCalc.Solver/README-BREED-ESTIMATE.md) | Players comfortable with probability math and developers checking estimates. Show step-by-step calculations; use code references where they help connect the math to the implementation. |
| [Research hub](README.md) | Players checking coverage, contributors, researchers and agents. Keep orientation and status concise; link detailed findings and procedures. |
| [Changelog](CHANGELOG.md) | Readers tracking checked versions, observed game changes and assessment scope. Use brief entries linking to detail. |
| `assessment.md` | Researchers, reviewers, developers and agents deciding what the findings establish. State technical conclusions, conditions and PalCalc comparisons directly, with evidence links. |
| `evidence.md` | Technical readers verifying or revisiting findings. Retain scoped models, identifiers, inputs, decisive excerpts and useful verification landmarks. |
| This workflow and the [template](ASSESSMENT-TEMPLATE.md) | Research authors, reviewers and agents. Give procedural and authoring instructions. |
| [REA guide](REA-GUIDE.md) and [historical references](HISTORICAL-DISCOVERY-REFERENCES.md) | Researchers and agents operating REA or locating native logic. Technical setup, procedures and build-specific discovery leads are appropriate. |
| [Review skill](palworld-breeding-review/SKILL.md) and its [notes](palworld-breeding-review/references/review-notes.md) | Reviewers and agents comparing retained findings. Explain comparison procedures and distinctions to check. |
| [Supporting mechanics](../palworld-misc/README.md) and [data-generation guide](../../../PalCalc.GenDB/README.md) | Developers, researchers and agents maintaining those calculations or data. Technical models, calibration assumptions and extraction procedures are appropriate. |

For the mechanics explanation, use the
[earlier breeding guide](https://github.com/tylercamp/palcalc/blob/66f18a000e2107640b219562437357ced5aff7eb/PalCalc.Solver/README-PALWORLD-MECHANICS.md)
as a reference for tone and depth. Its probability tables, ordered algorithms,
brief data-field explanations and implementation links are acceptable. Use current
accepted assessments for mechanics claims; that older text isn't a findings baseline.

Lead with the player-visible concept. For constants and in-game items, include
brief parenthetical source breadcrumbs at their introduction: the code name and
the relevant asset/table or property, where established by evidence. For example,
Special Cakes (`Cake05`, with `PassiveInheritCountOverride=4` in
`DA_BreedingItemEffectData`). Keep in-game names primary and explain what a value
means before relying on its identifier. Distinguish serialized asset values from
native defaults; don't guess a source table. A breadcrumb should orient a reader
without explaining the resource layout or repeating the reference at every mention.
Keep extended native traces, layout details and worked proof examples in the
version report, linked from the summary. This doesn't exclude a short breeding
example or a calculation that helps players understand the rule.

Retain material conditions and uncertainty in terms each audience can understand;
readers shouldn't need to reconstruct a caveat from evidence. Shortening a summary
doesn't remove the version report's responsibility to retain its supporting detail.

### 6. Implement only when requested

An assessment doesn't itself authorize solver or database changes. If requested,
inspect the shared calculation and callers using repository CodeGraph instructions.
Add focused checks distinguishing old and recovered behavior, including affected
combinations of species, passives, attacks, IVs, gender, and cake limits. Record
the implementation revision and tests actually run.

Preserve saved breeding plans, selected results, checked-node progress, targets,
and settings. Explain which older estimates may need a fresh solve; don't clear
player data to force recalculation. Review the
[solver overview](../../../PalCalc.Solver/README.md),
[worked calculations](../../../PalCalc.Solver/README-BREED-ESTIMATE.md), and
[limitations](../../../LIMITATIONS.md) when the implementation changes.

## Review close-out and PR readiness

Before final delivery, reconcile the original request and applicable instructions
with the result:

- Every scoped question has an evidence-supported disposition, with conditions,
  unresolved contradictions and dependent claims accounted for.
- Evidence references resolve; summaries, coverage, dates, version identities and
  the declared question set agree.
- Each coverage gap names a material unanswered result and its evidence boundary.
  Remove stale generic callback/override caveats when their relevant effects have
  been settled, and reassess each affected mechanic's grade independently.
- Supporting-mechanics links, checked dates, and coverage agree between the
  versioned assessment and the research hub.
- Each finding has an explicit PalCalc disposition: implemented and checked,
  deliberately scoped out or approximated, or outside the requested comparison.
  Explain the consequences of omissions and remaining gaps. A comparison outside
  the current task can remain pending for PR completion.
- Each affected document was updated, needs no change, or remains explicitly
  pending outside the authorized scope. Report only checks actually performed.
- Record remaining work affecting PR completeness and complete any applicable
  operational handoff or session cleanup.

Keep operational close-out notes private; publish the material conclusions and
limitations. Apply this check within the task's authorized scope.

Mechanics research and related updates should be developed in a PR. Before merging
to `main`, the review should be finished for its agreed scope, and each finding's
consequences for PalCalc should be addressed through implementation and validation,
or an explicit, documented scoping or modeling decision. Reports, coverage summaries,
solver documentation and limitations should agree on that disposition. Ongoing
investigations and unexplained implementation gaps should remain on the branch.
Treat this as a best-practice convention. A finished investigation can retain
justified coverage gaps under the [completion rules](#when-to-finish); a bare TODO leaves the
implementation disposition open. This convention does not authorize implementation
outside the requested scope or narrowing agreed questions merely to finish a PR.
