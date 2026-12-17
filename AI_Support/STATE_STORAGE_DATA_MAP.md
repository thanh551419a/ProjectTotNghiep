# STATE_STORAGE_DATA_MAP — authoritative state, transitions and execution evidence

Status: Phase 1 (source tracing) **and** Phase 2 (execution evidence). Every transition below was
observed in a JSONL file produced by running the real simulation, unless it is explicitly marked
**source-only** (with the reason it was not reached). Evidence references are `file:line` in
[`Diagnostics/`](file:///y:/Learn/ProjectTotNghiep/Diagnostics/README.md). They are copied from the
machine-generated [transition_index.md](file:///y:/Learn/ProjectTotNghiep/Diagnostics/transition_index.md).
Source root: `core-os-lib/Source`. Coordinates/units: see [COMPONENT_STORAGE_DATA_MAP.md](file:///y:/Learn/ProjectTotNghiep/COMPONENT_STORAGE_DATA_MAP.md) header.

---

## 1. Where state actually lives

| Class | Status | Evidence |
|---|---|---|
| `StateStorage` ([StateStorage.h](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/ECSCore/StateStorage/StateStorage.h)) | **dead code**: declares `ballGameplayStatePool`, `matchStatePool`, `rallyStatePool` + `Init/Reset`, but is only instantiated inside `Storage` | grep: the only references are `Storage.h/.cpp` |
| `Storage` ([Storage.h](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/ECSCore/Storage/Storage.h)) | **dead code**: never instantiated by `MainScene`, `SimulationRuntime`, tests | grep |
| `ComponentStorage` | **live**: holds the three state pools (same names/types as `StateStorage`) and is the only state written by systems | `ComponentStorage::InitState()` adds match 0 to each pool |

Therefore "StateStorage data" in this project = the match-keyed pools inside `ComponentStorage`
(`ballGameplayStatePool`, `matchStatePool`, `rallyStatePool`) **plus** the per-entity state components
`characterActionStatePool` and `jumpUpFramePool`, the tick-scoped `IntentStorage`, and a few
runtime/process values (§2.7). All of them are exported in the snapshot (section in brackets).

Persistence classes:

| Class | Data | Lifetime |
|---|---|---|
| Persistent per match (key `DEFAULT_MATCH = 0`) | `BallGamePlayState`, `MatchState`, `RallyState` | from `InitComponent` until `Reset`/`Shutdown` |
| Persistent per entity | `CharacterActionState` (0..5), `JumpUpFrameComponent` (0..5) | same |
| Per tick | `CharacterIntent`, `VelocityIntent`, (`BallIntent`, never written) | cleared at step 1 of `Update`; readable after the tick (snapshot `intents.producedByTick`) |
| Derived per tick | `GetPositionData` cache | not state; rebuilt each tick |
| Runtime | tick counter, `lastUpdateFrozenByVictory`, latched input | `SimulationRuntime` members |

---

## 2. Field inventory (every field of every state type)

### 2.1 `BallGamePlayState` — [BallGamePlayState.h](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/ECSCore/States/BallGamePlayState.h) — snapshot `matches[0].states.ballGameplayStatePool`

| Field | Type | Meaning | Init | Writers (system → when) | Readers | Observed values |
|---|---|---|---|---|---|---|
| `stateFrame` | int | **rally phase**: `0` = Reset (ball attached to server, waiting for Serve); `−1` = Alive (ball in play); `1..50` = post-point countdown (`FrameFlyUntilReset = 50`) | 0 | `UpdateTrajectoryFromIntent` (Serve: 0→−1); `GameRuleEvaluationSystem` (−1→50 on point/fault); `ApplyBallTrajectory` (−1 per tick while >0) | `FramePreparationSystem` (50: formation; 0: attach/reset ball), `PlayerInput`(via clamps), `AIInputSystem` (Alive: defend/attack; Reset+RIGHT serving: Serve), `UpdateTrajectoryFromIntent` (Serve allowed only at 0; touch/state only at −1), `ApplyHorizontalMovement` (clamp set), `GameRuleEvaluationSystem` (acts only at −1) | 0, −1, 50…1 (all values observed: S04, every tick) |
| `landingX` | float px | predicted x where the ball reaches `MIN_Y` on the current trajectory | 9999 (`DefaultLandingX`) | `FramePreparationSystem/ResetBall` (=0 while stateFrame 0); `UpdateLandingX` after every new trajectory (`UpdateTrajectoryFromIntent`, `UpdateTrajectoryByCollision`); `GameRuleEvaluationSystem` (=0 on point) | `AIInputSystem` (trend + target x), Bump auto-move (`MoveCharacterTowardLanding`) | 9999→0 at tick 0 (S01_idle.jsonl:9); 868.04 (AI serve); 1879.95 (player serve); 1773.71/882.45 (SpikeMedium loop); 2239–2256 (SpikeStrong, out) |
| `collisionState` | `BallCollisionState : uint8` {None, NetTop, NetMiddle, NetBottom} | intended net-contact classification | None | **none** (no writer in any source) | none | always `None` (0) in every snapshot of every run |

### 2.2 `MatchState` — [MatchState.h](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/ECSCore/States/MatchState.h) — snapshot `matches[0].states.matchStatePool`

| Field | Type | Meaning | Init | Writers | Readers | Observed |
|---|---|---|---|---|---|---|
| `leftScore` | int | points of team LEFT (entities 0–2) | 0 | `GameRuleEvaluationSystem::HandleMatchState` | VictoryCheck, presentation | 0→11 (S14) |
| `rightScore` | int | points of team RIGHT (3–5) | 0 | same | same | 0→15 (S09) |
| `servingTeam` | `Team : uint8` {LEFT=0, RIGHT=1, NONE=2} | team that serves next | LEFT | same (= winner when winner ≠ current server) | `FramePreparation` (which side gets the ball), `AIInputSystem` (Serve), `UpdateTrajectoryFromIntent` (only serving team may Serve), `ApplyHorizontalMovement` (pre-serve clamps) | LEFT↔RIGHT (S04:3486, S14:4035) |
| `leftServingEntity` | `Entity` u32 | rotation index for LEFT (0→1→2→0) | 0 | same (incremented when LEFT wins serve back) | `ResetCharacters` (formation order) | 0→1→2→0 (S14:4034, 8452, 13124) |
| `rightServingEntity` | `Entity` u32 | rotation index for RIGHT (3→4→5→3) | 3 | same | `ResetCharacters` | 3→4→5→3 (S04:3485, S14:6692, 11316) |
| `finished` | bool | match over (a score reached `SCORE_TO_WIN`=15) | false | `SimulationRuntime::Update` step 0 (VictoryCheck) | VictoryCheck (freezes) | false→true at tick 1921 (S09:1972) |
| `matchWinner` | Team | winner | NONE | VictoryCheck | presentation | NONE→RIGHT (S09:1973) |

### 2.3 `RallyState` — [RallyState.h](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/ECSCore/States/RallyState.h) — snapshot `matches[0].states.rallyStatePool`

| Field | Type | Meaning | Init | Writers | Readers | Observed |
|---|---|---|---|---|---|---|
| `lastTouch` | `Entity` u32 | entity that last successfully touched the ball; `8` (`GameConfig::NONE`) = nobody this rally | 8 | `UpdateRallyTouch` (on a successful touch while `stateFrame == −1`); `RallyState::Reset` (→8 on point) | `UpdateRallyTouch` (same team?), `GameRuleEvaluation` (fault team; out → winner), `AIInputSystem::HasUsedItsTouch` | 8→0, 8→3, 0→3, 3→0, x→8 |
| `touchCount` | uint8 | consecutive touches by `lastTouch`'s team | 0 | `UpdateRallyTouch` (same team: +1, else =1); `Reset` (→0) | `GameRuleEvaluation` (`> MAX_TOUCH_PER_TEAM(3)` ⇒ fault), AI | 0→1 (serve), 1→2 (S11:4891), 2→3 (S12:5758), 3→4 (S12:6662) |

### 2.4 `CharacterActionState` — [ActionState.h](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/ECSCore/States/ActionState.h) — snapshot `entities[e].components.characterActionStatePool` (e = 0..5)

| Field | Type | Meaning | Init | Writers | Readers | Observed |
|---|---|---|---|---|---|---|
| `status` | `ActionState : uint8` {None, Jump, Spike, Slide, Serve, Bump, Set, SpikeLight, SpikeMedium, SpikeStrong} | last **successful** ball action of the character (the hit animation state) | None | `ApplyCharacterActionState` (in `UpdateTrajectoryFromIntent`, only for a hit while `stateFrame == −1`); `UpdateCharacterActionStateSystem` (→None when `remainTime` reaches 0); `ResetCharacters` (→None at `stateFrame == 50`) | `AIInputSystem` (AI acts only when None) | None, Serve, Bump, Set, Spike, SpikeLight, SpikeMedium, SpikeStrong (entity 0); None, Serve, SpikeMedium (entity 3) |
| `remainTime` | float **ms** | cooldown left | 0 | `ApplyCharacterActionState` (= `Cooldown[status]`: Serve/Bump 300, Set/Spike 200, SpikeL/M/S 150); `UpdateCharacterActionStateSystem` (−`dt·1000`, i.e. −16.667 per tick at 60 Hz, clamped ≥0); `ResetCharacters` (0) | `PlayerInputSystem` (entity 0 accepts **no input at all** while > 0) | 300→16.67→0 in 18 ticks (S04:25, 462) |

Entities 1, 2, 4, 5 never change state (no input system drives them).

### 2.5 `JumpUpFrameComponent` — snapshot `entities[e].components.jumpUpFramePool`

| Field | Type | Meaning | Init | Writers | Readers | Observed |
|---|---|---|---|---|---|---|
| `remainingFrames` | int ticks | upward impulse ticks left | 0 | `JumpStartSystem` (=30 if intent Jump and `y == MIN_Y`), `ApplyJumpFrames` (−1 per tick) | `ApplyJumpFrames` | 0→30 (S03:17), 30…1→0 at tick 29 (S03:809) |

Jump arc (S03, entity 0, from `characterPositionPool.position.y` changes): tick 0 `ApplyJumpFrames` 265→284.62;
ticks 1–29 `ApplyJumpFrames` +19.62 then `ApplyVerticalVelocity` −9.81 (net +9.81); apex **569.11** at end of tick 28/29;
afterwards −9.81 per tick (`velocityIntentPool.vy = −9.81`), clamped at 265 (~tick 60). Airborne `moveX` is halved.

### 2.6 Tick-scoped intents (`IntentStorage`) — snapshot `intents` (`lifetime: "tick"`, `producedByTick`)

| Field | Values produced | Producer | Consumers | Lifetime evidence |
|---|---|---|---|---|
| `characterIntentPool[e].finalIntent` | None, Jump, Spike, Bump, Set, Serve, SpikeLight/Medium/Strong (entity 0); None, Serve, SpikeMedium (entity 3) | `PlayerInputSystem`, `AIInputSystem` | `JumpStartSystem`, `UpdateTrajectoryFromIntent` | add at step 3/4, removed by `IntentStorage.clear` at step 1 of the next tick (e.g. S03:12 add Jump t=0 → S03:36 remove t=1) |
| `characterIntentPool[e].moveX` | ±7, axis·7, 0 | same + `MoveCharacterTowardLanding` (Bump overrides) | `ApplyHorizontalMovement` | same |
| `velocityIntentPool[e].vx / vy` | 0 / −9.81 | `VelocityIntentSystem` (airborne by cached y) | `ApplyVerticalVelocity` | same |
| `ballIntentPool` | — (never written) | none | none | always empty |

PlayerInput priority (later overrides earlier): JumpSpike(pressed: Jump if grounded else Spike) < Bump(held) < Set < Serve < SpikeLight < SpikeMedium < SpikeStrong ([PlayerInputSystem.cpp](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/System/PlayerInputSystem.cpp)).
No intent at all is produced for entity 0 while `remainTime > 0`.

### 2.7 Runtime / process state (snapshot `tick`, `globals`)

| Field | Meaning | Writers | Observed |
|---|---|---|---|
| `tick` | executed ticks since Initialize/Reset | `Update` (not incremented when frozen) | stays 1921 for 5 frozen updates (S09:1975–1981) |
| `globals.runtime.lastUpdateFrozenByVictory` | last `Update` returned early in VictoryCheck | `Update` | true after S09 victory |
| `globals.input.*` | latched input (`pressedButtons` = edge vs previous mask; stays latched until next `Sim_SetInput`) | `Sim_SetInput` | `input` records in every detailed scenario |
| `globals.testTrajectory.frame` | incremented once per tick in step 8 | `UpdateTrajectoryFromIntent` | equals tick+1 after each tick |
| `globals.testTrajectory.AttackPower` | 180 if entity 0 issues Spike, 150 for others; persists | `UpdateTrajectoryFromIntent` | 10→180 (S08:4026); reset to 10 by `Sim_Reset` (fix F2) |

---

## 3. State machines (observed)

### 3.1 Rally phase — `BallGamePlayState.stateFrame`

```mermaid
stateDiagram-v2
    [*] --> Reset0 : InitComponent (stateFrame=0)
    Reset0 --> Alive : Serve intent from serving team (UpdateTrajectoryFromIntent)
    Alive --> Fly50 : ball y<=265 or touchCount>3 (GameRuleEvaluationSystem)
    Fly50 --> Fly49 : ApplyBallTrajectory (same tick as formation)
    Fly49 --> Fly1 : -1 per tick
    Fly1 --> Reset0 : ApplyBallTrajectory (1 -> 0)
    Reset0 --> Reset0 : FramePreparation attaches ball to server every tick
```

| # | From → To | Condition | System (source) | Same-tick side effects | Evidence |
|---|---|---|---|---|---|
| R1 | 0 → −1 | Serve intent, `stateFrame==0`, entity team == `servingTeam` | `UpdateTrajectoryFromIntent` [L103-118](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/System/Trajectory/UpdateTrajectoryFromIntent.cpp#L103-L118) | new trajectory (a=−0.0045/5, v0 100·5), `landingX`, `status=Serve`, `remainTime=300`, `touchCount 0→1`, `lastTouch 8→server` | S04:20 (player), S04:4624 (AI t=193) |
| R2 | −1 → 50 | `ball.y ≤ 265` (landing) or `touchCount > 3` | `GameRuleEvaluationSystem` [L102-143](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/System/GameRuleEvaluationSystem.cpp#L102-L143) | score++, maybe `servingTeam`/serving entity, `landingX=0`, `RallyState::Reset` | S04:3483 (t=142), S12:6668 (fault) |
| R3 | 50 → … → 1 | every tick while > 0 | `ApplyBallTrajectory` [L425-428](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Utils/ApplyIntentToComponent.h#L425-L428) | at the tick where step 2 sees 50: formation + all action states → None | S04:3497 (formation t=143) |
| R4 | 1 → 0 | countdown end | `ApplyBallTrajectory` | next tick step 2: ball attached to server, trajectory zeroed, `landingX=0` | S04:4592 (t=192) |

**The ball keeps flying during 50…1** (trajectory is not reset until stateFrame 0). After it reaches
the floor `y` is clamped to 265 and it keeps sliding along the floor at `speed` px/tick; x reaches
values far outside the court (2987, 3033, 3264 > `VIRTUAL_WIDTH` 2720; S14:4402, 8822, 13494) and can
drop below the floor when it slides into the net (D3). Presentation must therefore treat
`stateFrame ≥ 1` as "point scored / ball dead" (e.g. hide or fade the ball) rather than inventing a
different position.

### 3.2 Character action — `CharacterActionState.status` (entity 0 and 3)

```mermaid
stateDiagram-v2
    [*] --> None
    None --> Action : successful hit while stateFrame==-1 (UpdateTrajectoryFromIntent)
    Action --> None : remainTime reaches 0 (UpdateCharacterActionStateSystem)
    Action --> None : stateFrame==50 formation (FramePreparationSystem)
```

| From → To | Condition | Writer | Evidence |
|---|---|---|---|
| None → Serve | R1 | `ApplyCharacterActionState` | S04:26 |
| None → Bump | Bump intent (held), detection ≤ `DISTANCE_DETECTION_BUMP` % of height | same | S05:3835 (t=265) |
| None → Set | Set pressed, detection ≤ `DISTANCE_DETECTION_SET` % | same | S06:3470 |
| None → Spike | JumpSpike pressed **while airborne**, `TrajectoryConfig::Get(distance%, angle)` ≠ 0 (distance ∈ [20, 60) %, angle ∈ [0°, 250°)) | same | S13:4959 (t=388) |
| None → SpikeLight / Medium / Strong | button pressed, distance < 50 % of height | same | S07a:3500, S04:1707 (AI Medium), S07c:3499 |
| X → None | `remainTime` 16.67→0 | `UpdateCharacterActionStateSystem` | S04:463, S05:4144, S07a:3656 |
| X → None | formation at `stateFrame==50` | `FramePreparationSystem::ResetCharacters` [L117-127](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/System/FramePreparationSystem.cpp#L117-L127) | S12:6679, S13:5089 |

Cooldown evidence: Serve 300 ms = 18 ticks (S04 t=0→18); SpikeMedium 150 ms = 9 ticks (t=74→83);
Set 200 ms = 12 ticks (S06 t=264→276); Bump 300 ms = 18 ticks (S05 t=265→283).

A press that is out of range produces an intent but **no** state change (S08: 43 `Spike` intents,
0 `status=Spike`: naive timing left the distance outside 20–60 %).

### 3.3 Rally touches — `RallyState`

| Transition | Condition | Writer | Evidence |
|---|---|---|---|
| `touchCount` 0→1, `lastTouch` 8→server | serve (R1) | `UpdateRallyTouch` [L32-48](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/System/Trajectory/RallyStateUtils.cpp#L32-L48) | S04:28-29 |
| `lastTouch` 3→0 (count stays 1) | touch by the other team → `touchCount = 1` | same | S05:3837 |
| `touchCount` 1→2→3→4 | consecutive touches by the same team (index/3 equal) | same | S11:4891, S12:5758, S12:6662 |
| fault: `touchCount 4 → 0`, point to other team | `touchCount > MAX_TOUCH_PER_TEAM (3)` checked in the **same tick** | `GameRuleEvaluationSystem` | S12:6671 (t=630, `rightScore 1→2`) |
| reset to {8, 0} | any point | `RallyState::Reset` | S04:3487-3488 |

### 3.4 Match — `MatchState`

| Transition | Condition | Evidence |
|---|---|---|
| `rightScore++` | ball lands on LEFT court (`650 ≤ x < 1370`), or out with `lastTouch < 3`, or LEFT fault | S04:3484, S11 (SpikeStrong out at 2255.9 → RIGHT) |
| `leftScore++` | ball lands on RIGHT court (`1370 ≤ x ≤ 2090`), or out with `lastTouch ≥ 3`, or RIGHT fault | S14:4033 (Spike from the net) |
| `servingTeam` flips + serving entity rotates | winner ≠ current server | S04:3485-3486, S14:4034-4035 |
| `finished=false→true`, `matchWinner=NONE→RIGHT` | score ≥ 15 at the start of the next `Update` | S09:1972-1973 |
| frozen | while finished: `Update` returns before step 1, tick does not advance | S09:1975-1981 |
| reset | `Sim_Reset` → all fields default | S09:1982-1983, T01 PASS |

### 3.5 Formation at `stateFrame == 50` (observed positions)

LEFT slots x = 970, 1150, 1330 ordered `[server, server−1, server+1]`; RIGHT slots x = 1490, 1670, 1850
ordered `[server+1, server+2, server]`; then `SetServingEntityPositionVer2` moves **entity 0** to 330
(LEFT serving) or **entity 3** to 2410 (RIGHT serving); all `y = 265`.
Evidence: S14:4046-4050 (LEFT serving, `leftServingEntity=1`: e0→330, e1→970, e2→1330),
S14:2103-2107 (RIGHT serving: e0→970, e3→2410, e4→1850, e5→1490).

---

## 4. States not reached, and why

| State / value | Blocking reason (source) | Classification |
|---|---|---|
| `BallGamePlayState.collisionState ≠ None` | no writer anywhere | dead field |
| `ActionState::Jump`, `ActionState::Slide` as `status` | `ApplyCharacterActionState` is only called with Serve/Bump/Set/Spike/SpikeL/M/S; jumping is represented by `jumpUpFramePool` + `position.y` | dead enum values |
| `FinalIntent::Feint`, `Block`, `Slide` | no input system produces them | dead enum values |
| `ballIntentPool` entries | no writer | dead pool |
| AI `Bump`/`Set`/`Spike`/`SpikeLight`/`SpikeStrong` | AI only produces Serve and `PickAttackIntent` (SpikeLight/Medium/Strong). In every run only SpikeMedium was predicted in-court; T03: different seeds never diverge → the `std::rand` branch never changed an outcome | reachable in principle (geometry-dependent), not observed |
| Net collision **Side → Parabolic** (reflection.y > 0) | requires the ball to hit the net side while rising; observed Side cases were descending (→ Linear) | not observed |
| `matchWinner = LEFT` | the AI wins the serve-only run; S14 reached 11–12 within 3600 ticks | reachable (S14 scoring path proven), not run to 15 |
| Touch/state changes while `stateFrame ≠ −1` | `UpdateTrajectoryFromIntent` [L145-146](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/System/Trajectory/UpdateTrajectoryFromIntent.cpp#L145-L146) returns before `UpdateRallyTouch` | **source-only** (see D2) |
| `remainingFrames > 0` at formation | formation does not reset `jumpUpFramePool`; not hit in runs | **source-only** (see D7) |

---

## 5. Defects and notable behaviour found (documented, not changed — gameplay preserved)

| ID | Finding | Evidence |
|---|---|---|
| D1 | Serving rotation only changes formation; the server/ball attach is always entity 0 (LEFT) or 3 (RIGHT) (`SetServingEntityPositionVer2`, `PrepareBall`) | S14:4046-4050 + 4402-4403 (`leftServingEntity=1`, ball → 375 next to e0) |
| D2 | Bump/Set/Spike/SpikeX while `stateFrame` is 0 or >0 still overwrite the trajectory, then `return` (skips touch/state and any later entity in the loop) | source [UpdateTrajectoryFromIntent.cpp L141-152](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/System/Trajectory/UpdateTrajectoryFromIntent.cpp#L141-L152) |
| D3 | Ball keeps moving for 50 ticks after a point: it slides along the floor outside the court (x observed from −151.8 to 3691.8; `VIRTUAL_WIDTH` 2720) and, when the slide hits the net side, the Side branch of `ApplyParabolicTrajectory` recomputes `y` from the parabola **without the floor clamp** (y observed down to −539.0). Measured only while `stateFrame` ≠ −1 (never during play) | S07a_spike_light.jsonl:4451 (t=348, stateFrame 29, y 265→−420.08 at x 1349.2); S14:4402, 13494; source [ApplyIntentToComponent.h L352-367](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Utils/ApplyIntentToComponent.h#L352-L367) |
| D4 | AI attack choice: `std::rand` only matters with ≠1 valid option; never mattered in runs | T03_seed_determinism.json |
| D5 | Deterministic endless SpikeMedium exchange (player at ≈882 ↔ AI at ≈1773) | S07b (12/13 exchanges, 1 point), S10 (151/152 exchanges in 20000 ticks) |
| D6 | Dead data: `collisionState`, `ballIntentPool`, `Jump/Slide` status, `Feint/Block/Slide` intents, `StateStorage`/`Storage` classes, `ComponentStorage::sizeTemp` | grep + all snapshots |
| D7 | `jumpUpFramePool` not cleared at formation | source FramePreparationSystem.cpp L69-128 |
| D8 | Process globals (`TestTrajectory`) survived `Reset` — **fixed (F2)** | T01 PASS |
| D9 | Legacy per-tick "Ball Position" log spam — **made switchable (F3)**, default unchanged | `Sim_SetLegacyLogEnabled` |
| D10 | `CharacterStatStorage` values were indeterminate — **fixed (F1)**; still never read by any system | coverage_report.json |

---

## 6. Presentation relevance (input for the Unity field-disposition table)

| State | Presentation use |
|---|---|
| `characterActionStatePool.status` | drives the character animation state (existing Unity state machine): None→Idle/Run/Air by movement & `y`, Serve/Bump/Set/Spike/SpikeL/M/S → hit animations |
| `characterActionStatePool.remainTime` | optional: animation normalized time (`1 − remainTime/Cooldown`) |
| `jumpUpFramePool.remainingFrames`, `position.y > 265` | airborne / jump-rise animation |
| `stateFrame` | rally phase UI: 0 = waiting for serve (show "Serve" hint if `servingTeam==LEFT`), −1 = in play, 50..1 = point scored / fly-out (camera/UI) |
| `matchStatePool.*` | score board, serving indicator, victory screen (`finished`, `matchWinner`) |
| `rallyStatePool.*` | HUD (touch count, last touch) / diagnostics |
| `landingX` | optional landing marker / diagnostics |
| `collisionState`, intents, globals | diagnostics only (no visual meaning invented) |


---

## 7. `v2.3.0` State Transitions, Bounce & Presentation Union Addendum (`2026-11-25`)

The following `v2.3.0` upgrades supersede earlier Phase 1/2 baseline notes where applicable while preserving the `36B / 156B / 4772B` C-ABI byte layout:

1. **2-Stage Post-Ground-Impact Parabolic Bounce & Zero-Lag Reset (`stateFrame > 0 -> 0`):**
   - On point/fault (`stateFrame: -1 -> FrameFlyUntilReset`), `ApplyBallTrajectory` no longer slides the ball flat or drops below `MIN_Y (265.0f)`. Instead, floor contact clears slow-motion (`TriggerSlowMotion(0)`) and executes a **2-stage parabolic bounce** (`retainRatio = 0.55f`, `BOUNCE_SPEED_THRESHOLD_K = 48.0f`, `BOUNCE_C_MULTIPLIER = 120.0f`):
     - **Stage 1 (`impactSpeed > 48.0f`):** Raises `c = max(c, 265) + (impactSpeed / 48) * 120` and decays `speed *= 0.55f`.
     - **Stage 2 (`impactSpeed <= 48.0f`):** Decays `c = 265 + (c - 265) * 0.55f` and `speed *= 0.55f` until rolling at `y = 265`.
   - When `stateFrame` reaches `0` (`Reset`), `ApplyBallTrajectory` immediately zeroes `speed = 0`, `FramePreparationSystem` initializes the base Attack Serve preview parabola `(baseA, b, baseC, landingX)` attached to the server, and `lastAct` resets to `ActionState::None`.
2. **2-Phase Hold-`Bump` Attack Serve & 9m Airborne Jump-Serve State (`stateFrame == 0 -> -1`, `touchCount == 0`):**
   - Holding `Bump` during `stateFrame == 0` (`servingTeam == LEFT`) emits `FinalIntent::PrepareAttackServe (13)` (accumulating `(a, c)` up to `3x` Set spread and `<= 4.30m` [`609 px`] apex while `stateFrame` stays `0`).
   - Releasing `Bump` emits `FinalIntent::LaunchAttackServe (14)`, transitioning `stateFrame: 0 -> -1` (`Alive`) with **`rallyState.touchCount = 0`** and `lastAct = Bump`. While `stateFrame == -1 && touchCount == 0`, the server may jump forward across `LEFT_9M (650 px)` in mid-air (`y > 265`) to spike (`touchCount -> 1`); landing on the floor while `touchCount == 0` immediately clamps `x` back to `650 px`.
3. **Dynamic Cooldowns, `80%` Jump Gate & Authoritative `SimCharacterPresentationData` (`20B` Union):**
   - Airborne `Spike` / `Serve` / `SpikeLight/Medium/Strong` require jump ascent `>= 80%` of `JUMP_UP_TIME = 0.45s` (`MIN_SPIKE_HEIGHT_RATIO = 0.80f`), and valid airborne strikes cut remaining upward jump frames (`CancelJumpAscentOnStrike`).
   - Action cooldowns follow `jumpTime = BASE_JUMP_TIME_UP * (jump / BASE_JUMP_STAT) -> cooldownMs -> remainTime`: `Serve = 0ms`, `Bump = 300ms` **only when hitting the ball** (`0ms` on whiff), and airborne `Spike*` only when hitting the ball.
   - Characters export `SimCharacterPresentationData { animId (SimAnimId), cooldownAction, cooldownRemainMs, cooldownDurationMs, reserved }` at `SimEntityData` offset `+124..+143` (`20B` union), while `ENTITY_BALL (7)` exports `lastAct` (`+100`) and `shouldZoomInCamera` (`+112`, preserved across `stateFrame > 0` bounces so `Serve/Spike*` keep `1.00x = 4.95m` camera width and `Reset/LaunchAttackServe/Bump/Set` zoom `-20%` to `0.80x = 3.96m`).
4. **Rally State Telemetry (`+673` & `+674` of `NativeSimData`):**
   - `SimRallyStateData.slowMoFramesRemaining` (`+673`, `30` frames @ `1/6` world speed on `Spike` contact) and `spikeContactHeight` (`+674`, paired with `Sim_GetLastSpikeContactHeight()`).
