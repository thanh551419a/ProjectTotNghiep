# Night Ticket · system checks · 0.1.0

| Check | Result | Evidence |
| --- | --- | --- |
| Schema validation | PASS | PowerShell Test-Json accepted design-tokens.json, component-map.json and screen-map.json against their supplied schemas. |
| Cross-file references | PASS | Node resolved all 50 token values and all component state token IDs. 108 unique placement IDs reference 18 component types across 24 nonempty screen maps. |
| Text contrast | PASS on specified opaque surfaces | WCAG relative luminance calculations gave 14.71:1 for text on canvas, 7.47:1 for secondary text on panels and 13.64:1 for ink on the ivory ticket. Amber focus against a panel measured 8.04:1. Composited overlays still need rendered review. |
| Representative layout | Draft | home-layout.png overlays proposed placements on the approved Home study at 960 × 540. The screen map also defines 844 × 390, 1280 × 800 and 1920 × 1080 design test sizes. The menu hit floor and scroll treatment must be measured on implemented previews. |
| Figma | Blocked | Native development plugin syntax passed node --check. An actual Design document, execution and readback remain necessary for G3. |
| Runtime and responsive review | Pending | Dynamic focus traversal, gesture arbitration, translated text, occlusion, insets and touch targets require interactive testing. Proposed mappings without confirmed native bindings remain unresolved. |

The package validator requires modern Python and jsonschema. The installed Python launcher lists a legacy interpreter. Schema and graph checks above were executed independently. Representative layout and component mapping are design specifications, not evidence of implemented runtime behavior.
