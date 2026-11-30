---
name: game-ui-implementation
description: Implement and validate only the approved game UI/HUD presentation from a frozen handoff, preserving all existing behavior. Independent from the design consultation.
---

# Game Ui Implementation

## Inputs and constraints
Load only the approved release and existing game project; do not load design history. Read `references/implementation.md` and `references/functional-checklist.md`. Existing game is authoritative for function; approved art spec for visual principles; Figma for reusable components; web for composition; tokens for styling; maps for integration. Resolve conflicts explicitly before affected work. Do not edit gameplay, callbacks, input behavior, navigation, data bindings or architecture. Do not change UI framework or copy HTML/CSS into the engine.
## Execution
1. Verify release approval, manifest hashes, version, URLs/access, native component evidence and mapping. Stop if approval missing or Figma/web conflict. Inspect game project, existing UI framework, scenes, prefabs, control IDs, event handlers and data flow. Resolve null paths using observed evidence; never guess. Record baseline source revision, dirty worktree and before screenshots plus tests/logs. Do not revert user work.
2. Plan minimal presentation-only changes by screen/component; create rollback boundary. Use existing native UI stack (Unity uGUI/UI Toolkit as observed). Change art, sprites, type, dimensions, anchors, backgrounds and presentation motion only. Preserve control identity, reference wiring, raycast layers and input press/hold/release/cancel semantics. Keep dynamic text and simulation state bound to original providers. No new gameplay or navigation.
3. Implement in small groups; inspect diffs and test after each. If a design cannot be implemented without functional changes, stop that part and report conflict to designer/user; do not improvise replacement art.
4. Run visual comparisons at supported resolutions and interaction states; run behavior tests/logs comparing baseline and new build. Use actual runtime screenshots for appearance, tests and logs for behavior; screenshots are not proof of functionality. Record performance impact and device coverage; untested is not pass.
## Completion
Provide change list, evidence, mapping resolution, visual deviation and functional regression reports. Claim completion only if visual acceptance and functional preservation pass, otherwise report blocked/partial. Do not independently redesign approved art.
