---
name: design-system
description: Create semantic game UI design tokens, component specifications and responsive styling from approved art direction.
---

# Design System

## Inputs and workflow
Load approved art-direction specification, inventory, layouts, and orchestrator `assets/schemas/design-tokens.schema.json`. Read `references/requirements.md`.
- Define primitive values and semantic aliases; semantic component roles must be shared by Figma and web. Include colors, type, spacing, dimensions, radii, borders, opacity, elevation, layering, states and motion as applicable. Specify units and coordinate conventions. Use explicit values or resolvable references, never cycles. Record intentionally omitted categories and reasons.
- Derive sizing/contrast from target devices and readability, use licensed fonts, check fallbacks and reduced-motion needs. Test colors over real backgrounds, not only solid swatches. Use tokens for state differences without color-only signals where feasible.
- Build component recipes: semantic ID, variant axes, default/pressed/disabled etc., content slots, dynamic values, assets, responsive constraints and token IDs. No invented interactions. Generate CSS custom properties and Figma variable/style mappings from the same JSON; keep a single version.
## Outputs and gate
`draft/design-tokens.json`, component recipes and token bindings, generated CSS and documented exceptions. Validate schema and alias graph via orchestrator validator. Ensure each relevant interaction state has a spec and dynamic text stays separate. No full production before G2.
