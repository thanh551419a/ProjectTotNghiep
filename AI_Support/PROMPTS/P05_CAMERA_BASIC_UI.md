# P05 — Stable 1v1 Camera & Minimal HUD

Precondition: P02 PASS.

Assign **spike_camera_ui_engineer**, **spike_unity_guardian** and **spike_qa_release**. Keep P02 four buttons intact; coordinate ownership of any button/overlay UI file. Pass a concise **Context Packet** (target camera/HUD file paths, line ranges, and diffs) to each subagent so they inspect only their department's code without re-reading project-wide Markdown docs.

1. Inspect current orthographic/perspective camera (`CameraFollow.cs`), actual arena size (`CourtGeometry.cs`), net, ground, player and ball positions. Use reference gameplay only as aesthetic/framing guidance, not as license to copy assets or change gameplay.
2. Compose a stable side-on 1v1 view showing both players, ball, net and floor in representative rally frames. Tune camera offset, ortho size, clamp/smoothing if supported; avoid tracking that hides characters or modifies native coordinates.
3. UI: maintain accessible Jump + 3 Spike buttons, basic match scoreboard/status (`SpikeSimulationManager.OnGUI()`) only if C++ output provides it, limited pause/menu controls as supported. Do not fabricate score.
4. Verify responsive UI layout on targeted desktop dimensions, optionally mobile if existing game targets it.
5. Request batch source approval, exact protected diff and guardian review as needed.
6. Test spawn, rally, close-to-net, high ball, end rally, camera jitter, UI touches and regression of button mappings.

OUTPUT: before/after camera screenshots, UI change summary and QA P05 report.
