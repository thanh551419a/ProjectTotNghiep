using System;
using System.Collections;
using System.Collections.Generic;
using Spike.Meta;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Spike.UI.Meta
{
    public enum MetaUiSfxKind
    {
        Tap = 0,
        Primary = 1,
        Back = 2,
        SlideWhoosh = 3,
        UpgradeCommit = 4,
        Breakthrough = 5,
        GachaNew = 6,
        GachaDuplicate = 7,
        Error = 8,
        Victory = 9,
        Defeat = 10
    }

    public enum MetaUiMicroSfxKind
    {
        Hover = 0,
        ModalOpen = 1,
        ModalClose = 2
    }

    public enum PreMatchSfxKind
    {
        SlotReelTick = 0,
        SlotReelStop = 1,
        OpponentRevealChime = 2,
        VersusLightningSlash = 3,
        VersusImpactHit = 4
    }

    [DisallowMultipleComponent]
    public sealed class SpikeMetaAudioController : MonoBehaviour
    {
        private const string ControllerObjectName = "SpikeMetaAudioController";
        private const string MainMenuSceneName = "MainMenu";
        private const string GameplaySceneName = "New Scene";

        private const int SfxPolyphonyChannelCount = 8;
        private const int SfxKindCount = 11;
        private const int MicroSfxKindCount = 3;
        private const int PreMatchSfxKindCount = 5;
        public const float MinSlotReelTickIntervalSeconds = 0.024f;
        private const int SineLutSize = 4096;
        private const int SineLutMask = SineLutSize - 1;

        public const float HoverDefaultVolumeScale = 0.16f;
        public const float HoverMinCooldownSeconds = 0.045f;
        public const float ModalOpenDefaultVolumeScale = 0.44f;
        public const float ModalCloseDefaultVolumeScale = 0.38f;
        private const float MaxUiSfxFinalGain = 0.92f;
        private const float MaxProceduralWaveformPeak = 0.85f;
        private const float UiPitchVariationRange = 0.03f;

        private const int BgmSampleRate = 44100;
        private const int BgmBeatsTotal = 96; // 24 bars of 4/4 at 90 BPM = 64.0000s 3-section progressive lounge BGM!
        private const int BgmSamplesPerBeat = 29400; // Exact: 44100 * (60 / 90) = 29400
        private const int BgmTotalSamples = BgmBeatsTotal * BgmSamplesPerBeat; // 2,822,400 frames
        private const int BgmFilterWarmupSamples = 4096;

        private const int SfxSampleRate = 44100;

        private const float DefaultBgmVolume = 0.80f;
        private const float DefaultSfxVolume = 0.85f;
        private const float MasterBgmBaseGain = 0.28f;
        private const float MasterSfxBaseGain = 0.90f;
        private const float SceneEnterBgmFadeInSeconds = 0.55f;
        private const float GameplayEnterBgmFadeOutSeconds = 0.18f;
        private const float PreviewTickVolumeScale = 0.82f;

        private static readonly List<Button> ReusableButtonBuffer = new List<Button>(64);

        private static float[] sineLut;
        private static AudioClip cachedLobbyBgmClip;
        private static AudioClip[] cachedSfxClips;
        private static AudioClip[] cachedMicroSfxClips;
        private static AudioClip[] cachedPreMatchSfxClips;
        private static bool staticSceneHookRegistered;

        public static SpikeMetaAudioController Instance { get; private set; }

        [SerializeField] private bool currentBgmMuted;
        [SerializeField] private bool currentSfxMuted;
        [SerializeField, Range(0f, 1f)] private float currentBgmVolume = DefaultBgmVolume;
        [SerializeField, Range(0f, 1f)] private float currentSfxVolume = DefaultSfxVolume;

        private AudioSource bgmSource;
        private AudioSource[] sfxChannels;
        private int nextSfxChannelCursor;
        private float lastHoverPlayedUnscaledTime = -10f;
        private float lastSlotReelTickUnscaledTime = -10f;
        private uint uiPitchRngState = 0x85EBCA6Bu;
        private bool initialized;
        private bool isLobbyBgmRequested;
        private float currentFadeMultiplier = 1f;
        private Coroutine activeBgmFadeCoroutine;
        private SpikeMetaDataService subscribedDataService;
        private SpikeSettingsService subscribedSettingsService;

        public bool IsLobbyBgmPlaying => isLobbyBgmRequested;
        public bool IsBgmMuted => currentBgmMuted;
        public bool IsSfxMuted => currentSfxMuted;
        public float CurrentBgmVolume => currentBgmVolume;
        public float CurrentSfxVolume => currentSfxVolume;
        public float EffectiveBgmGain => (currentBgmMuted || currentBgmVolume <= 0.0001f) ? 0f : MasterBgmBaseGain * currentBgmVolume;
        public int TotalSfxPlayedCount { get; private set; }
        public int SlotReelTickPlayedCount { get; private set; }
        public int SlotReelStopPlayedCount { get; private set; }
        public int PreMatchSfxPlayedCount { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            SceneManager.sceneLoaded -= OnStaticSceneLoaded;
            staticSceneHookRegistered = false;
            Instance = null;
            cachedLobbyBgmClip = null;
            cachedSfxClips = null;
            cachedMicroSfxClips = null;
            cachedPreMatchSfxClips = null;
            ReusableButtonBuffer.Clear();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RegisterSceneLifecycleWatcherOnStartup()
        {
            EnsureStaticSceneWatcherRegistered();
        }

        private static void EnsureStaticSceneWatcherRegistered()
        {
            if (staticSceneHookRegistered)
            {
                return;
            }

            SceneManager.sceneLoaded -= OnStaticSceneLoaded;
            SceneManager.sceneLoaded += OnStaticSceneLoaded;
            staticSceneHookRegistered = true;
        }

        private static void OnStaticSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (SpikeMetaSession.IsCourtSceneName(scene.name))
            {
                if (Instance != null)
                {
                    StopLobbyBgm(GameplayEnterBgmFadeOutSeconds);
                }
                return;
            }

            if (SpikeMetaSession.IsMetaSceneName(scene.name))
            {
                StartLobbyBgm(SceneEnterBgmFadeInSeconds);
            }
        }

        public static SpikeMetaAudioController EnsureInstance()
        {
            EnsureStaticSceneWatcherRegistered();

            if (Instance != null)
            {
                Instance.InitializeIfNeeded();
                return Instance;
            }

            SpikeMetaAudioController existing = FindFirstObjectByType<SpikeMetaAudioController>();
            if (existing != null)
            {
                Instance = existing;
                Instance.InitializeIfNeeded();
                return Instance;
            }

            GameObject rootObj = new GameObject(ControllerObjectName);
            if (Application.isPlaying)
            {
                DontDestroyOnLoad(rootObj);
            }

            Instance = rootObj.AddComponent<SpikeMetaAudioController>();
            Instance.InitializeIfNeeded();
            return Instance;
        }

        public static void StartLobbyBgm(float fadeInSeconds = 0.5f)
        {
            SpikeMetaAudioController controller = EnsureInstance();
            controller.StartLobbyBgmInternal(Mathf.Max(0f, fadeInSeconds));
        }

        public static void StopLobbyBgm(float fadeOutSeconds = 0.22f)
        {
            if (Instance == null)
            {
                return;
            }

            Instance.StopLobbyBgmInternal(Mathf.Max(0f, fadeOutSeconds));
        }

        public static void SyncVolumesFromSave()
        {
            SpikeMetaAudioController controller = EnsureInstance();
            controller.SyncVolumesFromSaveInternal();
        }

        public static void PreviewVolumes(float bgmVol, float sfxVol, bool playPreviewTick = false)
        {
            SpikeMetaAudioController controller = EnsureInstance();
            controller.ApplySettingsInternal(controller.currentBgmMuted, controller.currentSfxMuted, bgmVol, sfxVol);
            if (playPreviewTick)
            {
                controller.PlaySfxInternal(MetaUiSfxKind.Tap, PreviewTickVolumeScale);
            }
        }

        public static void PreviewSettings(bool bgmMuted, bool sfxMuted, float bgmVol, float sfxVol, bool playPreviewTick = false)
        {
            SpikeMetaAudioController controller = EnsureInstance();
            controller.ApplySettingsInternal(bgmMuted, sfxMuted, bgmVol, sfxVol);
            if (playPreviewTick)
            {
                controller.PlaySfxInternal(MetaUiSfxKind.Tap, PreviewTickVolumeScale);
            }
        }

        public static void PlaySfx(MetaUiSfxKind kind, float volumeScale = 1f)
        {
            SpikeMetaAudioController controller = EnsureInstance();
            controller.PlaySfxInternal(kind, volumeScale);
        }

        public static void PlayMicroSfx(MetaUiMicroSfxKind kind, float volumeScale = 1f)
        {
            SpikeMetaAudioController controller = EnsureInstance();
            controller.PlayMicroSfxInternal(kind, volumeScale);
        }

        public static bool PlayPreMatchSfx(PreMatchSfxKind kind, float volumeScale = 1f, float pitch = 1f)
        {
            SpikeMetaAudioController controller = EnsureInstance();
            return controller.PlayPreMatchSfxInternal(kind, volumeScale, pitch);
        }

        public static void ResetPreMatchAudioCounters()
        {
            SpikeMetaAudioController controller = EnsureInstance();
            controller.SlotReelTickPlayedCount = 0;
            controller.SlotReelStopPlayedCount = 0;
            controller.PreMatchSfxPlayedCount = 0;
            controller.lastSlotReelTickUnscaledTime = -10f;
        }

        public static void BindButtonSfx(Button button, MetaUiSfxKind kind = MetaUiSfxKind.Tap)
        {
            if (button == null)
            {
                return;
            }

            if (!button.TryGetComponent<MetaButtonSfxTag>(out MetaButtonSfxTag tag))
            {
                tag = button.gameObject.AddComponent<MetaButtonSfxTag>();
            }

            tag.BindOnce(button, kind);
        }

        public static void BindAllChildButtons(Transform root, MetaUiSfxKind defaultKind = MetaUiSfxKind.Tap)
        {
            if (root == null)
            {
                return;
            }

            ReusableButtonBuffer.Clear();
            root.GetComponentsInChildren(true, ReusableButtonBuffer);
            int count = ReusableButtonBuffer.Count;
            for (int i = 0; i < count; i++)
            {
                Button btn = ReusableButtonBuffer[i];
                if (btn == null)
                {
                    continue;
                }

                if (!btn.TryGetComponent<MetaButtonSfxTag>(out _))
                {
                    BindButtonSfx(btn, defaultKind);
                }
            }

            ReusableButtonBuffer.Clear();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                if (Application.isPlaying)
                {
                    Destroy(gameObject);
                }
                else
                {
                    DestroyImmediate(gameObject);
                }
                return;
            }

            Instance = this;
            if (Application.isPlaying && transform.parent == null)
            {
                DontDestroyOnLoad(gameObject);
            }

            InitializeIfNeeded();
        }

        private void OnEnable()
        {
            EnsureSettingsServiceSubscription();
            if (initialized)
            {
                SyncVolumesFromSaveInternal();
            }
        }

        private void OnDisable()
        {
            UnsubscribeSettingsService();
        }

        private void OnDestroy()
        {
            UnsubscribeSettingsService();
            UnsubscribeDataService();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void InitializeIfNeeded()
        {
            EnsureStaticSceneWatcherRegistered();
            EnsureSineLut();

            if (!initialized)
            {
                EnsureAudioSources();
                EnsureSfxClips();
                initialized = true;
                SyncVolumesFromSaveInternal();
            }
            else
            {
                EnsureSettingsServiceSubscription();
                EnsureDataServiceSubscription();
            }
        }

        private void EnsureSettingsServiceSubscription()
        {
            SpikeSettingsService service = SpikeSettingsService.Instance;
            if (service == null || subscribedSettingsService == service)
            {
                return;
            }

            UnsubscribeSettingsService();
            subscribedSettingsService = service;
            subscribedSettingsService.OnSettingsChanged += HandlePersistentSettingsChanged;
        }

        private void UnsubscribeSettingsService()
        {
            if (subscribedSettingsService != null)
            {
                subscribedSettingsService.OnSettingsChanged -= HandlePersistentSettingsChanged;
                subscribedSettingsService = null;
            }
        }

        private void HandlePersistentSettingsChanged(SpikeSettingsData cfg)
        {
            if (cfg == null)
            {
                return;
            }

            ApplySettingsInternal(cfg.bgmMuted, cfg.sfxMuted, cfg.bgmVolume, cfg.sfxVolume);
        }

        private void EnsureDataServiceSubscription()
        {
            SpikeMetaDataService service = SpikeMetaDataService.Instance;
            if (service == null || subscribedDataService == service)
            {
                return;
            }

            UnsubscribeDataService();
            subscribedDataService = service;
            subscribedDataService.OnPlayerDataChanged += HandlePlayerDataChanged;
        }

        private void UnsubscribeDataService()
        {
            if (subscribedDataService != null)
            {
                subscribedDataService.OnPlayerDataChanged -= HandlePlayerDataChanged;
                subscribedDataService = null;
            }
        }

        private void HandlePlayerDataChanged()
        {
            SyncVolumesFromSaveInternal();
        }

        private void SyncVolumesFromSaveInternal()
        {
            EnsureSettingsServiceSubscription();
            EnsureDataServiceSubscription();
            SpikeSettingsService settingsService = SpikeSettingsService.Instance;
            SpikeSettingsData cfg = settingsService != null ? settingsService.Current : null;
            if (cfg != null)
            {
                ApplySettingsInternal(cfg.bgmMuted, cfg.sfxMuted, cfg.bgmVolume, cfg.sfxVolume);
                return;
            }

            PlayerSaveData save = subscribedDataService != null ? subscribedDataService.PlayerData : null;
            if (save != null)
            {
                ApplySettingsInternal(currentBgmMuted, currentSfxMuted, save.bgmVolume, save.sfxVolume);
            }
            else
            {
                ApplySettingsInternal(currentBgmMuted, currentSfxMuted, currentBgmVolume, currentSfxVolume);
            }
        }

        private void ApplyVolumesInternal(float bgmVol, float sfxVol)
        {
            ApplySettingsInternal(currentBgmMuted, currentSfxMuted, bgmVol, sfxVol);
        }

        private void ApplySettingsInternal(bool bgmMuted, bool sfxMuted, float bgmVol, float sfxVol)
        {
            currentBgmMuted = bgmMuted;
            currentSfxMuted = sfxMuted;
            currentBgmVolume = Mathf.Clamp01(bgmVol);
            currentSfxVolume = Mathf.Clamp01(sfxVol);

            if (bgmSource != null)
            {
                bool effectiveBgmMuted = currentBgmMuted || currentBgmVolume <= 0.0001f;
                bgmSource.mute = effectiveBgmMuted;
                float effectiveFade = isLobbyBgmRequested ? currentFadeMultiplier : 0f;
                bgmSource.volume = EffectiveBgmGain * effectiveFade;

                if (effectiveBgmMuted)
                {
                    if (bgmSource.isPlaying)
                    {
                        bgmSource.Pause();
                    }
                }
                else if (isLobbyBgmRequested && Application.isPlaying)
                {
                    EnsureLobbyBgmClipAssigned();
                    if (bgmSource.clip != null && !bgmSource.isPlaying)
                    {
                        bgmSource.Play();
                    }
                }
            }

            if (sfxChannels != null)
            {
                bool effectiveSfxMuted = currentSfxMuted || currentSfxVolume <= 0.0001f;
                for (int i = 0; i < sfxChannels.Length; i++)
                {
                    AudioSource channel = sfxChannels[i];
                    if (channel != null)
                    {
                        channel.mute = effectiveSfxMuted;
                        channel.volume = effectiveSfxMuted ? 0f : 1f;
                    }
                }
            }
        }

        private void StartLobbyBgmInternal(float fadeInSeconds)
        {
            InitializeIfNeeded();
            EnsureLobbyBgmClipAssigned();

            bool wasAlreadyRequested = isLobbyBgmRequested;
            isLobbyBgmRequested = true;

            if (activeBgmFadeCoroutine != null)
            {
                StopCoroutine(activeBgmFadeCoroutine);
                activeBgmFadeCoroutine = null;
            }

            if (bgmSource == null)
            {
                return;
            }

            bool effectiveBgmMuted = currentBgmMuted || currentBgmVolume <= 0.0001f;
            bgmSource.mute = effectiveBgmMuted;

            if (effectiveBgmMuted)
            {
                currentFadeMultiplier = 1f;
                bgmSource.volume = 0f;
                if (bgmSource.isPlaying)
                {
                    bgmSource.Pause();
                }
                return;
            }

            bool alreadyAudiblyPlaying = wasAlreadyRequested && bgmSource.isPlaying && currentFadeMultiplier >= 0.98f;
            if (alreadyAudiblyPlaying)
            {
                currentFadeMultiplier = 1f;
                bgmSource.volume = EffectiveBgmGain;
                return;
            }

            bool canRunFadeCoroutine = Application.isPlaying && isActiveAndEnabled && fadeInSeconds > 0.005f;
            if (!canRunFadeCoroutine)
            {
                currentFadeMultiplier = 1f;
                bgmSource.volume = EffectiveBgmGain;
                if (Application.isPlaying && bgmSource.clip != null && !bgmSource.isPlaying && !bgmSource.mute)
                {
                    bgmSource.Play();
                }
                return;
            }

            if (!bgmSource.isPlaying)
            {
                currentFadeMultiplier = 0f;
                bgmSource.volume = 0f;
                if (bgmSource.clip != null && !bgmSource.mute)
                {
                    bgmSource.Play();
                }
            }

            activeBgmFadeCoroutine = StartCoroutine(FadeBgmMultiplierRoutine(1f, fadeInSeconds, stopSourceOnComplete: false));
        }

        private void StopLobbyBgmInternal(float fadeOutSeconds)
        {
            isLobbyBgmRequested = false;

            if (activeBgmFadeCoroutine != null)
            {
                StopCoroutine(activeBgmFadeCoroutine);
                activeBgmFadeCoroutine = null;
            }

            if (bgmSource == null)
            {
                currentFadeMultiplier = 0f;
                return;
            }

            bool canRunFadeCoroutine = Application.isPlaying && isActiveAndEnabled && bgmSource.isPlaying && fadeOutSeconds > 0.005f;
            if (!canRunFadeCoroutine)
            {
                currentFadeMultiplier = 0f;
                bgmSource.volume = 0f;
                bgmSource.Stop();
                return;
            }

            activeBgmFadeCoroutine = StartCoroutine(FadeBgmMultiplierRoutine(0f, fadeOutSeconds, stopSourceOnComplete: true));
        }

        private IEnumerator FadeBgmMultiplierRoutine(float targetMultiplier, float durationSeconds, bool stopSourceOnComplete)
        {
            float startMultiplier = currentFadeMultiplier;
            float elapsed = 0f;
            float invDuration = 1f / Mathf.Max(0.005f, durationSeconds);

            while (elapsed < durationSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed * invDuration);
                float smooth = t * t * (3f - 2f * t);
                currentFadeMultiplier = Mathf.Lerp(startMultiplier, targetMultiplier, smooth);

                if (bgmSource != null)
                {
                    bool effectiveBgmMuted = currentBgmMuted || currentBgmVolume <= 0.0001f;
                    bgmSource.mute = effectiveBgmMuted;
                    bgmSource.volume = EffectiveBgmGain * currentFadeMultiplier;
                }

                yield return null;
            }

            currentFadeMultiplier = targetMultiplier;
            if (bgmSource != null)
            {
                bool effectiveBgmMuted = currentBgmMuted || currentBgmVolume <= 0.0001f;
                bgmSource.mute = effectiveBgmMuted;
                bgmSource.volume = EffectiveBgmGain * currentFadeMultiplier;
                if (stopSourceOnComplete && !isLobbyBgmRequested)
                {
                    bgmSource.Stop();
                }
            }

            activeBgmFadeCoroutine = null;
        }

        private void PlaySfxInternal(MetaUiSfxKind kind, float volumeScale)
        {
            InitializeIfNeeded();

            int index = (int)kind;
            if (cachedSfxClips == null || index < 0 || index >= cachedSfxClips.Length)
            {
                return;
            }

            AudioClip clip = cachedSfxClips[index];
            if (clip == null || volumeScale <= 0f)
            {
                return;
            }

            TotalSfxPlayedCount++;

            if (currentSfxMuted)
            {
                return;
            }

            float finalGain = Mathf.Clamp(currentSfxVolume * MasterSfxBaseGain * volumeScale, 0f, MaxUiSfxFinalGain);
            if (finalGain <= 0.0001f || sfxChannels == null || sfxChannels.Length == 0 || !Application.isPlaying)
            {
                return;
            }

            AudioSource selected = SelectPolyphonicSfxChannel();
            if (selected != null && !selected.mute)
            {
                bool varyPitch = kind == MetaUiSfxKind.Tap;
                selected.pitch = varyPitch ? NextUiVariedPitch() : 1f;
                selected.PlayOneShot(clip, finalGain);
            }
        }

        private void PlayMicroSfxInternal(MetaUiMicroSfxKind kind, float volumeScale)
        {
            InitializeIfNeeded();
            EnsureMicroSfxClips();

            int index = (int)kind;
            if (cachedMicroSfxClips == null || index < 0 || index >= cachedMicroSfxClips.Length)
            {
                return;
            }

            AudioClip clip = cachedMicroSfxClips[index];
            if (clip == null || volumeScale <= 0f)
            {
                return;
            }

            if (kind == MetaUiMicroSfxKind.Hover && Application.isPlaying)
            {
                float now = Time.unscaledTime;
                if (now >= lastHoverPlayedUnscaledTime && (now - lastHoverPlayedUnscaledTime) < HoverMinCooldownSeconds)
                {
                    return;
                }
                lastHoverPlayedUnscaledTime = now;
            }

            if (currentSfxMuted)
            {
                return;
            }

            float finalGain = Mathf.Clamp(currentSfxVolume * MasterSfxBaseGain * volumeScale, 0f, MaxUiSfxFinalGain);
            if (finalGain <= 0.0001f || sfxChannels == null || sfxChannels.Length == 0 || !Application.isPlaying)
            {
                return;
            }

            AudioSource selected = SelectPolyphonicSfxChannel();
            if (selected != null && !selected.mute)
            {
                selected.pitch = kind == MetaUiMicroSfxKind.Hover ? NextUiVariedPitch() : 1f;
                selected.PlayOneShot(clip, finalGain);
            }
        }

        private bool PlayPreMatchSfxInternal(PreMatchSfxKind kind, float volumeScale, float pitch)
        {
            InitializeIfNeeded();
            EnsurePreMatchSfxClips();

            int index = (int)kind;
            if (cachedPreMatchSfxClips == null || index < 0 || index >= cachedPreMatchSfxClips.Length)
            {
                return false;
            }

            AudioClip clip = cachedPreMatchSfxClips[index];
            if (clip == null || volumeScale <= 0f)
            {
                return false;
            }

            if (kind == PreMatchSfxKind.SlotReelTick && Application.isPlaying)
            {
                float now = Time.unscaledTime;
                if (now >= lastSlotReelTickUnscaledTime &&
                    (now - lastSlotReelTickUnscaledTime) < MinSlotReelTickIntervalSeconds)
                {
                    return false;
                }
                lastSlotReelTickUnscaledTime = now;
            }

            TotalSfxPlayedCount++;
            PreMatchSfxPlayedCount++;
            if (kind == PreMatchSfxKind.SlotReelTick)
            {
                SlotReelTickPlayedCount++;
            }
            else if (kind == PreMatchSfxKind.SlotReelStop)
            {
                SlotReelStopPlayedCount++;
            }

            if (currentSfxMuted)
            {
                return true;
            }

            float finalGain = Mathf.Clamp(currentSfxVolume * MasterSfxBaseGain * volumeScale, 0f, MaxUiSfxFinalGain);
            if (finalGain <= 0.0001f || sfxChannels == null || sfxChannels.Length == 0 || !Application.isPlaying)
            {
                return true;
            }

            AudioSource selected = SelectPolyphonicSfxChannel();
            if (selected != null && !selected.mute)
            {
                selected.pitch = Mathf.Clamp(pitch, 0.65f, 1.45f);
                selected.PlayOneShot(clip, finalGain);
            }

            return true;
        }

        private float NextUiVariedPitch()
        {
            uint x = uiPitchRngState;
            if (x == 0u) x = 0x85EBCA6Bu;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            uiPitchRngState = x;
            float unit01 = (x & 0xFFFFu) / 65535f;
            return 1f + (unit01 * 2f - 1f) * UiPitchVariationRange;
        }

        private AudioSource SelectPolyphonicSfxChannel()
        {
            int count = sfxChannels.Length;
            for (int offset = 0; offset < count; offset++)
            {
                int idx = (nextSfxChannelCursor + offset) % count;
                AudioSource candidate = sfxChannels[idx];
                if (candidate != null && !candidate.isPlaying)
                {
                    nextSfxChannelCursor = (idx + 1) % count;
                    return candidate;
                }
            }

            int fallbackIdx = nextSfxChannelCursor % count;
            nextSfxChannelCursor = (fallbackIdx + 1) % count;
            return sfxChannels[fallbackIdx];
        }

        private void EnsureAudioSources()
        {
            Transform bgmChild = transform.Find("MetaLobbyBgmSource");
            GameObject bgmObj = bgmChild != null ? bgmChild.gameObject : new GameObject("MetaLobbyBgmSource");
            bgmObj.transform.SetParent(transform, false);
            bgmSource = bgmObj.GetComponent<AudioSource>();
            if (bgmSource == null)
            {
                bgmSource = bgmObj.AddComponent<AudioSource>();
            }
            bgmSource.playOnAwake = false;
            bgmSource.loop = true;
            bgmSource.spatialBlend = 0f;
            bgmSource.bypassEffects = true;
            bgmSource.bypassListenerEffects = true;
            bgmSource.bypassReverbZones = true;
            bgmSource.pitch = 1f;
            bgmSource.volume = 0f;

            sfxChannels = new AudioSource[SfxPolyphonyChannelCount];
            Transform sfxRootTransform = transform.Find("MetaUiSfxPool");
            GameObject sfxRootObj = sfxRootTransform != null ? sfxRootTransform.gameObject : new GameObject("MetaUiSfxPool");
            sfxRootObj.transform.SetParent(transform, false);

            for (int i = 0; i < SfxPolyphonyChannelCount; i++)
            {
                string channelName = "MetaUiSfxChannel_" + i;
                Transform existing = sfxRootObj.transform.Find(channelName);
                GameObject channelObj = existing != null ? existing.gameObject : new GameObject(channelName);
                channelObj.transform.SetParent(sfxRootObj.transform, false);

                AudioSource source = channelObj.GetComponent<AudioSource>();
                if (source == null)
                {
                    source = channelObj.AddComponent<AudioSource>();
                }
                ConfigureSfxChannel(source);
                sfxChannels[i] = source;
            }
        }

        private static void ConfigureSfxChannel(AudioSource source)
        {
            if (source == null)
            {
                return;
            }

            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
            source.bypassEffects = true;
            source.bypassListenerEffects = true;
            source.bypassReverbZones = true;
            source.volume = 1f;
            source.pitch = 1f;
        }

        private void EnsureLobbyBgmClipAssigned()
        {
            if (cachedLobbyBgmClip == null)
            {
                cachedLobbyBgmClip = SynthesizeSunsetGymLobbyBgmClip();
            }

            if (bgmSource != null && bgmSource.clip != cachedLobbyBgmClip)
            {
                bgmSource.clip = cachedLobbyBgmClip;
            }
        }

        private static void EnsureSineLut()
        {
            if (sineLut != null && sineLut.Length == SineLutSize)
            {
                return;
            }

            sineLut = new float[SineLutSize];
            const float step = (2f * Mathf.PI) / SineLutSize;
            for (int i = 0; i < SineLutSize; i++)
            {
                sineLut[i] = Mathf.Sin(i * step);
            }
        }

        private static float FastSin01(float phaseNormalized)
        {
            float scaled = phaseNormalized * SineLutSize;
            int idx0 = ((int)Mathf.Floor(scaled)) & SineLutMask;
            int idx1 = (idx0 + 1) & SineLutMask;
            float frac = scaled - Mathf.Floor(scaled);
            return sineLut[idx0] + (sineLut[idx1] - sineLut[idx0]) * frac;
        }

        private static float MidiToHz(int midiNote)
        {
            return 440f * Mathf.Pow(2f, (midiNote - 69) / 12f);
        }

        // =====================================================================
        // SUNSET-GYM LO-FI SPORTS LOUNGE RHODES BGM (8 BARS @ 90 BPM, SEAMLESS)
        // =====================================================================
        private static AudioClip SynthesizeSunsetGymLobbyBgmClip()
        {
            EnsureSineLut();

            float[] mix = new float[BgmTotalSamples];

            // Warm 8-bar progression: Fmaj9 -> Em7 -> Dm9 -> Cmaj7/G (+ G9sus4 turnaround)
            int[] fMaj9 = new int[] { 53, 57, 60, 64, 67 };     // F3 A3 C4 E4 G4
            int[] fMaj9Comp = new int[] { 57, 60, 64, 69 };     // A3 C4 E4 A4
            int[] eMin7 = new int[] { 52, 55, 59, 62, 67 };     // E3 G3 B3 D4 G4
            int[] eMin7Comp = new int[] { 55, 59, 62, 67 };     // G3 B3 D4 G4
            int[] dMin9 = new int[] { 50, 53, 57, 60, 64 };     // D3 F3 A3 C4 E4
            int[] dMin9Comp = new int[] { 53, 57, 60, 65 };     // F3 A3 C4 F4
            int[] cMaj7OverG = new int[] { 55, 59, 60, 64, 67 };// G3 B3 C4 E4 G4
            int[] g9SusTurn = new int[] { 53, 57, 60, 62, 67 }; // F3 A3 C4 D4 G4 -> resolves smoothly to Fmaj9

            // 1..4. Build 3 evolving 8-bar sections (Section A: Warm Rhodes & Sub, Section B: Full Groove + Bell Melody, Section C: Airy Upper-Octave Variation)
            for (int sec = 0; sec < 3; sec++)
            {
                float off = sec * 32.0f;
                float rhodesGain = sec == 2 ? 0.145f : 0.165f;
                AddRhodesChord(mix, off + 0.00f, 5.45f, fMaj9, rhodesGain);
                AddRhodesChord(mix, off + 5.50f, 2.45f, fMaj9Comp, 0.105f);
                AddRhodesChord(mix, off + 8.00f, 5.45f, eMin7, rhodesGain * 0.97f);
                AddRhodesChord(mix, off + 13.50f, 2.45f, eMin7Comp, 0.102f);
                AddRhodesChord(mix, off + 16.00f, 5.45f, dMin9, rhodesGain);
                AddRhodesChord(mix, off + 21.50f, 2.45f, dMin9Comp, 0.105f);
                AddRhodesChord(mix, off + 24.00f, 4.45f, cMaj7OverG, rhodesGain * 0.97f);
                AddRhodesChord(mix, off + 28.50f, 3.85f, g9SusTurn, 0.122f);

                AddSubBassNote(mix, off + 0.00f, 2.25f, 41, 0.22f);
                AddSubBassNote(mix, off + 2.50f, 1.35f, 41, 0.17f);
                AddSubBassNote(mix, off + 4.00f, 2.25f, 41, 0.21f);
                AddSubBassNote(mix, off + 6.50f, 1.35f, 48, 0.15f);
                AddSubBassNote(mix, off + 8.00f, 2.25f, 40, 0.22f);
                AddSubBassNote(mix, off + 10.50f, 1.35f, 40, 0.17f);
                AddSubBassNote(mix, off + 12.00f, 2.25f, 40, 0.21f);
                AddSubBassNote(mix, off + 14.50f, 1.35f, 43, 0.15f);
                AddSubBassNote(mix, off + 16.00f, 2.25f, 38, 0.23f);
                AddSubBassNote(mix, off + 18.50f, 1.35f, 38, 0.17f);
                AddSubBassNote(mix, off + 20.00f, 2.25f, 38, 0.21f);
                AddSubBassNote(mix, off + 22.50f, 1.35f, 45, 0.15f);
                AddSubBassNote(mix, off + 24.00f, 2.25f, 43, 0.21f);
                AddSubBassNote(mix, off + 26.50f, 1.35f, 43, 0.16f);
                AddSubBassNote(mix, off + 28.00f, 2.25f, 36, 0.22f);
                AddSubBassNote(mix, off + 30.50f, 1.40f, 43, 0.17f);

                if (sec >= 1)
                {
                    int oct = sec == 2 ? 2 : 0; // Gentle melodic variation on 3rd pass
                    AddAiryBellNote(mix, off + 1.50f, 1.15f, 76, 0.088f);
                    AddAiryBellNote(mix, off + 2.50f, 1.15f, 79, 0.082f);
                    AddAiryBellNote(mix, off + 3.50f, 2.40f, 72 + oct, 0.094f);
                    AddAiryBellNote(mix, off + 10.00f, 1.45f, 74, 0.085f);
                    AddAiryBellNote(mix, off + 11.50f, 1.10f, 76, 0.080f);
                    AddAiryBellNote(mix, off + 12.50f, 2.60f, 71, 0.090f);
                    AddAiryBellNote(mix, off + 17.50f, 1.10f, 72, 0.084f);
                    AddAiryBellNote(mix, off + 18.50f, 1.10f, 74, 0.086f);
                    AddAiryBellNote(mix, off + 19.50f, 1.45f, 76, 0.090f);
                    AddAiryBellNote(mix, off + 21.00f, 2.60f, 69, 0.092f);
                    AddAiryBellNote(mix, off + 25.50f, 1.45f, 76, 0.086f);
                    AddAiryBellNote(mix, off + 27.00f, 1.85f, 74, 0.084f);
                    AddAiryBellNote(mix, off + 29.00f, 2.60f, 72, 0.092f);
                }

                for (int bar = 0; bar < 8; bar++)
                {
                    float barBeat = off + bar * 4.0f;
                    if (sec != 2 || (bar & 1) == 0)
                    {
                        AddSoftLoFiPulseKick(mix, barBeat + 0.00f, 0.095f);
                        AddSoftLoFiPulseKick(mix, barBeat + 2.50f, 0.075f);
                    }
                    for (int eighth = 0; eighth < 8; eighth++)
                    {
                        bool isOffBeat = (eighth & 1) == 1;
                        float swingOffset = isOffBeat ? 0.035f : 0f;
                        float shakerGain = (isOffBeat ? 0.024f : ((eighth % 4 == 2) ? 0.030f : 0.015f)) * (sec == 0 ? 0.72f : 1.0f);
                        AddBrushedShaker(mix, barBeat + eighth * 0.5f + swingOffset, shakerGain, 1900 + sec * 313 + bar * 17 + eighth);
                    }
                }
            }

            // 5. Stereo Auto-Pan Tremolo + Warm Tape Low-Pass Filter + Haas Stereo Width (44.1 kHz, 2-Channel Stereo!)
            float lp = 0f;
            const float lpAlpha = 0.24f; // Smooth ~3.2 kHz warm lo-fi rolloff at 44.1 kHz
            const float tremoloCycles = 192f; // Exact integer cycles across 64s
            const int haasDelaySamples = 520; // ~11.8ms warm stereo room spread

            for (int w = BgmTotalSamples - BgmFilterWarmupSamples; w < BgmTotalSamples; w++)
            {
                float trem = 1f + 0.045f * FastSin01((w * tremoloCycles) / BgmTotalSamples);
                lp += (mix[w] * trem - lp) * lpAlpha;
            }

            float[] monoFiltered = new float[BgmTotalSamples];
            for (int i = 0; i < BgmTotalSamples; i++)
            {
                float trem = 1f + 0.045f * FastSin01((i * tremoloCycles) / BgmTotalSamples);
                lp += (mix[i] * trem - lp) * lpAlpha;
                float saturated = lp / (1f + 0.35f * Mathf.Abs(lp));
                monoFiltered[i] = Mathf.Clamp(saturated * 1.12f, -0.92f, 0.92f);
            }

            float[] stereoSamples = new float[BgmTotalSamples * 2];
            for (int i = 0; i < BgmTotalSamples; i++)
            {
                float panPhase = (i * 48f) / BgmTotalSamples;
                float pan = 0.07f * FastSin01(panPhase);
                int delayedIdx = i >= haasDelaySamples ? (i - haasDelaySamples) : (BgmTotalSamples + i - haasDelaySamples);
                float dry = monoFiltered[i];
                float side = (dry - monoFiltered[delayedIdx]) * 0.22f;
                stereoSamples[i * 2] = Mathf.Clamp(dry * (1f - pan) + side, -0.95f, 0.95f);
                stereoSamples[i * 2 + 1] = Mathf.Clamp(dry * (1f + pan) - side, -0.95f, 0.95f);
            }

            AudioClip clip = AudioClip.Create("SpikeMeta_SunsetGymLobbyBgm", BgmTotalSamples, 2, BgmSampleRate, false);
            clip.SetData(stereoSamples, 0);
            return clip;
        }

        private static void AddRhodesChord(float[] mix, float startBeat, float durationBeats, int[] midiNotes, float voiceGain)
        {
            const float rollStaggerSeconds = 0.018f;
            for (int v = 0; v < midiNotes.Length; v++)
            {
                float voiceScale = v == 0 ? 0.92f : (v == midiNotes.Length - 1 ? 0.88f : 1f);
                float startSec = startBeat * (60f / 90f) + v * rollStaggerSeconds;
                float durSec = durationBeats * (60f / 90f);
                AddRhodesVoice(mix, startSec, durSec, MidiToHz(midiNotes[v]), voiceGain * voiceScale);
            }
        }

        private static void AddRhodesVoice(float[] mix, float startSeconds, float durationSeconds, float freqHz, float gain)
        {
            int startSample = Mathf.RoundToInt(startSeconds * BgmSampleRate) % BgmTotalSamples;
            if (startSample < 0) startSample += BgmTotalSamples;

            int lengthSamples = Mathf.Clamp(Mathf.RoundToInt(durationSeconds * BgmSampleRate), 64, BgmTotalSamples - 64);
            int attackSamples = Mathf.Max(24, Mathf.RoundToInt(0.007f * BgmSampleRate));
            int releaseSamples = Mathf.Max(64, Mathf.RoundToInt(0.055f * BgmSampleRate));

            float phase = 0f;
            float phaseStep = freqHz / BgmSampleRate;
            float invSampleRate = 1f / BgmSampleRate;

            int writeIdx = startSample;
            for (int k = 0; k < lengthSamples; k++)
            {
                float t = k * invSampleRate;
                float env = ComputeSmoothAttackRelease(k, lengthSamples, attackSamples, releaseSamples) * Mathf.Exp(-t * 0.72f);

                float p2 = phase * 2f;
                float p3 = phase * 3f;
                float fundamental = FastSin01(phase);
                float tine2 = FastSin01(p2) * Mathf.Exp(-t * 3.8f) * 0.23f;
                float tine3 = FastSin01(p3) * Mathf.Exp(-t * 8.5f) * 0.055f;

                mix[writeIdx] += (fundamental + tine2 + tine3) * env * gain;

                phase += phaseStep;
                if (phase >= 1f) phase -= 1f;

                writeIdx++;
                if (writeIdx >= BgmTotalSamples) writeIdx = 0;
            }
        }

        private static void AddSubBassNote(float[] mix, float startBeat, float durationBeats, int midiNote, float gain)
        {
            float startSeconds = startBeat * (60f / 90f);
            float durationSeconds = durationBeats * (60f / 90f);
            int startSample = Mathf.RoundToInt(startSeconds * BgmSampleRate) % BgmTotalSamples;
            if (startSample < 0) startSample += BgmTotalSamples;

            int lengthSamples = Mathf.Clamp(Mathf.RoundToInt(durationSeconds * BgmSampleRate), 64, BgmTotalSamples - 64);
            int attackSamples = Mathf.Max(32, Mathf.RoundToInt(0.012f * BgmSampleRate));
            int releaseSamples = Mathf.Max(64, Mathf.RoundToInt(0.045f * BgmSampleRate));

            float freqHz = MidiToHz(midiNote);
            float phase = 0f;
            float phaseStep = freqHz / BgmSampleRate;
            float invSampleRate = 1f / BgmSampleRate;

            int writeIdx = startSample;
            for (int k = 0; k < lengthSamples; k++)
            {
                float t = k * invSampleRate;
                float env = ComputeSmoothAttackRelease(k, lengthSamples, attackSamples, releaseSamples) * Mathf.Exp(-t * 1.65f);
                float sub = FastSin01(phase) + 0.16f * FastSin01(phase * 2f) * Mathf.Exp(-t * 3.2f);
                mix[writeIdx] += sub * env * gain;

                phase += phaseStep;
                if (phase >= 1f) phase -= 1f;

                writeIdx++;
                if (writeIdx >= BgmTotalSamples) writeIdx = 0;
            }
        }

        private static void AddAiryBellNote(float[] mix, float startBeat, float durationBeats, int midiNote, float gain)
        {
            float startSeconds = startBeat * (60f / 90f);
            float durationSeconds = durationBeats * (60f / 90f);
            int startSample = Mathf.RoundToInt(startSeconds * BgmSampleRate) % BgmTotalSamples;
            if (startSample < 0) startSample += BgmTotalSamples;

            int lengthSamples = Mathf.Clamp(Mathf.RoundToInt(durationSeconds * BgmSampleRate), 64, BgmTotalSamples - 64);
            int attackSamples = Mathf.Max(24, Mathf.RoundToInt(0.008f * BgmSampleRate));
            int releaseSamples = Mathf.Max(64, Mathf.RoundToInt(0.050f * BgmSampleRate));

            float freqHz = MidiToHz(midiNote);
            float phase = 0f;
            float phaseStep = freqHz / BgmSampleRate;
            float invSampleRate = 1f / BgmSampleRate;

            int writeIdx = startSample;
            for (int k = 0; k < lengthSamples; k++)
            {
                float t = k * invSampleRate;
                float env = ComputeSmoothAttackRelease(k, lengthSamples, attackSamples, releaseSamples) * Mathf.Exp(-t * 1.45f);
                float tone = FastSin01(phase) + 0.18f * FastSin01(phase * 2f) * Mathf.Exp(-t * 6.2f);
                mix[writeIdx] += tone * env * gain;

                phase += phaseStep;
                if (phase >= 1f) phase -= 1f;

                writeIdx++;
                if (writeIdx >= BgmTotalSamples) writeIdx = 0;
            }
        }

        private static void AddSoftLoFiPulseKick(float[] mix, float startBeat, float gain)
        {
            float startSeconds = startBeat * (60f / 90f);
            int startSample = Mathf.RoundToInt(startSeconds * BgmSampleRate) % BgmTotalSamples;
            if (startSample < 0) startSample += BgmTotalSamples;

            int lengthSamples = Mathf.RoundToInt(0.16f * BgmSampleRate);
            int attackSamples = Mathf.Max(12, Mathf.RoundToInt(0.004f * BgmSampleRate));
            int releaseSamples = Mathf.Max(32, Mathf.RoundToInt(0.025f * BgmSampleRate));

            float phase = 0f;
            float invSampleRate = 1f / BgmSampleRate;
            int writeIdx = startSample;

            for (int k = 0; k < lengthSamples; k++)
            {
                float t = k * invSampleRate;
                float freq = Mathf.Lerp(54f, 108f, Mathf.Exp(-t * 28f));
                phase += freq * invSampleRate;
                if (phase >= 1f) phase -= 1f;

                float env = ComputeSmoothAttackRelease(k, lengthSamples, attackSamples, releaseSamples) * Mathf.Exp(-t * 16f);
                mix[writeIdx] += FastSin01(phase) * env * gain;

                writeIdx++;
                if (writeIdx >= BgmTotalSamples) writeIdx = 0;
            }
        }

        private static void AddBrushedShaker(float[] mix, float startBeat, float gain, int seed)
        {
            float startSeconds = startBeat * (60f / 90f);
            int startSample = Mathf.RoundToInt(startSeconds * BgmSampleRate) % BgmTotalSamples;
            if (startSample < 0) startSample += BgmTotalSamples;

            int lengthSamples = Mathf.RoundToInt(0.055f * BgmSampleRate);
            int attackSamples = Mathf.Max(10, Mathf.RoundToInt(0.004f * BgmSampleRate));
            int releaseSamples = Mathf.Max(20, Mathf.RoundToInt(0.015f * BgmSampleRate));

            System.Random rng = new System.Random(seed);
            float lp = 0f;
            float invSampleRate = 1f / BgmSampleRate;
            int writeIdx = startSample;

            for (int k = 0; k < lengthSamples; k++)
            {
                float t = k * invSampleRate;
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (raw - lp) * 0.25f;
                float brushedHp = raw - lp; // Soft high-passed air brush

                float env = ComputeSmoothAttackRelease(k, lengthSamples, attackSamples, releaseSamples) * Mathf.Exp(-t * 42f);
                mix[writeIdx] += brushedHp * env * gain;

                writeIdx++;
                if (writeIdx >= BgmTotalSamples) writeIdx = 0;
            }
        }

        private static float ComputeSmoothAttackRelease(int index, int totalLength, int attackSamples, int releaseSamples)
        {
            float env = 1f;
            if (index < attackSamples)
            {
                float a = index / (float)attackSamples;
                env *= 0.5f - 0.5f * Mathf.Cos(Mathf.PI * a);
            }

            int remain = totalLength - 1 - index;
            if (remain < releaseSamples)
            {
                float r = Mathf.Max(0f, remain / (float)releaseSamples);
                env *= 0.5f - 0.5f * Mathf.Cos(Mathf.PI * r);
            }

            return env;
        }

        // =====================================================================
        // 11 TACTILE PROCEDURAL UI SFX CLIPS
        // =====================================================================
        private static void EnsureSfxClips()
        {
            if (cachedSfxClips != null && cachedSfxClips.Length == SfxKindCount && cachedSfxClips[0] != null)
            {
                return;
            }

            EnsureSineLut();
            cachedSfxClips = new AudioClip[SfxKindCount];
            cachedSfxClips[(int)MetaUiSfxKind.Tap] = CreateTapClip();
            cachedSfxClips[(int)MetaUiSfxKind.Primary] = CreatePrimaryConfirmClip();
            cachedSfxClips[(int)MetaUiSfxKind.Back] = CreateBackClip();
            cachedSfxClips[(int)MetaUiSfxKind.SlideWhoosh] = CreateSlideWhooshClip();
            cachedSfxClips[(int)MetaUiSfxKind.UpgradeCommit] = CreateUpgradeCommitClip();
            cachedSfxClips[(int)MetaUiSfxKind.Breakthrough] = CreateBreakthroughClip();
            cachedSfxClips[(int)MetaUiSfxKind.GachaNew] = CreateGachaNewClip();
            cachedSfxClips[(int)MetaUiSfxKind.GachaDuplicate] = CreateGachaDuplicateClip();
            cachedSfxClips[(int)MetaUiSfxKind.Error] = CreateErrorClip();
            cachedSfxClips[(int)MetaUiSfxKind.Victory] = CreateVictoryClip();
            cachedSfxClips[(int)MetaUiSfxKind.Defeat] = CreateDefeatClip();
            EnsureMicroSfxClips();
        }

        private static void EnsureMicroSfxClips()
        {
            if (cachedMicroSfxClips != null && cachedMicroSfxClips.Length == MicroSfxKindCount && cachedMicroSfxClips[0] != null)
            {
                return;
            }

            EnsureSineLut();
            cachedMicroSfxClips = new AudioClip[MicroSfxKindCount];
            cachedMicroSfxClips[(int)MetaUiMicroSfxKind.Hover] = CreateHoverClip();
            cachedMicroSfxClips[(int)MetaUiMicroSfxKind.ModalOpen] = CreateModalOpenClip();
            cachedMicroSfxClips[(int)MetaUiMicroSfxKind.ModalClose] = CreateModalCloseClip();
        }

        private static void EnsurePreMatchSfxClips()
        {
            if (cachedPreMatchSfxClips != null &&
                cachedPreMatchSfxClips.Length == PreMatchSfxKindCount &&
                cachedPreMatchSfxClips[0] != null)
            {
                return;
            }

            EnsureSineLut();
            cachedPreMatchSfxClips = new AudioClip[PreMatchSfxKindCount];
            cachedPreMatchSfxClips[(int)PreMatchSfxKind.SlotReelTick] = CreateSlotReelTickClip();
            cachedPreMatchSfxClips[(int)PreMatchSfxKind.SlotReelStop] = CreateSlotReelStopClip();
            cachedPreMatchSfxClips[(int)PreMatchSfxKind.OpponentRevealChime] = CreateOpponentRevealChimeClip();
            cachedPreMatchSfxClips[(int)PreMatchSfxKind.VersusLightningSlash] = CreateVersusLightningSlashClip();
            cachedPreMatchSfxClips[(int)PreMatchSfxKind.VersusImpactHit] = CreateVersusImpactHitClip();
        }

        private static AudioClip BuildClipFromSamples(string name, float[] samples)
        {
            AudioClip clip = AudioClip.Create(name, samples.Length, 1, SfxSampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static void LayerChimeTone(
            float[] buffer,
            float startSec,
            float durSec,
            float freqHz,
            float gain,
            float decayRate,
            float harmonic2Gain = 0.22f,
            float harmonic3Gain = 0.05f)
        {
            int startIdx = Mathf.Max(0, Mathf.RoundToInt(startSec * SfxSampleRate));
            int len = Mathf.Min(buffer.Length - startIdx, Mathf.RoundToInt(durSec * SfxSampleRate));
            if (len <= 16)
            {
                return;
            }

            int attack = Mathf.Max(16, Mathf.RoundToInt(0.0022f * SfxSampleRate));
            int release = Mathf.Max(32, Mathf.RoundToInt(0.014f * SfxSampleRate));
            float phase = 0f;
            float phaseStep = freqHz / SfxSampleRate;
            float invRate = 1f / SfxSampleRate;

            for (int i = 0; i < len; i++)
            {
                float t = i * invRate;
                float env = ComputeSmoothAttackRelease(i, len, attack, release) * Mathf.Exp(-t * decayRate);
                float sig = FastSin01(phase)
                            + harmonic2Gain * FastSin01(phase * 2f) * Mathf.Exp(-t * (decayRate * 1.7f))
                            + harmonic3Gain * FastSin01(phase * 3f) * Mathf.Exp(-t * (decayRate * 2.6f));
                buffer[startIdx + i] += sig * env * gain;

                phase += phaseStep;
                if (phase >= 1f) phase -= 1f;
            }
        }

        private static void FinalizeSfxBuffer(float[] buffer, float peakTarget = 0.85f)
        {
            float clampedTarget = Mathf.Min(peakTarget, MaxProceduralWaveformPeak);
            float maxAbs = 0f;
            for (int i = 0; i < buffer.Length; i++)
            {
                float abs = Mathf.Abs(buffer[i]);
                if (abs > maxAbs) maxAbs = abs;
            }

            float scale = maxAbs > clampedTarget ? (clampedTarget / maxAbs) : 1f;
            int tailFade = Mathf.Min(buffer.Length / 4, Mathf.RoundToInt(0.006f * SfxSampleRate));
            for (int i = 0; i < buffer.Length; i++)
            {
                float fade = 1f;
                int rem = buffer.Length - 1 - i;
                if (rem < tailFade && tailFade > 0)
                {
                    fade = rem / (float)tailFade;
                }
                buffer[i] = Mathf.Clamp(buffer[i] * scale * fade, -MaxProceduralWaveformPeak, MaxProceduralWaveformPeak);
            }
        }

        // 0. Tap (~45ms): Crisp tactile hardwood-court / mechanical tick
        private static AudioClip CreateTapClip()
        {
            int count = Mathf.CeilToInt(0.045f * SfxSampleRate);
            float[] samples = new float[count];
            float clickPhase = 0f;
            float bodyPhase = 0f;
            float invRate = 1f / SfxSampleRate;
            int attack = Mathf.Max(8, Mathf.RoundToInt(0.0008f * SfxSampleRate));
            int release = Mathf.Max(24, Mathf.RoundToInt(0.008f * SfxSampleRate));

            for (int i = 0; i < count; i++)
            {
                float t = i * invRate;
                float clickFreq = Mathf.Lerp(1520f, 690f, Mathf.Clamp01(t / 0.012f));
                clickPhase += clickFreq * invRate;
                if (clickPhase >= 1f) clickPhase -= 1f;

                bodyPhase += 430f * invRate;
                if (bodyPhase >= 1f) bodyPhase -= 1f;

                float env = ComputeSmoothAttackRelease(i, count, attack, release);
                float transient = FastSin01(clickPhase) * Mathf.Exp(-t * 115f) * 0.62f;
                float woodBody = FastSin01(bodyPhase) * Mathf.Exp(-t * 72f) * 0.34f;
                samples[i] = (transient + woodBody) * env;
            }

            FinalizeSfxBuffer(samples, 0.72f);
            return BuildClipFromSamples("MetaSfx_Tap", samples);
        }

        // 1. Primary (~140ms): Energetic sports-arcade confirm (warm punch + rising fifth harmonic sparkle)
        private static AudioClip CreatePrimaryConfirmClip()
        {
            int count = Mathf.CeilToInt(0.140f * SfxSampleRate);
            float[] samples = new float[count];
            float punchPhase = 0f;
            float invRate = 1f / SfxSampleRate;

            for (int i = 0; i < count; i++)
            {
                float t = i * invRate;
                float punchFreq = Mathf.Lerp(235f, 150f, Mathf.Clamp01(t / 0.045f));
                punchPhase += punchFreq * invRate;
                if (punchPhase >= 1f) punchPhase -= 1f;
                samples[i] += FastSin01(punchPhase) * Mathf.Exp(-t * 32f) * 0.42f;
            }

            LayerChimeTone(samples, 0.000f, 0.095f, 698.46f, 0.48f, 20f, 0.25f, 0.06f); // F5
            LayerChimeTone(samples, 0.036f, 0.104f, 1046.50f, 0.56f, 16f, 0.28f, 0.08f); // C6

            FinalizeSfxBuffer(samples, 0.84f);
            return BuildClipFromSamples("MetaSfx_Primary", samples);
        }

        // 2. Back (~110ms): Smooth two-note descending soft-click
        private static AudioClip CreateBackClip()
        {
            int count = Mathf.CeilToInt(0.110f * SfxSampleRate);
            float[] samples = new float[count];

            LayerChimeTone(samples, 0.000f, 0.062f, 783.99f, 0.46f, 26f, 0.14f, 0.0f); // G5
            LayerChimeTone(samples, 0.038f, 0.072f, 523.25f, 0.50f, 24f, 0.12f, 0.0f); // C5

            FinalizeSfxBuffer(samples, 0.74f);
            return BuildClipFromSamples("MetaSfx_Back", samples);
        }

        // 3. SlideWhoosh (~190ms): Silky filtered noise + subtle tonal air sweep
        private static AudioClip CreateSlideWhooshClip()
        {
            const float duration = 0.190f;
            int count = Mathf.CeilToInt(duration * SfxSampleRate);
            float[] samples = new float[count];
            System.Random rng = new System.Random(3090);

            float lpFast = 0f;
            float lpSlow = 0f;
            float airPhase = 0f;
            float invRate = 1f / SfxSampleRate;

            for (int i = 0; i < count; i++)
            {
                float u = i / (float)(count - 1);
                float bell = Mathf.Pow(Mathf.Sin(Mathf.PI * u), 1.65f);

                float rawNoise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float fastAlpha = Mathf.Lerp(0.08f, 0.28f, Mathf.Sin(Mathf.PI * u));
                float slowAlpha = fastAlpha * 0.30f;

                lpFast += (rawNoise - lpFast) * fastAlpha;
                lpSlow += (rawNoise - lpSlow) * slowAlpha;
                float bandNoise = lpFast - lpSlow;

                float airFreq = Mathf.Lerp(260f, 430f, u);
                airPhase += airFreq * invRate;
                if (airPhase >= 1f) airPhase -= 1f;

                samples[i] = (bandNoise * 0.78f + FastSin01(airPhase) * 0.10f) * bell;
            }

            FinalizeSfxBuffer(samples, 0.58f);
            return BuildClipFromSamples("MetaSfx_SlideWhoosh", samples);
        }

        // 4. UpgradeCommit (~280ms): Crisp rising arpeggio chime (C5 -> E5 -> G5 -> C6)
        private static AudioClip CreateUpgradeCommitClip()
        {
            int count = Mathf.CeilToInt(0.280f * SfxSampleRate);
            float[] samples = new float[count];

            LayerChimeTone(samples, 0.000f, 0.220f, 523.25f, 0.40f, 14f, 0.26f, 0.06f); // C5
            LayerChimeTone(samples, 0.046f, 0.210f, 659.25f, 0.42f, 13f, 0.26f, 0.06f); // E5
            LayerChimeTone(samples, 0.092f, 0.188f, 783.99f, 0.45f, 12f, 0.28f, 0.07f); // G5
            LayerChimeTone(samples, 0.138f, 0.142f, 1046.50f, 0.54f, 10f, 0.30f, 0.08f); // C6

            FinalizeSfxBuffer(samples, 0.85f);
            return BuildClipFromSamples("MetaSfx_UpgradeCommit", samples);
        }

        // 5. Breakthrough (~520ms): Heroic resonant power-chord + crystalline high shimmer
        private static AudioClip CreateBreakthroughClip()
        {
            int count = Mathf.CeilToInt(0.520f * SfxSampleRate);
            float[] samples = new float[count];

            // Warm sub-bass impact & resonant major-add9 chord
            LayerChimeTone(samples, 0.000f, 0.440f, 130.81f, 0.42f, 6.5f, 0.35f, 0.10f); // C3
            LayerChimeTone(samples, 0.008f, 0.450f, 196.00f, 0.34f, 6.2f, 0.28f, 0.08f); // G3
            LayerChimeTone(samples, 0.018f, 0.480f, 261.63f, 0.34f, 5.8f, 0.24f, 0.06f); // C4
            LayerChimeTone(samples, 0.030f, 0.480f, 329.63f, 0.32f, 5.6f, 0.22f, 0.06f); // E4
            LayerChimeTone(samples, 0.042f, 0.470f, 587.33f, 0.30f, 5.4f, 0.24f, 0.06f); // D5

            // Crystalline upper shimmer cascade
            LayerChimeTone(samples, 0.060f, 0.440f, 783.99f, 0.32f, 6.0f, 0.30f, 0.09f); // G5
            LayerChimeTone(samples, 0.105f, 0.415f, 1046.50f, 0.36f, 5.5f, 0.32f, 0.10f); // C6
            LayerChimeTone(samples, 0.155f, 0.365f, 1318.51f, 0.34f, 5.2f, 0.28f, 0.08f); // E6

            FinalizeSfxBuffer(samples, 0.90f);
            return BuildClipFromSamples("MetaSfx_Breakthrough", samples);
        }

        // 6. GachaNew (~600ms): Exciting celebratory 4-note rising fanfare chime
        private static AudioClip CreateGachaNewClip()
        {
            int count = Mathf.CeilToInt(0.600f * SfxSampleRate);
            float[] samples = new float[count];

            LayerChimeTone(samples, 0.000f, 0.260f, 698.46f, 0.42f, 11f, 0.28f, 0.08f); // F5
            LayerChimeTone(samples, 0.082f, 0.260f, 880.00f, 0.44f, 10f, 0.28f, 0.08f); // A5
            LayerChimeTone(samples, 0.164f, 0.280f, 1046.50f, 0.46f, 9f, 0.30f, 0.09f); // C6

            // Radiant final star chord
            LayerChimeTone(samples, 0.255f, 0.345f, 349.23f, 0.32f, 5.8f, 0.22f, 0.05f); // F4 warm anchor
            LayerChimeTone(samples, 0.255f, 0.345f, 698.46f, 0.30f, 5.8f, 0.24f, 0.06f); // F5
            LayerChimeTone(samples, 0.255f, 0.345f, 1396.91f, 0.50f, 5.2f, 0.32f, 0.10f); // F6

            FinalizeSfxBuffer(samples, 0.90f);
            return BuildClipFromSamples("MetaSfx_GachaNew", samples);
        }

        // 7. GachaDuplicate (~320ms): Bright crystalline double-chime
        private static AudioClip CreateGachaDuplicateClip()
        {
            int count = Mathf.CeilToInt(0.320f * SfxSampleRate);
            float[] samples = new float[count];

            LayerChimeTone(samples, 0.000f, 0.220f, 1174.66f, 0.44f, 12f, 0.32f, 0.12f); // D6
            LayerChimeTone(samples, 0.088f, 0.232f, 1567.98f, 0.48f, 9.5f, 0.34f, 0.12f); // G6
            LayerChimeTone(samples, 0.088f, 0.232f, 783.99f, 0.24f, 10.5f, 0.20f, 0.05f); // G5 octave body

            FinalizeSfxBuffer(samples, 0.82f);
            return BuildClipFromSamples("MetaSfx_GachaDuplicate", samples);
        }

        // 8. Error (~140ms): Muted low wooden double-thud
        private static AudioClip CreateErrorClip()
        {
            int count = Mathf.CeilToInt(0.140f * SfxSampleRate);
            float[] samples = new float[count];
            AddMutedWoodThud(samples, 0.000f, 0.068f, 190f, 118f, 0.65f);
            AddMutedWoodThud(samples, 0.066f, 0.074f, 156f, 96f, 0.72f);

            FinalizeSfxBuffer(samples, 0.78f);
            return BuildClipFromSamples("MetaSfx_Error", samples);
        }

        private static void AddMutedWoodThud(float[] buffer, float startSec, float durSec, float fStart, float fEnd, float gain)
        {
            int startIdx = Mathf.RoundToInt(startSec * SfxSampleRate);
            int len = Mathf.Min(buffer.Length - startIdx, Mathf.RoundToInt(durSec * SfxSampleRate));
            int attack = Mathf.Max(12, Mathf.RoundToInt(0.002f * SfxSampleRate));
            int release = Mathf.Max(24, Mathf.RoundToInt(0.012f * SfxSampleRate));

            float phase = 0f;
            float invRate = 1f / SfxSampleRate;
            for (int i = 0; i < len; i++)
            {
                float t = i * invRate;
                float freq = Mathf.Lerp(fStart, fEnd, Mathf.Clamp01(t / 0.045f));
                phase += freq * invRate;
                if (phase >= 1f) phase -= 1f;

                float env = ComputeSmoothAttackRelease(i, len, attack, release) * Mathf.Exp(-t * 38f);
                float tone = FastSin01(phase) + 0.18f * FastSin01(phase * 2f) * Mathf.Exp(-t * 60f);
                buffer[startIdx + i] += tone * env * gain;
            }
        }

        // 9. Victory (~750ms): Triumphant major9 chord fanfare
        private static AudioClip CreateVictoryClip()
        {
            int count = Mathf.CeilToInt(0.750f * SfxSampleRate);
            float[] samples = new float[count];

            // Triumphant brass-bell fanfare pickup: G4 -> C5 -> E5 -> Cmaj9!
            LayerChimeTone(samples, 0.000f, 0.180f, 392.00f, 0.38f, 12f, 0.30f, 0.08f); // G4
            LayerChimeTone(samples, 0.092f, 0.180f, 523.25f, 0.42f, 11f, 0.30f, 0.08f); // C5
            LayerChimeTone(samples, 0.184f, 0.190f, 659.25f, 0.44f, 10f, 0.30f, 0.08f); // E5

            // Glorious sustained Cmaj9 victory chord
            LayerChimeTone(samples, 0.280f, 0.470f, 130.81f, 0.40f, 4.2f, 0.32f, 0.08f); // C3
            LayerChimeTone(samples, 0.285f, 0.465f, 261.63f, 0.32f, 4.4f, 0.26f, 0.06f); // C4
            LayerChimeTone(samples, 0.292f, 0.458f, 392.00f, 0.32f, 4.4f, 0.26f, 0.06f); // G4
            LayerChimeTone(samples, 0.300f, 0.450f, 493.88f, 0.28f, 4.5f, 0.24f, 0.06f); // B4
            LayerChimeTone(samples, 0.308f, 0.442f, 587.33f, 0.32f, 4.5f, 0.24f, 0.06f); // D5
            LayerChimeTone(samples, 0.316f, 0.434f, 783.99f, 0.42f, 4.2f, 0.30f, 0.08f); // G5

            FinalizeSfxBuffer(samples, 0.90f);
            return BuildClipFromSamples("MetaSfx_Victory", samples);
        }

        // 10. Defeat (~550ms): Gentle somber minor-seventh resolve
        private static AudioClip CreateDefeatClip()
        {
            int count = Mathf.CeilToInt(0.550f * SfxSampleRate);
            float[] samples = new float[count];

            // Gentle descending motif into warm Am7 resolve
            LayerChimeTone(samples, 0.000f, 0.200f, 659.25f, 0.34f, 10f, 0.16f, 0.0f); // E5
            LayerChimeTone(samples, 0.110f, 0.200f, 523.25f, 0.34f, 9.5f, 0.15f, 0.0f); // C5
            LayerChimeTone(samples, 0.220f, 0.330f, 440.00f, 0.38f, 5.2f, 0.16f, 0.0f); // A4

            // Warm somber Am7 cushion
            LayerChimeTone(samples, 0.220f, 0.330f, 110.00f, 0.36f, 5.0f, 0.20f, 0.0f); // A2
            LayerChimeTone(samples, 0.226f, 0.324f, 220.00f, 0.28f, 5.2f, 0.15f, 0.0f); // A3
            LayerChimeTone(samples, 0.232f, 0.318f, 261.63f, 0.26f, 5.2f, 0.14f, 0.0f); // C4
            LayerChimeTone(samples, 0.238f, 0.312f, 392.00f, 0.26f, 5.2f, 0.14f, 0.0f); // G4

            FinalizeSfxBuffer(samples, 0.78f);
            return BuildClipFromSamples("MetaSfx_Defeat", samples);
        }

        // 11. Hover (~18ms): Soft velvet micro-tick for desktop pointer focus
        private static AudioClip CreateHoverClip()
        {
            int count = Mathf.CeilToInt(0.018f * SfxSampleRate);
            float[] samples = new float[count];
            float phase = 0f;
            float lpNoise = 0f;
            float invRate = 1f / SfxSampleRate;
            System.Random rng = new System.Random(11018);
            int attack = Mathf.Max(6, Mathf.RoundToInt(0.0008f * SfxSampleRate));
            int release = Mathf.Max(16, Mathf.RoundToInt(0.0055f * SfxSampleRate));

            for (int i = 0; i < count; i++)
            {
                float t = i * invRate;
                float freq = Mathf.Lerp(960f, 510f, Mathf.Clamp01(t / 0.014f));
                phase += freq * invRate;
                if (phase >= 1f) phase -= 1f;

                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                lpNoise += (raw - lpNoise) * 0.22f;

                float env = ComputeSmoothAttackRelease(i, count, attack, release) * Mathf.Exp(-t * 145f);
                samples[i] = (FastSin01(phase) * 0.74f + lpNoise * 0.26f) * env;
            }

            FinalizeSfxBuffer(samples, 0.52f);
            return BuildClipFromSamples("MetaSfx_Hover", samples);
        }

        // 12. ModalOpen (~95ms): Soft upward air-shutter + velvet cushion
        private static AudioClip CreateModalOpenClip()
        {
            const float duration = 0.095f;
            int count = Mathf.CeilToInt(duration * SfxSampleRate);
            float[] samples = new float[count];
            System.Random rng = new System.Random(12095);
            float lpFast = 0f;
            float lpSlow = 0f;
            float airPhase = 0f;
            float invRate = 1f / SfxSampleRate;

            for (int i = 0; i < count; i++)
            {
                float u = i / (float)(count - 1);
                float env = Mathf.Pow(Mathf.Sin(Mathf.PI * u), 1.35f);
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                float alphaFast = Mathf.Lerp(0.09f, 0.26f, u);
                lpFast += (raw - lpFast) * alphaFast;
                lpSlow += (raw - lpSlow) * (alphaFast * 0.32f);
                float bandAir = lpFast - lpSlow;

                float sweepHz = Mathf.Lerp(260f, 590f, u);
                airPhase += sweepHz * invRate;
                if (airPhase >= 1f) airPhase -= 1f;

                samples[i] = (bandAir * 0.58f + FastSin01(airPhase) * 0.22f) * env;
            }

            LayerChimeTone(samples, 0.006f, 0.072f, 392.00f, 0.22f, 28f, 0.10f, 0.0f); // G4
            LayerChimeTone(samples, 0.026f, 0.068f, 523.25f, 0.26f, 24f, 0.12f, 0.0f); // C5
            FinalizeSfxBuffer(samples, 0.62f);
            return BuildClipFromSamples("MetaSfx_ModalOpen", samples);
        }

        // 13. ModalClose (~95ms): Soft downward air-shutter tuck
        private static AudioClip CreateModalCloseClip()
        {
            const float duration = 0.095f;
            int count = Mathf.CeilToInt(duration * SfxSampleRate);
            float[] samples = new float[count];
            System.Random rng = new System.Random(13095);
            float lpFast = 0f;
            float lpSlow = 0f;
            float airPhase = 0f;
            float invRate = 1f / SfxSampleRate;

            for (int i = 0; i < count; i++)
            {
                float u = i / (float)(count - 1);
                float env = Mathf.Pow(Mathf.Sin(Mathf.PI * u), 1.35f);
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                float alphaFast = Mathf.Lerp(0.24f, 0.08f, u);
                lpFast += (raw - lpFast) * alphaFast;
                lpSlow += (raw - lpSlow) * (alphaFast * 0.32f);
                float bandAir = lpFast - lpSlow;

                float sweepHz = Mathf.Lerp(560f, 240f, u);
                airPhase += sweepHz * invRate;
                if (airPhase >= 1f) airPhase -= 1f;

                samples[i] = (bandAir * 0.54f + FastSin01(airPhase) * 0.22f) * env;
            }

            LayerChimeTone(samples, 0.004f, 0.065f, 440.00f, 0.22f, 30f, 0.08f, 0.0f); // A4
            LayerChimeTone(samples, 0.026f, 0.068f, 329.63f, 0.24f, 26f, 0.08f, 0.0f); // E4
            FinalizeSfxBuffer(samples, 0.56f);
            return BuildClipFromSamples("MetaSfx_ModalClose", samples);
        }

        // 14. SlotReelTick (~24ms): Crisp mechanical ratchet / number-draw machine tooth click
        private static AudioClip CreateSlotReelTickClip()
        {
            int count = Mathf.CeilToInt(0.024f * SfxSampleRate);
            float[] samples = new float[count];
            float toothPhase = 0f;
            float drumPhase = 0f;
            float lpNoise = 0f;
            float invRate = 1f / SfxSampleRate;
            System.Random rng = new System.Random(14024);
            int attack = Mathf.Max(4, Mathf.RoundToInt(0.0005f * SfxSampleRate));
            int release = Mathf.Max(16, Mathf.RoundToInt(0.006f * SfxSampleRate));

            for (int i = 0; i < count; i++)
            {
                float t = i * invRate;
                float toothHz = Mathf.Lerp(2380f, 940f, Mathf.Clamp01(t / 0.008f));
                toothPhase += toothHz * invRate;
                if (toothPhase >= 1f) toothPhase -= 1f;

                drumPhase += 535f * invRate;
                if (drumPhase >= 1f) drumPhase -= 1f;

                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                lpNoise += (raw - lpNoise) * 0.34f;

                float env = ComputeSmoothAttackRelease(i, count, attack, release);
                float click = FastSin01(toothPhase) * Mathf.Exp(-t * 185f) * 0.66f;
                float body = FastSin01(drumPhase) * Mathf.Exp(-t * 110f) * 0.28f;
                float snap = lpNoise * Mathf.Exp(-t * 240f) * 0.24f;
                samples[i] = (click + body + snap) * env;
            }

            FinalizeSfxBuffer(samples, 0.76f);
            return BuildClipFromSamples("PreMatchSfx_SlotReelTick", samples);
        }

        // 15. SlotReelStop (~175ms): Distinct mechanical lock-detent clunk + crisp latch chime
        private static AudioClip CreateSlotReelStopClip()
        {
            int count = Mathf.CeilToInt(0.175f * SfxSampleRate);
            float[] samples = new float[count];
            AddMutedWoodThud(samples, 0.000f, 0.072f, 340f, 138f, 0.78f);
            AddMutedWoodThud(samples, 0.018f, 0.065f, 620f, 285f, 0.44f);
            LayerChimeTone(samples, 0.012f, 0.145f, 880.00f, 0.42f, 18f, 0.24f, 0.07f); // A5
            LayerChimeTone(samples, 0.036f, 0.135f, 1318.51f, 0.46f, 15f, 0.28f, 0.08f); // E6
            FinalizeSfxBuffer(samples, 0.85f);
            return BuildClipFromSamples("PreMatchSfx_SlotReelStop", samples);
        }

        // 16. OpponentRevealChime (~240ms): Focused athletic rival reveal pulse
        private static AudioClip CreateOpponentRevealChimeClip()
        {
            int count = Mathf.CeilToInt(0.240f * SfxSampleRate);
            float[] samples = new float[count];
            AddMutedWoodThud(samples, 0.000f, 0.080f, 220f, 112f, 0.48f);
            LayerChimeTone(samples, 0.004f, 0.200f, 440.00f, 0.36f, 11f, 0.24f, 0.06f); // A4
            LayerChimeTone(samples, 0.048f, 0.192f, 659.25f, 0.40f, 10f, 0.26f, 0.07f); // E5
            LayerChimeTone(samples, 0.092f, 0.148f, 880.00f, 0.44f, 9f, 0.28f, 0.08f);  // A5
            FinalizeSfxBuffer(samples, 0.82f);
            return BuildClipFromSamples("PreMatchSfx_OpponentReveal", samples);
        }

        // 17. VersusLightningSlash (~230ms): High-voltage diagonal energy slash + electric crackle
        private static AudioClip CreateVersusLightningSlashClip()
        {
            const float duration = 0.230f;
            int count = Mathf.CeilToInt(duration * SfxSampleRate);
            float[] samples = new float[count];
            System.Random rng = new System.Random(17230);
            float lpFast = 0f;
            float lpSlow = 0f;
            float slashPhase = 0f;
            float invRate = 1f / SfxSampleRate;

            for (int i = 0; i < count; i++)
            {
                float t = i * invRate;
                float u = i / (float)(count - 1);
                float env = Mathf.Exp(-t * 11.5f) * Mathf.Clamp01(t / 0.006f);
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                float fastA = Mathf.Lerp(0.55f, 0.16f, u);
                lpFast += (raw - lpFast) * fastA;
                lpSlow += (raw - lpSlow) * (fastA * 0.22f);
                float crackle = lpFast - lpSlow;
                if (Mathf.Abs(raw) > 0.92f)
                {
                    crackle += raw * 0.45f * Mathf.Exp(-t * 14f);
                }

                float sweepHz = Mathf.Lerp(1840f, 360f, Mathf.Pow(u, 0.55f));
                slashPhase += sweepHz * invRate;
                if (slashPhase >= 1f) slashPhase -= 1f;

                samples[i] = (crackle * 0.68f + FastSin01(slashPhase) * 0.34f) * env;
            }

            FinalizeSfxBuffer(samples, 0.84f);
            return BuildClipFromSamples("PreMatchSfx_VersusLightningSlash", samples);
        }

        // 18. VersusImpactHit (~360ms): Dramatic anime VS confrontation slam + metallic resonance
        private static AudioClip CreateVersusImpactHitClip()
        {
            int count = Mathf.CeilToInt(0.360f * SfxSampleRate);
            float[] samples = new float[count];
            AddMutedWoodThud(samples, 0.000f, 0.145f, 185f, 62f, 0.90f);
            AddMutedWoodThud(samples, 0.006f, 0.095f, 420f, 140f, 0.48f);
            LayerChimeTone(samples, 0.002f, 0.320f, 146.83f, 0.38f, 7.5f, 0.34f, 0.12f); // D3
            LayerChimeTone(samples, 0.010f, 0.310f, 220.00f, 0.34f, 7.0f, 0.30f, 0.10f); // A3
            LayerChimeTone(samples, 0.018f, 0.300f, 587.33f, 0.32f, 8.2f, 0.32f, 0.11f); // D5
            LayerChimeTone(samples, 0.026f, 0.290f, 880.00f, 0.30f, 8.5f, 0.30f, 0.10f); // A5
            FinalizeSfxBuffer(samples, 0.88f);
            return BuildClipFromSamples("PreMatchSfx_VersusImpactHit", samples);
        }
    }
}
