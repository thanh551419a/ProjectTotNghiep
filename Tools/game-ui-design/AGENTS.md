# Design work continuity

At the start of work in this design workspace, read RESUME.md, state.json and the recent entries of progress/prompts.jsonl.

The owner requires a durable progress event for every prompt. Append the prompt event before substantive work. Append results after meaningful work units and before ending the turn. Update state.json atomically and retain numbered checkpoint snapshots. Record pending operations and concrete resume actions before context compaction whenever possible.

Use the event structure and limits documented in RESUME.md. Keep actual approvals and current Figma identifiers. Re-check tool availability when continuing.

This workspace contains design artifacts. Production game edits require the separate implementation workflow.
