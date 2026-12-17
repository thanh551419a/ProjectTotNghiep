# Source evidence

Inspection date 2026-11-27. Unity project paths below are relative to `Unity/TheSpike/My project/`.

| Evidence | What it establishes |
| --- | --- |
| `ProjectSettings/EditorBuildSettings.asset`, `ProjectSettings/ProjectSettings.asset`, `ProjectSettings/ProjectVersion.txt` | MainMenu and New Scene are enabled in that order. SampleScene is disabled. Landscape rotation, default display size and Unity 6000.5.8f1. |
| `Assets/Scenes/MainMenu.unity`, `Assets/Resources/New Scene.unity` | Main menu serializes the camera and global light. Match scene includes the canvas, serve/bump objects, event system, camera rigs, court, ball, net and simulation. Menu UI is assembled at runtime. |
| `Assets/Scripts/UI/Meta/SpikeMainMenuController.cs`, `SpikeMetaUiWidgets.cs`, `SpikeMetaVisualFactory.cs` in the same directory | Registered routes, directional navigation and back, shared bar, modal roots, palette, runtime-generated icons and safe-area fitter. |
| `Assets/Scripts/UI/Meta/SpikeMetaArenaViews.cs`, `SpikeMetaRosterViews.cs`, `SpikeMetaInventoryView.cs` | Home composition, destinations, mode entry, scouting, roster, upgrade, inventory and contextual actions. |
| `Assets/Scripts/UI/Meta/SpikeMatchResultOverlay.cs` | Three outcome-specific layouts and return, retry and advance handlers. |
| `Assets/Scripts/Simulation/SpikeSimulationManager.cs`, `ActionButtonLayoutController.cs` | Scoreboard, utility bar, pause, tutorial, replay, input customization and diagnostics. |
| Repository `AI_READ_SCOPE.md` and `docs/AgentPackets/pkt_manifest.json` | Authoritative gameplay data flow, camera, trail, spike controls and native platforms. |

## Local art

| Path under Assets | Pixel dimensions or use |
| --- | --- |
| `Resources/MetaUI/court_arena_1920.jpg` | 1920 × 960 gym, wider than the 16:9 reference canvas. Check crop/stretch around the court line. |
| `Resources/MetaUI/alt_arena_bg.jpg` | 1667 × 943 alternate stadium backdrop. |
| `Resources/MetaUI/char_idle.png`, `char_jump.png`, `char_opponent.png`, `char_serve.png`, `char_spike_strong.png` in the same folder | 237 × 453, 312 × 568, 316 × 576, 258 × 486 and 282 × 468 respectively. The source uses idle as fallback. Check scaling and differing pose silhouettes at the intended hero size. |
| `Resources/MetaUI/volleyball_icon.png` | 504 × 504. |
| `Resources/Background/volleyball-full-court-no-lines-5440x2720.png` | Match-environment image. Court lines and net are separate presentation elements. |
| `Photo/Bump.png`, `Photo/Serve.png`, `Photo/MoveLeft.png`, `Photo/MoveRight.png` | Existing named action art. Assignment to each runtime variant needs verification. |

These are local project assets. License and external redistribution rights are unresolved for each entry. Local analysis preserved the images in place.

## Verification limits

The inspected Screenshots asset directory had no non-metadata contents. Project rules reserve live-game verification for logs. This baseline uses source configuration and dimension readings. It contains no runtime screenshots, new acceptance results, frame timings, measured contrast against live backgrounds or device-level behavior claims. The scope excludes editor utility screens and the disabled sample scene.

The first design decision is which visual identity to carry through the hub and subsequent screens. Remaining handoff inputs are the target phone/tablet sizes, expected language coverage and any approved art licenses for external publication.
