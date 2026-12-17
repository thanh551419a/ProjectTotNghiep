# P02 — MANDATORY FOUR ACTION BUTTONS: JUMP + THREE SPIKE INTENSITIES

**DO NOT START P03/P04/P05 until QA confirms P02 PASS.** Current game is 1v1 ping-pong rally.

**CONTEXT-PACKET DELEGATION:** Pass exact target file paths, line ranges, and proposed diffs directly in the delegation prompt to `spike_input_contract_engineer`, `spike_cpp_guardian`, `spike_unity_guardian`, and `spike_qa_release` so each subagent inspects only its department's code without re-reading project-wide Markdown docs.

1. Manager confirms P00/P01 docs, named approved diffs and all existing native/Unity file ownership.
2. Assign **spike_input_contract_engineer** as sole implementation owner of approved UI Input/Button and bridge files. Guardians inspect affected C++ and C# methods; request additional owner approval before expanding scope.
3. Implement **four visibly separate click/touch buttons** labeled exactly: `Jump`, `Spike Light`, `Spike Medium`, `Spike Strong`. Determine button creation method from project source; preserve current PC keyboard support and 1v1 rally controls.
4. For each button, trace the actual native pipeline: UI onClick or pointer -> C# input adapter -> next simulation call with frame-local input payload -> C++ Input -> Intent -> legality check / action realization -> authoritative state/output -> Unity state table/presentation. Test stable entityId mapping.
5. Do NOT invent C++ enum values, strength numbers, animation IDs, frame offsets or signal semantics. If engine supports single Spike+strength input, encode variants through existing verified format. If only one Spike currently exists, propose minimal ABI/Intent extension with an exact unapplied diff and wait for owner approval.
6. Verify invalid requests: pressing Spike while grounded or out of valid window must not bypass simulation rules or force accepted spike presentation.
7. Verify press, hold, release and rapid click behavior: no duplicate one-shots, no dropped presses, no broken Left/Right movement or opponent AI.
8. Hand off to **spike_qa_release** with a targeted Context Packet to execute native harness + Unity PlayMode/standalone checks, capture logs/screenshots and complete the P02 Action Matrix in `docs/ai_spike/PHASE_GATES.md`.

GATE: All four buttons work end-to-end with executed evidence and both guardians + QA report PASS. If any item is FAIL/BLOCKED/NOT_RUN, stop and report exact blocker.
