# COMPONENT_STORAGE_DATA_MAP — exhaustive field inventory

Scope: every pool in `ComponentStorage`, `IntentStorage`, `CharacterStatStorage`, and the
simulation-owned globals. State pools that the code physically stores in `ComponentStorage`
(`ballGameplayStatePool`, `matchStatePool`, `rallyStatePool`) are listed here for completeness and
analysed in depth (including transitions) in [STATE_STORAGE_DATA_MAP.md](file:///y:/Learn/ProjectTotNghiep/STATE_STORAGE_DATA_MAP.md).

Coordinate system (all positions): world pixels, origin bottom-left, +x right, +y up.
`PIXELS_PER_METER = 80`. Floor `MIN_Y = offsetY = 265`. Court x ∈ [10, 2730], net centre `NET_X = 1370`.
Positions are the **bottom-left corner** of the AABB (see `AABBHelper::CheckAABB`, `DetectPlayerBall`
which adds `size*0.5` to get centres). Time unit: ticks (1/60 s) unless stated (`remainTime` is ms).

Legend for "Snapshot": **Y** = exported in `TheSpike.SimSnapshot` v1 (all fields are; no omissions).

---

## 0. Container: `ComponentPool<T>` ([ComponentPool.h](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/ECSCore/ComponentPools/ComponentPool.h))

Sparse set. `sparse` (10000 × `uint32_t`, `INVALID_INDEX=0xFFFFFFFF`) maps entity/key → dense index.
`denseEntities` + `denseComponents` hold the **only** valid data. `add` is a no-op if the key exists,
`remove` swap-backs, `clear` invalidates sparse entries and empties dense arrays.
Not data: the sparse array, vector capacity, unused slots. The serializer iterates
`entities()`/`components()` only, so invalid capacity is never exported (verified by coverage test).

Key spaces: **entity** (`Entity = uint32_t`, 0..7 from `GameConfig`) or **match id** (`DEFAULT_MATCH = 0`).

| Entity | Constant | Team | Role |
|---|---|---|---|
| 0 | `PLAYER` | LEFT | human-controlled (Sim_SetInput) |
| 1 | `TEAMMATE_1` | LEFT | idle teammate (no input system) |
| 2 | `TEAMMATE_2` | LEFT | idle teammate |
| 3 | `OPPONENT_1` | RIGHT | AI-controlled (`AIInputSystem`) |
| 4 | `OPPONENT_2` | RIGHT | idle |
| 5 | `OPPONENT_3` | RIGHT | idle |
| 6 | `NET` | – | **no components**; geometry from `MatchObjectConfig` |
| 7 | `BALL` | – | ball |
| 8 | `NONE` | – | sentinel (e.g. `RallyState.lastTouch` default); not an entity |

---

## 1. `ComponentStorage` ([ComponentStorage.h](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/ECSCore/ComponentStorage/ComponentStorage.h))

Created by `SimulationRuntime` (member) / `MainScene` (`new`). Populated by `InitComponent()` →
`InitState()`; emptied by `Reset()` (all 9 pools) and `Shutdown()`. Persistent across ticks.
Non-data member: `SizeComponent sizeTemp` — public, never read or written by any code (verified by grep);
excluded from snapshot as it is not simulation data (listed in `excluded` in the schema).

### 1.1 `characterPositionPool : ComponentPool<PositionComponent>` — keys 0..5

`PositionComponent { SimMath::Vec2 position; }` ([PositionComponent.h](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/ECSCore/Components/PositionComponent.h)).
`Vec2 { union{float x; float width;}; union{float y; float height;}; }` — `width/height` alias the same storage, so the logical fields are `x`,`y` only.

| Field | Type | Meaning / units | Init (InitComponent) | Writers | Readers | Change conditions | Affects |
|---|---|---|---|---|---|---|---|
| `position.x` | float | AABB left edge, px | e0 330, e1 1330, e2 1150, e3 1850, e4 1490, e5 1670 | `ApplyHorizontalMovement` (+moveX, clamps); `ResetCharacters` (formation at `stateFrame==50`); `SetServingEntityPositionVer2` (server x 330 / 2410) | `GetPositionData` (detection, AI), `AttachBallToCharacter`, `MoveCharacterTowardLanding`, `AIInputSystem` (e3) | intent with moveX≠0; rally reset | movement, hit detection, AI, rendering |
| `position.y` | float | AABB bottom, px; 265 = grounded | 265 all | `ApplyJumpFrames` (+19.62/tick while jumping); `ApplyVerticalVelocity` (max(265, y−9.81)); `ResetCharacters` (=265) | `PlayerInputSystem` (`y==MIN_Y` → Jump else Spike), `JumpStartSystem`, `ApplyHorizontalMovement` (airborne half speed), `VelocityIntentSystem` via cache, `AttachBallToCharacter` | jump start; gravity while airborne | jump arc, spike eligibility, rendering |

### 1.2 `characterSizePool : ComponentPool<SizeComponent>` — keys 0..5

`SizeComponent { SimMath::Size size; }` (`Size` same union layout as Vec2: `x/width`, `y/height`).

| Field | Type | Meaning | Init | Writers | Readers | Affects |
|---|---|---|---|---|---|---|
| `size.x` | float | hitbox width px | 40 (0.5 m) for all | InitComponent only | `GetPositionData`→`DetectPlayerBall`, `AttachBallToCharacter` (ball offset) | hit detection radius origin, ball attach point, rendering scale |
| `size.y` | float | hitbox height px | e0 160, e1 152, e2 160, e3 120, e4 128, e5 136 | InitComponent only | `DetectPlayerBall` (distance as % of height), `AttachBallToCharacter` (centre y) | hit thresholds: Bump ≤ 60 %, Set ≤ 100 % (both with the character centre shifted by `Size(HEIGHT_PERCENT_CHANGE=−20, WIDTH_PERCENT_CHANGE=15)` applied as x→width −20 %, y→height +15 %), SpikeL/M/S < 50 %, airborne Spike: `TrajectoryConfig::Get` requires distance ∈ [20, 60) % and angle ∈ [0°, 250°); rendering |

Constant after init (never mutated during ticks; confirmed by changed-field logs: no `characterSizePool` change records).

### 1.3 `ballPositionPool : ComponentPool<PositionComponent>` — key 7

| Field | Type | Meaning | Init | Writers | Readers | Change conditions |
|---|---|---|---|---|---|---|
| `position.x` | float | ball AABB left px (size 28.8² = 0.36 m; historically 16.8²) | 375 (=330+40+5) | `AttachBallToCharacter` (stateFrame 0), `ApplyParabolicTrajectory`/`ApplyLinearTrajectory` (x += speed; swept net clamp) | `GetPositionData`, `UpdateNewTrajectory`/`CalculateB`, `UpdateLandingX`, `UpdateTrajectoryByCollision`, `AIInputSystem`, `GameRuleEvaluationSystem` (court/out) | every tick while `trajectory.a≠0` (parabolic) or linear |
| `position.y` | float | ball AABB bottom px | 333 (= 265 + 136/2; uses 1.7 m, not the server height) → 345 on tick 1 by `AttachBallToCharacter` (265+160/2) | same | same + `GameRuleEvaluationSystem` (`y<=265` ⇒ landed), AI attack threshold (`y<300`) | parabolic: `y=a(x+b)²+c`, clamped ≥265 |

### 1.4 `jumpUpFramePool : ComponentPool<JumpUpFrameComponent>` — keys 0..5

`JumpUpFrameComponent { int remainingFrames = 0; }`

| Field | Type | Meaning | Init | Writer | Readers | Values |
|---|---|---|---|---|---|---|
| `remainingFrames` | int | ticks of upward impulse left | 0 | `JumpStartSystem` (=`JUMP_FRAME`=30 on Jump intent while grounded), `ApplyJumpFrames` (−1/tick while >0) | `ApplyJumpFrames` | 0 (no impulse) … 30 |

### 1.5 `ballTrajectoryPool : ComponentPool<BallTrajectoryComponent>` — key 7

`BallTrajectoryComponent { TrajectoryType type; float speed, a, b, c; }`, `enum class TrajectoryType { Linear=0, Parabolic=1 }` (underlying `int`).

| Field | Type | Meaning | Init | Writers | Readers |
|---|---|---|---|---|---|
| `type` | TrajectoryType | integration model | Parabolic | `ResetBall` (Parabolic), `UpdateNewTrajectory` (Parabolic), `UpdateTrajectoryByCollision` (Side: Parabolic if bouncing up, else Linear; Top: Parabolic) | `ApplyBallTrajectory` dispatch, `UpdateTrajectoryByCollision` (old pos reconstruction) |
| `speed` | float | Δx per tick px (sign = direction; +→right) | 0 | `ResetBall` (0), `UpdateNewTrajectory` (`dir·v0/100·4·v0Multiplier`), collision Side (negated) | Apply*Trajectory, `CalculateLandingPoint` (root choice), collision normal, AI |
| `a` | float | parabolic: curvature (px⁻¹); linear: slope | 0 | `ResetBall`, `UpdateNewTrajectory` (`data.a / aFlattenFactor`), collision (−0.005 or slope) | `ApplyParabolicTrajectory` (**a==0 ⇒ ball frozen**), landing calc, AI `CrossesNetCleanly` |
| `b` | float | parabolic: −(apex x); linear: intercept | 0 | `ResetBall`, `UpdateNewTrajectory` (`CalculateB`), collision (`CalculateBounceB` / intercept) | same |
| `c` | float | parabolic: apex height px | 0 | `ResetBall`, `UpdateNewTrajectory` (`CalculateC(v0)` or ball y, minus decreaseC %), collision (y+70) | same |

`CalculateB` takes `sqrt((y0−c)/a)`; if the argument is negative the result is NaN. The snapshot
encodes non-finite floats as the strings `"NaN"`, `"+Inf"`, `"-Inf"` (never dropped).

### 1.6 `characterActionStatePool : ComponentPool<CharacterActionState>` — keys 0..5

`CharacterActionState { ActionState status = None; float remainTime = 0; }`,
`enum class ActionState : uint8_t { None, Jump, Spike, Slide, Serve, Bump, Set, SpikeLight, SpikeMedium, SpikeStrong, Count }`.
Cooldowns (ms, `ActionStateInfo::Cooldown`): 0,150,200,800,300,300,200,150,150,150.

| Field | Type | Meaning | Init | Writers | Readers |
|---|---|---|---|---|---|
| `status` | ActionState (uint8) | last successful ball action (presentation state) | None | `ApplyCharacterActionState` (on hit), `UpdateCharacterActionStateSystem` (→None when timer hits 0), `ResetCharacters` (None) | `AIInputSystem` (e3 acts only if None) |
| `remainTime` | float ms | cooldown remaining | 0 | `ApplyCharacterActionState` (=Cooldown[status]), `UpdateCharacterActionStateSystem` (−dt·1000, ≥0), `ResetCharacters` (0) | `PlayerInputSystem` (e0 accepts input only if ==0) |

`Jump`/`Slide` are never written as status by current code (no writer passes them) — documented in the state map.

### 1.7 State pools stored in ComponentStorage (detail in STATE map)

| Pool | Key | Type | Fields |
|---|---|---|---|
| `ballGameplayStatePool` | match 0 | `BallGamePlayState` | `landingX` float (init 9999), `stateFrame` int (init 0), `collisionState` `BallCollisionState:uint8` (init None) |
| `matchStatePool` | match 0 | `MatchState` | `leftScore` int, `rightScore` int, `servingTeam` `Team:uint8`, `leftServingEntity` u32, `rightServingEntity` u32, `finished` bool, `matchWinner` Team |
| `rallyStatePool` | match 0 | `RallyState` | `lastTouch` u32 (init 8=NONE), `touchCount` uint8 |

---

## 2. `IntentStorage` ([IntentStorage.h](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/ECSCore/IntentStorage/IntentStorage.h)) — per-tick, transient

Lifetime: `clear()` at step 1 of every `Update`; filled during steps 3–10; **remains readable after
the tick** until the next `Update` clears it. The snapshot exports it under `intents` tagged with
`producedByTick` (= tick index that produced them, i.e. `tick-1` after an `Update`), never merged
into persistent components. After `Initialize`/`Reset`, all intent pools are empty.

### 2.1 `characterIntentPool : ComponentPool<CharacterIntent>` — keys 0 and/or 3

`CharacterIntent { float moveX = 0; FinalIntent finalIntent = None; }`,
`enum class FinalIntent { None=0, Jump=1, Spike=2, Feint=3, Block=4, Bump=5, Slide=6, Set=7, Serve=8, SpikeLight=9, SpikeMedium=10, SpikeStrong=11, PrepareAttackServe=13, LaunchAttackServe=14 }` (int).

| Field | Type | Meaning | Writers | Readers |
|---|---|---|---|---|
| `moveX` | float px/tick | desired horizontal step | `PlayerInputSystem` (±speed or axis·speed), `AIInputSystem` (±aiSpeed), `MoveCharacterTowardLanding` (Bump: overrides toward `landingX`) | `ApplyHorizontalMovement` |
| `finalIntent` | FinalIntent | requested action | `PlayerInputSystem` (in Reset w/ LEFT serve: Hold Bump → `PrepareAttackServe(13)`, Release Bump → `LaunchAttackServe(14)`; grounded vs airborne `>=80%` jump gate for `Spike*`/`Serve`), `AIInputSystem` (Serve, SpikeLight/Medium/Strong) | `JumpStartSystem` (Jump), `UpdateTrajectoryFromIntent` (Spike, Bump, Set, Serve, SpikeL/M/S, PrepareAttackServe, LaunchAttackServe) |

`Feint`, `Block`, `Slide` are pre-built Phase 2–4 enum hooks (not yet emitted by current 1v1 input systems).

### 2.2 `ballIntentPool : ComponentPool<BallIntent>` — always empty

`BallIntent { float newX = 0, newY = 0; }` — no writer, no reader in any compiled source (grep).
Exported as an empty list (presence of the pool, count 0) so its emptiness is observable.

### 2.3 `velocityIntentPool : ComponentPool<VelocityIntent>` — keys ⊆ 0..5

`VelocityIntent { float vx = 0, vy = 0; }`

| Field | Meaning | Writer | Reader |
|---|---|---|---|
| `vx` | always 0 (never set) | `VelocityIntentSystem` | `VelocityIntentSystem` (add condition) |
| `vy` | −9.81 px/tick for characters whose cached y > 265 | `VelocityIntentSystem` | `ApplyVerticalVelocity` |

---

## 3. `CharacterStatStorage` ([CharacterStatStorage.h](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Gameplay/MatchData/CharacterStatStorage.h))

`matchStatPool : ComponentPool<MatchCharacterStat>` keyed by match 0 (created in constructor and `reset()`).
`MatchCharacterStat { CharacterStat stats[6]; }`, `CharacterStat { float AttackPower, DefensePower, Speed, JumpPower; }`.

| Field | Meaning | Writer | Readers | Native runtime value |
|---|---|---|---|---|
| `stats[i].AttackPower` | design stat | `LoadStatsData::LoadCharacterStat` (Axmol only) | **none** | 0 (value-initialized, fix F1; previously indeterminate) |
| `stats[i].DefensePower` | " | " | none | 0 |
| `stats[i].Speed` | " | " | none | 0 |
| `stats[i].JumpPower` | " | " | none | 0 |

Exported under `matchData.characterStatStorage` with `"loaded": false` so consumers can distinguish
"not loaded" from real data. No gameplay effect today.

---

## 4. Simulation-owned globals exported under `globals`

| Field | Type | Source | Meaning |
|---|---|---|---|
| `testTrajectory.frame` | int | `TestTrajectory::frame` | incremented in step 8 every tick; CSV log tick index |
| `testTrajectory.AttackPower` | float | `TestTrajectory::AttackPower` | 10 at start; 180 after entity 0 Spike intent, 150 after other Spike |
| `input.holdingButtons` | u32 | `SimulationRuntime::_currentInput` | last submitted held mask |
| `input.pressedButtons` | u32 | " | edge mask (latched until next SetInput) |
| `input.moveAxisX` | float | " | analog axis |
| `input.prevButtonMask` | u32 | `_prevButtonMask` | for edge detection |
| `inputMapping.playerSpeed/aiSpeed/aiAttackHeightThreshold` | float | `InputMapping` | tuning (defaults 7, 7, 300) |

Not exported (not simulation data): `TestTrajectory` private table/x/y/`tempTrajectory`/`Change`/`source`/`GotoX`/`step` (Axmol test tool only; never read by native systems), `GetPositionData` cache (derived, rebuildable from positions + config), `ComponentStorage::sizeTemp`.

## 5. Static world configuration exported under `world`

Net position (1366, 265), net size (8, 224), ball size (16.8, 16.8), court lines (`NET_X` 1370,
`LEFT/RIGHT_3M` 1130/1610, `LEFT/RIGHT_9M` 650/2090), x-clamps (`MIN_X_LEFT` 10, `MAX_X_LEFT` 1326,
`MIN_X_RIGHT` 1346, `MAX_X_RIGHT` 2720), `MIN_Y` 265, `GRAVITY` −9.81, `JUMP_FRAME` 30,
`PIXELS_PER_METER` 80, `TICK_RATE` 60, rules (`SCORE_TO_WIN` 15, `MAX_TOUCH_PER_TEAM` 3, `ENABLE_BOT` true),
`FrameFlyUntilReset` 50.

## 6. Field coverage proof

`SimSnapshotCoverageTest` (Phase 3) asserts at compile time the aggregate field count of every
type above (a new field breaks the build until the serializer and the test are updated), and at run
time compares every exported value bit-exactly against storage. Report: `Diagnostics/coverage_report.json`.

## 7. Execution evidence (writers observed)

The machine-generated table "Every (pool, field, writer system, op) observed changing" in
[transition_index.md](file:///y:/Learn/ProjectTotNghiep/Diagnostics/transition_index.md) lists 62
(pool, field, writer) combinations seen in the runs, each with its first `file:line`. It confirms the
Writers columns above, with these execution facts:

* `characterSizePool`, `world`, `inputMapping` never change (no change records in any run).
* `characterIntentPool.moveX` is also written by `UpdateTrajectoryFromIntent` (Bump auto-move,
  `MoveCharacterTowardLanding`; S05_bump_rally.jsonl:639).
* `ballTrajectoryPool.type` changes only via `UpdateTrajectoryByCollision` (Parabolic→Linear,
  S05:7147) and `FramePreparationSystem` (back to Parabolic at stateFrame 0, S05:7775).
* `ballIntentPool` and `ballGameplayStatePool.collisionState` have **no** change record in any run.
* `globals.testTrajectory.frame` changes every tick (step 8); `AttackPower` only on Spike intents.
* `coverage_report.json`: 12 types / 13 pools, every leaf compared against storage (e.g.
  `MatchCharacterStat` 24 leaves × 67 checkpoints), 0 failures, 0 unaccounted fields.

Observed ranges (all change records of S01–S14): LEFT characters x ∈ [10, 1330] (1330 = formation
slot, set by `FramePreparationSystem`, above the play clamp 1326), RIGHT characters x ∈ [1490, 2410]
(entity 3 only moved by the AI/formation), character y ∈ [265, 578.92] (578.92 is the intermediate value
after `ApplyJumpFrames` inside a tick; per-tick apex after gravity is 569.11). Ball x ∈ [−151.8, 3691.8]
and y ∈ [−539.0, 901.7]; values outside the court/below the floor occur only in the post-point window
(STATE map D3). No NaN/Inf in any run (S10: 20000 ticks).


---

## 8. `v2.3.0` Architecture, Runtime Globals & `156B` ABI Union Addendum (`2026-11-25`)

1. **Why `ballPositionPool` (`key 7`) Is Separated From `characterPositionPool` (`keys 0..5`):**
   - Intentional **`1-to-1` Character Archetype Alignment**: keeping `BALL` in `ballPositionPool` ensures all character component pools (`characterPositionPool`, `characterSizePool`, `jumpUpFramePool`, `characterActionStatePool`) maintain aligned `0..5` dense indices without mixing non-character entities.
2. **Active Simulation-Owned Runtime Fields & Live Tuning State (`ComponentStorage` & `SystemConfig`):**
   - `_slowMoFramesRemaining` (`uint8_t`, exported at byte offset `+673` of `NativeSimData`): set to `30` frames (`500 ms` @ `60 Hz`, `1/6` speed via `SLOW_MO_SPEED_DIVISOR = 6`) on valid `Spike` ball contact while `stateFrame == -1`; cleared immediately to `0` on floor contact.
   - `_lastSpikeContactHeight` (`float` px, exported at `+674` of `NativeSimData` & `Sim_GetLastSpikeContactHeight()`): records `ballPos.y` on valid `Spike*` contact.
   - `g_prepareAttackServeArmed` / `_preparingAttackServe` & `SystemConfig::g_attackServeConfig` (`SimAttackServeConfig` `24B` live RAM struct `{ baseA, maxA, baseC, maxC, totalStep, tossV0 }` exported via `Sim_GetAttackServeConfigPtr()`): drives 2-phase Hold-`Bump` `PrepareAttackServe (13)` -> Release-`Bump` `LaunchAttackServe (14)`.
   - `BallGamePlayState.lastAct` (`_lastBallAction`) & `shouldZoomInCamera` (`_shouldZoomInCamera`): tracks the last ball-affecting action (`Bump/Set/LaunchAttackServe/Reset` -> `shouldZoomInCamera = true` [`0.80x = 3.96m`]; `Serve/Spike*` -> `false` [`1.00x = 4.95m`]), preserved across `stateFrame > 0` post-ground bounces and reset to `None` only when `stateFrame == 0`.
   - **Active Character Stats (`ComponentStorage::InitComponent` & `Sim_Get/SetCharacterStats`):** `PLAYER (0)` initializes to `{ AttackPower=300, Defense=80, Speed=300, Jump=300 }`; **`OPPONENT_1 (3)` intentionally initializes `AttackPower = 20.0f`** so the Bot floats slow balls for immediate `Spike` testing (do NOT flag as a bug). Action cooldowns use the 3-step dynamic formula `jumpTime = BASE_JUMP_TIME_UP * (jump / BASE_JUMP_STAT) -> cooldownMs -> remainTime` (`Serve = 0ms`, `Bump = 300ms` on ball contact only).
3. **`156B` `SimEntityData` Byte `+124..+143` (`20B`) Union & Overloaded Ball Slots (`SimulationApi.h`):**
   - **Offset `+124..+143` (`20B` Union):** Exports `SimBallTrajectoryData { type, speed, a, b, c }` when `flags.hasBallTrajectory != 0` (`ENTITY_BALL = 7`), and `SimCharacterPresentationData { int32 animId (SimAnimId), int32 cooldownAction, float cooldownRemainMs, float cooldownDurationMs, int32 reserved }` on character entities (`0, 3`) so Unity presentation consumes authoritative `animId` + cooldowns without reading raw physics flags.
   - **Overloaded `ENTITY_BALL (7)` Slots (Zero ABI Size Change):** `ent.actionState.actionState` (`+100`) carries `BallGamePlayState.lastAct`, and `ent.characterIntent.finalIntent` (`+112`) carries `shouldZoomInCamera` (`0/1`).
