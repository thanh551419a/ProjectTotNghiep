# Existing interface inventory

The build opens on a volleyball gym hub. Its five main destinations are campaign, arena, scouting, players and inventory. Upgrade is reached from athlete management or a compatible stone. The match and settlements run in a second Unity scene. These observations come from build configuration, scene serialization and UI construction code. Session behavior on physical devices remains unverified.

## Routes and protected player actions

| Surface | Action and information to preserve |
| --- | --- |
| Home | Account level and EXP, wallet, settings, bag, equipped athlete and live destination summaries. Play PvE receives the largest action. Play PvP and the three utility tiles share a right-hand rail. Clicking the athlete summary opens that athlete. |
| Campaign | Scroll/select stages, distinguish selected and locked stages, read stage details and earned stars, enter an available stage. Background follows the selected environment. |
| PvP arena | Cycle rivals, select a diamond stake, inspect status and enter when eligible. Affordability messaging and its next action matter. |
| Scouting | Inspect featured athletes, pool and drop rates. Recruit one or ten. Preserve costs and outcomes. Single reveal supports equip where eligible and repeat. Batch reveal displays the batch and repeat action. |
| Players | Browse the roster grid, inspect an athlete, compare stats, distinguish owned and equipped state, equip or open upgrade. |
| Upgrade | Inspect selected athlete, adjust pending stat steps individually, reset pending allocation or confirm, and perform an eligible breakthrough. The bonus overlay acknowledges the result. |
| Inventory | Switch All/Owned stones, select a stone, inspect quantity and compatible athletes. Eligible rows route to athlete upgrade, other actions can lead to scouting. Empty owned inventory retains its recovery action. |
| Settings | Preview separate BGM and SFX sliders, choose touch + keyboard or keyboard priority, then save. Preserve saved values and Escape handling. |
| Shared dialogs | Resource warning supports a contextual action; confirmation carries the pending action; account level-up displays level and diamond reward. Each requires clear dismissal. |
| Live match | Display score, point banner, ball tracking, spike speed and contact height. Preserve movement, jump, serve, bump, spike strength, cooldown feedback, guide, audio, pause and input diagnostics. Keep ball flight, attacker, net and landing lane visible at every camera zoom. |
| Pause and guide | Resume, open guide, customize HUD, restart, return to menu and adjust audio. The spotlight guide supports previous, next/finish and skip. Layout editing freezes play and reserves the top 15% during drag. |
| Match utilities | Custom UI supports repositioning, scaling and movement style selection. RAM Stats is an existing tuning utility. The optional start gate is disabled by default. The fallback completion panel supports replay. |
| Result | PvE win offers home, retry and next-stage handling. PvE loss offers home, upgrades and retry. PvP settlement offers home, arena lobby and retry. Keep reward, settlement, eligibility and saved progression authoritative. |

## Visual baseline and opportunities

**Representative screen — Home.** It combines the shared HUD, economy, avatar, gym, persistent progress and five navigation targets. A visual direction can be assessed here before extending it to transactional screens. Match play needs an additional occlusion check because ball movement and camera zoom are unique to that route.

At 1920 × 1080 the home athlete rig is 640 × 760, anchored at 42% of the viewport width near the floor tape. The safe-content area holds a 442 × 76 account bar at upper left, a 506 × 154 player summary at lower left and a 492 × 510 navigation rail on the right. The gym, dark wash and vignette sit behind the character. Preserve the space around the silhouette and keep the floor-contact cue readable.

The source uses charcoal panels, vermilion primary actions, cyan diamonds, gold emphasis and emerald accents. Repeated framed panels and competing accent colors can give unrelated actions equal weight. The home account header is 12 reference pixels and its level-up hint is 11. Check both for legibility at phone scale. The right rail contains multiple subtitles, some in Vietnamese beside English labels. Test accented text, long names and changing currency values for clipping. These are source-based risks. Readability, overlap and perceived depth require owner or design-prototype review.

## Target and implementation constraints

- Desktop defaults to 1920 × 1080. The meta Canvas scales from that reference with a 0.5 width/height match. Rotation settings allow both landscape orientations. Project maps document Windows x64 and Android arm64. The configured Web default of 960 × 600 is a project setting; a Web shipping target requires confirmation.
- Meta safe content follows the device safe rectangle with another 96 horizontal and 32 vertical reference pixels of padding per edge. Backgrounds bleed to the viewport. Match HUD uses its own safe-rectangle calculations and scale. Test narrow landscape, wide landscape and an inset display in the prototype. Owner-approved target devices and accessibility criteria are open.
- Preserve uGUI events, touch and keyboard paths, Escape/back, saved preferences, modal ordering, native input authority and scene return routes. The dedicated spike selects strength via hold-drag, direct strength taps remain available, Bump uses press/hold/release and cooldowns follow native snapshot data. Gameplay overlays mix uGUI and IMGUI.
- Geometry and copy may be explored in the design prototype. Bindings, balances, costs, unlocks, native simulation and settlement rules remain protected.

## Mapping coverage

The screen map lists seven hub routes, seven meta dialogs/reveals and the match, utility and result states. Its reference routes under `/draft/` are reserved design identifiers. Empty target-viewport lists mean the device matrix awaits agreement. Instance paths cover source-resolved home controls, shared HUDs and modal roots. Entries with empty instance lists still require per-control geometry and binding extraction before implementation. Layer 100 denotes the meta Canvas sorting order. Sizes use parent-relative anchors plus size delta. A zero width on a stretched bar spans its parent.

The source register records files, asset dimensions, evidence limits and the remaining review questions in [baseline evidence](../evidence/baseline/provenance.md).
