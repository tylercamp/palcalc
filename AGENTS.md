# Code comments

Write inline comments like a helpful note to another developer: casual, direct,
and technically precise. Explain why we chose an approach, what assumption makes
it valid, or what tradeoff we accept. Use "we," contractions, and concrete
language where natural. Match the surrounding capitalization and formatting.

Preserve useful existing explanations and phrasing, including constraints and
accuracy caveats. Keep XML documentation somewhat more formal, focused on purpose,
workflow, and caller-visible limitations. For comment reviews, follow
[docs-refinement](.opencode/skills/docs-refinement/SKILL.md) for fuller guidance
and examples.

# Mechanics research

Before editing mechanics documentation, agents must read the workflow's
[audience and detail guidance](docres/research/palworld-breeding/ASSESSMENT-WORKFLOW.md#writing-for-each-audience).

For new REA analysis or comparisons after a game update, start with the
[mechanics checklist and status](docres/research/palworld-breeding/README.md#current-verification-status),
then read the [assessment workflow](docres/research/palworld-breeding/ASSESSMENT-WORKFLOW.md)
and relevant sections of the [REA guide](docres/research/palworld-breeding/REA-GUIDE.md).
On resumption, revisit
[Investigation decisions](docres/research/palworld-breeding/ASSESSMENT-WORKFLOW.md#investigation-decisions)
with the private checkpoint before another query. Apply the
[relevance and stopping rule](docres/research/palworld-breeding/ASSESSMENT-WORKFLOW.md#deciding-what-to-investigate-next)
before extending a trace. Standard updates cover the full required checklist.
Map conversion and breeding time are supporting topics.

Agents must also read the assessment workflow before updating the research
checklist or verification coverage. Follow its
[review close-out and PR-readiness guidance](docres/research/palworld-breeding/ASSESSMENT-WORKFLOW.md#review-close-out-and-pr-readiness)
before final delivery or preparing research changes for merge.

For published research, organize findings by game version and mechanic. Use
build IDs and hashes as supporting metadata. Follow the workflow for checklist
and changelog updates, distinguishing game changes from corrections to our
understanding.

For reviewing completed findings, explicitly read the repository's
[review skill](docres/research/palworld-breeding/palworld-breeding-review/SKILL.md)
and its [notes](docres/research/palworld-breeding/palworld-breeding-review/references/review-notes.md).
This is a comparison of retained evidence, not authorization to start another
native investigation. The [research hub](docres/research/palworld-breeding/README.md)
explains the task routes, published reports, and document relationships.
