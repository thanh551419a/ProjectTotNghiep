# P03 — Animation Driven by Accepted C++ States

Precondition: QA documented P02 PASS (four controls + native input chain). Otherwise STOP.

Assign **spike_animation_engineer**. **spike_cpp_guardian** and **spike_unity_guardian** review boundary modifications; **spike_qa_release** designs and runs accepted/rejected scenarios. Pass a concise **Context Packet** (target Animator/state-table file paths, line numbers, and diffs) to each subagent so they inspect only their department's code without re-reading project-wide Markdown docs.

1. Inspect existing Animator state machine (`KnightAnim.controller`), animation clips, parameter names, output/state table (`SimulationDataTable.cs`, `CharacterStateTable.cs`) and entity view ID mapping; do not assume new enum values or animation clips exist.
2. Ensure pressing Jump/Spike Light/Medium/Strong produces visual animation **only when C++ authoritative output indicates accepted action or mapped state**. If variants have only one supported action clip, document the limitation and propose minimally invasive reuse or authored clips; never fake distinct simulation outcomes.
3. Verify Idle/Move/Jump/Bump/Set/Spike and recovery only where actually present in real code; facing direction, grounded transitions and opponent mapping.
4. Add diagnostic instrumentation at button input, native acceptance, Unity binder and Animator clip for timing comparisons; no Unity-side gameplay authority.
5. Ask owner approval for source change batch, exact diff for Core methods/ABI; make no unauthorized changes.
6. Run 1v1 action transitions, invalid action rejection, hold/tap, no animation loop/stuck state, test from Windows Player when possible.

OUTPUT: Updated state map, file diff, recorded tests, P03 PASS/FAIL and limitations.
