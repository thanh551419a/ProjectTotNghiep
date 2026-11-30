---
name: design-review
description: Manage visual feedback, targeted revisions, Figma/web synchronization, approval gates and frozen version state.
---

# Design Review

## Inputs and workflow
Read state, current evidence, workflow gates and visual quality checklist in orchestrator references. Present actual reachable previews with one Vietnamese question per turn. Separate changes into art direction, tokens, component recipe, layout, asset or interaction conflict. For each revision identify affected IDs and dependent screens; invalidate impacted approvals, update source tokens/spec first, then Figma, then web, then mapping and evidence. Do not regenerate unrelated work. Reverify changed and adjacent states at target viewports; record concise revision log. If functional change requested, distinguish it and stop affected design until scope is explicitly resolved.
## Outputs and gate
Approval record with gate ID, exact candidate version, explicit user statement, timestamp and evidence paths. Never treat delegated preferences as approval. Reject silence, ambiguous feedback or outdated version approval. G4 requires all screen previews, native Figma readback, sync and quality evidence; G5 requires explicit approval of the exact final candidate. Freeze only after structural and semantic checks. Keep older releases immutable.
