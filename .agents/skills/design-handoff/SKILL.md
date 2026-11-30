---
name: design-handoff
description: Package an explicitly approved game UI design into an implementation-ready immutable release with Figma, web, tokens, mapping and assets.
---

# Design Handoff

## Inputs and workflow
Read G1–G5 evidence, approved specification, maps, Figma readback, web source, asset metadata and quality evidence. Use orchestrator handoff template and schemas. Build candidate package in staging; include actual Figma and web URLs, reproducible source, component IDs and node refs, layouts/anchors, states, typography, animation, license and integration constraints. Map actual existing controls only from evidence; unresolved paths stay null with a resolution task for Game AI. No rejected alternatives, no transcript, no production game edits.
- Verify path existence, license, all ID links and shared tokens, Figma/web agreement, and scope completeness. Run `validate.py --release <candidate> --candidate` in orchestrator scripts; fix failures. Ask for explicit G5 approval of exact version via design-review if not already recorded. Re-run with `--release <candidate> --freeze` after approval, then verify using `--release <candidate>`; move the frozen package to the versioned release directory. Never overwrite a frozen release. Any later revision gets a new version.
## Outputs and gate
`releases/<version>/` containing only approved files, manifest, evidence and README; provide to separate Game AI with independent implementation skill. A blocked Figma or incomplete preview means no approved release. State records handoff status, not implementation success.
