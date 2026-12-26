using System;
using Simulation;
using Spike.Meta;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Spike.UI.Meta
{
    /// <summary>
    /// Centralized Scene & Stage Transition Asset/Overlay/VFX Cleaner:
    /// - Purges lingering transient VFX (ball trails, sonic rings, 48-dot trajectory preview, spike HUD, particles),
    ///   settles/clears active NightTicket UI tweens, and force-closes stale modals/overlays before and during
    ///   every scene transition or in-place stage switch.
    /// - Releases unreferenced Resources textures/sprites/audio asynchronously via Resources.UnloadUnusedAssets()
    ///   so 5440x2720 stage backgrounds and previous-scene assets never stay stuck across scenes.
    /// </summary>
    public static class SpikeSceneTransitionCleaner
    {
        private static bool hooksRegistered;
        private static AsyncOperation activeUnloadOp;
        private static float lastUnloadRealtime = -99f;
        private const float MinUnloadIntervalSeconds = 0.35f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            if (hooksRegistered)
            {
                SceneManager.sceneUnloaded -= OnSceneUnloaded;
                SceneManager.sceneLoaded -= OnSceneLoaded;
                hooksRegistered = false;
            }
            activeUnloadOp = null;
            lastUnloadRealtime = -99f;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void EnsureRegistered()
        {
            if (hooksRegistered) return;
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
            SceneManager.sceneUnloaded += OnSceneUnloaded;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            hooksRegistered = true;
        }

        /// <summary>
        /// Call immediately when leaving a scene, closing the transition shutter, or restarting/advancing a stage.
        /// Default unloadUnusedAssets is false during live transitions to avoid synchronous PreloadManager
        /// MarkDependencies + GC stalls and texture cache eviction across scene switches.
        /// </summary>
        public static void PurgeBeforeSceneOrMatchSwitch(bool unloadUnusedAssets = false, bool isInPlaceCourtSwitch = false)
        {
            // 1. Settle/cancel any active UI tweens from the outgoing view
            NightTicketUiMotion.SettleAllImmediately();

            // 2. Dismiss transient modals & match result overlays so they never leak across scenes
            SpikeMatchResultOverlay.DismissIfPresent();
            if (!isInPlaceCourtSwitch)
            {
                SpikeDailyGiftModal.ForceCloseAndCleanupOnSceneExit();
            }

            // 3. Clear any active court VFX (trails, sonic rings, 48-dot preview, spike speed HUD, particles)
            PurgeActiveCourtFeedbackPresenters();

            // 4. Refresh stage background when switching stages/modes in-place
            if (isInPlaceCourtSwitch)
            {
                GameplayStageBackgroundController[] bgControllers =
                    UnityEngine.Object.FindObjectsByType<GameplayStageBackgroundController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                for (int i = 0; i < bgControllers.Length; i++)
                {
                    if (bgControllers[i] != null)
                    {
                        bgControllers[i].ApplySessionBackground();
                    }
                }
            }

            // 5. Schedule async unload of unreferenced Resources assets
            if (unloadUnusedAssets)
            {
                RequestUnloadUnusedAssetsSafe();
            }
        }

        public static void PurgeActiveCourtFeedbackPresenters()
        {
            if (!Application.isPlaying) return;
            Presentation.Feedback.BallFeedbackPresenter[] presenters =
                UnityEngine.Object.FindObjectsByType<Presentation.Feedback.BallFeedbackPresenter>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < presenters.Length; i++)
            {
                if (presenters[i] != null)
                {
                    presenters[i].PurgeTransientVfxForSceneOrStageTransition();
                }
            }
        }

        private static void OnSceneUnloaded(Scene unloadedScene)
        {
            _ = unloadedScene;
            if (!Application.isPlaying) return;

            SpikeDailyGiftModal.ForceCloseAndCleanupOnSceneExit();
        }

        private static void OnSceneLoaded(Scene loadedScene, LoadSceneMode mode)
        {
            _ = mode;
            if (!Application.isPlaying || !loadedScene.IsValid()) return;

            // Whenever a Meta Menu scene finishes loading and no pre-match sequence is actively running,
            // force-hide any stale PreMatchPresentationCanvas elements immediately.
            if (!SpikeMetaSession.IsCourtSceneName(loadedScene.name))
            {
                SpikePreMatchPresentationCoordinator.ForceClearIfIdle();
                SpikeMatchResultOverlay.DismissIfPresent();
            }

            if (!string.Equals(loadedScene.name, SpikeMetaSession.MainMenuSceneName, StringComparison.OrdinalIgnoreCase))
            {
                SpikeDailyGiftModal.ForceCloseAndCleanupOnSceneExit();
            }
        }

        public static void RequestUnloadUnusedAssetsSafe()
        {
            if (!Application.isPlaying || Application.isBatchMode) return;
            if (activeUnloadOp != null && !activeUnloadOp.isDone) return;

            float now = Time.realtimeSinceStartup;
            if (now - lastUnloadRealtime < MinUnloadIntervalSeconds) return;
            lastUnloadRealtime = now;

            try
            {
                activeUnloadOp = Resources.UnloadUnusedAssets();
            }
            catch (Exception)
            {
                activeUnloadOp = null;
            }
        }
    }
}
