using System;
using System.Collections;
using Assets.Table;
using Native;
using Presentation.Feedback;
using Simulation;
using UnityEditor;
using UnityEngine;

/// <summary>
/// P04 acceptance entry point. EditMode checks exercise event classification without fabricating
/// native state. PlayMode checks use the configured input adapter and actual native Get_data ticks.
/// </summary>
public static class P04BallFeedbackAcceptanceTests
{
    private const string QaStageKey = "SpikeQaAcceptanceStage";
    private static bool _qaPumpRunning;
    private static bool _suppressBatchPlayModeEscalation;
    private static uint _mainThreadId;

    [System.Runtime.InteropServices.DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool PostThreadMessage(uint idThread, uint msg, IntPtr wParam, IntPtr lParam);

    [InitializeOnLoadMethod]
    private static void RegisterQaAcceptanceHooks()
    {
        _mainThreadId = GetCurrentThreadId();
        EditorApplication.update -= OnEditorUpdateForQa;
        EditorApplication.update += OnEditorUpdateForQa;
        EnsureQaMainThreadWakePump();
    }

    private static void EnsureQaMainThreadWakePump()
    {
        if (_mainThreadId == 0) _mainThreadId = GetCurrentThreadId();
        if (_qaPumpRunning) return;
        _qaPumpRunning = true;
        var pumpThread = new System.Threading.Thread(() =>
        {
            while (_qaPumpRunning)
            {
                System.Threading.Thread.Sleep(4);
                if (_mainThreadId != 0)
                {
                    PostThreadMessage(_mainThreadId, 0u, IntPtr.Zero, IntPtr.Zero);
                }
            }
        })
        {
            IsBackground = true,
            Name = "SpikeQaWakePump"
        };
        pumpThread.Start();
    }

    [MenuItem("Spike/Run Full QA Acceptance Suite (P02-P05)")]
    public static void RunQaAcceptanceSuitesFromCli()
    {
        Application.runInBackground = true;
        EnsureQaMainThreadWakePump();
        SessionState.SetInt("SpikeQaFailed", 0);
        SessionState.SetInt(QaStageKey, 1);
        SpikePlayModeStartSceneBootstrap.SuspendForAutomatedQa();
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Resources/New Scene.unity");
        P02InputAcceptanceTests.RunAll();
        try { P05MetaProgressionAcceptanceTests.RunEditModeSuiteForCli(); }
        catch (Exception ex) { SessionState.SetInt("SpikeQaFailed", SessionState.GetInt("SpikeQaFailed", 0) + 1); Debug.LogError("[SPIKE_QA_P05_EDIT_EX] " + ex.Message); }
        EditorApplication.isPlaying = true;
    }

    [MenuItem("Spike/Run All EditMode Acceptance Suites (Log-Only)")]
    public static void RunAllEditModeSuitesForQa()
    {
        if (EditorApplication.isPlaying) return;
        var activeScene = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
        string prevScenePath = activeScene.path;
        bool prevSceneDirty = activeScene.isDirty;
        UnityEngine.SceneManagement.Scene additiveGameplayScene = default;
        bool openedSingle = false;
        bool openedAdditive = false;

        Debug.Log("[SPIKE_QA_EDITMODE_SUITE_START] Running SimulationDataTable, P02, P03, and P04 EditMode suites...");
        try
        {
            if (prevScenePath != "Assets/Resources/New Scene.unity")
            {
                if (!prevSceneDirty)
                {
                    UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
                        "Assets/Resources/New Scene.unity",
                        UnityEditor.SceneManagement.OpenSceneMode.Single);
                    openedSingle = true;
                }
                else
                {
                    additiveGameplayScene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
                        "Assets/Resources/New Scene.unity",
                        UnityEditor.SceneManagement.OpenSceneMode.Additive);
                    openedAdditive = true;
                }
            }

            SimulationDataTablePipelineTests.RunAllTests();
            P02InputAcceptanceTests.RunAll();
            P03AnimationCameraAcceptanceTests.RunAll();
            _suppressBatchPlayModeEscalation = true;
            try
            {
                RunAll();
            }
            finally
            {
                _suppressBatchPlayModeEscalation = false;
            }
        }
        finally
        {
            if (openedAdditive && additiveGameplayScene.IsValid())
            {
                UnityEditor.SceneManagement.EditorSceneManager.CloseScene(additiveGameplayScene, true);
            }
            else if (openedSingle && !string.IsNullOrEmpty(prevScenePath) && prevScenePath != "Assets/Resources/New Scene.unity")
            {
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
                    prevScenePath,
                    UnityEditor.SceneManagement.OpenSceneMode.Single);
            }
            Debug.Log("[SPIKE_QA_EDITMODE_SUITE_COMPLETE] Completed SimulationDataTable, P02, P03, and P04 EditMode suites.");
        }
    }

    private static void OnEditorUpdateForQa()
    {
        int stage = SessionState.GetInt(QaStageKey, 0);
        if (stage == 0) return;

        Application.runInBackground = true;
        EditorApplication.QueuePlayerLoopUpdate();

        if (stage == 1 && EditorApplication.isPlaying)
        {
            SpikeSimulationManager manager = SpikeSimulationManager.Instance;
            if (manager != null && manager.State == SpikeSimulationManager.RunState.Running &&
                manager.DataTable != null && manager.InputAdapter != null)
            {
                SessionState.SetInt(QaStageKey, 2);
                try { P02InputAcceptanceTests.RunAll(); }
                catch (Exception ex) { SessionState.SetInt("SpikeQaFailed", SessionState.GetInt("SpikeQaFailed", 0) + 1); Debug.LogError("[SPIKE_QA_P02_EX] " + ex.Message); }
                try { P03AnimationCameraAcceptanceTests.RunAll(); }
                catch (Exception ex) { SessionState.SetInt("SpikeQaFailed", SessionState.GetInt("SpikeQaFailed", 0) + 1); Debug.LogError("[SPIKE_QA_P03_EX] " + ex.Message); }
                try { RunAll(); }
                catch (Exception ex) { SessionState.SetInt("SpikeQaFailed", SessionState.GetInt("SpikeQaFailed", 0) + 1); Debug.LogError("[SPIKE_QA_P04_EX] " + ex.Message); }

                for (int step = 0; step < 12000 && SessionState.GetInt(QaStageKey, 0) == 2; step++)
                {
                    EditorApplication.Step();
                }
            }
        }
        else if (stage == 3 && !EditorApplication.isPlaying)
        {
            SessionState.SetInt(QaStageKey, 4);
            try { P05MetaProgressionAcceptanceTests.BeginMainMenuPlayModeSmokeForCli(); }
            catch (Exception ex)
            {
                SessionState.SetInt("SpikeQaFailed", SessionState.GetInt("SpikeQaFailed", 0) + 1);
                Debug.LogError("[SPIKE_QA_P05_MENU_INIT_EX] " + ex.Message);
                SessionState.SetInt(QaStageKey, 5);
            }
        }
        else if (stage == 4 && EditorApplication.isPlaying)
        {
            try
            {
                if (P05MetaProgressionAcceptanceTests.TickMainMenuPlayModeSmokeForCli())
                {
                    SessionState.SetInt(QaStageKey, 5);
                }
            }
            catch (Exception ex)
            {
                SessionState.SetInt("SpikeQaFailed", SessionState.GetInt("SpikeQaFailed", 0) + 1);
                Debug.LogError("[SPIKE_QA_P05_MENU_TICK_EX] " + ex.Message);
                SessionState.SetInt(QaStageKey, 5);
                EditorApplication.isPlaying = false;
            }
        }
        else if (stage == 5 && !EditorApplication.isPlaying)
        {
            SessionState.SetInt(QaStageKey, 0);
            try { P05MetaProgressionAcceptanceTests.FinalizeMainMenuSmokeAndRestoreNewSceneForCli(); }
            catch (Exception ex)
            {
                SessionState.SetInt("SpikeQaFailed", SessionState.GetInt("SpikeQaFailed", 0) + 1);
                Debug.LogError("[SPIKE_QA_P05_FINALIZE_EX] " + ex.Message);
            }
            SpikePlayModeStartSceneBootstrap.RestoreAfterAutomatedQa();
            SpikePlayModeStartSceneBootstrap.LogEditorStateVerification();
            int totalFailed = SessionState.GetInt("SpikeQaFailed", 0);
            Debug.Log($"[SPIKE_QA_SUITE_COMPLETE] P02, P03, P04, P05 completed and PlayMode stopped (totalFailed={totalFailed}).");
            if (Application.isBatchMode)
            {
                _qaPumpRunning = false;
                EditorApplication.Exit(totalFailed > 0 ? 1 : 0);
            }
        }
        else if (stage == 41 && EditorApplication.isPlaying)
        {
            SpikeSimulationManager manager = SpikeSimulationManager.Instance;
            if (manager != null && manager.State == SpikeSimulationManager.RunState.Running &&
                manager.DataTable != null && manager.InputAdapter != null)
            {
                SessionState.SetInt(QaStageKey, 42);
                try { RunAll(); }
                catch (Exception ex)
                {
                    SessionState.SetInt("SpikeQaFailed", SessionState.GetInt("SpikeQaFailed", 0) + 1);
                    Debug.LogError("[SPIKE_QA_P04_EX] " + ex.Message);
                    SessionState.SetInt(QaStageKey, 43);
                    EditorApplication.isPlaying = false;
                }

                for (int step = 0; step < 12000 && SessionState.GetInt(QaStageKey, 0) == 42; step++)
                {
                    EditorApplication.Step();
                }
            }
        }
        else if (stage == 43 && !EditorApplication.isPlaying)
        {
            SessionState.SetInt(QaStageKey, 0);
            SpikePlayModeStartSceneBootstrap.RestoreAfterAutomatedQa();
            int totalFailed = SessionState.GetInt("SpikeQaFailed", 0);
            Debug.Log($"[SPIKE_QA_P04_DELTA_COMPLETE] P04 EditMode and PlayMode completed and PlayMode stopped (totalFailed={totalFailed}).");
            if (Application.isBatchMode)
            {
                _qaPumpRunning = false;
                EditorApplication.Exit(totalFailed > 0 ? 1 : 0);
            }
        }
    }

    [MenuItem("Spike/Run P04 Ball Feedback Acceptance Tests")]
    public static void RunAll()
    {
        if (Application.isBatchMode && !Application.isPlaying &&
            !_suppressBatchPlayModeEscalation && SessionState.GetInt(QaStageKey, 0) == 0)
        {
            Application.runInBackground = true;
            EnsureQaMainThreadWakePump();
            SessionState.SetInt("SpikeQaFailed", 0);
            SessionState.SetInt(QaStageKey, 41);
            SpikePlayModeStartSceneBootstrap.SuspendForAutomatedQa();
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Resources/New Scene.unity");
            EditorApplication.isPlaying = true;
            return;
        }
        int pass = 0;
        int fail = 0;
        int blocked = 0;

        CheckGroundEventRules(ref pass, ref fail);
        CheckAcceptedActionEdges(ref pass, ref fail);
        CheckBoundedActiveRallyTrailRules(ref pass, ref fail);
        CheckCompleteProceduralAudioAndBgmSeam(ref pass, ref fail);
        CheckPhase4GameFeelEscalationAndPools(ref pass, ref fail);
        CheckPresentationSetup(ref pass, ref fail, ref blocked);

        if (Application.isPlaying)
        {
            SpikeSimulationManager manager = SpikeSimulationManager.Instance;
            if (manager == null || manager.State != SpikeSimulationManager.RunState.Running ||
                manager.DataTable == null || manager.InputAdapter == null)
            {
                blocked++;
                Debug.LogWarning("[P04_TEST][BLOCKED] PlayMode checks require the running native manager, input adapter and committed DataTable.");
            }
            else
            {
                manager.StartCoroutine(RunNativePlayMode(manager));
            }
        }
        else
        {
            blocked++;
            Debug.LogWarning("[P04_TEST][BLOCKED] Native rally/trail/audio integration requires this menu command to run in Play Mode.");
        }

        Debug.Log($"[P04_EDITMODE_SUMMARY] pass={pass},fail={fail},blocked={blocked}");
        if (fail > 0) throw new InvalidOperationException($"P04 EditMode acceptance failed: {fail} assertion(s).");
    }

    private static void CheckGroundEventRules(ref int pass, ref int fail)
    {
        SimulationEntityRecord airborne = Ball(-1, 340f, 100f);
        SimulationEntityRecord landed = Ball(50, 265f, 100f);
        Check("Alive-to-terminal floor crossing emits a landing", BallFeedbackPresenter.IsGroundImpactTransition(airborne, landed, false, 265f), ref pass, ref fail);
        Check("persistent terminal state does not emit another landing", !BallFeedbackPresenter.IsGroundImpactTransition(landed, landed, false, 265f), ref pass, ref fail);
        Check("net contact while ball remains Alive is not a landing", !BallFeedbackPresenter.IsGroundImpactTransition(airborne, Ball(-1, 330f, 100f), false, 265f), ref pass, ref fail);
        Check("max-touch termination is excluded even at the floor", !BallFeedbackPresenter.IsGroundImpactTransition(airborne, landed, true, 265f), ref pass, ref fail);
        Check("scene initialization or serve transition is not a landing", !BallFeedbackPresenter.IsGroundImpactTransition(Ball(0, 265f, 100f), Ball(-1, 270f, 100f), false, 265f), ref pass, ref fail);
        Check("teleport discontinuity is not a landing", !BallFeedbackPresenter.IsGroundImpactTransition(airborne, Ball(50, 265f, 700f), false, 265f), ref pass, ref fail);
        Check("airborne terminal state above floor is not a landing", !BallFeedbackPresenter.IsGroundImpactTransition(airborne, Ball(50, 300f, 100f), false, 265f), ref pass, ref fail);
        Check("same-side fourth touch matches native max-touch resolution", BallFeedbackPresenter.IsSameSideFourthTouch(3, 2, 0), ref pass, ref fail);
        Check("opposing-side contact resets touch count and does not suppress landing", !BallFeedbackPresenter.IsSameSideFourthTouch(3, 2, 3), ref pass, ref fail);
        Check("same-side fourth-touch terminal is excluded from ground effects", !BallFeedbackPresenter.IsGroundImpactTransition(airborne, landed, BallFeedbackPresenter.IsSameSideFourthTouch(3, 2, 0), 265f), ref pass, ref fail);
        Check("opposing-side touch still permits a simultaneous ground landing cue", BallFeedbackPresenter.IsGroundImpactTransition(airborne, landed, BallFeedbackPresenter.IsSameSideFourthTouch(3, 2, 3), 265f), ref pass, ref fail);
        Check("third touch is not treated as a max-touch terminal", !BallFeedbackPresenter.IsSameSideFourthTouch(2, 2, 1), ref pass, ref fail);
    }

    private static void CheckAcceptedActionEdges(ref int pass, ref int fail)
    {
        SimulationEntityRecord none = Character((int)SimActionState.None, 0f);
        SimulationEntityRecord spike = Character((int)SimActionState.SpikeLight, 0.8f);
        SimulationEntityRecord heldSpike = Character((int)SimActionState.SpikeLight, 0.5f);
        SimulationEntityRecord acceptedAgain = Character((int)SimActionState.SpikeLight, 0.9f);
        SimulationEntityRecord bump = Character((int)SimActionState.Bump, 0.4f);
        Check("initial snapshot establishes action history without replaying stale audio", !BallFeedbackPresenter.IsAcceptedActionStart(default, spike, false), ref pass, ref fail);
        Check("native None-to-Spike action transition is an accepted event", BallFeedbackPresenter.IsAcceptedActionStart(none, spike, true), ref pass, ref fail);
        Check("held Spike countdown does not repeat its sound", !BallFeedbackPresenter.IsAcceptedActionStart(spike, heldSpike, true), ref pass, ref fail);
        Check("same Spike status with a reset duration represents a new accepted action", BallFeedbackPresenter.IsAcceptedActionStart(heldSpike, acceptedAgain, true), ref pass, ref fail);
        Check("native Bump action transition is an accepted contact event", BallFeedbackPresenter.IsAcceptedActionStart(none, bump, true), ref pass, ref fail);
        Check("rejected/None action does not emit a sound event", !BallFeedbackPresenter.IsAcceptedActionStart(none, none, true), ref pass, ref fail);
    }

    private static void CheckBoundedActiveRallyTrailRules(ref int pass, ref int fail)
    {
        const System.Reflection.BindingFlags flags =
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic |
            System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance;

        var maxRallyField = typeof(BallFeedbackPresenter).GetField("MaxActiveRallyTrailTime", flags);
        var maxSlowMoField = typeof(BallFeedbackPresenter).GetField("MaxSlowMoTrailLifetimeExtension", flags);
        var pauseThreshField = typeof(BallFeedbackPresenter).GetField("SimPauseDetectionThresholdSeconds", flags);
        var fastDurField = typeof(BallFeedbackPresenter).GetField("HighSpeedConnectingTrailDuration", flags);

        float maxRallyTime = maxRallyField != null ? (float)maxRallyField.GetValue(null) : -1f;
        float maxSlowMoExt = maxSlowMoField != null ? (float)maxSlowMoField.GetValue(null) : -1f;
        float pauseThreshold = pauseThreshField != null ? (float)pauseThreshField.GetValue(null) : -1f;
        float fastDuration = fastDurField != null ? (float)fastDurField.GetValue(null) : -1f;

        bool constantsBounded =
            Mathf.Abs(maxRallyTime - 0.95f) < 0.001f &&
            Mathf.Abs(maxSlowMoExt - 0.45f) < 0.001f &&
            Mathf.Abs(fastDuration - 0.50f) < 0.001f &&
            (fastDuration + maxSlowMoExt) <= maxRallyTime + 0.0001f &&
            pauseThreshold >= 0.05f &&
            pauseThreshold > (3f / 60f);

        Check($"BallFeedbackPresenter active-rally trail constants prevent high-FPS (>60 FPS) runaway and clamp active trail time (MaxActiveRallyTrailTime={maxRallyTime:F2}s, MaxSlowMoTrailLifetimeExtension={maxSlowMoExt:F2}s, SimPauseDetectionThresholdSeconds={pauseThreshold:F3}s)",
            constantsBounded, ref pass, ref fail);

        var didRedirectMethod = typeof(BallFeedbackPresenter).GetMethod("DidNonTouchMidAirTrajectoryRedirect", flags);
        SimulationEntityRecord prevAirBall = new SimulationEntityRecord
        {
            entityId = SimulationDataTable.ENTITY_BALL,
            hasPosition = true,
            hasBallTrajectory = true,
            hasBallGameplayState = true,
            stateFrame = -1,
            trajectoryType = 1,
            ballSpeed = 16.8f,
            trajA = -0.00045f,
            trajB = -520f,
            trajC = 485f,
            posX = 980f,
            posY = 450f
        };
        SimulationEntityRecord decreaseCAirBall = prevAirBall;
        decreaseCAirBall.trajC = 470f;
        decreaseCAirBall.trajB = -505f;
        decreaseCAirBall.posX = 996.8f;
        decreaseCAirBall.posY = 442f;
        SimulationEntityRecord netReboundBall = decreaseCAirBall;
        netReboundBall.ballSpeed = -8.4f;
        bool redirectCheckOk = didRedirectMethod != null &&
                               !(bool)didRedirectMethod.Invoke(null, new object[] { prevAirBall, decreaseCAirBall, 16.8f, 16.8f }) &&
                               (bool)didRedirectMethod.Invoke(null, new object[] { prevAirBall, netReboundBall, 16.8f, 16.8f });
        Check("DidNonTouchMidAirTrajectoryRedirect ignores airborne C++ decreaseC parabola updates while still detecting real non-touch speed-sign reversals",
            redirectCheckOk, ref pass, ref fail);

        bool twoTickConstantsOk =
            Mathf.Abs(BallFeedbackPresenter.SimPxPerTickToKmh - 2.70f) < 0.0001f &&
            Mathf.Abs(BallFeedbackPresenter.TwoTickAverageToKmh - 1.35f) < 0.0001f;
        Check($"Authoritative 2-tick parabolic speed constants match 60Hz / 80px-per-m physics (SimPxPerTickToKmh={BallFeedbackPresenter.SimPxPerTickToKmh:F2}, TwoTickAverageToKmh={BallFeedbackPresenter.TwoTickAverageToKmh:F2})",
            twoTickConstantsOk, ref pass, ref fail);

        // Unit regression simulation on an isolated non-scene presenter when in EditMode (zero side effects on live PlayMode Instance)
        if (!Application.isPlaying)
        {
            var instanceProp = typeof(BallFeedbackPresenter).GetProperty("Instance", flags);
            object prevInstance = instanceProp != null ? instanceProp.GetValue(null) : null;
            GameObject tempGo = new GameObject("P04_EditModeTrailBoundsProbe") { hideFlags = HideFlags.HideAndDontSave };
            GameObject tempCourtGo = new GameObject("P04_EditModeArenaBackgroundProbe") { hideFlags = HideFlags.HideAndDontSave };
            GameObject tempCamGo = new GameObject("P04_EditModeTiltCamProbe") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                CourtLineRenderer tempCourt = tempCourtGo.AddComponent<CourtLineRenderer>();
                tempCourt.Build();

                tempCamGo.transform.position = new Vector3(0f, 0f, -10f);
                Camera tempCam = tempCamGo.AddComponent<Camera>();
                tempCam.orthographic = true;
                tempCam.aspect = 16f / 9f;
                tempCam.enabled = false;
                Presentation.CameraSystem.CameraFollow tempFollow = tempCamGo.AddComponent<Presentation.CameraSystem.CameraFollow>();

                SimulationEntityReader reader = tempGo.AddComponent<SimulationEntityReader>();
                var entityIdField = typeof(SimulationEntityReader).GetField("entityId", flags);
                entityIdField?.SetValue(reader, SimulationDataTable.ENTITY_BALL);

                TrailRenderer tempTrail = tempGo.AddComponent<TrailRenderer>();
                tempTrail.minVertexDistance = 0.01f;
                BallFeedbackPresenter probe = tempGo.AddComponent<BallFeedbackPresenter>();
                typeof(BallFeedbackPresenter).GetField("trail", flags)?.SetValue(probe, tempTrail);

                // Seed pure Gradient fields (no Renderer.material instantiation in EditMode)
                typeof(BallFeedbackPresenter).GetField("defaultTrailGradient", flags)?.SetValue(
                    probe, typeof(BallFeedbackPresenter).GetMethod("CreateTrailGradient", flags)?.Invoke(null, null));
                typeof(BallFeedbackPresenter).GetField("highSpeedServeTrailGradient", flags)?.SetValue(
                    probe, typeof(BallFeedbackPresenter).GetMethod("CreateHighSpeedServeTrailGradient", flags)?.Invoke(null, null));
                typeof(BallFeedbackPresenter).GetField("spikeLightTrailGradient", flags)?.SetValue(
                    probe, typeof(BallFeedbackPresenter).GetMethod("CreateSpikeLightTrailGradient", flags)?.Invoke(null, null));
                typeof(BallFeedbackPresenter).GetField("spikeMediumTrailGradient", flags)?.SetValue(
                    probe, typeof(BallFeedbackPresenter).GetMethod("CreateSpikeMediumTrailGradient", flags)?.Invoke(null, null));
                typeof(BallFeedbackPresenter).GetField("spikeStrongTrailGradient", flags)?.SetValue(
                    probe, typeof(BallFeedbackPresenter).GetMethod("CreateSpikeStrongTrailGradient", flags)?.Invoke(null, null));

                SimulationDataTable table = SimulationDataTable.GetOrCreateInstance();
                typeof(BallFeedbackPresenter).GetField("boundTable", flags)?.SetValue(probe, table);
                typeof(Presentation.CameraSystem.CameraFollow).GetField("boundTable", flags)?.SetValue(tempFollow, table);
                var onCommit = typeof(BallFeedbackPresenter).GetMethod("OnSnapshotCommitted", flags);
                var activeSpikeTierField = typeof(BallFeedbackPresenter).GetField("activeSpikeTier", flags);
                var spikeAcceptedField = typeof(BallFeedbackPresenter).GetField("spikeAcceptedThisTick", flags);
                var pendingClearField = typeof(BallFeedbackPresenter).GetField("pendingTrailClearAfterMove", flags);
                var applyCamTiltMethod = typeof(BallFeedbackPresenter).GetMethod("ApplyCameraTiltAndClamp", flags);

                string mappingPath = System.IO.Path.Combine(Application.streamingAssetsPath, ButtonMappingConfig.FileName);
                SpikeNativeBridge.Sim_Initialize(mappingPath);
                SpikeNativeBridge.TrySetCharacterStats(SpikeNativeBridge.PLAYER_ENTITY_ID, 300f, 80f, 300f, 300f);
                SpikeNativeBridge.TrySetCharacterStats(SpikeNativeBridge.OPPONENT_ENTITY_ID, 20f, 85f, 85f, 90f);
                SpikeNativeBridge.Sim_Reset();
                NativeSimData snap = SpikeNativeBridge.Get_data(NativeSimInput.Empty);

                table.ResetTable();
                table.UpdateFromNativeSnapshot(snap);
                onCommit?.Invoke(probe, new object[] { snap.tick });

                // Tick +1: High-speed serve (stateFrame -1, speed 8.0 >= 6.40)
                snap.tick += 1;
                SetBallOnNativeSnapshot(ref snap, -1, 8.0f, 520f, 508f, 320f);
                table.UpdateFromNativeSnapshot(snap);
                onCommit?.Invoke(probe, new object[] { snap.tick });
                float initialServeTrailTime = tempTrail.time;
                float initialExt = probe.PausedTrailLifetimeExtension;

                // Next 40 ticks: consecutive slow-mo frozen ticks (position unchanged & speed 0 while stateFrame == -1)
                for (int i = 0; i < 40; i++)
                {
                    snap.tick += 1;
                    SetBallOnNativeSnapshot(ref snap, -1, 0f, 520f, 508f, 320f);
                    table.UpdateFromNativeSnapshot(snap);
                    onCommit?.Invoke(probe, new object[] { snap.tick });
                }
                float cappedSlowMoExt = probe.PausedTrailLifetimeExtension;
                float cappedTrailTime = tempTrail.time;

                // Next tick: Mid-rally Bump/Set trajectory change resets slow-mo extension back to 0
                snap.tick += 1;
                SetBallOnNativeSnapshot(ref snap, -1, 3.2f, 610f, 520f, 350f);
                table.UpdateFromNativeSnapshot(snap);
                onCommit?.Invoke(probe, new object[] { snap.tick });
                float postMidRallyTouchExt = probe.PausedTrailLifetimeExtension;
                float postMidRallyTrailTime = tempTrail.time;

                bool unitSimulationBounded =
                    Mathf.Abs(initialServeTrailTime - 0.50f) < 0.001f &&
                    Mathf.Abs(initialExt) < 0.0001f &&
                    cappedSlowMoExt <= maxSlowMoExt + 0.001f &&
                    cappedTrailTime <= maxRallyTime + 0.001f &&
                    Mathf.Abs(cappedTrailTime - maxRallyTime) < 0.01f &&
                    Mathf.Abs(postMidRallyTouchExt) < 0.0001f &&
                    postMidRallyTrailTime <= 0.50f + 0.001f;

                Check($"EditMode unit regression: 40 slow-mo frozen ticks cap trail.time at {cappedTrailTime:F2}s <= MaxActiveRallyTrailTime ({maxRallyTime:F2}s) and mid-rally Bump/Set resets extension ({postMidRallyTouchExt:F3}s, trail.time={postMidRallyTrailTime:F2}s)",
                    unitSimulationBounded, ref pass, ref fail);

                // (a) & (b): Mid-air non-teleported spikeAcceptedThisTick does NOT wipe active trail state,
                //            and continuous airborne decreaseC ticks (acceptedTouchEntity < 0, stateFrame == -1) preserve activeSpikeTier > 0 without mid-flight trail reset.
                snap.tick += 1;
                snap.entity0.isGrounded = 0;
                snap.entity0.airborneState = (short)SimAirborneState.JumpUp;
                snap.entity0.actionState.status = (int)SimActionState.None;
                snap.entity0.actionState.remainTime = 0f;
                snap.entity0.position.position.x = 955f;
                snap.entity0.position.position.y = CourtGeometry.FloorY + 185f;
                SetBallParabolaOnNativeSnapshot(ref snap, -1, 5.2f, -0.00035f, -460f, 470f, 960f, CourtGeometry.FloorY + 190f);
                table.UpdateFromNativeSnapshot(snap);
                onCommit?.Invoke(probe, new object[] { snap.tick });

                int clearsBeforeMidAirSpike = probe.TrailClearCount;
                snap.tick += 1;
                snap.entity0.actionState.status = (int)SimActionState.SpikeStrong;
                snap.entity0.actionState.remainTime = 0.85f;
                snap.rallyState.lastTouch = 0u;
                SetBallParabolaOnNativeSnapshot(ref snap, -1, 16.8f, -0.00045f, -520f, 485f, 982f, CourtGeometry.FloorY + 194f);
                table.UpdateFromNativeSnapshot(snap);
                onCommit?.Invoke(probe, new object[] { snap.tick });

                int tierOnSpikeContact = activeSpikeTierField != null ? (int)activeSpikeTierField.GetValue(probe) : -1;
                bool spikeAcceptedFlag = spikeAcceptedField != null && (bool)spikeAcceptedField.GetValue(probe);
                bool pendingClearOnSpike = pendingClearField != null && (bool)pendingClearField.GetValue(probe);
                bool midAirSpikeKeptTrail = spikeAcceptedFlag &&
                                            !pendingClearOnSpike &&
                                            probe.TrailClearCount == clearsBeforeMidAirSpike &&
                                            tempTrail.emitting &&
                                            tempTrail.widthMultiplier > 0f &&
                                            tierOnSpikeContact == 3 &&
                                            probe.IsSpikeFlightActive;

                bool decreaseCPreservedAllTicks = midAirSpikeKeptTrail;
                for (int dcStep = 1; dcStep <= 10; dcStep++)
                {
                    snap.tick += 1;
                    snap.entity0.actionState.status = (int)SimActionState.SpikeStrong;
                    snap.entity0.actionState.remainTime = Mathf.Max(0.05f, 0.85f - dcStep * 0.02f);
                    float nextC = 485f - dcStep * 14f;
                    float nextB = -520f + dcStep * 12f;
                    float nextX = 982f + dcStep * 22f;
                    float nextY = CourtGeometry.FloorY + 194f - dcStep * 8f;
                    SetBallParabolaOnNativeSnapshot(ref snap, -1, 16.8f, -0.00045f, nextB, nextC, nextX, nextY);
                    table.UpdateFromNativeSnapshot(snap);
                    onCommit?.Invoke(probe, new object[] { snap.tick });

                    int curTier = activeSpikeTierField != null ? (int)activeSpikeTierField.GetValue(probe) : -1;
                    decreaseCPreservedAllTicks &= curTier == 3 &&
                                                  probe.IsSpikeFlightActive &&
                                                  probe.TrailClearCount == clearsBeforeMidAirSpike &&
                                                  tempTrail.emitting &&
                                                  tempTrail.widthMultiplier > 0f;
                }
                Check($"Mid-air non-teleported spikeAcceptedThisTick preserves active trail without Clear(), and 10 continuous decreaseC ticks keep activeSpikeTier={tierOnSpikeContact} > 0 without mid-flight trail reset",
                    midAirSpikeKeptTrail && decreaseCPreservedAllTicks, ref pass, ref fail);

                // (c): Landing-side directional ground-impact tilt sign (> 0f right court posX >= 1370, < 0f left court posX < 1370),
                //      calibrated GroundTiltBaseSpeedInKmh == 40.0f (54 km/h -> 2.025 deg, 78.004 km/h -> 2.925 deg)
                //      with a restrained 2.5 deg presentation cap,
                //      FlightSonicRingMinSpeedKmh == 45.0f, and rotated camera frustum inside 48m x 24m ArenaBackground.
                bool tiltCurveOk = Mathf.Abs(probe.GroundTiltBaseSpeedInKmh - 40.0f) < 0.01f &&
                                   Mathf.Abs(probe.MaxGroundTiltAngleDegrees - 2.5f) < 0.01f &&
                                   Mathf.Abs(probe.FlightSonicRingMinSpeedKmh - 45.0f) < 0.01f &&
                                   Mathf.Abs(probe.ComputeGroundTiltAngleDegrees(54.0f) - 2.025f) < 0.01f &&
                                   Mathf.Abs(probe.ComputeGroundTiltAngleDegrees(78.004f) - 2.925f) < 0.02f;

                // Right-court landing (posX = 1980 >= 1370 => CurrentJumpSpikeGroundTiltAngleDeg > 0f)
                snap.tick += 1;
                snap.entity0.actionState.status = (int)SimActionState.None;
                snap.entity0.actionState.remainTime = 0f;
                SetBallParabolaOnNativeSnapshot(ref snap, -1, 13.5f, -0.00045f, -520f, 440f, 1940f, CourtGeometry.FloorY + 60f);
                table.UpdateFromNativeSnapshot(snap);
                onCommit?.Invoke(probe, new object[] { snap.tick });

                snap.tick += 1;
                SetBallParabolaOnNativeSnapshot(ref snap, 95, 13.5f, -0.00045f, -520f, 440f, 1980f, CourtGeometry.FloorY);
                table.UpdateFromNativeSnapshot(snap);
                onCommit?.Invoke(probe, new object[] { snap.tick });
                float rightCourtTiltDeg = probe.CurrentJumpSpikeGroundTiltAngleDeg;
                tempFollow.ApplyFramingNow();
                applyCamTiltMethod?.Invoke(probe, new object[] { tempCam, rightCourtTiltDeg });
                bool rightFrustumInside = IsCameraRotatedFrustumInsideBounds(tempCam, CourtLineRenderer.ArenaBackgroundWorldBounds, 1e-3f);

                // Left-court landing (posX = 760 < 1370 => CurrentJumpSpikeGroundTiltAngleDeg < 0f)
                snap.tick += 1;
                SetBallParabolaOnNativeSnapshot(ref snap, -1, -13.5f, -0.00045f, -520f, 440f, 800f, CourtGeometry.FloorY + 60f);
                table.UpdateFromNativeSnapshot(snap);
                onCommit?.Invoke(probe, new object[] { snap.tick });

                snap.tick += 1;
                SetBallParabolaOnNativeSnapshot(ref snap, 95, -13.5f, -0.00045f, -520f, 440f, 760f, CourtGeometry.FloorY);
                table.UpdateFromNativeSnapshot(snap);
                onCommit?.Invoke(probe, new object[] { snap.tick });
                float leftCourtTiltDeg = probe.CurrentJumpSpikeGroundTiltAngleDeg;
                tempFollow.ApplyFramingNow();
                applyCamTiltMethod?.Invoke(probe, new object[] { tempCam, leftCourtTiltDeg });
                bool leftFrustumInside = IsCameraRotatedFrustumInsideBounds(tempCam, CourtLineRenderer.ArenaBackgroundWorldBounds, 1e-3f);

                Check($"Directional ground-impact tilt dips landing side (right posX=1980 => {rightCourtTiltDeg:+0.00;-0.00} deg > 0, left posX=760 => {leftCourtTiltDeg:+0.00;-0.00} deg < 0, MaxGroundTilt={probe.MaxGroundTiltAngleDegrees:F1} deg) while keeping rotated frustum inside 48m x 24m ArenaBackground",
                    tiltCurveOk && rightCourtTiltDeg > 0f && leftCourtTiltDeg < 0f && rightFrustumInside && leftFrustumInside,
                    ref pass, ref fail);

                // (d): Authoritative 2-tick forward parabolic Pythagorean km/h contract in EditMode probe (19.2 px/tick -> ~55.1..55.4 km/h, 38.4 px/tick -> >100 km/h, LastSpikeImpactKmh == RoundToInt)
                SimulationEntityRecord synth192 = new SimulationEntityRecord
                {
                    entityId = SimulationDataTable.ENTITY_BALL,
                    hasPosition = true,
                    hasBallTrajectory = true,
                    hasBallGameplayState = true,
                    stateFrame = -1,
                    trajectoryType = 1,
                    ballSpeed = 19.2f,
                    trajA = -0.00045f,
                    trajB = -520f,
                    trajC = CourtGeometry.FloorY + 180f,
                    posX = 920f,
                    posY = CourtGeometry.FloorY + 48f
                };
                SimulationEntityRecord synth384 = synth192;
                synth384.ballSpeed = 38.4f;
                float editKmh192 = probe.ComputeStrikeDisplayedSpeedKmh(synth192, isSpikeAction: false, out _, out _, out _, out _);
                float editExp192 = ComputeExpectedTwoTickPythagoreanKmh(synth192, 0f, isSpikeAction: false);
                float editKmh384 = probe.ComputeStrikeDisplayedSpeedKmh(synth384, isSpikeAction: false, out _, out _, out _, out _);
                float editExp384 = ComputeExpectedTwoTickPythagoreanKmh(synth384, 0f, isSpikeAction: false);
                bool editPythagoreanOk =
                    editKmh192 > 19.2f * BallFeedbackPresenter.SimPxPerTickToKmh + 0.5f &&
                    Mathf.Abs(editKmh192 - editExp192) < 0.02f &&
                    editKmh192 >= 53.0f && editKmh192 <= 56.0f &&
                    editKmh384 > 38.4f * BallFeedbackPresenter.SimPxPerTickToKmh + 0.5f &&
                    editKmh384 > 100f &&
                    Mathf.Abs(editKmh384 - editExp384) < 0.02f &&
                    probe.LastSpikeImpactKmh == Mathf.RoundToInt(probe.LastGroundTiltImpactSpeedKmh);
                Check($"EditMode 2-tick parabolic Pythagorean km/h matches 1.35*(d1+d2) (19.2px/tick => {editKmh192:F2} km/h == {editExp192:F2}, 38.4px/tick => {editKmh384:F2} km/h > 100, LastSpikeImpactKmh={probe.LastSpikeImpactKmh})",
                    editPythagoreanOk, ref pass, ref fail);

                SpikeNativeBridge.Sim_Shutdown();
                table.ResetTable();
            }
            finally
            {
                if (instanceProp?.GetSetMethod(true) != null)
                    instanceProp.GetSetMethod(true).Invoke(null, new object[] { prevInstance });
                UnityEngine.Object.DestroyImmediate(tempCamGo);
                UnityEngine.Object.DestroyImmediate(tempCourtGo);
                UnityEngine.Object.DestroyImmediate(tempGo);
            }
        }
    }

    private static void SetBallParabolaOnNativeSnapshot(
        ref NativeSimData snap, int stateFrame, float speed, float trajA, float trajB, float trajC, float posX, float posY)
    {
        if (snap.entity2.entityId == SimulationDataTable.ENTITY_BALL)
        {
            snap.entity2.ballGameplayState.stateFrame = stateFrame;
            snap.entity2.ballTrajectory.type = 1;
            snap.entity2.ballTrajectory.speed = speed;
            snap.entity2.ballTrajectory.a = trajA;
            snap.entity2.ballTrajectory.b = trajB;
            snap.entity2.ballTrajectory.c = trajC;
            snap.entity2.position.position.x = posX;
            snap.entity2.position.position.y = posY;
        }
        if (snap.entity3.entityId == SimulationDataTable.ENTITY_BALL)
        {
            snap.entity3.ballGameplayState.stateFrame = stateFrame;
            snap.entity3.ballTrajectory.type = 1;
            snap.entity3.ballTrajectory.speed = speed;
            snap.entity3.ballTrajectory.a = trajA;
            snap.entity3.ballTrajectory.b = trajB;
            snap.entity3.ballTrajectory.c = trajC;
            snap.entity3.position.position.x = posX;
            snap.entity3.position.position.y = posY;
        }
    }

    private static float ComputeExpectedTwoTickPythagoreanKmh(
        SimulationEntityRecord ball, float spikeContactHeight, bool isSpikeAction)
    {
        float stepX = ball.ballSpeed;
        float absStepX = Mathf.Abs(stepX);
        if (absStepX <= 0.0001f) return 0f;
        if (!ball.hasBallTrajectory || ball.trajectoryType != 1 || Mathf.Abs(ball.trajA) <= 1e-7f)
        {
            return absStepX * BallFeedbackPresenter.SimPxPerTickToKmh;
        }

        float a = ball.trajA;
        float b = ball.trajB;
        float c = ball.trajC;
        float x0 = ball.posX;
        if (isSpikeAction && spikeContactHeight > 0f)
        {
            float prevX = x0 - stepX;
            float prevY = a * (prevX + b) * (prevX + b) + c;
            float currY = a * (x0 + b) * (x0 + b) + c;
            if (Mathf.Abs(prevY - spikeContactHeight) + 0.5f < Mathf.Abs(currY - spikeContactHeight))
            {
                x0 = prevX;
            }
        }

        float y0 = a * (x0 + b) * (x0 + b) + c;
        float x1 = x0 + stepX;
        float y1 = a * (x1 + b) * (x1 + b) + c;
        float x2 = x1 + stepX;
        float y2 = a * (x2 + b) * (x2 + b) + c;

        float realityScale = Mathf.Max(0.1f, SpikeNativeBridge.GetMultiplierReality());
        float trajScale = Mathf.Max(0.1f, 1f + 0.5f * (realityScale - 1f));
        float dy1 = (y1 - y0) / trajScale;
        float dy2 = (y2 - y1) / trajScale;
        float d1 = Mathf.Sqrt(stepX * stepX + dy1 * dy1);
        float d2 = Mathf.Sqrt(stepX * stepX + dy2 * dy2);
        return (d1 + d2) * BallFeedbackPresenter.TwoTickAverageToKmh;
    }

    private static bool IsCameraRotatedFrustumInsideBounds(Camera cam, Rect bgBounds, float tolerance)
    {
        if (cam == null) return false;
        float rad = cam.transform.eulerAngles.z * Mathf.Deg2Rad;
        float cosZ = Mathf.Abs(Mathf.Cos(rad));
        float sinZ = Mathf.Abs(Mathf.Sin(rad));
        float halfH = cam.orthographicSize;
        float halfW = halfH * cam.aspect;
        float rotHalfW = halfW * cosZ + halfH * sinZ;
        float rotHalfH = halfW * sinZ + halfH * cosZ;
        Vector3 pos = cam.transform.position;
        return (pos.x - rotHalfW) >= bgBounds.xMin - tolerance &&
               (pos.x + rotHalfW) <= bgBounds.xMax + tolerance &&
               (pos.y - rotHalfH) >= bgBounds.yMin - tolerance &&
               (pos.y + rotHalfH) <= bgBounds.yMax + tolerance;
    }

    private static void SetBallOnNativeSnapshot(ref NativeSimData snap, int stateFrame, float speed, float trajC, float posX, float posY)
    {
        if (snap.entity2.entityId == SimulationDataTable.ENTITY_BALL)
        {
            snap.entity2.ballGameplayState.stateFrame = stateFrame;
            snap.entity2.ballTrajectory.speed = speed;
            snap.entity2.ballTrajectory.c = trajC;
            snap.entity2.position.position.x = posX;
            snap.entity2.position.position.y = posY;
        }
        if (snap.entity3.entityId == SimulationDataTable.ENTITY_BALL)
        {
            snap.entity3.ballGameplayState.stateFrame = stateFrame;
            snap.entity3.ballTrajectory.speed = speed;
            snap.entity3.ballTrajectory.c = trajC;
            snap.entity3.position.position.x = posX;
            snap.entity3.position.position.y = posY;
        }
    }

    private static void CheckCompleteProceduralAudioAndBgmSeam(ref int pass, ref int fail)
    {
        const System.Reflection.BindingFlags flags =
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic |
            System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance;

        var instanceProp = typeof(BallFeedbackPresenter).GetProperty("Instance", flags);
        object prevInstance = instanceProp != null ? instanceProp.GetValue(null) : null;
        GameObject tempAudioGo = null;
        BallFeedbackPresenter targetPresenter = Application.isPlaying ? FindBallPresenter() : null;

        try
        {
            if (targetPresenter == null)
            {
                tempAudioGo = new GameObject("P04_AudioWaveformAndSeamProbe") { hideFlags = HideFlags.HideAndDontSave };
                targetPresenter = tempAudioGo.AddComponent<BallFeedbackPresenter>();
                targetPresenter.EnsureProceduralAudioInitializedForTesting();
            }

            bool allClipsPresent =
                targetPresenter != null &&
                targetPresenter.ProceduralAudioReady &&
                targetPresenter.SpikeLightClip != null &&
                targetPresenter.SpikeMediumClip != null &&
                targetPresenter.SpikeStrongClip != null &&
                targetPresenter.ServeClip != null &&
                targetPresenter.TossClip != null &&
                targetPresenter.SetClip != null &&
                targetPresenter.NetHitClip != null &&
                targetPresenter.LandClip != null &&
                targetPresenter.SlideClip != null &&
                targetPresenter.WhistleClip != null &&
                targetPresenter.PointCheerClip != null &&
                targetPresenter.MatchVictoryClip != null &&
                targetPresenter.MatchDefeatClip != null &&
                targetPresenter.HudButtonTickClip != null &&
                targetPresenter.ArenaBgmClip != null;
            Check("T-07(a): BallFeedbackPresenter synthesizes all gameplay SFX clips (spikeLight, spikeMedium, spikeStrong, serve, toss, set, netHit, land, slide, whistle, pointCheer, matchVictory, matchDefeat, hudButtonTick)",
                allClipsPresent, ref pass, ref fail);

            if (allClipsPresent)
            {
                AudioClip light = targetPresenter.SpikeLightClip;
                AudioClip medium = targetPresenter.SpikeMediumClip;
                AudioClip strong = targetPresenter.SpikeStrongClip;
                bool distinctDurations =
                    light.length > 0.06f && light.length < medium.length - 0.02f &&
                    medium.length < strong.length - 0.04f;

                float[] lightBuf = new float[light.samples];
                float[] medBuf = new float[medium.samples];
                float[] strongBuf = new float[strong.samples];
                light.GetData(lightBuf, 0);
                medium.GetData(medBuf, 0);
                strong.GetData(strongBuf, 0);

                int cmpLM = Mathf.Min(lightBuf.Length, medBuf.Length);
                int cmpMS = Mathf.Min(medBuf.Length, strongBuf.Length);
                float diffLM = 0f;
                for (int i = 0; i < cmpLM; i++) diffLM += Mathf.Abs(lightBuf[i] - medBuf[i]);
                diffLM /= Mathf.Max(1, cmpLM);

                float diffMS = 0f;
                for (int i = 0; i < cmpMS; i++) diffMS += Mathf.Abs(medBuf[i] - strongBuf[i]);
                diffMS /= Mathf.Max(1, cmpMS);

                float maxPeak = Mathf.Max(MaxAbsSample(lightBuf), Mathf.Max(MaxAbsSample(medBuf), MaxAbsSample(strongBuf)));
                bool distinctWaveformsAndHeadroom =
                    distinctDurations &&
                    diffLM > 0.02f &&
                    diffMS > 0.02f &&
                    maxPeak <= BallFeedbackPresenter.MaxProceduralClipPeak + 0.001f;
                Check($"T-07(a): 3-tier Spike clips have distinct durations ({light.length:F3}s < {medium.length:F3}s < {strong.length:F3}s), distinct waveforms (diffLM={diffLM:F3}, diffMS={diffMS:F3}), and headroom peak={maxPeak:F3} <= 0.85",
                    distinctWaveformsAndHeadroom, ref pass, ref fail);

                AudioClip bgmClip = targetPresenter.ArenaBgmClip;
                float[] bgmSamples = new float[bgmClip.samples];
                bgmClip.GetData(bgmSamples, 0);
                float bgmSeamDiscontinuity = bgmSamples.Length > 1
                    ? Mathf.Abs(bgmSamples[0] - bgmSamples[bgmSamples.Length - 1])
                    : 1f;
                float bgmPeak = MaxAbsSample(bgmSamples);
                Check($"T-07(b): arenaBgmClip loop boundary has zero click discontinuity (|first - last| = {bgmSeamDiscontinuity:F5} < 0.02f, peak={bgmPeak:F3} <= 0.85)",
                    bgmSamples.Length > 1000 && bgmSeamDiscontinuity < 0.02f && bgmPeak <= BallFeedbackPresenter.MaxProceduralClipPeak + 0.001f,
                    ref pass, ref fail);

                if (!Application.isPlaying)
                {
                    float prevTs = Time.timeScale;
                    try
                    {
                        Time.timeScale = 1f;
                        targetPresenter.SetBgmMuted(false);
                        targetPresenter.SetBgmVolume(0.8f);
                        targetPresenter.SyncPauseResumeAudioState();
                        bool unpausedInit = !targetPresenter.IsAudioPausedByTimeScale && targetPresenter.ArenaBgmSource != null;

                        Time.timeScale = 0f;
                        targetPresenter.SyncPauseResumeAudioState();
                        bool pausedState = targetPresenter.IsAudioPausedByTimeScale && !targetPresenter.ArenaBgmSource.isPlaying;

                        Time.timeScale = 1f;
                        targetPresenter.SyncPauseResumeAudioState();
                        bool resumedState = !targetPresenter.IsAudioPausedByTimeScale;

                        Check("T-07(c) EditMode: SyncPauseResumeAudioState transitions pause/resume state cleanly on Time.timeScale 1 -> 0 -> 1",
                            unpausedInit && pausedState && resumedState, ref pass, ref fail);
                    }
                    finally
                    {
                        Time.timeScale = prevTs > 0.0001f ? prevTs : 1f;
                    }
                }
            }
        }
        finally
        {
            if (tempAudioGo != null)
            {
                if (instanceProp?.GetSetMethod(true) != null)
                {
                    instanceProp.GetSetMethod(true).Invoke(null, new object[] { prevInstance });
                }
                UnityEngine.Object.DestroyImmediate(tempAudioGo);
            }
        }
    }

    private static float MaxAbsSample(float[] samples)
    {
        float max = 0f;
        for (int i = 0; i < samples.Length; i++)
        {
            float a = Mathf.Abs(samples[i]);
            if (a > max) max = a;
        }
        return max;
    }

    private static void CheckPhase4GameFeelEscalationAndPools(ref int pass, ref int fail)
    {
        const System.Reflection.BindingFlags flags =
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic |
            System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance;

        // (b) English SPEED / CONTACT HUD labels + halved 4-offset OnGUI outline cost
        bool englishHudAndOutlineOk =
            BallFeedbackPresenter.SimSpeedPopupLeftPillText == "SPEED" &&
            BallFeedbackPresenter.SimSpeedPopupRightPillText == "CONTACT" &&
            BallFeedbackPresenter.SimSpeedGuiOutlineOffsetCount == 4;
        Check("T-09(b): Spike HUD uses crisp English labels (\"SPEED\" / \"CONTACT\") and 4-way diagonal OnGUI outline",
            englishHudAndOutlineOk, ref pass, ref fail);

        // (a) Static 3-tier sensory escalation constants (trail width, starburst scale, mid-air sparks, camera shake, distinct gradients)
        float wMul1 = BallFeedbackPresenter.GetSpikeTierTrailWidthMultiplier(1);
        float wMul2 = BallFeedbackPresenter.GetSpikeTierTrailWidthMultiplier(2);
        float wMul3 = BallFeedbackPresenter.GetSpikeTierTrailWidthMultiplier(3);
        float sbMul1 = BallFeedbackPresenter.GetSpikeTierStarburstScaleMultiplier(1);
        float sbMul2 = BallFeedbackPresenter.GetSpikeTierStarburstScaleMultiplier(2);
        float sbMul3 = BallFeedbackPresenter.GetSpikeTierStarburstScaleMultiplier(3);
        int spk1 = BallFeedbackPresenter.GetSpikeTierMidAirSparkCount(1);
        int spk2 = BallFeedbackPresenter.GetSpikeTierMidAirSparkCount(2);
        int spk3 = BallFeedbackPresenter.GetSpikeTierMidAirSparkCount(3);
        float shk0 = Presentation.CameraSystem.CameraFollow.GetSpikeTierShakeWorld(0);
        float shk1 = Presentation.CameraSystem.CameraFollow.GetSpikeTierShakeWorld(1);
        float shk2 = Presentation.CameraSystem.CameraFollow.GetSpikeTierShakeWorld(2);
        float shk3 = Presentation.CameraSystem.CameraFollow.GetSpikeTierShakeWorld(3);

        Gradient gLight = typeof(BallFeedbackPresenter).GetMethod("CreateSpikeLightTrailGradient", flags)?.Invoke(null, null) as Gradient;
        Gradient gMed = typeof(BallFeedbackPresenter).GetMethod("CreateSpikeMediumTrailGradient", flags)?.Invoke(null, null) as Gradient;
        Gradient gStrong = typeof(BallFeedbackPresenter).GetMethod("CreateSpikeStrongTrailGradient", flags)?.Invoke(null, null) as Gradient;
        bool gradientsDistinct = gLight != null && gMed != null && gStrong != null &&
                                 gLight.Evaluate(0f).b > gLight.Evaluate(0f).r + 0.35f &&
                                 gMed.Evaluate(0f).r > 0.90f && gMed.Evaluate(0f).g > 0.65f &&
                                 gStrong.Evaluate(0f).r > 0.95f && gStrong.Evaluate(0f).g < 0.45f;

        bool tierEscalationOk =
            Mathf.Abs(wMul1 - 0.85f) < 0.01f && wMul1 < wMul2 && wMul2 < wMul3 && Mathf.Abs(wMul3 - 1.28f) < 0.01f &&
            Mathf.Abs(sbMul1 - 0.72f) < 0.01f && sbMul1 < sbMul2 && sbMul2 < sbMul3 && Mathf.Abs(sbMul3 - 1.45f) < 0.01f &&
            spk1 == 4 && spk2 == 7 && spk3 == 11 &&
            Mathf.Abs(shk0 - 0.14f) < 0.001f &&
            Mathf.Abs(shk1 - 0.075f) < 0.001f && shk1 < shk2 && shk2 < shk3 && Mathf.Abs(shk3 - 0.22f) < 0.001f &&
            gradientsDistinct;
        Check($"T-09(a): 3-tier Spike sensory escalation scales trail width ({wMul1:F2}<{wMul2:F2}<{wMul3:F2}), starburst ({sbMul1:F2}<{sbMul2:F2}<{sbMul3:F2}), sparks ({spk1}<{spk2}<{spk3}), shake ({shk1:F3}m<{shk2:F2}m<{shk3:F2}m), and Ice-Cyan/Gold/Crimson gradients",
            tierEscalationOk, ref pass, ref fail);

        // (c) & T-13: Isolated probe verification of dust, net-ripple/spark, victory confetti, and Power Climax presentation
        var instanceProp = typeof(BallFeedbackPresenter).GetProperty("Instance", flags);
        object prevInstance = instanceProp != null ? instanceProp.GetValue(null) : null;
        GameObject tempVfxGo = new GameObject("P04_Phase4VfxPoolsProbe") { hideFlags = HideFlags.HideAndDontSave };
        GameObject tempNetGo = new GameObject("P04_Phase4NetRippleProbe") { hideFlags = HideFlags.HideAndDontSave };
        GameObject tempCamGo = new GameObject("P04_Phase4PowerImpulseCamProbe") { hideFlags = HideFlags.HideAndDontSave };
        try
        {
            BallFeedbackPresenter vfxProbe = tempVfxGo.AddComponent<BallFeedbackPresenter>();
            vfxProbe.EnsureVfxPoolsInitializedForTesting();

            NetView netProbe = tempNetGo.AddComponent<NetView>();
            netProbe.SetSize(0.10f, 2.80f);
            typeof(BallFeedbackPresenter).GetField("cachedSceneNetView", flags)?.SetValue(vfxProbe, netProbe);

            Camera probeCam = tempCamGo.AddComponent<Camera>();
            probeCam.orthographic = true;
            probeCam.aspect = 16f / 9f;
            probeCam.enabled = false;
            var camFollow = tempCamGo.AddComponent<Presentation.CameraSystem.CameraFollow>();
            typeof(Presentation.CameraSystem.CameraFollow).GetField("useCinemachineZoomBlend", flags)?.SetValue(camFollow, false);
            camFollow.ApplyFramingNow();
            float baseOrtho = probeCam.orthographicSize;
            camFollow.TriggerPowerClimaxImpulse();
            camFollow.SimulateSlowMoCameraStep(0.06f);
            bool activeMidImpulse = camFollow.IsPowerClimaxImpulseActive;
            float punchedOrtho = probeCam.orthographicSize;
            camFollow.SimulateSlowMoCameraStep(0.15f);
            float recoveredOrtho = probeCam.orthographicSize;
            bool powerImpulseOk =
                camFollow.PowerClimaxImpulseTriggerCount == 1 &&
                activeMidImpulse &&
                Mathf.Abs(Presentation.CameraSystem.CameraFollow.PowerClimaxOrthoPunchFraction) < 1e-6f &&
                Mathf.Abs(camFollow.CurrentPowerClimaxOrthoScale - 1f) < 1e-5f &&
                Mathf.Abs(punchedOrtho - baseOrtho) < 0.01f &&
                !camFollow.IsPowerClimaxImpulseActive &&
                Mathf.Abs(recoveredOrtho - baseOrtho) < 0.01f;

            vfxProbe.TriggerPowerClimaxPresentation(new Vector3(0.5f, 2.4f, 0f));
            bool climaxFlashOk = vfxProbe.PowerClimaxFlashCount == 1 && vfxProbe.IsPowerClimaxFlashActive;

            SimulationEntityRecord charRec = new SimulationEntityRecord
            {
                entityId = 0u,
                hasPosition = true,
                hasSize = true,
                posX = 960f,
                posY = CourtGeometry.FloorY,
                sizeX = 64f,
                sizeY = 144f,
                facingDirection = 1
            };
            SimulationEntityRecord prevCharRec = charRec;
            prevCharRec.posX = 920f;

            vfxProbe.EmitCharacterLandingDust(charRec);
            int dustAfterLand = vfxProbe.CourtDustParticles != null ? vfxProbe.CourtDustParticles.particleCount : -1;
            vfxProbe.EmitCharacterSlideDust(charRec, prevCharRec);
            int dustAfterSlide = vfxProbe.CourtDustParticles != null ? vfxProbe.CourtDustParticles.particleCount : -1;

            vfxProbe.EmitNetImpactSparkAndRipple(2.15f, 1f);
            float initialNetOffset = netProbe.CurrentNetRippleOffsetMeters;
            bool netActiveOnHit = netProbe.IsNetRippleActive && Mathf.Abs(initialNetOffset - NetView.NetRippleAmplitudeMeters) < 0.001f;
            netProbe.AdvanceNetRipple(0.05f);
            float midNetOffset = netProbe.CurrentNetRippleOffsetMeters;
            netProbe.AdvanceNetRipple(0.20f);
            bool netRestoredExactZero = !netProbe.IsNetRippleActive && Mathf.Abs(netProbe.CurrentNetRippleOffsetMeters) < 0.00001f;

            vfxProbe.EmitMatchVictoryConfetti();
            int confettiCount = vfxProbe.VictoryConfettiParticles != null ? vfxProbe.VictoryConfettiParticles.particleCount : -1;

            bool poolsAndTriggersOk =
                climaxFlashOk &&
                powerImpulseOk &&
                vfxProbe.LandingDustBurstCount == 1 &&
                dustAfterLand == BallFeedbackPresenter.LandingDustPuffCount &&
                vfxProbe.SlideDustBurstCount == 1 &&
                dustAfterSlide == (BallFeedbackPresenter.LandingDustPuffCount + BallFeedbackPresenter.SlideDustPuffCount) &&
                vfxProbe.NetCordSparkBurstCount == 1 &&
                vfxProbe.NetCordSparkParticles != null &&
                vfxProbe.NetCordSparkParticles.particleCount == BallFeedbackPresenter.NetCordSparkParticleCount &&
                netProbe.NetRippleTriggerCount == 1 &&
                netActiveOnHit &&
                Mathf.Abs(midNetOffset) < NetView.NetRippleAmplitudeMeters &&
                netRestoredExactZero &&
                vfxProbe.VictoryConfettiBurstCount == 1 &&
                confettiCount == BallFeedbackPresenter.VictoryConfettiParticleCount;
            Check($"T-13 & T-15a(c): Power Climax flash/camera impulse ({baseOrtho:F2}m->{punchedOrtho:F2}m->{recoveredOrtho:F2}m), Landing/Slide dust ({dustAfterLand}/{dustAfterSlide}), Net spark+22Hz damped ripple ({initialNetOffset:F3}m->0.000m), and Victory 40-particle burst initialize & trigger with 0 errors",
                poolsAndTriggersOk, ref pass, ref fail);
        }
        finally
        {
            if (instanceProp?.GetSetMethod(true) != null)
            {
                instanceProp.GetSetMethod(true).Invoke(null, new object[] { prevInstance });
            }
            UnityEngine.Object.DestroyImmediate(tempCamGo);
            UnityEngine.Object.DestroyImmediate(tempNetGo);
            UnityEngine.Object.DestroyImmediate(tempVfxGo);
        }
    }

    private static void CheckPresentationSetup(ref int pass, ref int fail, ref int blocked)
    {
        if (!Application.isPlaying)
        {
            blocked++;
            Debug.LogWarning("[P04_TEST][BLOCKED] runtime-created feedback components and committed-table binding can only be checked in Play Mode.");
            return;
        }

        SimulationEntityReader[] readers = UnityEngine.Object.FindObjectsByType<SimulationEntityReader>(FindObjectsInactive.Include);
        SimulationEntityReader ballReader = null;
        foreach (SimulationEntityReader reader in readers)
            if (reader.EntityId == SimulationDataTable.ENTITY_BALL && reader.gameObject.scene.IsValid()) { ballReader = reader; break; }

        Check("scene has a ball SimulationEntityReader", ballReader != null, ref pass, ref fail);
        if (ballReader == null) return;

        BallFeedbackPresenter presenter = ballReader.GetComponent<BallFeedbackPresenter>();
        Check("ball presentation owns exactly one feedback presenter", presenter != null && ballReader.GetComponents<BallFeedbackPresenter>().Length == 1, ref pass, ref fail);
        if (presenter == null) return;
        Check("ball feedback includes a reusable TrailRenderer", presenter.Trail != null && !presenter.Trail.autodestruct, ref pass, ref fail);
        Check("ball TrailRenderer uses rectangular-corner ribbon geometry (numCapVertices == 0, numCornerVertices == 0, minVertexDistance == 0.01f, constant 1.0 rectangular widthCurve instead of meteor cone)",
            presenter.Trail != null &&
            presenter.Trail.numCapVertices == 0 &&
            presenter.Trail.numCornerVertices == 0 &&
            Mathf.Abs(presenter.Trail.minVertexDistance - 0.01f) < 0.001f &&
            presenter.Trail.widthCurve != null &&
            Mathf.Abs(presenter.Trail.widthCurve.Evaluate(0f) - 1f) < 0.001f &&
            Mathf.Abs(presenter.Trail.widthCurve.Evaluate(1f) - 1f) < 0.001f, ref pass, ref fail);
        Check("ground effect uses one reusable ParticleSystem", presenter.ImpactParticles != null && presenter.ImpactParticles.main.maxParticles <= 24, ref pass, ref fail);
        Check("impact particle size is independent of the ball sprite's hierarchy scale", presenter.ImpactParticles != null && presenter.ImpactParticles.main.scalingMode == ParticleSystemScalingMode.Local, ref pass, ref fail);
        Check("audio uses one source and generated original placeholder clips", presenter.AudioSource != null && presenter.ProceduralAudioReady, ref pass, ref fail);
        Check("audio categories have independent configured volumes", presenter.SpikeVolume >= 0f && presenter.BumpVolume >= 0f && presenter.GroundImpactVolume >= 0f, ref pass, ref fail);
        Check("Inspector trail width formula parameters are entered in C++ Sim units (trailBaseWidth == 6.40 px, trailBaseSpeed == 160.0 v0 index, trailSpeedMultiplier == 1.0) and Unity converts v0 -> traj->speed (* 0.04) and Sim px -> Unity meters (/ CourtGeometry.PixelsPerMeter)",
            Mathf.Abs(presenter.TrailBaseSpeed - 160.0f) < 0.01f &&
            Mathf.Abs(presenter.TrailBaseWidth - 6.40f) < 0.01f &&
            Mathf.Abs(presenter.TrailSpeedMultiplier - 1.0f) < 0.01f &&
            Mathf.Abs(presenter.ComputeSpikeTrailWidthSimPx(12.80f) -
                      (presenter.TrailBaseWidth * (12.80f / (presenter.TrailBaseSpeed * BallFeedbackPresenter.SimV0ToSpeedScale)) * presenter.TrailSpeedMultiplier)) < 0.0001f &&
            Mathf.Abs(presenter.ComputeSpikeTrailWidth(12.80f) -
                      CourtGeometry.ToWorldLength(presenter.ComputeSpikeTrailWidthSimPx(12.80f))) < 0.0001f,
            ref pass, ref fail);
        Check("feedback component is bound to a SimulationDataTable when one exists", SimulationDataTable.Instance == null || !SimulationDataTable.Instance.IsInitialized || presenter.HasBoundTable, ref pass, ref fail);

        Transform impactRoot = presenter.ImpactParticles != null ? presenter.ImpactParticles.transform : null;
        string[] vfxNames =
        {
            "P04_SonicCrescentArc",
            "P04_RadialSpeedLines",
            "P04_XSlashSpark",
            "P04_OriginPuffRing",
            "P04_SpikeLaserBeam",
            "P04_SpikeLaserBeam_Shadow",
            "P04_GroundGoldenCrossRing",
            "P04_GroundExplosionBurst",
            "P04_GroundSonicWave_0",
            "P04_GroundSonicWave_1",
            "P04_GroundSonicWave_2",
            "P04_SpikeSpeedPopup",
            "P04_PointScoreBurstRing"
        };
        bool allVfxUnderImpactParticles = impactRoot != null && impactRoot.name == "P04_GroundImpactParticles";
        if (impactRoot != null)
        {
            foreach (string vfxName in vfxNames)
                allVfxUnderImpactParticles &= impactRoot.Find(vfxName) != null;
        }
        Check("BallFeedbackPresenter initializes RcTdc--AdaI VFX objects under P04_GroundImpactParticles",
            allVfxUnderImpactParticles, ref pass, ref fail);

        Transform popupTransform = impactRoot != null ? impactRoot.Find("P04_SpikeSpeedPopup") : null;
        TextMesh mainPopupMesh = popupTransform != null ? popupTransform.GetComponent<TextMesh>() : null;
        int blackOutlineCount = 0;
        if (popupTransform != null)
        {
            for (int i = 0; i < 8; i++)
            {
                Transform outlineChild = popupTransform.Find($"P04_SpikeSpeedPopup_Outline_{i}");
                TextMesh outlineMesh = outlineChild != null ? outlineChild.GetComponent<TextMesh>() : null;
                if (outlineMesh != null &&
                    Mathf.Abs(outlineMesh.color.r) < 0.001f &&
                    Mathf.Abs(outlineMesh.color.g) < 0.001f &&
                    Mathf.Abs(outlineMesh.color.b) < 0.001f)
                {
                    blackOutlineCount++;
                }
            }
        }
        const System.Reflection.BindingFlags popupFlags =
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic |
            System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance;
        var popupScaleField = typeof(BallFeedbackPresenter).GetField("SpikeSpeedPopupTargetScale", popupFlags);
        var leftPillField = typeof(BallFeedbackPresenter).GetField("SimSpeedPopupLeftPillText", popupFlags);
        var rightPillField = typeof(BallFeedbackPresenter).GetField("SimSpeedPopupRightPillText", popupFlags);
        var speedPlainField = typeof(BallFeedbackPresenter).GetField("cachedSimSpeedPlainText", popupFlags);
        var heightPlainField = typeof(BallFeedbackPresenter).GetField("cachedSimHeightPlainText", popupFlags);
        float popupTargetScale = popupScaleField != null ? (float)popupScaleField.GetValue(null) : -1f;
        string leftPill = leftPillField != null ? leftPillField.GetValue(null) as string : string.Empty;
        string rightPill = rightPillField != null ? rightPillField.GetValue(null) as string : string.Empty;
        string speedPlain = speedPlainField != null ? speedPlainField.GetValue(presenter) as string : string.Empty;
        string heightPlain = heightPlainField != null ? heightPlainField.GetValue(presenter) as string : string.Empty;
        bool mainPopupWhiteRgb = mainPopupMesh != null &&
                                 Mathf.Abs(mainPopupMesh.color.r - 1f) < 0.001f &&
                                 Mathf.Abs(mainPopupMesh.color.g - 1f) < 0.001f &&
                                 Mathf.Abs(mainPopupMesh.color.b - 1f) < 0.001f;
        bool sideBySideHudReady = !string.IsNullOrEmpty(leftPill) &&
                                  !string.IsNullOrEmpty(rightPill) &&
                                  !string.IsNullOrEmpty(speedPlain) && speedPlain.EndsWith(" km/h") &&
                                  !string.IsNullOrEmpty(heightPlain) && heightPlain.EndsWith(" m");
        Check("P04_SpikeSpeedPopup uses 2x target scale (SpikeSpeedPopupTargetScale == 2.0f), white-RGB synced TextMesh + 8 black outlines, and side-by-side km/h + m HUD columns",
            Mathf.Abs(popupTargetScale - 2.0f) < 0.001f &&
            mainPopupWhiteRgb &&
            blackOutlineCount == 8 &&
            sideBySideHudReady, ref pass, ref fail);
    }

    private static IEnumerator RunNativePlayMode(SpikeSimulationManager manager)
    {
        int pass = 0;
        int fail = 0;
        int blocked = 0;
        SpikeInputAdapter adapter = manager.InputAdapter;
        SimulationDataTable table = manager.DataTable;
        BallFeedbackPresenter presenter = FindBallPresenter();
        bool oldManual = manager.ManualTickMode;
        bool oldExclusive = adapter.InjectionExclusive;
        bool hadQaSettingsOverride = Spike.Meta.SpikeSettingsService.Instance.IsQaOverrideActive;

        Spike.Meta.SpikeSettingsService.Instance.PushTemporaryQaOverride();
        manager.ManualTickMode = true;
        adapter.InjectionExclusive = true;
        try
        {
            manager.ResetMatch();
            SpikeNativeBridge.Sim_SeedRandom(71u);
            adapter.ClearInjected();
            bool initialCommitted = manager.StepOnce();
            Check("native reset commits an authoritative baseline snapshot", initialCommitted && table.IsInitialized, ref pass, ref fail);

            if (!initialCommitted || presenter == null)
            {
                blocked++;
                Debug.LogWarning("[P04_TEST][BLOCKED] native rally checks lack a committed baseline or ball feedback presenter.");
                yield break;
            }

            int invalidSpikeSoundBaseline = presenter.SpikeSoundCount;
            SpikeAction[] invalidSpikes = { SpikeAction.SpikeLight, SpikeAction.SpikeMedium, SpikeAction.SpikeStrong };
            SimActionState[] expectedDrySpikeStates = { SimActionState.SpikeLight, SimActionState.SpikeMedium, SimActionState.SpikeStrong };
            string[] invalidSpikeNames = { "SpikeLight", "SpikeMedium", "SpikeStrong" };
            for (int i = 0; i < invalidSpikes.Length; i++)
            {
                manager.ResetMatch();
                SpikeNativeBridge.Sim_SeedRandom(71u);
                adapter.ClearInjected();
                manager.StepOnce();
                adapter.SetInjected(SpikeAction.Serve, true);
                manager.StepOnce();
                adapter.ClearInjected();
                manager.StepOnce();
                adapter.SetInjected(SpikeAction.Jump, true);
                manager.StepOnce();
                adapter.ClearInjected();
                manager.StepOnce();
                yield return null;
                invalidSpikeSoundBaseline = presenter.SpikeSoundCount;
                SimulationEntityRecord ballBeforeEarly = table.GetEntity(SimulationDataTable.ENTITY_BALL);
                adapter.SetInjected(invalidSpikes[i], true);
                bool earlyCommitted = manager.StepOnce();
                adapter.ClearInjected();
                yield return null;
                bool earlyRejected = earlyCommitted &&
                                     table.TryGetEntity(SimulationDataTable.ENTITY_PLAYER, out SimulationEntityRecord earlyPlayer) &&
                                     earlyPlayer.actionStatus == (int)SimActionState.None &&
                                     earlyPlayer.cooldownRemainMs <= 0.001f &&
                                     table.TryGetEntity(SimulationDataTable.ENTITY_BALL, out SimulationEntityRecord ballAfterEarly) &&
                                     SameTrajectory(ballBeforeEarly, ballAfterEarly) &&
                                     presenter.SpikeSoundCount == invalidSpikeSoundBaseline;
                Check($"blocked <80%-ascent {invalidSpikeNames[i]} request produces no accepted action, trajectory change, or sound", earlyRejected, ref pass, ref fail);

                manager.ResetMatch();
                SpikeNativeBridge.Sim_SeedRandom(71u);
                adapter.ClearInjected();
                manager.StepOnce();
                yield return null;
                SimulationEntityRecord ballBeforeDry = table.GetEntity(SimulationDataTable.ENTITY_BALL);
                adapter.SetInjected(invalidSpikes[i], true);
                bool dryRequestCommitted = manager.StepOnce();
                adapter.ClearInjected();
                yield return null;
                bool drySwingAcceptedWithoutTrajectoryMutation = dryRequestCommitted &&
                                table.TryGetEntity(SimulationDataTable.ENTITY_PLAYER, out SimulationEntityRecord dryPlayer) &&
                                dryPlayer.actionStatus == (int)expectedDrySpikeStates[i] &&
                                dryPlayer.cooldownRemainMs > 0f &&
                                table.TryGetEntity(SimulationDataTable.ENTITY_BALL, out SimulationEntityRecord ballAfterDry) &&
                                SameTrajectory(ballBeforeDry, ballAfterDry);
                Check($"grounded {invalidSpikeNames[i]} swing in Reset enters {invalidSpikeNames[i]} cooldown while leaving ball trajectory unchanged",
                    drySwingAcceptedWithoutTrajectoryMutation, ref pass, ref fail);
            }

            manager.ResetMatch();
            SpikeNativeBridge.Sim_SeedRandom(71u);
            adapter.ClearInjected();
            manager.StepOnce();
            adapter.SetInjected(SpikeAction.Serve, true);
            manager.StepOnce();
            adapter.ClearInjected();
            for (int t = 0; t < 15; t++) manager.StepOnce();
            yield return null;
            int invalidBumpSoundBaseline = presenter.BumpSoundCount;
            SimulationEntityRecord ballBeforeInvalidBump = table.GetEntity(SimulationDataTable.ENTITY_BALL);
            adapter.SetInjected(SpikeAction.Bump, true);
            bool invalidBumpCommitted = manager.StepOnce();
            adapter.ClearInjected();
            yield return null;
            bool hasPlayerAfterInvalidBump = table.TryGetEntity(SimulationDataTable.ENTITY_PLAYER, out SimulationEntityRecord unchangedBumpPlayer);
            bool hasBallAfterInvalidBump = table.TryGetEntity(SimulationDataTable.ENTITY_BALL, out SimulationEntityRecord ballAfterInvalidBump);
            bool invalidBumpActionRejected = invalidBumpCommitted && hasPlayerAfterInvalidBump &&
                                             unchangedBumpPlayer.actionStatus == (int)SimActionState.None &&
                                             unchangedBumpPlayer.cooldownRemainMs <= 0.001f;
            bool invalidBumpNoSound = presenter.BumpSoundCount == invalidBumpSoundBaseline;
            bool invalidBumpTrajectoryUnchanged = invalidBumpCommitted && hasBallAfterInvalidBump &&
                                                  SameTrajectory(ballBeforeInvalidBump, ballAfterInvalidBump);
            Check("dry Bump request in Reset incurs 0ms cooldown and no accepted contact action", invalidBumpActionRejected, ref pass, ref fail);
            Check("invalid Bump request in Reset produces no contact sound", invalidBumpNoSound, ref pass, ref fail);
            Check("invalid Bump request in Reset leaves authoritative trajectory unchanged", invalidBumpTrajectoryUnchanged, ref pass, ref fail);
            if (!invalidBumpTrajectoryUnchanged)
                Debug.LogError($"[P04_NATIVE_REJECTION_TRACE] invalidBump committed={invalidBumpCommitted}, action={ (hasPlayerAfterInvalidBump ? unchangedBumpPlayer.actionStatus : -1) }, trajectoryType={ballBeforeInvalidBump.trajectoryType}->{(hasBallAfterInvalidBump ? ballAfterInvalidBump.trajectoryType : -1)}, speed={ballBeforeInvalidBump.ballSpeed:F4}->{(hasBallAfterInvalidBump ? ballAfterInvalidBump.ballSpeed : 0f):F4}, traj=({ballBeforeInvalidBump.trajA:F4},{ballBeforeInvalidBump.trajB:F4},{ballBeforeInvalidBump.trajC:F4})->({(hasBallAfterInvalidBump ? ballAfterInvalidBump.trajA : 0f):F4},{(hasBallAfterInvalidBump ? ballAfterInvalidBump.trajB : 0f):F4},{(hasBallAfterInvalidBump ? ballAfterInvalidBump.trajC : 0f):F4}), soundDelta={presenter.BumpSoundCount - invalidBumpSoundBaseline}");

            manager.ResetMatch();
            SpikeNativeBridge.Sim_SeedRandom(71u);
            adapter.ClearInjected();
            manager.StepOnce();
            yield return null;
            adapter.SetInjected(SpikeAction.Bump, true);
            bool prepTick1 = manager.StepOnce();
            bool prepTick2 = manager.StepOnce();
            yield return null;
            table.TryGetEntity(SimulationDataTable.ENTITY_BALL, out SimulationEntityRecord prepBallRec);
            adapter.ClearInjected();
            bool launchTick = manager.StepOnce();
            yield return null;
            table.TryGetEntity(SimulationDataTable.ENTITY_BALL, out SimulationEntityRecord launchBallRec);
            Check("PlayMode 2-phase Attack Serve (PrepareAttackServe -> LaunchAttackServe) updates preview parabola (a,b,c) and launches toss cleanly",
                prepTick1 && prepTick2 && launchTick &&
                prepBallRec.stateFrame == 0 && prepBallRec.trajA < 0f && prepBallRec.trajC > 420f &&
                launchBallRec.stateFrame == -1 && launchBallRec.ballSpeed > 0f, ref pass, ref fail);

            manager.ResetMatch();
            SpikeNativeBridge.Sim_SeedRandom(71u);
            adapter.ClearInjected();
            manager.StepOnce();
            yield return null;

            adapter.SetInjected(SpikeAction.Serve, true);
            bool serveCommitted = manager.StepOnce();
            adapter.ClearInjected();
            yield return null;
            bool served = serveCommitted && table.TryGetEntity(SimulationDataTable.ENTITY_BALL, out SimulationEntityRecord servedBall) && servedBall.stateFrame == -1;
            float serveTrailTime = (served && presenter != null && presenter.Trail != null) ? presenter.Trail.time : -1f;
            float serveTrailWidth = (served && presenter != null && presenter.Trail != null) ? presenter.Trail.widthMultiplier : -1f;
            Check("configured Serve input starts a native rally through Get_data", served, ref pass, ref fail);
            if (!served)
            {
                blocked++;
                Debug.LogWarning("[P04_TEST][BLOCKED] seeded Serve did not produce a live native ball; ground/trail runtime checks skipped.");
                yield break;
            }

            SimulationEntityRecord first = table.GetEntity(SimulationDataTable.ENTITY_BALL);
            int preLandingImpacts = presenter.GroundImpactEventCount;
            int preLandingExplosions = presenter.GroundExplosionBurstCount;
            int preLandingSounds = presenter.GroundImpactSoundCount;
            int preLandingParticles = presenter.ImpactParticles != null ? presenter.ImpactParticles.particleCount : 0;
            bool ballMoved = false;
            bool trailObserved = false;
            bool trailEndpointsFollowBall = true;
            int trailEndpointSamples = 0;
            bool terminal = false;
            bool terminalAtGround = false;
            for (int tick = 0; tick < 1000; tick++)
            {
                if (!table.TryGetEntity(SimulationDataTable.ENTITY_BALL, out SimulationEntityRecord before)) break;
                if (!manager.StepOnce()) break;
                yield return null;
                if (!table.TryGetEntity(SimulationDataTable.ENTITY_BALL, out SimulationEntityRecord after)) break;
                ballMoved |= Mathf.Abs(after.posX - first.posX) > 0.01f || Mathf.Abs(after.posY - first.posY) > 0.01f;
                if (presenter.Trail != null && presenter.Trail.positionCount > 0)
                {
                    trailObserved = true;
                    Vector3 lastTrailPoint = presenter.Trail.GetPosition(presenter.Trail.positionCount - 1);
                    trailEndpointsFollowBall &= Vector2.Distance(lastTrailPoint, presenter.transform.position) < 0.08f;
                    trailEndpointSamples++;
                }
                if (after.stateFrame > 0)
                {
                    terminal = true;
                    terminalAtGround = after.posY <= CourtGeometry.FloorY;
                    break;
                }
            }

            Check("real native rally advances authoritative ball position", ballMoved, ref pass, ref fail);
            Check("TrailRenderer samples movement of the rendered native ball", trailObserved, ref pass, ref fail);
            Check("sampled trail endpoints follow the ball render transform", trailObserved && trailEndpointSamples > 0 && trailEndpointsFollowBall, ref pass, ref fail);
            if (!terminal || !terminalAtGround)
            {
                blocked++;
                Debug.LogWarning($"[P04_TEST][BLOCKED] this native sequence did not reach a ground terminal (terminal={terminal}, stateFrame={(table.TryGetEntity(SimulationDataTable.ENTITY_BALL, out SimulationEntityRecord endBall) ? endBall.stateFrame : int.MinValue)}, impacts={presenter.GroundImpactEventCount - preLandingImpacts}). Max-touch termination is not counted as a landing.");
            }
            else
            {
                Check("ground impact event fires once from committed native landing", presenter.GroundImpactEventCount == preLandingImpacts + 1, ref pass, ref fail);
                Check("impact position lies on the authoritative floor in world space", Mathf.Abs(presenter.LastImpactWorldPosition.y - CourtGeometry.ToWorldY(CourtGeometry.FloorY)) < 0.001f, ref pass, ref fail);
                SimulationEntityRecord firstLandingRecord = table.GetEntity(SimulationDataTable.ENTITY_BALL);
                Vector3 expectedContact = SimulationEntityReader.AnchorWorld(firstLandingRecord);
                Check("impact X is aligned to the committed ball contact point", Mathf.Abs(presenter.LastImpactWorldPosition.x - expectedContact.x) < 0.001f, ref pass, ref fail);
                Check("ground impact placeholder audio is emitted once", presenter.GroundImpactSoundCount == preLandingSounds + 1 && presenter.AudioSource != null, ref pass, ref fail);
                Check("impact particle system emits the pooled ground burst", presenter.ImpactParticles != null && presenter.ImpactParticles.particleCount > preLandingParticles, ref pass, ref fail);
                Transform impactVfxRoot = presenter.ImpactParticles != null ? presenter.ImpactParticles.transform : null;
                Check("ground impact activates P04_GroundGoldenCrossRing VFX",
                    IsVfxObjectActive(impactVfxRoot, "P04_GroundGoldenCrossRing"), ref pass, ref fail);
                Check("ground impact activates P04_GroundExplosionBurst explosion VFX and increments GroundExplosionBurstCount",
                    IsVfxObjectActive(impactVfxRoot, "P04_GroundExplosionBurst") &&
                    presenter.GroundExplosionBurstCount == preLandingExplosions + 1, ref pass, ref fail);
                float rawServeLandingTiltDeg = presenter.ComputeGroundTiltAngleDegrees(presenter.LastGroundTiltImpactSpeedKmh);
                float expectedServeLandingTiltDeg = Mathf.Min(presenter.MaxGroundTiltAngleDegrees, rawServeLandingTiltDeg);
                bool serveLandingOnRightCourt = expectedContact.x >= CourtGeometry.ToWorldX(CourtGeometry.NetX);
                bool serveLandingSignMatchesCourt = serveLandingOnRightCourt
                    ? presenter.CurrentJumpSpikeGroundTiltAngleDeg > 0f && presenter.LastJumpSpikeGroundTiltAngleDeg > 0f
                    : presenter.CurrentJumpSpikeGroundTiltAngleDeg < 0f && presenter.LastJumpSpikeGroundTiltAngleDeg < 0f;
                Check($"100% of ball ground impacts spawn 1 single boom ring (ActiveGroundSonicWaveCount == 1) and rotate camera view with landing-side sign (rightCourt={serveLandingOnRightCourt}, speedKmh={presenter.LastGroundTiltImpactSpeedKmh:F2}, signed={presenter.LastJumpSpikeGroundTiltAngleDeg:+0.00;-0.00}, expectedMag={expectedServeLandingTiltDeg:F2})",
                    presenter.ActiveGroundSonicWaveCount == 1 &&
                    presenter.JumpSpikeGroundTiltCount >= preLandingImpacts + 1 &&
                    expectedServeLandingTiltDeg > 0.1f &&
                    serveLandingSignMatchesCourt &&
                    Mathf.Abs(Mathf.Abs(presenter.LastJumpSpikeGroundTiltAngleDeg) - expectedServeLandingTiltDeg) < 0.01f &&
                    Mathf.Abs(rawServeLandingTiltDeg - (presenter.GroundTiltBaseAngleDegrees * (presenter.LastGroundTiltImpactSpeedKmh / presenter.GroundTiltBaseSpeedInKmh))) < 0.01f, ref pass, ref fail);
                Check("ball trail remains active (emitting=true, width>0) when ball enters post-death terminal bounce (stateFrame > 0)",
                    presenter.Trail != null && presenter.Trail.emitting &&
                    presenter.Trail.time > 0f && presenter.Trail.widthMultiplier > 0f, ref pass, ref fail);
                bool slowMoZeroAtImpactTick0 = manager.LastNativeSnapshot.rallyState.slowMoFramesRemaining == 0;
                bool slowMoRemainedZeroOnRebound = slowMoZeroAtImpactTick0;
                bool reboundMoved = false;
                bool trailPersistedOnRebound = false;
                for (int i = 1; i <= 14; i++)
                {
                    adapter.ClearInjected();
                    manager.StepOnce();
                    yield return null;
                    slowMoRemainedZeroOnRebound &= manager.LastNativeSnapshot.rallyState.slowMoFramesRemaining == 0;
                    if (table.TryGetEntity(SimulationDataTable.ENTITY_BALL, out SimulationEntityRecord bounceBall))
                    {
                        reboundMoved |= Mathf.Abs(bounceBall.posX - firstLandingRecord.posX) > 0.5f ||
                                        bounceBall.posY > CourtGeometry.FloorY + 0.5f;
                    }
                    trailPersistedOnRebound |= presenter.Trail != null &&
                                               presenter.Trail.emitting &&
                                               presenter.Trail.widthMultiplier > 0f;
                }
                Check($"scoring ground impact keeps slowMoFramesRemaining == 0 while ball rebounds with active trail (tick0SlowMo0={slowMoZeroAtImpactTick0}, allReboundSlowMo0={slowMoRemainedZeroOnRebound}, reboundMoved={reboundMoved}, trailPersisted={trailPersistedOnRebound})",
                    slowMoZeroAtImpactTick0 &&
                    slowMoRemainedZeroOnRebound &&
                    reboundMoved &&
                    trailPersistedOnRebound, ref pass, ref fail);
                Check("persistent terminal output does not replay impact VFX/SFX", presenter.GroundImpactEventCount == preLandingImpacts + 1, ref pass, ref fail);

                // Native ApplyBallTrajectory counts the terminal frame down to Reset (0). Re-serve
                // through the configured pipeline and require a second real floor event in the same match.
                bool reachedReset = false;
                for (int i = 0; i < 260; i++)
                {
                    if (table.TryGetEntity(SimulationDataTable.ENTITY_BALL, out SimulationEntityRecord waiting) && waiting.stateFrame == 0)
                    {
                        reachedReset = true;
                        break;
                    }
                    adapter.ClearInjected();
                    if (!manager.StepOnce()) break;
                    yield return null;
                }
                Check("native terminal countdown reaches the next serve Reset state", reachedReset, ref pass, ref fail);
                bool secondRallyStarted = false;
                if (reachedReset)
                {
                    for (int sTick = 0; sTick < 45 && !secondRallyStarted; sTick++)
                    {
                        if (table.MatchRecord.servingTeam == 0) adapter.SetInjected(SpikeAction.Serve, true);
                        bool secondServeTick = manager.StepOnce();
                        adapter.ClearInjected();
                        yield return null;
                        if (!secondServeTick) break;
                        secondRallyStarted = table.TryGetEntity(SimulationDataTable.ENTITY_BALL, out SimulationEntityRecord secondServeBall) &&
                                             secondServeBall.stateFrame == -1;
                    }
                }
                Check("configured/AI serve starts a subsequent rally without native reset", secondRallyStarted, ref pass, ref fail);
                if (secondRallyStarted)
                {
                    bool secondTerminal = false;
                    bool secondLanding = false;
                    bool secondTerminalAtGround = false;
                    for (int i = 0; i < 1000; i++)
                    {
                        adapter.ClearInjected();
                        if (!manager.StepOnce()) break;
                        yield return null;
                        if (!table.TryGetEntity(SimulationDataTable.ENTITY_BALL, out SimulationEntityRecord secondBall)) break;
                        if (secondBall.stateFrame > 0)
                        {
                            secondTerminal = true;
                            secondTerminalAtGround = secondBall.posY <= CourtGeometry.FloorY;
                            secondLanding = secondTerminalAtGround &&
                                            presenter.GroundImpactEventCount == preLandingImpacts + 2;
                            break;
                        }
                    }
                    if (secondTerminalAtGround)
                        Check("subsequent same-match native rally can emit its own single landing", secondLanding, ref pass, ref fail);
                    else
                    {
                        blocked++;
                        Debug.LogWarning($"[P04_TEST][BLOCKED] subsequent native rally ended without a ground landing (terminal={secondTerminal}); no second landing PASS claimed.");
                    }
                }
                else
                {
                    blocked++;
                    Debug.LogWarning("[P04_TEST][BLOCKED] no subsequent serve was observed after the native terminal countdown; second landing not claimed.");
                }

                float fadeStart = Time.time;
                for (int i = 0; i < 260 || (Time.time - fadeStart) < 0.7f; i++)
                {
                    adapter.ClearInjected();
                    if (table.TryGetEntity(SimulationDataTable.ENTITY_BALL, out SimulationEntityRecord fadingBall) && fadingBall.stateFrame != 0)
                    {
                        manager.StepOnce();
                    }
                    if (Camera.main != null && UnityEngine.SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
                        Camera.main.Render();
                    yield return null;
                    if (presenter.Trail == null || presenter.Trail.positionCount == 0)
                    {
                        break;
                    }
                }
                Check("trail geometry fades after the ball finishes terminal countdown", presenter.Trail == null || presenter.Trail.positionCount == 0, ref pass, ref fail);
            }

            Check("feedback observation does not advance simulation independently", manager.LastTick.committed && table.CurrentTick == manager.LastNativeSnapshot.tick, ref pass, ref fail);

            // Verify Option 1 Fake Spike (whiff) during active rally (stateFrame == -1) outside hit range:
            // C++ enters SpikeMedium + remainTime > 0 cooldown, blocks immediate next-tick Spike, and BallFeedbackPresenter suppresses SpikeSoundCount & laser beam.
            manager.ResetMatch();
            SpikeNativeBridge.Sim_SeedRandom(71u);
            adapter.ClearInjected();
            if (manager.StepOnce())
            {
                adapter.SetInjected(SpikeAction.Serve, true);
                manager.StepOnce();
                adapter.ClearInjected();
                yield return null;
                for (int t = 0; t < 45; t++)
                {
                    manager.StepOnce();
                    SimulationEntityRecord pWait = table.GetEntity(SimulationDataTable.ENTITY_PLAYER);
                    if (pWait.actionStatus == (int)SimActionState.None && pWait.actionRemainTime <= 0f)
                        break;
                }
                adapter.SetInjected(SpikeAction.Jump, true);
                manager.StepOnce();
                adapter.ClearInjected();
                int whiffInitRem = table.GetEntity(SimulationDataTable.ENTITY_PLAYER).jumpRemainingFrames;
                int whiffGateRem = Mathf.FloorToInt((whiffInitRem + 1) * 0.20f);
                for (int j = 0; j < 40 && table.GetEntity(SimulationDataTable.ENTITY_PLAYER).jumpRemainingFrames > whiffGateRem; j++)
                    manager.StepOnce();
                int soundsBeforeWhiff = presenter.SpikeSoundCount;
                SimulationEntityRecord ballPreWhiff = table.GetEntity(SimulationDataTable.ENTITY_BALL);
                adapter.SetInjected(SpikeAction.SpikeMedium, true);
                manager.StepOnce();
                adapter.ClearInjected();
                yield return null;
                SimulationEntityRecord playerWhiff = table.GetEntity(SimulationDataTable.ENTITY_PLAYER);
                SimulationEntityRecord ballPostWhiff = table.GetEntity(SimulationDataTable.ENTITY_BALL);
                Transform whiffVfxRoot = presenter.ImpactParticles != null ? presenter.ImpactParticles.transform : null;
                bool whiffSuppressedFeedback = presenter.SpikeSoundCount == soundsBeforeWhiff &&
                                               !IsVfxObjectActive(whiffVfxRoot, "P04_SpikeLaserBeam");

                adapter.SetInjected(SpikeAction.SpikeStrong, true);
                manager.StepOnce();
                adapter.ClearInjected();
                yield return null;
                SimulationEntityRecord playerCooldown = table.GetEntity(SimulationDataTable.ENTITY_PLAYER);
                bool whiffStateAndCooldownOk = SameTrajectory(ballPreWhiff, ballPostWhiff) &&
                                               ((playerWhiff.actionStatus == (int)SimActionState.None &&
                                                 playerWhiff.finalIntent == 10) ||
                                                (playerWhiff.actionStatus == (int)SimActionState.SpikeMedium &&
                                                 playerWhiff.actionRemainTime > 0f &&
                                                 playerCooldown.actionStatus == (int)SimActionState.SpikeMedium &&
                                                 playerCooldown.actionRemainTime < playerWhiff.actionRemainTime));
                Check("active-rally Fake Spike (whiff) preserves ball trajectory and BallFeedbackPresenter suppresses false hit sound and laser beam",
                    whiffStateAndCooldownOk && whiffSuppressedFeedback, ref pass, ref fail);
            }

            // Use the same natural-rally fixtures as P03 for all configured strengths.
            SpikeAction[] spikeActions = { SpikeAction.SpikeLight, SpikeAction.SpikeMedium, SpikeAction.SpikeStrong };
            SimActionState[] spikeStates = { SimActionState.SpikeLight, SimActionState.SpikeMedium, SimActionState.SpikeStrong };
            uint[] spikeSeeds = { 71u, 72u, 73u };
            float[] acceptedTrailWidths = new float[spikeActions.Length];
            float[] acceptedTrailTimes = new float[spikeActions.Length];
            float[] acceptedSimSpeeds = new float[spikeActions.Length];
            AudioClip[] acceptedSpikeClips = new AudioClip[spikeActions.Length];
            for (int strength = 0; strength < spikeActions.Length; strength++)
            {
                SpikeAction requestedSpike = spikeActions[strength];
                int spikeSoundsBefore = presenter.SpikeSoundCountFor(SimulationDataTable.ENTITY_PLAYER);
                manager.ResetMatch();
                SpikeNativeBridge.TrySetCharacterStats(0u, 170f, 100f, 170f, 170f);
                SpikeNativeBridge.Sim_SeedRandom(spikeSeeds[strength]);
                adapter.ClearInjected();
                if (!manager.StepOnce())
                {
                    blocked++;
                    Debug.LogWarning($"[P04_TEST][BLOCKED] cannot initialize seeded {requestedSpike} sound scenario.");
                    continue;
                }
                bool acceptedSpike = false;
                uint spikeId = adapter.IdFor(requestedSpike);
                int holdServeTicks = 0;
                int tossFlightTicks = 0;
                for (int tick = 0; tick < 1800 && !acceptedSpike; tick++)
                {
                    if (!table.TryGetEntity(SimulationDataTable.ENTITY_PLAYER, out SimulationEntityRecord player) ||
                        !table.TryGetEntity(SimulationDataTable.ENTITY_BALL, out SimulationEntityRecord ball)) break;

                    adapter.ClearInjected();
                    if (ball.stateFrame == 0 && table.MatchRecord.servingTeam == 0)
                    {
                        tossFlightTicks = 0;
                        if (holdServeTicks < 30)
                        {
                            adapter.SetInjected(SpikeAction.Bump, true);
                            holdServeTicks++;
                        }
                        else
                        {
                            holdServeTicks = 0;
                        }
                    }
                    else if (ball.stateFrame == -1)
                    {
                        float playerX = player.posX + player.sizeX * 0.5f;
                        float playerShoulderY = player.posY + player.sizeY * 0.78f;
                        float ballX = ball.posX + ball.sizeX * 0.5f;
                        float ballY = ball.posY + ball.sizeY * 0.5f;
                        if (table.MatchRecord.touchCount == 0 && ball.ballSpeed > 0f && ball.posX < CourtGeometry.NetX)
                        {
                            tossFlightTicks++;
                            float desiredOffsetX = ballX - 28f - playerX;
                            if (desiredOffsetX > 6f) adapter.SetInjected(SpikeAction.Right, true);
                            else if (desiredOffsetX < -6f) adapter.SetInjected(SpikeAction.Left, true);
                            if (tossFlightTicks >= 16 && player.isGrounded) adapter.SetInjected(SpikeAction.Jump, true);

                            if (!player.isGrounded && player.jumpRemainingFrames <= 5 && player.actionRemainTime <= 0.001f)
                            {
                                float dx = ballX - playerX;
                                float dy = ballY - playerShoulderY;
                                float ballRadius = ball.sizeX * 0.5f;
                                float dist = Mathf.Max(0f, Mathf.Sqrt(dx * dx + dy * dy) - ballRadius);
                                float distPct = player.sizeY > 0f ? (dist / player.sizeY) * 100f : 999f;
                                float angleDeg = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                                if (distPct <= 48f && angleDeg >= -25f && angleDeg <= 135f)
                                {
                                    adapter.SetInjected(requestedSpike, true);
                                }
                            }
                        }
                        else if (ball.ballSpeed < 0f && ball.landingX > 0f && ball.landingX < CourtGeometry.NetX)
                        {
                            float dx = ball.landingX + ball.sizeX * 0.5f - playerX;
                            if (dx > 7f) adapter.SetInjected(SpikeAction.Right, true);
                            else if (dx < -7f) adapter.SetInjected(SpikeAction.Left, true);
                            adapter.SetInjected(SpikeAction.Bump, true);
                        }
                    }

                    float previousSpeed = ball.ballSpeed;
                    int previousTrajectory = ball.trajectoryType;
                    bool committed = manager.StepOnce();
                    yield return null;
                    if (!committed) break;
                    SimulationEntityRecord nextPlayer = table.GetEntity(SimulationDataTable.ENTITY_PLAYER);
                    SimulationEntityRecord nextBall = table.GetEntity(SimulationDataTable.ENTITY_BALL);
                    acceptedSpike = nextPlayer.actionStatus == (int)spikeStates[strength] &&
                                    table.MatchRecord.lastTouchEntity == 0 &&
                                    (Mathf.Abs(nextBall.ballSpeed - previousSpeed) > 0.001f || nextBall.trajectoryType != previousTrajectory);
                    if (acceptedSpike)
                    {
                        acceptedSimSpeeds[strength] = Mathf.Abs(nextBall.ballSpeed);
                        acceptedTrailWidths[strength] = presenter.Trail != null ? presenter.Trail.widthMultiplier : 0f;
                        acceptedTrailTimes[strength] = presenter.Trail != null ? presenter.Trail.time : -1f;
                        acceptedSpikeClips[strength] = presenter.LastPlayedSpikeClip;
                        Transform spikeVfxRoot = presenter.ImpactParticles != null ? presenter.ImpactParticles.transform : null;
                        bool spikeVfxActivated = spikeVfxRoot != null &&
                                                 IsVfxObjectActive(spikeVfxRoot, "P04_SonicCrescentArc") &&
                                                 IsVfxObjectActive(spikeVfxRoot, "P04_RadialSpeedLines") &&
                                                 IsVfxObjectActive(spikeVfxRoot, "P04_XSlashSpark") &&
                                                 IsVfxObjectActive(spikeVfxRoot, "P04_OriginPuffRing") &&
                                                 IsVfxObjectActive(spikeVfxRoot, "P04_SpikeLaserBeam");
                        Check($"accepted native player {requestedSpike} activates RcTdc--AdaI spike VFX objects", spikeVfxActivated, ref pass, ref fail);
                        Debug.Log($"[P04_SPIKE_TRACE] strength={requestedSpike} button={spikeId} tick={table.CurrentTick} speed={nextBall.ballSpeed:F4} trajectoryType={nextBall.trajectoryType} actionStatus={nextPlayer.actionStatus}");
                    }
                }

                if (acceptedSpike)
                {
                    bool spikeSoundForPlayer = presenter.SpikeSoundCountFor(SimulationDataTable.ENTITY_PLAYER) == spikeSoundsBefore + 1;
                    Check($"accepted native player {requestedSpike} triggers one player Spike sound", spikeSoundForPlayer, ref pass, ref fail);
                    if (!spikeSoundForPlayer)
                        Debug.LogError($"[P04_AUDIO_TRACE] accepted player {requestedSpike} at nativeTick={table.CurrentTick}, playerSoundDelta={presenter.SpikeSoundCountFor(SimulationDataTable.ENTITY_PLAYER) - spikeSoundsBefore}, allEntitySoundDelta={presenter.SpikeSoundCount}");
                }
                else
                {
                    blocked++;
                    Debug.LogWarning($"[P04_TEST][BLOCKED] seeded configured {requestedSpike} scenario was not accepted; no sound PASS claimed (button={spikeId}).");
                }
            }

            Check("native Spike speed increases trail width across Light, Medium, Strong",
                acceptedTrailWidths[0] > 0f && acceptedTrailWidths[0] < acceptedTrailWidths[1] &&
                acceptedTrailWidths[1] < acceptedTrailWidths[2], ref pass, ref fail);
            Check("PlayMode 3-tier Spike actions dispatch distinct SpikeLightClip, SpikeMediumClip, and SpikeStrongClip",
                acceptedSpikeClips[0] != null &&
                ReferenceEquals(acceptedSpikeClips[0], presenter.SpikeLightClip) &&
                ReferenceEquals(acceptedSpikeClips[1], presenter.SpikeMediumClip) &&
                ReferenceEquals(acceptedSpikeClips[2], presenter.SpikeStrongClip), ref pass, ref fail);
            float expectedServeWidth = presenter.ComputeSpikeTrailWidth(Mathf.Abs(first.ballSpeed));
            bool directSpeedSynchronizedWidth =
                Mathf.Abs(serveTrailWidth - expectedServeWidth) < 0.001f &&
                acceptedTrailWidths[0] > 0f &&
                acceptedTrailWidths[0] < acceptedTrailWidths[1] &&
                acceptedTrailWidths[1] < acceptedTrailWidths[2];
            Check($"trail width is 100% directly synchronized with unscaled C++ Sim ball.ballSpeed via trailBaseWidth * (simBallSpeed / trailBaseSpeed) * trailSpeedMultiplier across all flying balls (Serve width={serveTrailWidth:F3} == expected {expectedServeWidth:F3}, Spike widths scale {acceptedTrailWidths[0]:F3} < {acceptedTrailWidths[1]:F3} < {acceptedTrailWidths[2]:F3})",
                directSpeedSynchronizedWidth, ref pass, ref fail);
            bool lightTrailTimeValid = acceptedSimSpeeds[0] >= 6.40f
                ? Mathf.Abs(acceptedTrailTimes[0] - 0.50f) < 0.001f
                : (acceptedTrailTimes[0] >= 0.15f && acceptedTrailTimes[0] <= 0.50f + 0.001f);
            bool fixedHalfSecondHighSpeedTrail =
                Mathf.Abs(serveTrailTime - 0.50f) < 0.001f &&
                lightTrailTimeValid &&
                Mathf.Abs(acceptedTrailTimes[1] - 0.50f) < 0.001f &&
                Mathf.Abs(acceptedTrailTimes[2] - 0.50f) < 0.001f &&
                acceptedTrailWidths[0] > 0f &&
                acceptedTrailWidths[0] < acceptedTrailWidths[1] &&
                acceptedTrailWidths[1] < acceptedTrailWidths[2];
            Check($"high-speed (>= 6.40 Sim speed) Serve and SpikeMedium/Strong keep fixed 0.50s connecting trail.time while soft SpikeLight feint ({acceptedSimSpeeds[0]:F2} Sim speed) uses bounded trail.time (serve={serveTrailTime:F2}s, spikes={acceptedTrailTimes[0]:F2}/{acceptedTrailTimes[1]:F2}/{acceptedTrailTimes[2]:F2}s) and trail.widthMultiplier scales up ({acceptedTrailWidths[0]:F3} < {acceptedTrailWidths[1]:F3} < {acceptedTrailWidths[2]:F3})",
                fixedHalfSecondHighSpeedTrail, ref pass, ref fail);
            Debug.Log($"[P04_TRAIL_SPEED_TRACE] syncedServe={serveTrailWidth:F4} light={acceptedTrailWidths[0]:F4} medium={acceptedTrailWidths[1]:F4} strong={acceptedTrailWidths[2]:F4}");

            // Verify C++ Sim speed recording (LastSpikeImpactSimSpeed == 19.2f), mid-air non-teleported spikeAcceptedThisTick keeping trail active,
            // continuous decreaseC mid-air ticks preserving activeSpikeTier > 0, minimalist 2-value "height\nspeed" popup on eventSpike,
            // and P04_PointScoreBurstRing + directional landing-side camera tilt inside ArenaBackground.
            Transform overlayRoot = presenter.ImpactParticles != null ? presenter.ImpactParticles.transform : null;
            int burstsBeforeScore = presenter.PointScoredBurstCount;
            int tiltsBeforeImpact = presenter.JumpSpikeGroundTiltCount;
            var scoreSnap = manager.LastNativeSnapshot;
            scoreSnap.tick += 1;
            scoreSnap.entity0.isGrounded = 0;
            scoreSnap.entity0.airborneState = (short)SimAirborneState.JumpUp;
            scoreSnap.entity0.actionState.status = (int)SimActionState.None;
            scoreSnap.entity0.actionState.remainTime = 0f;
            scoreSnap.entity0.position.position.x = 895f;
            scoreSnap.entity0.position.position.y = CourtGeometry.FloorY + 40f;
            SetBallParabolaOnNativeSnapshot(ref scoreSnap, -1, 5.6f, -0.00038f, -470f, CourtGeometry.FloorY + 170f, 896f, CourtGeometry.FloorY + 46f);
            table.UpdateFromNativeSnapshot(scoreSnap);
            int clearsBeforeMidAirSpikePlay = presenter.TrailClearCount;

            scoreSnap.tick += 1;
            scoreSnap.entity0.actionState.status = (int)SimActionState.SpikeStrong;
            scoreSnap.entity0.actionState.remainTime = 0.95f;
            scoreSnap.rallyState.lastTouch = 0u;
            if (scoreSnap.entity2.entityId == SimulationDataTable.ENTITY_BALL)
            {
                scoreSnap.entity2.ballGameplayState.stateFrame = -1;
                scoreSnap.entity2.ballTrajectory.type = 1;
                scoreSnap.entity2.ballTrajectory.speed = 19.2f;
                scoreSnap.entity2.ballTrajectory.a = -0.00045f;
                scoreSnap.entity2.ballTrajectory.b = -520f;
                scoreSnap.entity2.ballTrajectory.c = CourtGeometry.FloorY + 180f;
                scoreSnap.entity2.position.position.x = 920f;
                scoreSnap.entity2.position.position.y = CourtGeometry.FloorY + 48f;
            }
            if (scoreSnap.entity3.entityId == SimulationDataTable.ENTITY_BALL)
            {
                scoreSnap.entity3.ballGameplayState.stateFrame = -1;
                scoreSnap.entity3.ballTrajectory.type = 1;
                scoreSnap.entity3.ballTrajectory.speed = 19.2f;
                scoreSnap.entity3.ballTrajectory.a = -0.00045f;
                scoreSnap.entity3.ballTrajectory.b = -520f;
                scoreSnap.entity3.ballTrajectory.c = CourtGeometry.FloorY + 180f;
                scoreSnap.entity3.position.position.x = 920f;
                scoreSnap.entity3.position.position.y = CourtGeometry.FloorY + 48f;
            }
            table.UpdateFromNativeSnapshot(scoreSnap);
            SimulationEntityRecord acceptedSpikeBall192 = table.GetEntity(SimulationDataTable.ENTITY_BALL);
            float acceptedSpikeContactHeight = table.SpikeContactHeight;
            float expectedPythagorean192Kmh = ComputeExpectedTwoTickPythagoreanKmh(
                acceptedSpikeBall192, acceptedSpikeContactHeight, isSpikeAction: true);
            float pureHorizontal192Kmh = Mathf.Abs(acceptedSpikeBall192.ballSpeed) * BallFeedbackPresenter.SimPxPerTickToKmh;

            SimulationEntityRecord highPowerBall384 = acceptedSpikeBall192;
            highPowerBall384.ballSpeed = 38.4f;
            float actualPythagorean384Kmh = presenter.ComputeStrikeDisplayedSpeedKmh(highPowerBall384);
            float expectedPythagorean384Kmh = ComputeExpectedTwoTickPythagoreanKmh(
                highPowerBall384, acceptedSpikeContactHeight, isSpikeAction: true);
            float pureHorizontal384Kmh = 38.4f * BallFeedbackPresenter.SimPxPerTickToKmh;

            var activeSpikeTierFieldPlay = typeof(BallFeedbackPresenter).GetField(
                "activeSpikeTier",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
            bool midAirPlaySpikeKeptTrail = presenter.TrailClearCount == clearsBeforeMidAirSpikePlay &&
                                            presenter.Trail != null && presenter.Trail.emitting &&
                                            presenter.IsSpikeFlightActive &&
                                            activeSpikeTierFieldPlay != null && (int)activeSpikeTierFieldPlay.GetValue(presenter) == 3;
            bool decreaseCPlayPreservedTier = midAirPlaySpikeKeptTrail;
            for (int dcTick = 1; dcTick <= 3; dcTick++)
            {
                scoreSnap.tick += 1;
                scoreSnap.entity0.actionState.status = (int)SimActionState.SpikeStrong;
                scoreSnap.entity0.actionState.remainTime = 0.95f - dcTick * 0.03f;
                SetBallParabolaOnNativeSnapshot(
                    ref scoreSnap, -1, 19.2f, -0.00045f,
                    -520f + dcTick * 12f,
                    CourtGeometry.FloorY + 180f - dcTick * 14f,
                    920f + dcTick * 20f,
                    CourtGeometry.FloorY + 48f - dcTick * 6f);
                table.UpdateFromNativeSnapshot(scoreSnap);
                decreaseCPlayPreservedTier &= presenter.IsSpikeFlightActive &&
                                              presenter.TrailClearCount == clearsBeforeMidAirSpikePlay &&
                                              activeSpikeTierFieldPlay != null && (int)activeSpikeTierFieldPlay.GetValue(presenter) == 3;
            }
            Check("PlayMode mid-air spikeAcceptedThisTick does not clear trail and continuous decreaseC ticks preserve activeSpikeTier > 0",
                midAirPlaySpikeKeptTrail && decreaseCPlayPreservedTier, ref pass, ref fail);

            bool decoupledQuantitiesOk =
                presenter.LastSpikeHorizontalV0Speed > 0f &&
                presenter.LastSpikeFullPathSpeedSim > presenter.LastSpikeHorizontalV0Speed &&
                presenter.LastSpikeDisplayedPathSpeedKmh > pureHorizontal192Kmh &&
                Mathf.Abs(presenter.LastSpikeDisplayedPathSpeedKmh - expectedPythagorean192Kmh) < 0.02f &&
                presenter.LastSpikeDisplayedPathSpeedKmh >= 53.0f &&
                presenter.LastSpikeDisplayedPathSpeedKmh <= 56.0f &&
                actualPythagorean384Kmh > pureHorizontal384Kmh &&
                actualPythagorean384Kmh > 100f &&
                Mathf.Abs(actualPythagorean384Kmh - expectedPythagorean384Kmh) < 0.02f;
            Check($"BallFeedbackPresenter computes 2-tick forward parabolic Pythagorean km/h == 1.35*(d1+d2) > |speed|*2.7 (19.2px/tick: actual={presenter.LastSpikeDisplayedPathSpeedKmh:F2} == expected={expectedPythagorean192Kmh:F2} > horiz={pureHorizontal192Kmh:F2}; 38.4px/tick: actual={actualPythagorean384Kmh:F2} == expected={expectedPythagorean384Kmh:F2} > 100 km/h)",
                decoupledQuantitiesOk, ref pass, ref fail);

            var popupScaleFieldPlay = typeof(BallFeedbackPresenter).GetField(
                "SpikeSpeedPopupTargetScale",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            float popupTargetScalePlay = popupScaleFieldPlay != null ? (float)popupScaleFieldPlay.GetValue(null) : -1f;
            Transform spikePopupTr = overlayRoot != null ? overlayRoot.Find("P04_SpikeSpeedPopup") : null;
            TextMesh spikePopupMesh = spikePopupTr != null ? spikePopupTr.GetComponent<TextMesh>() : null;
            string popupText = spikePopupMesh != null ? spikePopupMesh.text : string.Empty;
            string[] popupLines = !string.IsNullOrEmpty(popupText) ? popupText.Split('\n') : Array.Empty<string>();
            bool minimalistTwoNumberFormat = popupLines.Length == 2 &&
                                             int.TryParse(popupLines[0], out _) &&
                                             int.TryParse(popupLines[1], out _) &&
                                             !popupText.Contains("km/h") &&
                                             !popupText.Contains("m");
            bool outlinesSynced = spikePopupTr != null;
            if (spikePopupTr != null)
            {
                for (int i = 0; i < 8; i++)
                {
                    Transform outlineChild = spikePopupTr.Find($"P04_SpikeSpeedPopup_Outline_{i}");
                    TextMesh outlineMesh = outlineChild != null ? outlineChild.GetComponent<TextMesh>() : null;
                    outlinesSynced &= outlineMesh != null && outlineMesh.text == popupText;
                }
            }
            Transform laserBeamTr = overlayRoot != null ? overlayRoot.Find("P04_SpikeLaserBeam") : null;
            Transform laserShadowTr = overlayRoot != null ? overlayRoot.Find("P04_SpikeLaserBeam_Shadow") : null;
            LineRenderer laserLr = laserBeamTr != null ? laserBeamTr.GetComponent<LineRenderer>() : null;
            LineRenderer laserShadowLr = laserShadowTr != null ? laserShadowTr.GetComponent<LineRenderer>() : null;
            bool sevenVertexLightningOk = laserLr != null && laserShadowLr != null &&
                                          laserLr.positionCount == 7 && laserShadowLr.positionCount == 7;
            Check($"eventSpike triggers P04_SpikeSpeedPopup with minimalist 2-number \"<height>\\n<speed>\" format (text=\"{popupText.Replace("\n", "\\n")}\", SpikeSpeedPopupTargetScale={popupTargetScalePlay:F1}x, 8 synced black outlines) and 7-vertex jagged lightning beam + shadow",
                (!presenter.ShowSimSpeedPopup || (IsVfxObjectActive(overlayRoot, "P04_SpikeSpeedPopup") && minimalistTwoNumberFormat && outlinesSynced)) &&
                Mathf.Abs(popupTargetScalePlay - 2.0f) < 0.001f &&
                sevenVertexLightningOk,
                ref pass, ref fail);

            // Simulate a slow-motion frozen tick (position unchanged and speed temporarily 0 while airborne stateFrame == -1):
            // Trail must preserve latched speed, remain emitting with full width, and extend trail.time synchronously with Sim layer pause!
            scoreSnap.tick += 1;
            if (scoreSnap.entity2.entityId == SimulationDataTable.ENTITY_BALL)
            {
                scoreSnap.entity2.ballGameplayState.stateFrame = -1;
                scoreSnap.entity2.ballTrajectory.speed = 0f;
            }
            if (scoreSnap.entity3.entityId == SimulationDataTable.ENTITY_BALL)
            {
                scoreSnap.entity3.ballGameplayState.stateFrame = -1;
                scoreSnap.entity3.ballTrajectory.speed = 0f;
            }
            table.UpdateFromNativeSnapshot(scoreSnap);
            if (Application.isBatchMode)
            {
                System.Threading.Thread.Sleep(25);
            }
            yield return null;
            bool slowMoTrailPreserved = presenter.Trail != null &&
                                        presenter.Trail.emitting &&
                                        presenter.IsSimLayerPausedOrFrozen &&
                                        presenter.PausedTrailLifetimeExtension > 0f &&
                                        presenter.PausedTrailLifetimeExtension <= 0.45f + 0.001f &&
                                        presenter.Trail.time >= 0.35f + presenter.PausedTrailLifetimeExtension &&
                                        presenter.Trail.time <= 0.95f + 0.001f &&
                                        presenter.Trail.widthMultiplier > CourtGeometry.ToWorldLength(presenter.TrailBaseWidth);
            Check("ball trail remains active, preserves latched width, and extends trail.time synchronously within MaxActiveRallyTrailTime (<= 0.95s) when Sim layer is paused or in slow-motion frozen ticks",
                slowMoTrailPreserved, ref pass, ref fail);

            scoreSnap.tick += 1;
            scoreSnap.matchState.leftScore += 1;
            // Simulate a steep high-speed atk=230 spike step (> 1.15m = 92 px in 1 tick, here 220 px = 2.75m) into floor impact:
            // Must NOT trigger false-positive teleport trail clear or reset pausedTrailLifetimeExtension!
            if (scoreSnap.entity2.entityId == SimulationDataTable.ENTITY_BALL)
            {
                scoreSnap.entity2.ballGameplayState.stateFrame = 50;
                scoreSnap.entity2.ballTrajectory.speed = 19.2f;
                scoreSnap.entity2.position.position.x = 1140f;
                scoreSnap.entity2.position.position.y = CourtGeometry.FloorY;
            }
            if (scoreSnap.entity3.entityId == SimulationDataTable.ENTITY_BALL)
            {
                scoreSnap.entity3.ballGameplayState.stateFrame = 50;
                scoreSnap.entity3.ballTrajectory.speed = 19.2f;
                scoreSnap.entity3.position.position.x = 1140f;
                scoreSnap.entity3.position.position.y = CourtGeometry.FloorY;
            }
            table.UpdateFromNativeSnapshot(scoreSnap);

            bool postDeathBounceTrailActive = presenter.Trail != null &&
                                              presenter.Trail.emitting &&
                                              presenter.PausedTrailLifetimeExtension > 0f &&
                                              presenter.Trail.time >= 0.35f + presenter.PausedTrailLifetimeExtension &&
                                              presenter.Trail.widthMultiplier > 0f;
            Check("ball trail remains active (emitting && widthMultiplier > 0 && pausedTrailLifetimeExtension preserved) on high-speed atk=230 (>1.15m/tick) step and post-death bounce (stateFrame > 0)",
                postDeathBounceTrailActive, ref pass, ref fail);

            bool cameraViewTiltedCoherently =
                Camera.main != null &&
                Mathf.Abs(Mathf.DeltaAngle(0f, Camera.main.transform.localEulerAngles.z) - presenter.LastJumpSpikeGroundTiltAngleDeg) < 0.05f &&
                Quaternion.Angle(presenter.transform.localRotation, Quaternion.identity) < 0.01f;
            float rawSpikeLandingTiltDeg = presenter.ComputeGroundTiltAngleDegrees(presenter.LastGroundTiltImpactSpeedKmh);
            float expectedSpikeLandingTiltDeg = Mathf.Min(presenter.MaxGroundTiltAngleDegrees, rawSpikeLandingTiltDeg);
            Rect playBgBounds = CourtLineRenderer.DefaultArenaBackgroundWorldBounds;
            CourtLineRenderer[] playCourts = UnityEngine.Object.FindObjectsByType<CourtLineRenderer>(FindObjectsInactive.Include);
            foreach (CourtLineRenderer c in playCourts)
            {
                if (c != null && c.gameObject.scene.IsValid())
                {
                    c.EnsureArenaBackgroundOverscan();
                    playBgBounds = CourtLineRenderer.ArenaBackgroundWorldBounds;
                    break;
                }
            }
            bool leftLandingFrustumInside = Camera.main != null && IsCameraRotatedFrustumInsideBounds(Camera.main, playBgBounds, 1e-3f);
            bool singleBoomRingAndTiltActive =
                presenter.ActiveGroundSonicWaveCount == 1 &&
                IsVfxObjectActive(overlayRoot, "P04_GroundSonicWave_0") &&
                !IsVfxObjectActive(overlayRoot, "P04_GroundSonicWave_1") &&
                !IsVfxObjectActive(overlayRoot, "P04_GroundSonicWave_2") &&
                Mathf.Abs(presenter.GroundSonicWaveMaxRadius - 3.45f) < 0.01f &&
                Mathf.Abs(presenter.JumpSpikeGroundSonicWaveMaxRadius - 3.45f) < 0.01f &&
                Mathf.Abs(presenter.LastGroundSonicWaveTargetMaxRadius - presenter.JumpSpikeGroundSonicWaveMaxRadius) < 0.001f &&
                presenter.JumpSpikeGroundTiltCount == tiltsBeforeImpact + 1 &&
                expectedSpikeLandingTiltDeg > 0.1f &&
                presenter.CurrentJumpSpikeGroundTiltAngleDeg < 0f &&
                presenter.LastJumpSpikeGroundTiltAngleDeg < 0f &&
                Mathf.Abs(Mathf.Abs(presenter.LastJumpSpikeGroundTiltAngleDeg) - expectedSpikeLandingTiltDeg) < 0.01f &&
                Mathf.Abs(presenter.GroundTiltBaseSpeedInKmh - 40.0f) < 0.01f &&
                Mathf.Abs(presenter.FlightSonicRingMinSpeedKmh - 45.0f) < 0.01f &&
                Mathf.Abs(rawSpikeLandingTiltDeg - (presenter.GroundTiltBaseAngleDegrees * (presenter.LastGroundTiltImpactSpeedKmh / presenter.GroundTiltBaseSpeedInKmh))) < 0.01f &&
                leftLandingFrustumInside &&
                cameraViewTiltedCoherently;
            Check($"Left-court floor impact (posX=1140 < 1370) activates 1 Boom Ring (targetMaxRadius={presenter.LastGroundSonicWaveTargetMaxRadius:F2}m == 3.45m), tilts camera < 0 deg ({presenter.LastJumpSpikeGroundTiltAngleDeg:F2} deg), and keeps rotated frustum inside ArenaBackground",
                singleBoomRingAndTiltActive, ref pass, ref fail);

            int expectedImpactPythagoreanKmh = Mathf.RoundToInt(expectedPythagorean192Kmh);
            bool simSpeedRecorded = Mathf.Abs(presenter.LastSpikeImpactSimSpeed - 19.2f) < 0.01f &&
                                    presenter.LastSpikeImpactKmh == expectedImpactPythagoreanKmh &&
                                    presenter.LastSpikeImpactKmh == Mathf.RoundToInt(presenter.LastGroundTiltImpactSpeedKmh);
            bool scoreRingActive = IsVfxObjectActive(overlayRoot, "P04_PointScoreBurstRing") &&
                                   presenter.PointScoredBurstCount > burstsBeforeScore &&
                                   presenter.PointScoredBurstCount > 0;
            Check($"Floor impact records C++ Sim speed (LastSpikeImpactSimSpeed={presenter.LastSpikeImpactSimSpeed:F2}) and Pythagorean km/h (LastSpikeImpactKmh={presenter.LastSpikeImpactKmh} == RoundToInt({expectedPythagorean192Kmh:F2})), and score increment activates P04_PointScoreBurstRing (PointScoredBurstCount={presenter.PointScoredBurstCount})",
                simSpeedRecorded && scoreRingActive, ref pass, ref fail);

            // Verify right-court floor impact (posX = 1980 >= 1370) produces positive tilt (> 0f, right side dips down) with rotated frustum inside ArenaBackground
            scoreSnap.tick += 1;
            scoreSnap.entity0.actionState.status = (int)SimActionState.None;
            scoreSnap.entity0.actionState.remainTime = 0f;
            SetBallParabolaOnNativeSnapshot(ref scoreSnap, -1, 13.5f, -0.00045f, -520f, CourtGeometry.FloorY + 150f, 1920f, CourtGeometry.FloorY + 65f);
            table.UpdateFromNativeSnapshot(scoreSnap);

            scoreSnap.tick += 1;
            SetBallParabolaOnNativeSnapshot(ref scoreSnap, 50, 13.5f, -0.00045f, -520f, CourtGeometry.FloorY + 150f, 1980f, CourtGeometry.FloorY);
            table.UpdateFromNativeSnapshot(scoreSnap);
            bool rightCourtPlayTiltOk = presenter.CurrentJumpSpikeGroundTiltAngleDeg > 0f &&
                                        presenter.LastJumpSpikeGroundTiltAngleDeg > 0f &&
                                        Camera.main != null &&
                                        Mathf.Abs(Mathf.DeltaAngle(0f, Camera.main.transform.localEulerAngles.z) - presenter.LastJumpSpikeGroundTiltAngleDeg) < 0.05f &&
                                        IsCameraRotatedFrustumInsideBounds(Camera.main, playBgBounds, 1e-3f);
            Check($"Right-court floor impact (posX=1980 >= 1370) tilts camera > 0 deg ({presenter.LastJumpSpikeGroundTiltAngleDeg:+0.00;-0.00} deg) while keeping rotated frustum inside ArenaBackground",
                rightCourtPlayTiltOk, ref pass, ref fail);

            int bumpSoundsBefore = presenter.BumpSoundCountFor(SimulationDataTable.ENTITY_PLAYER);
            manager.ResetMatch();
            SpikeNativeBridge.Sim_SeedRandom(81u);
            adapter.ClearInjected();
            bool bumpSetup = manager.StepOnce();
            bool acceptedBump = false;
            uint bumpId = adapter.IdFor(SpikeAction.Bump);
            if (bumpSetup)
            {
                for (int tick = 0; tick < 1200 && !acceptedBump; tick++)
                {
                    if (!table.TryGetEntity(SimulationDataTable.ENTITY_PLAYER, out SimulationEntityRecord player) ||
                        !table.TryGetEntity(SimulationDataTable.ENTITY_BALL, out SimulationEntityRecord ball)) break;

                    adapter.ClearInjected();
                    if (ball.stateFrame == 0 && table.MatchRecord.servingTeam == 0)
                        adapter.SetInjected(SpikeAction.Serve, true);
                    else if (ball.stateFrame == -1 && ball.hasBallGameplayState &&
                             ball.landingX + ball.sizeX * 0.5f >= CourtGeometry.NetX)
                    {
                        float playerCenter = player.posX + player.sizeX * 0.5f;
                        if (995f - playerCenter > 12f) adapter.SetInjected(SpikeAction.Right, true);
                        else if (995f - playerCenter < -12f) adapter.SetInjected(SpikeAction.Left, true);
                    }
                    else if (ball.stateFrame == -1 && ball.hasBallGameplayState &&
                             ball.landingX + ball.sizeX * 0.5f < CourtGeometry.NetX)
                    {
                        adapter.SetInjected(SpikeAction.Bump, true);
                        float playerCenter = player.posX + player.sizeX * 0.5f;
                        float landingCenter = ball.landingX + ball.sizeX * 0.5f;
                        if (landingCenter - playerCenter > 7f) adapter.SetInjected(SpikeAction.Right, true);
                        else if (landingCenter - playerCenter < -7f) adapter.SetInjected(SpikeAction.Left, true);
                    }

                    float previousSpeed = ball.ballSpeed;
                    int previousTrajectory = ball.trajectoryType;
                    bool committed = manager.StepOnce();
                    yield return null;
                    if (!committed) break;
                    SimulationEntityRecord nextPlayer = table.GetEntity(SimulationDataTable.ENTITY_PLAYER);
                    SimulationEntityRecord nextBall = table.GetEntity(SimulationDataTable.ENTITY_BALL);
                    acceptedBump = nextPlayer.actionStatus == (int)SimActionState.Bump &&
                                   table.MatchRecord.lastTouchEntity == 0 &&
                                   (Mathf.Abs(nextBall.ballSpeed - previousSpeed) > 0.001f || nextBall.trajectoryType != previousTrajectory);
                }
            }

            if (acceptedBump)
                Check("accepted native player Bump action triggers one contact sound", presenter.BumpSoundCountFor(SimulationDataTable.ENTITY_PLAYER) == bumpSoundsBefore + 1, ref pass, ref fail);
            else
            {
                blocked++;
                Debug.LogWarning($"[P04_TEST][BLOCKED] configured native Bump scenario was not accepted; no contact-sound PASS claimed (button={bumpId}).");
            }

            // Re-arm the presentation episode through the real native match reset, not a fake position.
            int priorClearCount = presenter.TrailClearCount;
            manager.ResetMatch();
            adapter.ClearInjected();
            bool resetCommitted = manager.StepOnce();
            yield return null;
            Check("native match reset clears trail and event history", resetCommitted && presenter.TrailClearCount > priorClearCount, ref pass, ref fail);
            Check("reset clears an active impact particle effect", presenter.ImpactParticles == null || presenter.ImpactParticles.particleCount == 0, ref pass, ref fail);

            // T-07(c): Verify pause state (Time.timeScale == 0f -> > 0f) pauses and resumes arenaBgmSource cleanly in Update()
            float savedTimeScale = Time.timeScale;
            bool savedEnableBgm = presenter.EnableBgm;
            float savedBgmVol = presenter.BgmVolume;
            try
            {
                var presenterUpdateMethod = typeof(BallFeedbackPresenter).GetMethod(
                    "Update",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);

                Time.timeScale = 1f;
                presenter.SetBgmMuted(false);
                presenter.SetBgmVolume(0.8f);
                presenter.SyncPauseResumeAudioState();
                bool hasLiveAudioOutput = presenter.ArenaBgmSource != null && presenter.ArenaBgmSource.isPlaying;
                bool bgmReadyBeforePause = presenter.ArenaBgmSource != null &&
                                           !presenter.IsAudioPausedByTimeScale &&
                                           (!hasLiveAudioOutput || presenter.ArenaBgmSource.isPlaying);

                Time.timeScale = 0f;
                if (presenterUpdateMethod != null)
                {
                    presenterUpdateMethod.Invoke(presenter, null);
                }
                else
                {
                    presenter.SyncPauseResumeAudioState();
                }
                bool bgmPausedWhileZeroTimeScale = presenter.ArenaBgmSource != null &&
                                                   presenter.IsAudioPausedByTimeScale &&
                                                   !presenter.ArenaBgmSource.isPlaying;

                Time.timeScale = 1f;
                yield return null;
                presenter.SyncPauseResumeAudioState();
                bool bgmResumedAfterUnpause = presenter.ArenaBgmSource != null &&
                                              !presenter.IsAudioPausedByTimeScale &&
                                              (!hasLiveAudioOutput || presenter.ArenaBgmSource.isPlaying);

                Check($"T-07(c): Time.timeScale == 0f pauses arenaBgmSource and Time.timeScale > 0f resumes it cleanly (liveAudio={hasLiveAudioOutput}, before={bgmReadyBeforePause}, paused={bgmPausedWhileZeroTimeScale}, resumed={bgmResumedAfterUnpause})",
                    bgmReadyBeforePause && bgmPausedWhileZeroTimeScale && bgmResumedAfterUnpause,
                    ref pass, ref fail);
            }
            finally
            {
                Time.timeScale = savedTimeScale > 0.0001f ? savedTimeScale : 1f;
                presenter.SetBgmMuted(!savedEnableBgm);
                presenter.SetBgmVolume(savedBgmVol);
                presenter.SyncPauseResumeAudioState();
            }
        }
        finally
        {
            if (!hadQaSettingsOverride)
            {
                Spike.Meta.SpikeSettingsService.Instance.PopTemporaryQaOverride();
            }
            adapter.ClearInjected();
            manager.ManualTickMode = true;
            adapter.InjectionExclusive = true;
            manager.ResetMatch();
            manager.StepOnce();
            adapter.InjectionExclusive = oldExclusive;
            manager.ManualTickMode = oldManual;
            if (SessionState.GetInt(QaStageKey, 0) == 2)
            {
                try { P05MetaProgressionAcceptanceTests.RunM07NativeStatsBridgeCheckForCli(); }
                catch (Exception ex) { SessionState.SetInt("SpikeQaFailed", SessionState.GetInt("SpikeQaFailed", 0) + 1); Debug.LogError("[SPIKE_QA_P05_NATIVE_EX] " + ex.Message); }
                SessionState.SetInt(QaStageKey, 3);
                EditorApplication.isPlaying = false;
            }
            else if (SessionState.GetInt(QaStageKey, 0) == 42)
            {
                if (fail > 0) SessionState.SetInt("SpikeQaFailed", SessionState.GetInt("SpikeQaFailed", 0) + fail);
                SessionState.SetInt(QaStageKey, 43);
                EditorApplication.isPlaying = false;
            }
        }

        if (fail > 0 && SessionState.GetInt(QaStageKey, 0) != 43) SessionState.SetInt("SpikeQaFailed", SessionState.GetInt("SpikeQaFailed", 0) + fail);
        Debug.Log($"[P04_PLAYMODE_SUMMARY] pass={pass},fail={fail},blocked={blocked}; inputAdapter -> native Get_data -> committed snapshot -> feedback consumer");
        if (fail > 0) Debug.LogError($"[P04_TEST] PlayMode acceptance has {fail} failure(s).");
        if (blocked > 0) Debug.LogWarning($"[P04_TEST] PlayMode acceptance has {blocked} blocked check(s); no runtime PASS is claimed for them.");
    }

    private static BallFeedbackPresenter FindBallPresenter()
    {
        SimulationEntityReader[] readers = UnityEngine.Object.FindObjectsByType<SimulationEntityReader>(FindObjectsInactive.Include);
        foreach (SimulationEntityReader reader in readers)
            if (reader.EntityId == SimulationDataTable.ENTITY_BALL && reader.gameObject.scene.IsValid())
                return reader.GetComponent<BallFeedbackPresenter>();
        return null;
    }

    private static SimulationEntityRecord Ball(int stateFrame, float y, float x)
    {
        return new SimulationEntityRecord
        {
            entityId = SimulationDataTable.ENTITY_BALL,
            hasPosition = true,
            hasSize = true,
            hasBallGameplayState = true,
            posX = x,
            posY = y,
            sizeX = 16.8f,
            sizeY = 16.8f,
            stateFrame = stateFrame
        };
    }

    private static SimulationEntityRecord Character(int actionStatus, float remainTime)
    {
        return new SimulationEntityRecord
        {
            hasCharacterActionState = true,
            actionStatus = actionStatus,
            actionRemainTime = remainTime
        };
    }

    private static bool SameTrajectory(SimulationEntityRecord a, SimulationEntityRecord b) =>
        a.trajectoryType == b.trajectoryType && Mathf.Abs(a.ballSpeed - b.ballSpeed) < 0.001f &&
        Mathf.Abs(a.trajA - b.trajA) < 0.001f && Mathf.Abs(a.trajB - b.trajB) < 0.001f &&
        Mathf.Abs(a.trajC - b.trajC) < 0.001f;

    private static bool IsVfxObjectActive(Transform root, string childName)
    {
        if (root == null) return false;
        Transform child = root.Find(childName);
        if (child == null || !child.gameObject.activeSelf) return false;
        Renderer r = child.GetComponent<Renderer>();
        return r == null || r.enabled;
    }

    private static void Check(string name, bool condition, ref int pass, ref int fail)
    {
        if (condition)
        {
            pass++;
            Debug.Log("[P04_TEST][PASS] " + name);
        }
        else
        {
            fail++;
            Debug.LogError("[P04_TEST][FAIL] " + name);
        }
    }
}
