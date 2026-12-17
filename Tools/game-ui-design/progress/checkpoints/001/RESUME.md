# Resume Night Ticket

Read this file, state.json and the last entries of progress/prompts.jsonl first. Load only the skill required by the active phase. All paths below are relative to game-ui-design unless absolute.

## Current position

- Project is The Spike Cross Remastered, Y:/Learn/ProjectTotNghiep.
- Phase 06, native Figma library. Candidate version 0.1.0.
- G0 discovery, G1 direction and G2 specification are approved. G3, G4 and G5 remain pending.
- No consultation question is pending. The latest owner request is to persist work for every prompt and recover from context loss.
- Owner chose poster atmosphere, full-body athlete and then C, Night Ticket. The approved visual reference is draft/directions/c.png. The latest correction explicitly demands fidelity to this image.
- Production game code is outside the authorized design scope. Consult in Vietnamese, one visually illustrated multiple-choice question at a time where a decision is needed. Documentation is English.

## Figma

File https://www.figma.com/design/yyEKcjh8PhOokoWd0EyZxe?node-id=1-59

Session 2e24be63-91aa-439f-984f-574ba4951d2d. Reuse it for this task on tools that accept sessionId.

Home frame 1:59. Component sets 1:11 (mode), 1:27 (utility), 1:43 (athlete summary), each with Normal, Focused, Pressed, Disabled and Selected. Latest correction restored account progress, wallet and utility icons, perspective court, lighting, ticket details and typography scale. Lora and Inter replaced unavailable Georgia in the actual Figma file. The original athlete is the sole raster content asset in Home.

Treat the current native file as authoritative for the latest Figma edits. draft/figma-home/code.js is an earlier fallback and will not reproduce the corrected file. Do not run it on the existing document.

## Remaining work in order

1. Read back current Home and masters. Check instance overrides, editable text, component properties, native variables and bounds. Several added icons and decorative cues are currently Home-level nodes and need reuse through masters where appropriate.
2. Reconcile the available Lora/Inter fonts and actual native bindings with draft/design-tokens.json, tokens.css, component recipes and specification. Native variables currently cover only the representative subset. Add native component IDs to component-map.json after verification.
3. Compare the Home composition to draft/directions/c.png. Update evidence and pass G3 only after actual representative validation. The prior home-layout.png reflects an earlier study and must be refreshed when used as current evidence.
4. Extend the native library and scoped screens, then build complete interactive web previews under the design workspace, using shared tokens and behavior from draft/inventory.md.
5. Verify responsive layouts, input states and functionality. Perform G4 review and obtain explicit G5 final approval before freezing a release.

## Evidence limits

The JSON maps cover 24 screens/states, 18 component categories and 108 proposed placements. Many original callbacks and bindings remain unresolved. They require targeted verification before implementation. 50 local tokens passed schema/reference checks. Contrast numbers in evidence/system-checks.md apply to specified opaque color pairs.

The supplied Python validator was not run because the launcher points to an unavailable legacy interpreter. PowerShell schema validation and Node reference checks ran successfully. Browser capability checks previously failed; discover available tools again before declaring a current blocker. Figma is now connected and writes succeeded.

No complete interactive web preview or frozen handoff exists. The HTML under draft/directions is a static comparison gallery.

## Prompt persistence

For every new owner prompt, append an entry to progress/prompts.jsonl before substantive work, with status in-progress. Include the original prompt when feasible, interpreted intent, current phase, authorized constraints and expected output.

After each meaningful work unit, atomically update state.json via a sibling temporary file and rename. Append a progress event with changed paths, tool/file/node IDs, checks, known limitations and next action. Save before a long operation, any handoff or the end of the turn. Record completion as another append-only event with the same prompt ID. Keep old events.

Before ending a turn, refresh this resume file if the next action or current position changed, and save a numbered state snapshot under progress/checkpoints/. Never fabricate historical timestamps, approvals or validation. Historical prompt entries are reconstructed summaries where marked. They are not exact chat exports.
