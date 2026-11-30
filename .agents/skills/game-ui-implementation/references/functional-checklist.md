# Functional preservation checklist
For each item record baseline evidence, post-change evidence, test command/device and PASS/FAIL/NOT RUN; any required FAIL/NOT RUN prevents unconditional completion.
- [ ] Each original control retains stable identity, callback target, parameters, listener count, interactability and press/hold/release/cancel behavior.
- [ ] Navigation graph, modal close/back and keyboard/controller/touch focus behavior unchanged in purpose.
- [ ] Scores, names, timers and other live state update from original bindings; no mock values enter production.
- [ ] Gameplay, simulation ticks, rules, state machine and native contracts untouched; inspect diffs and run project regression tests.
- [ ] HUD and decorative overlays do not intercept gameplay input; test multitouch and safe areas where relevant.
- [ ] No removed or unauthorized functionality, no framework migration, no unintended prefab/scene reference changes.
- [ ] Runtime appearance compared to approved web/Figma for each scoped screen and state; no clipping or important gameplay occlusion.
- [ ] Build/device and performance checks run or explicitly marked NOT RUN with limitation.
