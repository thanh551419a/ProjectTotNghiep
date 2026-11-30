---
name: figma-component-design
description: Create and verify actual native reusable Figma game UI components, variants, variables, styles and assets. Do not claim creation without readback.
---

# Figma Component Design

## Inputs and procedure
Use approved G2 specification, tokens, component recipes, layout maps, actual assets and verified writable Figma destination. Read `references/requirements.md` and `references/figma-production.md`.
- Discover tools and confirm actual write permissions; read-only access is not enough. Use an authorized native write mechanism in a draft/sandbox file. If blocked, prepare a plugin/import specification with native component creation instructions; mark status blocked until a human/agent executes and readback verifies. No screenshots as substitute.
- Create variables/styles first, then component masters, sets, variants, text/content properties, Auto Layout and scalable assets. Use stable semantic IDs and preserve Figma node IDs when revising. Build representative screen from instances. Verify G3 representative composition before expanding to all scoped components.
- Read back node types, IDs, properties, variable bindings, variants, actual file URL, instance use and exported assets. Capture screenshot and compare against recipes; note unsupported bindings with rationale. Do not publish to shared libraries without authorization.
## Outputs and gate
Figma URL and per-component native node references, token bindings, screenshots, export metadata, actual library status in state. Pass when all required components and their states are verified; fallback is not a pass. Preserve dynamic text, keep export assets licensed, and never invent IDs.
