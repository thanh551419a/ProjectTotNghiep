---
name: web-prototyping
description: Build a runnable interactive game UI preview with full screens, component states and shared Figma tokens; never implement gameplay.
---

# Web Prototyping

## Inputs and workflow
Read approved direction, screen maps, Figma component refs and tokens. Read `references/requirements.md` and `references/web-architecture.md`.
- Create a local website in `draft/web/` with reusable components indexed by semantic IDs. Use actual game assets and mock values, existing navigation and visual interaction states only. Do not create unrelated screens or implement actual simulation.
- Build complete representative screen first for G3, then all scoped screens after G3. Provide screens, components, tokens, before/after comparison and clean fullscreen modes; inspection chrome outside simulated game. Support target aspect ratios, scaling, safe areas and input modes.
- Use Figma node and token IDs in a mapping manifest; generate CSS from token JSON rather than manually duplicating values. Capture runtime screenshots at target viewports, test interactions and report deviations. If Figma write is blocked, clearly label web work provisional and do not treat G4 as passed.
## Outputs and gate
Runnable source, startup instructions, preview URL accessible to user (verify actual reachability or explain how to start), all screen and state evidence and synchronization report. A component gallery alone is a fail. No final approval without verified Figma/web consistency and complete screens.
