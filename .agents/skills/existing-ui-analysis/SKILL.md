---
name: existing-ui-analysis
description: Inventory existing game screens, assets, interaction contracts and visual issues before design consultation. Read-only.
---

# Existing Ui Analysis

## Inputs and workflow
Use the project scope, screenshots, screen recordings, target devices, assets, and read-only project inspection. Read `references/requirements.md` when performing discovery.
- Inventory screens, routes, overlays, controls, bindings, dynamic labels, input modes, safe areas and viewport targets. Capture before screenshots and source evidence, plus the currently working behavior baseline; distinguish verified facts, user reports and unknowns.
- Assign stable semantic IDs to screen/component types and unique instance IDs to each placement; record actual paths/callbacks only when observed. Separate game functionality from visual decisions. Identify gameplay-critical regions and occlusion risks.
- Audit hierarchy, contrast, layout, asset cohesion, visual depth and opportunities. Select a representative high-value screen that covers most shared components.
- Keep assets referenced by path and license; never upload private assets externally without authorization. Ask only one essential missing question if blocked.
## Outputs and gate
Write `draft/inventory.md`, draft component/screen maps using the orchestrator schemas, and `evidence/baseline/` with available screenshots, logs/tests and provenance. Inventory every in-scope existing screen or mark gaps; unknown object IDs remain null/unresolved. Pass when functional requirements and constraints are sufficiently understood to consult; record unresolved gaps.
