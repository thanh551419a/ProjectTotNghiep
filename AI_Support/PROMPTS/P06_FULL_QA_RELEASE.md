# P06 — 1v1 Regression, Windows Build, Release Readiness

Precondition: P02 PASS and all relevant earlier phases either PASS or explicitly owner-waived with limitations. Assign **spike_qa_release** with Manager and both Guardians (**spike_cpp_guardian**, **spike_unity_guardian**). Pass a concise **Context Packet** (active test/build script paths and active `SpikeCrossCore.dll` paths) so subagents do not re-read project-wide Markdown docs or scan stale backup directories.

1. Re-run native simulation harness with known input sequences and verify authoritative state, event/snapshot correctness, deterministic replay where supported, no ABI mismatch. Inspect `SpikeCrossCore.dll` ONLY at `Release/build_win/Release/SpikeCrossCore.dll` (or `core-os-lib/Source/Simulation/build_win/Release/SpikeCrossCore.dll`) and `presentation layer/TheSpike/My project/Assets/Plugins/x86_64/SpikeCrossCore.dll` using boolean symbol filters (`Get_data`, `Sim_CheckAndResetMatch`).
2. Run Unity tests/editor then build Windows standalone player (`GameBuilder.cs`); test 1v1 rally start, serve, move, Jump, Spike Light/Medium/Strong, invalid inputs, animation transitions, ball trail, landing effect/sound, camera framing and basic HUD.
3. Confirm no orphan processes, corrupt scenes/prefabs, duplicate event listeners or unhandled exceptions; filter `.log` checks to error/summary lines only.
4. Optional Android build only if toolchain/settings already exist and owner requested it; otherwise record `NOT_RUN` with reason.
5. Compile final release report: commit/diff summary, file ownership, executed commands, test matrix (`PASS/FAIL/BLOCKED/NOT_RUN`), artifact paths, known limitations and rollback instructions.

GATE: Release candidate accepted only when P02 and all mandatory runtime checks PASS with real artifacts.
