# Release README template
Version: <candidate> | Project: <id> | Approved scope: <screens>
## Source of truth
Existing game = functions; art-direction.md = principles; figma.json = component source; web/ = complete screen composition; design-tokens.json = values; maps = integration. Conflicts must be resolved, not silently overridden.
## Files
- approval.json: array of gate records G1/G2/G4/G5, exact version and explicit user statements; evidence paths.
- art-direction.md; design-tokens.json; component-map.json; screen-map.json; figma.json (actual URL, native readback evidence); web/ (source and startup README); assets/ (exports and license inventory); evidence/ (approved screen screenshots, sync, quality and scope checks); manifest.sha256 (generated at freeze).
## Web
URL: <actual preview or documented local URL>; start command, runtime, port, access instructions, target viewport list. Include fullscreen preview.
## Implementation
Approved scope and allowed visual changes, protected behavior, unresolved mapping resolution tasks, engine constraints, known limitations, asset licenses and integration instructions. Include no rejected options or interview transcripts. Use independent game-ui-implementation skill.
