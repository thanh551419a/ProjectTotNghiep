# Spike Cross 1v1 Stage Gates — Team Contract

## Authority
The project README describes an evolving C++ ECS simulation with `Input -> Intent -> Simulation Systems -> authoritative Components/State -> Output`. Unity is a render/interaction adapter; gameplay is not owned by Unity. Current runnable prototype may legitimately use Axmol math types, DEFAULT_MATCH, ObjectData caches and test helpers. Verify code; do not prematurely rewrite the framework.

## Governance
- Manager dispatches and integrates. Discovery Analyst is first and documents actual state before implementations.
- C++ Guardian controls interpretation of ECS, Intent legality, deterministic tick and C ABI at native boundary.
- Unity Guardian controls native marshalling, entity/ID state binding, animation, UI, camera, audio and visual presentation boundary.
- Guardians give technical review; the owner provides actual approval for every protected change.
- Source edits, even unprotected, require prior owner approval (a coherent diff batch is sufficient). Documentation and read-only tests are allowed unless test writes or starts a build.
- Autonomous shell execution does not bypass user/source approvals or sandbox.
- Changes to an existing public native API must be jointly reviewed; prefer additive backward-compatible output where possible, never assume fixed export count.

## Phases and release gates
- **P00 Discovery**: inventory relevant Markdown, C++, Unity C#, assets and actual 1v1 flow. Generate evidence-backed onboarding docs. Gate: docs delivered, unknowns labeled, no source writes.
- **P01 Guardians**: inspect P00 artifacts and source; publish protected boundaries, Input/Intent/API/action support matrix, proposed exact edit spans, baseline tests. Gate: manager accepts and owner approves any code-scope changes.
- **P02 Four Buttons — OWNER ACCEPTED** (2026-11-05): the owner reports manual functional PASS for all eight configured controls. Historical Unity EditMode result remains 17 PASS, 0 FAIL, 2 BLOCKED in its fixture/bootstrap checks; PlayMode UI regression remains 3 PASS, 0 FAIL with physical pointer interaction NOT_RUN. These fixture limitations are retained and are not relabeled PASS. The owner’s acceptance unblocks later phases.
- **P03 Animation — FUNCTIONALLY ACCEPTED** (2026-11-05): three distinct Animator states map only from accepted native Spike Light/Medium/Strong state-table output. Automated evidence: 40 PASS, 0 FAIL, 0 BLOCKED; native-driven scenarios accepted and recovered for all three strengths. The owner manually reports all three branches PASS. All three currently reference the existing Bump clip.
- **P04 Ball Feedback — READY FOR HANDOFF, NOT STARTED**: render-only ball trail; one ground-impact particle and sound only on authoritative ground contact. No graphic-side gameplay collision authority. See `P04_BALL_FEEDBACK_HANDOFF.md` for the inspected signal contract and limitations.
- **P05 Camera/HUD — SCOPED EXCEPTION ACCEPTED** (2026-11-05): ball-follow camera behavior requested alongside P03 is functionally accepted; owner reports smooth follow, reset and rapid-altitude behavior PASS. Automated P03 camera checks passed. The rest of P05, including HUD work, remains NOT_STARTED.
- **P06 QA/Release**: replay 1v1 rallies, state/action tests, native harness, regression, Windows playable build; Android only if configured.

## P02 Action Matrix (fill from actual source; never predeclare enum values)
| UI control | Input semantics | Unity request mapping | C++ intent/validation | Output evidence | Test status |
|---|---|---|---|---|---|
| Jump | TBD from source | TBD | TBD | TBD | NOT_RUN |
| Spike Light | TBD | TBD | TBD | TBD | NOT_RUN |
| Spike Medium | TBD | TBD | TBD | TBD | NOT_RUN |
| Spike Strong | TBD | TBD | TBD | TBD | NOT_RUN |

The term *event* needs precise distinction: a **button input request** is not authoritative proof that a Spike occurred. Decide from real API whether inputs use four enum commands, one Spike + strength parameter, or another existing format. Preserve validity checks and never map three buttons to identical native data unless that's genuinely the current supported behavior and owner approves it.

## Critical P02 tests
1. Visual: four buttons visible and usable at target dimensions, UI clicks actually enter input adapter.
2. Every button separately traced: UI callback → frame-local input → native marshaled payload → C++ consumption → Intent/validation → output → Unity observation.
3. Successful Spike strength distinctions verified with source and output; no guessed numeric power values or clip IDs.
4. Invalid actions do not wrongly play accepted-action animations; input may be rejected by simulation.
5. Press/release/held and rapid taps do not lose or duplicate one-shots.
6. Jump command remains intact; Left/Right and opponent AI remain correct.
7. On each native tick, entity IDs/positions/struct layout stay consistent and no unmanaged lifetime faults appear.
8. Compare logs before and after; C++ remains authoritative and Unity does not introduce new collision or trajectory logic.

## Evidence protocol
Each gate report includes exact source path and method; command executed and exit status; timestamp; screenshot/log path when appropriate; limitations, rollback guidance and status PASS/FAIL/BLOCKED/NOT_RUN. No source edits by two agents concurrently.
