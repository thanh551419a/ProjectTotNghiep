# Phase router and gates
Work inside `Tools/game-ui-design/`; project code is read-only for Design AI. State paths are relative to that workspace. Draft files can change; releases cannot. Gates apply to the candidate version and evidence; mark pending/approved/invalidated/blocked explicitly. Only G1, G2 and G5 are user approvals; G0/G3/G4 are evidence checkpoints. User may additionally review G3.

| Phase | Load only | Exit evidence |
|---|---|---|
| 01 discovery | existing-ui-analysis | G0 baseline, screens, functional inventory, target constraints, preflight |
| 02 interview | visual-interview | sufficient preferences and recorded answers |
| 03 exploration | game-art-direction | G1 explicit selection of candidate direction |
| 04 specification | game-art-direction | G2 explicit specification approval |
| 05 system | design-system, layout-refinement | token JSON, recipes, screen maps |
| 06 Figma | figma-component-design; layout-refinement if needed | G3 representative composition verified before expansion; native components readback |
| 07 web | web-prototyping | full scoped screens, source, state/viewport evidence |
| 08 review | design-review; only affected production modules | G4 native Figma/web consistency, all screen evidence, no critical issue |
| 09 approval | design-review | G5 explicit approval of exact final candidate |
| 10 handoff | design-handoff | validated frozen release, manifest |
| 11 implementation | independent game-ui-implementation in separate session | implementation and regression evidence |
| 12 validation | independent game-ui-implementation | functional + visual acceptance report |

G3 can use a small representative web preview before full web production. Do not claim Figma capability or pass G3/G4 if native creation/readback is missing. Provisional web work can proceed if clearly labeled. G5 cannot override missing G4. If later changes affect direction/spec, reopen G1/G2 as relevant; token/layout changes reopen G3/G4/G5 as relevant. Reuse unaffected verified evidence only when its inputs are unchanged; rebind to new version with rationale. Record explicit approvals with exact scope and candidate version; silence, delegation or generic praise never counts. Freeze no rejected options. User-facing status: phase, evidence produced, blocker, next decision (in Vietnamese).
