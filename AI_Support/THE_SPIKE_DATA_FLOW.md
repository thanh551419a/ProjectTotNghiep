# The Spike Cross Remastered — Authoritative End-to-End Data Flow (`v2.3.0`)

**Version:** `2.3.0` | **Last Updated:** `2026-11-25`
**Companion Docs:** [AI_START_HERE.md](file:///y:/Learn/ProjectTotNghiep/AI_START_HERE.md) | [AI_READ_SCOPE.md](file:///y:/Learn/ProjectTotNghiep/AI_READ_SCOPE.md) | [SIMULATION_SYSTEM_FLOW.md](file:///y:/Learn/ProjectTotNghiep/SIMULATION_SYSTEM_FLOW.md)

## 1. End-to-End 60 Hz Data Pipeline (`UI -> C-ABI -> C++ ECS -> Unity Micro-Consumers`)

```text
┌──────────────────────────────────────────────────────────────────────────────┐
│                     UNITY INPUT & TRACE LAYER (C#)                           │
│  • UI Touch Buttons ("Bump" hold/release, "Spike Medium" tap / >=0.22s       │
│    hold-drag mode switcher, Context Jump/JumpSpike, Capsule Slider / 2 BTN)  │
│  • Keyboard (A/D, W/Space, S, J/K/L) & Automated Test Injection              │
│  • SpikeInputAdapter.BuildInput() -> NativeSimInput (36B: count + 8 IDs)     │
│    + zero-alloc InputTraceItem[10] (classifies PRESSED vs HOLD per button)   │
└──────────────────────────────────────┬───────────────────────────────────────┘
                                       │ 36-Byte Blittable Struct (60 Hz FixedUpdate)
                                       ▼
┌──────────────────────────────────────────────────────────────────────────────┐
│          SHADOW-COPY HOT-RELOAD C-ABI BRIDGE (SpikeNativeBridge.cs)          │
│  • Windows Editor loads Temp/SpikeNativeHotReload/SpikeCrossCore_hot_*.dll   │
│  • Android APK loads Assets/Plugins/Android/libs/arm64-v8a/libSpikeCrossCore │
│  • SpikeSimulationManager [-100]: Sim_CheckAndResetMatch() + Get_data(input) │
│  • Live RAM Pointers: Sim_GetAttackServeConfigPtr() & Sim_SetCharacterStats  │
└──────────────────────────────────────┬───────────────────────────────────────┘
                                       │ extern "C" Get_data(Input)
                                       ▼
┌──────────────────────────────────────────────────────────────────────────────┐
│               C++20 AUTHORITATIVE SIMULATION CORE (core-os-lib/Source)            │
│  [Step 0]  VictoryCheck (15 pts)  |  [Step 0b] 1/6 Slow-Mo Frame-Gate        │
│  [Step 1]  IntentStorage::clear()                                            │
│  [Step 2]  FramePreparationSystem (Formation / Attach Ball & Base Serve Arc) │
│  [Step 3]  PlayerInputSystem (2-Phase Hold-Bump Prepare/LaunchAttackServe;   │
│            Grounded vs >=80% Jump-Height Airborne Gate)                      │
│  [Step 4]  AIInputSystem (OPPONENT_1 CharacterIntent; Bot.atk=20 test float) │
│  [Step 5]  UpdateCharacterActionStateSystem (remainTime -= dt*1000)          │
│  [Step 6]  JumpStartSystem (jumpTime = baseTime * jump / baseJump)           │
│  [Step 7]  GetPositionData (cache[8]; BallSize = 28.8x28.8 px = 0.36m)       │
│  [Step 8]  UpdateTrajectoryFromIntent (TrajectoryUpdate + TrajectoryMath:    │
│            speed = finalV0*0.04, NaN-safe CalculateC, 3-step dynamic         │
│            cooldown, Slow-Mo trigger, spikeContactHeight, Ball.lastAct)      │
│  [Step 9]  UpdateTrajectoryByCollision (Min-penetration Net Top vs Side)     │
│  [Step 10] VelocityIntentSystem (vy = -9.81 px/tick)                         │
│  [Step 11-13] ApplyJumpFrames -> ApplyHorizontalMovement (9m Airborne Serve  │
│               Rule while touchCount==0) -> ApplyVerticalVelocity             │
│  [Step 14] ApplyBallTrajectory (ONLY Position writer for Ball: Swept         │
│            [1337.2, 1374.0] Net Clamp + 2-Stage Parabolic Bounce + 0-Lag Rst)│
│  [Step 15-16] GameRuleEvaluationSystem (Score, Rotation, PostPoint) -> tick++│
└──────────────────────────────────────┬───────────────────────────────────────┘
                                       │ 4772-Byte NativeSimData (#pragma pack(4))
                                       │ • entities[4] x 156B {0:PLAYER, 3:AI, 7:BALL, 6:NET}
                                       │   - +124..+143 (20B Union): BallTraj | CharPresentation(animId, cooldowns)
                                       │   - BALL +100: lastAct | BALL +108: shouldZoomInCamera
                                       │ • matchState (28B @ +640)
                                       │ • rallyState (8B @ +668: slowMo@673, spikeContactHeight@674)
                                       ▼
┌──────────────────────────────────────────────────────────────────────────────┐
│             UNITY DOUBLE-BUFFERED STATE TABLES (SimulationDataTable)         │
│  • ValidateSnapshot() -> Atomic front/back swap -> OnSnapshotCommitted(tick) │
│  • SyncToCharacterStateTable() + RecordUpperLayerInputTrace(snap.tick)       │
└──────────────────────────────────────┬───────────────────────────────────────┘
                                       │ Deterministic [DefaultExecutionOrder]
                                       ▼
┌──────────────────────────────────────────────────────────────────────────────┐
│                 UNITY PRESENTATION MICRO-CONSUMERS (READ-ONLY)               │
│  [-100] SpikeSimulationManager: Two-Layer Pause (Time.timeScale=0), Score    │
│         HUD, Top-Left INPUT TRACE HUD & [INPUT_TRACE] Console telemetry      │
│  [ -50] CharacterAnimationBinder: Reads ONLY GetEntityAnim + Cooldown +      │
│         SlowMo (Animator.speed = 1/6 in slow-mo, 0 on pause)                 │
│  [ -50] CourtLineRenderer: 5440x2720 Arena + 10 2.5D Trapezoid Court Lines   │
│  [   0] CharacterDirectionConsumer (flipX) & NetView (FrontBluePost)         │
│  [+100] SimulationEntityReader: SOLE writer of Transform.position/localScale │
│  [+110] BallShadowView: Ground shadow projection                             │
│  [+200] CameraFollow: Cinemachine 3.1.6 Dual-VCam (4.95m <-> 3.10m slow-mo), │
│         Ball.lastAct -20% Prep Zoom (3.96m vs 4.95m), High-Speed Spike Pan   │
│  [32000] BallFeedbackPresenter: Sim-Unit Ribbon Trail, 48-Dot Attack Serve   │
│          Preview + C++ RAM Tuning, 3x 3-Wave Sonic Impact + 15% Tilt,        │
│          Side-by-Side Spike km/h & m HUD, 8-Channel Polyphonic SFX + BGM     │
└──────────────────────────────────────────────────────────────────────────────┘
```

---

## 2. Non-Negotiable Data-Flow Invariants

1. **Unidirectional Gameplay Authority:** C++ (`core-os-lib/Source/`) owns 100% of positions, trajectories, net/floor collisions, jump gates, action cooldowns, slow-motion ticks, and match scoring. Unity never computes physics or fabricates ball velocities.
2. **Upper-Layer `anim`-Only Blindness for Character Presentation:** `CharacterAnimationBinder` and action button cooldown overlays (`P02ActionButtonBootstrap` / `SpikeInputAdapter`) consume strictly the authoritative `SimCharacterPresentationData` (`animId` + `cooldownRemainMs/DurationMs`) exported by C++, never inferring legality from raw `posY` or `isGrounded`.
3. **Single Transform Writer (`SimulationEntityReader`):** Only `SimulationEntityReader` (`[DefaultExecutionOrder(100)]`) writes authoritative entity `Transform.position` and `Transform.localScale` (camera/arena Z-tilt in `BallFeedbackPresenter` explicitly excludes `ENTITY_BALL`).
4. **Event-Driven Snapshot Consumption:** Presenters react to `SimulationDataTable.OnSnapshotCommitted(ulong tick)` with zero per-frame allocations or `Find`/`GetComponent` lookups in hot loops.
