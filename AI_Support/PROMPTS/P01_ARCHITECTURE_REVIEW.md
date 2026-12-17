# P01 — Dual Architecture Guardian Review and Source-change Plan

Use Phase 0 documentation, but independently verify vulnerable code against live source. Assign **spike_cpp_guardian** and **spike_unity_guardian** concurrently, with **spike_input_contract_engineer** in read-only proposal mode.

**CONTEXT-PACKET DELEGATION:** Pass each subagent a concise **Context Packet** containing only its department's target source file paths and symbols (`MyGame/Source/...` for `spike_cpp_guardian`, `Unity/TheSpike/My project/Assets/...` for `spike_unity_guardian`, and input/bridge files for `spike_input_contract_engineer`). Do NOT have subagents re-read `README.md`, `AI_READ_SCOPE.md`, or `PHASE_GATES.md` on startup.

CPP Guardian: trace native `Input -> Intent -> validation -> Components/State -> Output`. Validate spike command variants or strength parameter, jump semantics and invalid-action handling. Note intentional prototype helpers that must remain. List exact protected native methods, ABI/struct changes, determinism risks and existing harness.

Unity Guardian: inspect input UI/adapters, simulation tick, marshaling, state table, entity-by-ID binding, animator and presentations. Verify that button presses only request action; authoritative acceptance comes from C++. Validate current 1v1 scope and UI prefab/runtime generation.

Bridge Engineer: build a **four-row action contract matrix**, each row capturing actual existing command, C# encoding, C ABI field/enum and C++ consumer, accepted output and unknowns; do not implement yet. Propose two options where necessary: reuse existing exact input semantics (preferred), or minimal additive extension (requiring explicit owner approval).

Manager merges and asks owner to approve a coherent non-Core source diff batch and each named protected Core/ABI diff. An approval of a phase is NOT implicit approval of every future Core method.

GATE: Current-source protection map signed off by both guardians; P02 scopes and exact approval status captured. STOP if missing owner permission; continue independent read-only research only.
