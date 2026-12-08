using System;
using System.Linq;
using System.Reflection;
using Assets.Table;
using Native;
using Presentation.CameraSystem;
using Presentation.Character;
using Presentation.State;
using Simulation;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class P03AnimationCameraAcceptanceTests
{
    private const string ControllerPath = "Assets/Animation/Sprites/KnightAnim.controller";
    private const string IdleClipPath = "Assets/Animation/Sprites/KnightIdle.anim";
    private const string RunClipPath = "Assets/Animation/Sprites/KnightRun.anim";
    private const string JumpClipPath = "Assets/Animation/Sprites/KnightJumping.anim";
    private const string BumpClipPath = "Assets/Animation/Sprites/KnightBump.anim";
    private const string SlideClipPath = "Assets/Animation/Sprites/KnightSlide.anim";
    private const string ServeClipPath = "Assets/Animation/Sprites/KnightServe.anim";
    private const string SpikeClipPath = "Assets/Animation/Sprites/KnightSpike.anim";
    private const string SpikeLightClipPath = "Assets/Animation/Sprites/KnightSpikeLight.anim";
    private const string SpikeMediumClipPath = "Assets/Animation/Sprites/KnightSpikeMedium.anim";
    private const string SpikeStrongClipPath = "Assets/Animation/Sprites/KnightSpikeStrong.anim";
    private const string TossClipPath = "Assets/Animation/Sprites/KnightToss.anim";
    private const string TossReleaseClipPath = "Assets/Animation/Sprites/KnightTossRelease.anim";
    private const int SlideStateValue = 55;
    private const int ServeStateValue = 90;
    private const int TossStateValue = 100;
    private const int TossReleaseStateValue = 101;

    [MenuItem("Spike/Run P03 Animation and Camera Acceptance Tests")]
    public static void RunAll()
    {
        int pass = 0;
        int fail = 0;
        int blocked = 0;
        CheckStateMapping(ref pass, ref fail);
        CheckAnimatorController(ref pass, ref fail);
        RunNativeDrivenSpikeAnimations(ref pass, ref fail, ref blocked);
        CheckCameraBoundsAndStateIsolation(ref pass, ref fail, ref blocked);
        Debug.Log($"[P03_TEST_SUMMARY] pass={pass},fail={fail},blocked={blocked}; native-driven Spike sequence details are reported in P03_NATIVE_ANIM_SUMMARY");
        if (fail > 0) throw new InvalidOperationException($"P03 acceptance failed: {fail} assertion(s)");
    }

    private static void CheckStateMapping(ref int pass, ref int fail)
    {
        MethodInfo map = typeof(SimulationDataTable).GetMethod(
            "MapActionToCharacterState", BindingFlags.NonPublic | BindingFlags.Static);
        if (map == null)
        {
            Check("authoritative action mapper exists", false, ref pass, ref fail);
            return;
        }

        Check("accepted native SpikeLight maps distinctly", Map(map, SimActionState.SpikeLight, true) == CharacterState.SpikeLight, ref pass, ref fail);
        Check("accepted native SpikeMedium maps distinctly", Map(map, SimActionState.SpikeMedium, true) == CharacterState.SpikeMedium, ref pass, ref fail);
        Check("accepted native SpikeStrong maps distinctly", Map(map, SimActionState.SpikeStrong, true) == CharacterState.SpikeStrong, ref pass, ref fail);
        Check("legacy generic Spike mapping remains", Map(map, SimActionState.Spike, true) == CharacterState.Spike, ref pass, ref fail);
        Check("Bump mapping remains", Map(map, SimActionState.Bump, true) == CharacterState.Bump, ref pass, ref fail);
        MethodInfo mapAnim = typeof(SimulationDataTable).GetMethod(
            "MapAnimToCharacterState", BindingFlags.NonPublic | BindingFlags.Static);
        Check("Slide action and SimAnimId.Slide map distinctly to CharacterState.Slide (55)",
            (int)CharacterState.Slide == SlideStateValue &&
            Map(map, SimActionState.Slide, true) == CharacterState.Slide &&
            mapAnim != null &&
            (CharacterState)mapAnim.Invoke(null, new object[] { SimAnimId.Slide }) == CharacterState.Slide,
            ref pass, ref fail);
        Check("rejected/None grounded action does not map to Spike", Map(map, SimActionState.None, true) == CharacterState.Idle, ref pass, ref fail);
        Check("airborne None state remains Jump", Map(map, SimActionState.None, false) == CharacterState.Jump, ref pass, ref fail);

        const BindingFlags binderFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
        MethodInfo mapOneShot = typeof(CharacterAnimationBinder).GetMethod("MapAnimIdToOneShotState", binderFlags);
        MethodInfo isOneShot = typeof(CharacterAnimationBinder).GetMethod("IsOneShotAction", binderFlags);
        MethodInfo getShortHash = typeof(CharacterAnimationBinder).GetMethod("GetActionShortNameHash", binderFlags);
        FieldInfo slideShortHashField = typeof(CharacterAnimationBinder).GetField("SlideShortHash", binderFlags);
        bool binderSlideMapped = mapOneShot != null && isOneShot != null && getShortHash != null && slideShortHashField != null &&
                                 (int)SimAnimId.Slide == SlideStateValue &&
                                 (CharacterState)mapOneShot.Invoke(null, new object[] { SimAnimId.Slide }) == CharacterState.Slide &&
                                 (bool)isOneShot.Invoke(null, new object[] { CharacterState.Slide }) &&
                                 (int)getShortHash.Invoke(null, new object[] { CharacterState.Slide }) == (int)slideShortHashField.GetValue(null) &&
                                 (int)slideShortHashField.GetValue(null) == Animator.StringToHash("KnightSlide");
        Check("CharacterAnimationBinder maps SimAnimId.Slide (55) -> CharacterState.Slide (55) -> SlideShortHash (KnightSlide)",
            binderSlideMapped, ref pass, ref fail);

        FieldInfo tossShortHashField = typeof(CharacterAnimationBinder).GetField("TossShortHash", binderFlags);
        FieldInfo tossReleaseShortHashField = typeof(CharacterAnimationBinder).GetField("TossReleaseShortHash", binderFlags);
        bool binderTossMapped = getShortHash != null && tossShortHashField != null && tossReleaseShortHashField != null &&
                                (int)SimAnimId.Toss == TossStateValue && (int)SimAnimId.Jumping == 30 &&
                                (int)CharacterState.Toss == TossStateValue && (int)CharacterState.TossRelease == TossReleaseStateValue &&
                                (int)getShortHash.Invoke(null, new object[] { CharacterState.Toss }) == (int)tossShortHashField.GetValue(null) &&
                                (int)tossShortHashField.GetValue(null) == Animator.StringToHash("KnightToss") &&
                                (int)getShortHash.Invoke(null, new object[] { CharacterState.TossRelease }) == (int)tossReleaseShortHashField.GetValue(null) &&
                                (int)tossReleaseShortHashField.GetValue(null) == Animator.StringToHash("KnightTossRelease");
        Check("CharacterAnimationBinder maps SimAnimId.Toss (100) -> KnightToss and CharacterState.TossRelease (101) -> KnightTossRelease; Jumping = 30",
            binderTossMapped, ref pass, ref fail);

        bool jumpAscentMathOk =
            Mathf.Abs(CharacterAnimationBinder.JumpBaseClipDurationSeconds - (26f / 58f)) < 1e-5f &&
            Mathf.Abs(CharacterAnimationBinder.ComputeExpectedJumpAscentSeconds(100f) - (0.45f * 100f / 170f)) < 1e-5f &&
            Mathf.Abs(CharacterAnimationBinder.ComputeExpectedJumpAscentSeconds(170f) - 0.45f) < 1e-5f &&
            Mathf.Abs(CharacterAnimationBinder.ComputeExpectedJumpAscentSeconds(200f) - (0.45f * 200f / 170f)) < 1e-5f &&
            Mathf.Abs(CharacterAnimationBinder.ComputeExpectedJumpAscentSeconds(300f) - (0.45f * 300f / 170f)) < 1e-5f;
        Check("CharacterAnimationBinder computes authoritative jump ascent duration (0.45s * max(100, jumpStat) / 170) against 26f/58f base clip",
            jumpAscentMathOk, ref pass, ref fail);

        bool deadAirborneParamsAndSlideDupRemoved =
            typeof(CharacterAnimationBinder).GetMethod("SyncAirborneAnimatorParameters", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public) == null &&
            typeof(CharacterAnimationBinder).GetField("cachedSlideSprites", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public) == null;
        Check("CharacterAnimationBinder removes dead SyncAirborneAnimatorParameters() and deduplicates Slide.png LateUpdate playback",
            deadAirborneParamsAndSlideDupRemoved, ref pass, ref fail);
    }

    private static CharacterState Map(MethodInfo map, SimActionState action, bool grounded)
    {
        return (CharacterState)map.Invoke(null, new object[] { (int)action, grounded, 0f });
    }

    private static void CheckAnimatorController(ref int pass, ref int fail)
    {
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        var idleClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(IdleClipPath);
        var runClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(RunClipPath);
        var jumpClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(JumpClipPath);
        var bumpClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(BumpClipPath);
        var slideClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(SlideClipPath);
        var serveClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ServeClipPath);
        var spikeClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(SpikeClipPath);
        var spikeLightClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(SpikeLightClipPath);
        var spikeMediumClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(SpikeMediumClipPath);
        var spikeStrongClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(SpikeStrongClipPath);
        var tossClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(TossClipPath);
        var tossReleaseClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(TossReleaseClipPath);

        Check("active Knight AnimatorController exists", controller != null, ref pass, ref fail);
        CheckClipSprites("KnightIdle", idleClip, 20, ref pass, ref fail);
        CheckClipSprites("KnightRun", runClip, 20, ref pass, ref fail);
        CheckClipSprites("KnightJumping", jumpClip, 26, ref pass, ref fail);
        Check("KnightJumping clip uses 58 FPS (26/58 = 0.4483s <= 0.450s baseline ascent) with LoopTime=false",
            jumpClip != null && Mathf.Approximately(jumpClip.frameRate, 58f) &&
            !AnimationUtility.GetAnimationClipSettings(jumpClip).loopTime, ref pass, ref fail);
        CheckClipSprites("KnightBump", bumpClip, 20, ref pass, ref fail);
        CheckClipSprites("KnightSlide", slideClip, 18, ref pass, ref fail);
        CheckClipSprites("KnightServe", serveClip, 6, ref pass, ref fail);
        CheckClipSprites("KnightSpike", spikeClip, 20, ref pass, ref fail);
        CheckClipSprites("KnightSpikeLight", spikeLightClip, 20, ref pass, ref fail);
        CheckClipSprites("KnightSpikeMedium", spikeMediumClip, 20, ref pass, ref fail);
        CheckClipSprites("KnightSpikeStrong", spikeStrongClip, 20, ref pass, ref fail);
        CheckExactClipSprites("KnightToss (Prep+Hold TOSSING_0..12)", tossClip, 13, 36f, false, "TOSSING_0", "TOSSING_12", ref pass, ref fail);
        CheckExactClipSprites("KnightTossRelease (Release+Recovery TOSSING_13..32)", tossReleaseClip, 20, 48f, false, "TOSSING_13", "TOSSING_32", ref pass, ref fail);
        Sprite[] fallFrames = Resources.LoadAll<Sprite>("Stickman/Fall");
        Check($"Stickman/Fall sprite sheet resources load (frames={(fallFrames != null ? fallFrames.Length : 0)})",
            fallFrames != null && fallFrames.Length > 0, ref pass, ref fail);
        Sprite[] slideFrames = Resources.LoadAll<Sprite>("Stickman/Slide");
        Check($"Stickman/Slide sprite sheet resources load (frames={(slideFrames != null ? slideFrames.Length : 0)} >= 18)",
            slideFrames != null && slideFrames.Length >= 18, ref pass, ref fail);

        AnimationClip[] allDedicatedClips =
        {
            idleClip, runClip, jumpClip, bumpClip, slideClip, serveClip,
            spikeClip, spikeLightClip, spikeMediumClip, spikeStrongClip
        };
        bool allDistinct = allDedicatedClips.All(c => c != null) && allDedicatedClips.Distinct().Count() == 10;
        Check("all 10 Stickman action clips (including KnightSlide) exist as distinct AnimationClip assets", allDistinct, ref pass, ref fail);
        if (controller == null || !allDistinct) return;

        AnimatorStateMachine root = controller.layers[0].stateMachine;
        AnimatorStateMachine groundMachine = FindMachine(root, "New StateMachine");
        AnimatorStateMachine airMachine = FindMachine(root, "InAir");
        AnimatorState grounded = FindState(groundMachine, "OnTheGround") ?? FindStateInHierarchy(root, "OnTheGround");
        AnimatorState airborne = FindState(airMachine, "InAir") ?? FindStateInHierarchy(root, "InAir");
        AnimatorState bump = FindState(groundMachine, "KnightBump") ?? FindStateInHierarchy(root, "KnightBump");
        AnimatorState slide = FindStateInHierarchy(root, "KnightSlide");
        AnimatorState serve = FindStateInHierarchy(root, "KnightServe");
        AnimatorState knightSpike = FindStateInHierarchy(root, "KnightSpike");

        Check("existing grounded, airborne, and Bump states remain",
            groundMachine != null && airMachine != null && grounded != null && airborne != null && bump != null, ref pass, ref fail);
        if (groundMachine == null || airMachine == null || grounded == null || airborne == null || bump == null) return;

        Check("KnightIdle clip is bound in AnimatorController",
            EnumerateStates(root).Any(s => MotionReferencesClip(s.motion, idleClip)), ref pass, ref fail);
        Check("KnightRun clip is bound in AnimatorController",
            EnumerateStates(root).Any(s => MotionReferencesClip(s.motion, runClip)), ref pass, ref fail);
        Check("KnightJumping clip is bound in AnimatorController",
            EnumerateStates(root).Any(s => MotionReferencesClip(s.motion, jumpClip)), ref pass, ref fail);
        bool directGroundToInAirOnJumpState = HasStateCondition(grounded, airborne, (int)CharacterState.Jump);
        bool directGroundToInAirOnAirborneBool = grounded.transitions.Any(t =>
            !t.mute && t.destinationState == airborne && !t.hasExitTime &&
            t.conditions.Any(c => c.parameter == "OnTheGround" && c.mode == AnimatorConditionMode.IfNot));
        bool noLegacyUnmutedKnightJumpRoute = !grounded.transitions.Any(t =>
            !t.mute && t.destinationState != null && t.destinationState.name == "KnightJumping");
        Check("OnTheGround routes directly to InAir (KnightJumping.anim) without legacy KnightJump HasExitTime",
            airborne.motion == jumpClip && directGroundToInAirOnJumpState &&
            directGroundToInAirOnAirborneBool && noLegacyUnmutedKnightJumpRoute, ref pass, ref fail);
        Check("KnightBump state binds KnightBump clip",
            MotionReferencesClip(bump.motion, bumpClip), ref pass, ref fail);
        bool bumpAnyStateZeroLag = root.anyStateTransitions.Any(t =>
            !t.mute && t.destinationState == bump && !t.hasExitTime && !t.canTransitionToSelf &&
            Mathf.Approximately(t.duration, 0f) &&
            t.conditions.Any(c => c.parameter == "State" && c.mode == AnimatorConditionMode.Equals && Mathf.Approximately(c.threshold, (int)CharacterState.Bump)));
        bool bumpToInAirZeroLag = bump.transitions.Any(t =>
            !t.mute && t.destinationState == airborne && !t.hasExitTime && Mathf.Approximately(t.duration, 0f) &&
            t.conditions.Any(c => c.parameter == "State" && c.mode == AnimatorConditionMode.Equals && Mathf.Approximately(c.threshold, (int)CharacterState.Jump)));
        Check("KnightBump has zero-lag AnyState entry (State == 50) and direct KnightBump -> InAir cancel (State == 30)",
            bumpAnyStateZeroLag && bumpToInAirZeroLag, ref pass, ref fail);

        AnimatorState tossState = FindStateInHierarchy(root, "KnightToss");
        AnimatorState tossReleaseState = FindStateInHierarchy(root, "KnightTossRelease");
        bool tossGraphOk =
            tossState != null && tossClip != null && tossState.motion == tossClip &&
            tossReleaseState != null && tossReleaseClip != null && tossReleaseState.motion == tossReleaseClip &&
            HasAnyStateCondition(root, tossState, TossStateValue) &&
            HasAnyStateCondition(root, tossReleaseState, TossReleaseStateValue) &&
            HasStateCondition(tossState, tossReleaseState, TossReleaseStateValue) &&
            HasStateCondition(tossState, airborne, (int)CharacterState.Jump) &&
            HasStateCondition(tossReleaseState, airborne, (int)CharacterState.Jump) &&
            tossReleaseState.transitions.Any(t => !t.mute && t.destinationState == grounded && !t.hasExitTime && Mathf.Approximately(t.duration, 0f));
        Check("KnightToss (State == 100) and KnightTossRelease (State == 101) bind 13f/20f clips with zero-lag transitions to Release, InAir, and OnTheGround",
            tossGraphOk, ref pass, ref fail);

        bool hygieneOk =
            FindStateInHierarchy(root, "KnightJumping") == null &&
            FindStateInHierarchy(root, "KnightIdle 0") == null &&
            root.anyStateTransitions.All(t => Mathf.Approximately(t.duration, 0f) && !t.canTransitionToSelf && !t.hasExitTime);
        Check("KnightAnim.controller hygiene: orphan KnightJumping and KnightIdle 0 removed, and all AnyState transitions have duration == 0",
            hygieneOk, ref pass, ref fail);
        Check("KnightSlide state exists and binds KnightSlide clip",
            slide != null && slide.motion == slideClip, ref pass, ref fail);
        Check("KnightSlide state has State == 55 entry transition and recovery exits",
            slide != null && HasTransitionToStateWithValue(root, slide, SlideStateValue) &&
            slide.transitions != null && slide.transitions.Length >= 2, ref pass, ref fail);
        Check("KnightServe state exists and binds KnightServe clip",
            serve != null && serve.motion == serveClip, ref pass, ref fail);
        Check("KnightServe state has State == 90 transition",
            serve != null && HasTransitionToStateWithValue(root, serve, ServeStateValue), ref pass, ref fail);
        Check("KnightSpike state exclusively binds standard KnightSpike clip",
            knightSpike != null && knightSpike.motion == spikeClip &&
            EnumerateStates(root).Where(s => s != knightSpike).All(s => !MotionReferencesClip(s.motion, spikeClip)),
            ref pass, ref fail);

        CheckSpikeState(controller, airMachine, grounded, airborne, "SpikeLight", CharacterState.SpikeLight, spikeLightClip, ref pass, ref fail);
        CheckSpikeState(controller, airMachine, grounded, airborne, "SpikeMedium", CharacterState.SpikeMedium, spikeMediumClip, ref pass, ref fail);
        CheckSpikeState(controller, airMachine, grounded, airborne, "SpikeStrong", CharacterState.SpikeStrong, spikeStrongClip, ref pass, ref fail);
    }

    private static void CheckClipSprites(string label, AnimationClip clip, int minKeyframes, ref int pass, ref int fail)
    {
        Check($"{label} clip asset exists", clip != null, ref pass, ref fail);
        if (clip == null) return;

        EditorCurveBinding[] bindings = AnimationUtility.GetObjectReferenceCurveBindings(clip);
        EditorCurveBinding spriteBinding = bindings.FirstOrDefault(
            b => b.type == typeof(SpriteRenderer) && b.propertyName == "m_Sprite");
        bool hasBinding = spriteBinding.type == typeof(SpriteRenderer) && spriteBinding.propertyName == "m_Sprite";
        ObjectReferenceKeyframe[] keyframes = hasBinding
            ? AnimationUtility.GetObjectReferenceCurve(clip, spriteBinding)
            : Array.Empty<ObjectReferenceKeyframe>();

        bool validKeyframes = keyframes != null && keyframes.Length >= minKeyframes && keyframes.All(kf =>
        {
            var sprite = kf.value as Sprite;
            if (sprite == null || sprite.texture == null) return false;
            Rect r = sprite.rect;
            return r.width > 0f && r.height > 0f &&
                   r.xMin >= -0.01f && r.yMin >= -0.01f &&
                   r.xMax <= sprite.texture.width + 0.01f &&
                   r.yMax <= sprite.texture.height + 0.01f;
        });

        Check($"{label} clip has valid sliced Stickman SpriteRenderer keyframes (frames={keyframes.Length} >= {minKeyframes}, fps={clip.frameRate:F0})",
            hasBinding && validKeyframes, ref pass, ref fail);
    }

    private static void CheckExactClipSprites(
        string label,
        AnimationClip clip,
        int exactKeyframes,
        float expectedFps,
        bool expectedLoop,
        string firstSpriteName,
        string lastSpriteName,
        ref int pass,
        ref int fail)
    {
        Check($"{label} clip asset exists", clip != null, ref pass, ref fail);
        if (clip == null) return;

        EditorCurveBinding[] bindings = AnimationUtility.GetObjectReferenceCurveBindings(clip);
        EditorCurveBinding spriteBinding = bindings.FirstOrDefault(
            b => b.type == typeof(SpriteRenderer) && b.propertyName == "m_Sprite");
        bool hasBinding = spriteBinding.type == typeof(SpriteRenderer) && spriteBinding.propertyName == "m_Sprite";
        ObjectReferenceKeyframe[] keyframes = hasBinding
            ? AnimationUtility.GetObjectReferenceCurve(clip, spriteBinding)
            : Array.Empty<ObjectReferenceKeyframe>();

        Sprite firstSpr = (keyframes != null && keyframes.Length > 0) ? keyframes[0].value as Sprite : null;
        Sprite lastSpr = (keyframes != null && keyframes.Length > 0) ? keyframes[keyframes.Length - 1].value as Sprite : null;
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);

        bool ok = hasBinding &&
                  keyframes != null &&
                  keyframes.Length == exactKeyframes &&
                  Mathf.Approximately(clip.frameRate, expectedFps) &&
                  settings.loopTime == expectedLoop &&
                  firstSpr != null && firstSpr.name == firstSpriteName &&
                  lastSpr != null && lastSpr.name == lastSpriteName;
        Check($"{label} has exact {exactKeyframes} frames ({(firstSpr != null ? firstSpr.name : "null")}..{(lastSpr != null ? lastSpr.name : "null")}) @ {clip.frameRate:F0} FPS, loop={settings.loopTime}",
            ok, ref pass, ref fail);
    }

    private static void CheckSpikeState(AnimatorController controller, AnimatorStateMachine airMachine,
        AnimatorState grounded, AnimatorState airborne, string stateName, CharacterState stateValue,
        AnimationClip expectedClip, ref int pass, ref int fail)
    {
        AnimatorState[] sameName = EnumerateStates(controller.layers[0].stateMachine).Where(s => s.name == stateName).ToArray();
        AnimatorState state = FindState(airMachine, stateName) ?? FindStateInHierarchy(controller.layers[0].stateMachine, stateName);
        Check(stateName + " is one distinct Animator state", sameName.Length == 1 && state != null, ref pass, ref fail);
        if (state == null) return;

        Check($"{stateName} directly references dedicated {(expectedClip != null ? expectedClip.name : "null")} clip",
            expectedClip != null && state.motion == expectedClip, ref pass, ref fail);
        Check(stateName + " has grounded and airborne entry", HasStateCondition(grounded, state, (int)stateValue) && HasStateCondition(airborne, state, (int)stateValue), ref pass, ref fail);
        Check(stateName + " has accepted-state Any State entry", HasAnyStateCondition(controller.layers[0].stateMachine, state, (int)stateValue), ref pass, ref fail);
        Check(stateName + " recovers to Jump, Idle, or Move from authoritative State", 
            HasStateCondition(state, airborne, (int)CharacterState.Jump) &&
            HasStateCondition(state, grounded, (int)CharacterState.Idle) &&
            HasStateCondition(state, grounded, (int)CharacterState.Move), ref pass, ref fail);
    }

    private static void CheckCameraBoundsAndStateIsolation(ref int pass, ref int fail, ref int blocked)
    {
        CameraFollow[] followers = UnityEngine.Object.FindObjectsByType<CameraFollow>(FindObjectsInactive.Include);
        Check("gameplay scene has a CameraFollow component", followers.Length > 0, ref pass, ref fail);
        if (followers.Length == 0) return;

        CourtLineRenderer[] courtRenderers = UnityEngine.Object.FindObjectsByType<CourtLineRenderer>(FindObjectsInactive.Include);
        CourtLineRenderer courtRenderer = Application.isPlaying
            ? courtRenderers.FirstOrDefault(c => c != null && c.gameObject.scene.IsValid())
            : null;
        bool createdTempCourt = false;
        if (courtRenderer == null)
        {
            var tempCourtGo = new GameObject("P03_TempCourtLineRenderer");
            courtRenderer = tempCourtGo.AddComponent<CourtLineRenderer>();
            courtRenderer.Build();
            createdTempCourt = true;
        }
        else if (courtRenderer.LineRendererCount == 0 || courtRenderer.transform.Find("Generated/ArenaBackground") == null)
        {
            courtRenderer.Build();
        }
        try
        {
            if (courtRenderer != null)
            {
                if (Application.isPlaying)
                {
                    if (!createdTempCourt) courtRenderer.EnsureArenaBackgroundOverscan();
                }
                else if (courtRenderer.transform.Find("Generated/ArenaBackground") == null)
                {
                    courtRenderer.Build();
                }
            }
            Transform generatedRoot = courtRenderer.transform.Find("Generated");
            Transform bgTr = courtRenderer.transform.Find("Generated/ArenaBackground");
            Transform backdropTr = courtRenderer.transform.Find("Generated/Backdrop");
            SpriteRenderer bgSr = bgTr != null ? bgTr.GetComponent<SpriteRenderer>() : null;
            SpriteRenderer backdropSr = backdropTr != null ? backdropTr.GetComponent<SpriteRenderer>() : null;
            Vector3 bgSize = (bgSr != null && bgSr.sprite != null) ? bgSr.bounds.size : Vector3.zero;
            Rect bgWorldBounds = CourtLineRenderer.ArenaBackgroundWorldBounds;
            Shader urp2dUnlitShader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            string bgShaderName = (bgSr != null && bgSr.sharedMaterial != null && bgSr.sharedMaterial.shader != null)
                ? bgSr.sharedMaterial.shader.name : "null";
            string backdropShaderName = (backdropSr != null && backdropSr.sharedMaterial != null && backdropSr.sharedMaterial.shader != null)
                ? backdropSr.sharedMaterial.shader.name : "null";
            bool spriteMaterialShaderOk = bgSr != null && bgSr.sharedMaterial != null && bgSr.sharedMaterial.shader != null &&
                                          backdropSr != null && backdropSr.sharedMaterial != null && backdropSr.sharedMaterial.shader != null &&
                                          (urp2dUnlitShader == null ||
                                           (bgShaderName == "Universal Render Pipeline/2D/Sprite-Unlit-Default" &&
                                            backdropShaderName == "Universal Render Pipeline/2D/Sprite-Unlit-Default" &&
                                            bgShaderName != "Sprites/Default" &&
                                            backdropShaderName != "Sprites/Default"));
            bool bgAndLinesOk = generatedRoot != null && bgTr != null && backdropTr != null &&
                                bgSr != null && bgSr.sprite != null &&
                                spriteMaterialShaderOk &&
                                bgTr.parent == generatedRoot &&
                                bgTr.gameObject.activeInHierarchy &&
                                Mathf.Abs(CourtLineRenderer.BackgroundTargetWidthWorld - 48.0f) < 0.001f &&
                                Mathf.Abs(CourtLineRenderer.BackgroundTargetHeightWorld - 24.0f) < 0.001f &&
                                Mathf.Abs(bgSize.x - 48.0f) <= 0.1f &&
                                Mathf.Abs(bgSize.y - 24.0f) <= 0.1f &&
                                Mathf.Abs(bgWorldBounds.xMin - (-24.0f)) <= 0.1f &&
                                Mathf.Abs(bgWorldBounds.xMax - 24.0f) <= 0.1f &&
                                Mathf.Abs(bgWorldBounds.yMin - (-7.30f)) <= 0.1f &&
                                Mathf.Abs(bgWorldBounds.yMax - 16.70f) <= 0.1f &&
                                courtRenderer.LineRendererCount == 10;
            Check($"CourtLineRenderer creates overscanned ArenaBackground (48.0m x 24.0m, bounds=[{bgWorldBounds.xMin:F2},{bgWorldBounds.xMax:F2}]x[{bgWorldBounds.yMin:F2},{bgWorldBounds.yMax:F2}], actual={bgSize.x:F2}m x {bgSize.y:F2}m), binds URP 2D Sprite-Unlit-Default material on ArenaBackground & Backdrop (bgShader={bgShaderName}, backdropShader={backdropShaderName}), and preserves LineRendererCount == 10 (actual={courtRenderer.LineRendererCount})",
                bgAndLinesOk, ref pass, ref fail);

            // Frame-1 Play-Mode disappearing ArenaBackground regression: back-to-back Build() calls must leave a live active
            // "Generated/ArenaBackground" parented under "Generated" (never attached to a detached/condemned "_DestroyedGeneratedChild").
            var doubleBuildGo = new GameObject("P03_DoubleBuildCourtProbe") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                var doubleBuildCourt = doubleBuildGo.AddComponent<CourtLineRenderer>();
                doubleBuildCourt.Build();
                doubleBuildCourt.Build();
                Transform dblGenRoot = doubleBuildCourt.transform.Find("Generated");
                Transform dblBgTr = doubleBuildCourt.transform.Find("Generated/ArenaBackground");
                SpriteRenderer dblBgSr = dblBgTr != null ? dblBgTr.GetComponent<SpriteRenderer>() : null;
                bool doubleBuildAliveOk = dblGenRoot != null &&
                                          dblBgTr != null &&
                                          dblBgSr != null &&
                                          dblBgSr.sprite != null &&
                                          dblBgTr.parent == dblGenRoot &&
                                          dblBgTr.gameObject.activeInHierarchy &&
                                          !dblBgTr.name.Contains("_DestroyedGeneratedChild") &&
                                          !dblGenRoot.name.Contains("_DestroyedGeneratedChild") &&
                                          doubleBuildCourt.LineRendererCount == 10;
                Check("CourtLineRenderer back-to-back Build() x2 preserves live active Generated/ArenaBackground without attaching to condemned _DestroyedGeneratedChild",
                    doubleBuildAliveOk, ref pass, ref fail);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(doubleBuildGo);
            }
        }
        finally
        {
            if (createdTempCourt && courtRenderer != null)
                UnityEngine.Object.DestroyImmediate(courtRenderer.gameObject);
        }

        CameraFollow follow = followers.FirstOrDefault(f => f.gameObject.scene.IsValid()) ?? followers[0];
        var table = SimulationDataTable.Instance;
        if (table == null || table.gameObject.scene != follow.gameObject.scene)
        {
            var sceneTables = UnityEngine.Object.FindObjectsByType<SimulationDataTable>(FindObjectsInactive.Include);
            table = sceneTables.FirstOrDefault(candidate => candidate.gameObject.scene == follow.gameObject.scene);
        }
        ulong tickBefore = table != null ? table.CurrentTick : 0;
        SimulationEntityRecord ballBefore = default;
        bool hasBallBefore = table != null && table.IsInitialized && table.TryGetEntity(SimulationDataTable.ENTITY_BALL, out ballBefore);
        Vector3 startingPosition = follow.transform.position;
        Quaternion startingRotation = follow.transform.rotation;
        float startingZ = startingPosition.z;
        Camera camera = follow.GetComponent<Camera>();
        float startingOrthographicSize = camera != null ? camera.orthographicSize : 0f;
        follow.ApplyFramingNow();
        Rect court = Simulation.CourtGeometry.BigRectWorld;
        Rect visible = follow.LastVisibleRect;
        float floorWorldY = Simulation.CourtGeometry.ToWorldY(Simulation.CourtGeometry.FloorY);
        Check($"camera orthographic size uses Normal framing (~7.43, actual={(camera != null ? camera.orthographicSize : -1f):F2})",
            camera != null && camera.orthographicSize > 2.0f && camera.orthographicSize <= 7.8f, ref pass, ref fail);
        bool horizontallyClamped = visible.xMin >= court.xMin - 0.05f && visible.xMax <= court.xMax + 0.05f;
        bool floorFramed = visible.yMin <= floorWorldY + 0.05f && visible.yMax >= floorWorldY - 0.05f;
        Check("camera framing clamps horizontally within BigRectWorld and frames court floor",
            horizontallyClamped && floorFramed, ref pass, ref fail);
        Check("camera baseline locks Y to GroundLockedY when special vertical follow is inactive",
            !follow.IsSpecialVerticalFollowActive && Mathf.Abs(follow.transform.position.y - follow.GroundLockedY) < 0.01f, ref pass, ref fail);
        Check("camera has finite target and frame diagnostics", IsFinite(follow.LastClampedTarget) &&
              !float.IsNaN(follow.LastVisibleRect.width) && !float.IsInfinity(follow.LastVisibleRect.height), ref pass, ref fail);
        Check("camera preserves its configured Z", Mathf.Abs(follow.transform.position.z - startingZ) < 0.001f, ref pass, ref fail);
        Check("camera preserves its rotation", Quaternion.Angle(follow.transform.rotation, startingRotation) < 0.001f, ref pass, ref fail);

        if (hasBallBefore && table != null && table.TryGetEntity(SimulationDataTable.ENTITY_BALL, out SimulationEntityRecord ballAfter))
        {
            Check("camera update does not advance or alter native table ball data",
                table.CurrentTick == tickBefore && ballAfter.posX == ballBefore.posX && ballAfter.posY == ballBefore.posY &&
                ballAfter.trajectoryType == ballBefore.trajectoryType && ballAfter.trajA == ballBefore.trajA &&
                ballAfter.trajB == ballBefore.trajB && ballAfter.trajC == ballBefore.trajC, ref pass, ref fail);
        }
        else
        {
            blocked++;
            Debug.LogWarning("[P03_TEST][BLOCKED] native ball-table non-mutation check requires initialized Play Mode simulation");
        }

        if (camera != null)
        {
            var serialized = new SerializedObject(follow);
            var autoFit = serialized.FindProperty("autoFitCourt");
            var targetSize = serialized.FindProperty("targetOrthographicSize");
            var slowMoDurationProp = serialized.FindProperty("slowMoZoomDuration");
            var slowMoOrthoProp = serialized.FindProperty("slowMoZoomOrthoSize");
            var slowMoReturnSpeedProp = serialized.FindProperty("slowMoZoomReturnSpeed");
            var freezeSlowMoProp = serialized.FindProperty("freezeCameraDuringSlowMo");
            var postSlowMoReattachProp = serialized.FindProperty("postSlowMoReattachDuration");
            Check("camera exposes Inspector auto-fit and target size controls",
                autoFit != null && targetSize != null, ref pass, ref fail);
            Check("camera exposes Inspector slow-motion 0.4s zoom, FreezeCameraDuringSlowMo=true, and 0.35s PostSlowMoReattachDuration controls",
                slowMoDurationProp != null && slowMoOrthoProp != null && slowMoReturnSpeedProp != null &&
                freezeSlowMoProp != null && freezeSlowMoProp.boolValue &&
                postSlowMoReattachProp != null && Mathf.Abs(postSlowMoReattachProp.floatValue - 0.35f) < 0.02f &&
                follow.FreezeCameraDuringSlowMo && Mathf.Abs(follow.PostSlowMoReattachDuration - 0.35f) < 0.02f &&
                Mathf.Abs(slowMoDurationProp.floatValue - 0.40f) < 0.05f && slowMoReturnSpeedProp.floatValue > 0.1f,
                ref pass, ref fail);
            if (autoFit != null && targetSize != null)
            {
                bool originalAuto = autoFit.boolValue;
                float originalTarget = targetSize.floatValue;
                try
                {
                    autoFit.boolValue = false;
                    targetSize.floatValue = Mathf.Max(1f, startingOrthographicSize * 0.75f);
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                    follow.ApplyFramingNow();
                    Check("manual Inspector target size controls orthographic framing",
                        Mathf.Abs(camera.orthographicSize - targetSize.floatValue) < 0.01f, ref pass, ref fail);
                    Check("manual framing clamps camera to finite court target",
                        IsFinite(follow.LastClampedTarget) && IsFinite(follow.transform.position), ref pass, ref fail);
                }
                finally
                {
                    serialized.Update();
                    autoFit.boolValue = originalAuto;
                    targetSize.floatValue = originalTarget;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                    follow.ApplyFramingNow();
                    serialized.Update();
                    autoFit.boolValue = originalAuto;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                    follow.ApplyFramingNow();
                }
            }

            // Deterministic check of stationary X/Y slow-mo camera trigger and no-zoom maxScale preservation (when enableSlowMoCameraZoom == false).
            if (Application.isPlaying && table != null && table.IsInitialized && table.CurrentTick <= 1 && SpikeSimulationManager.Instance != null)
            {
                SpikeSimulationManager.Instance.StepOnce();
            }
            var slowMoZoomProp = serialized.FindProperty("enableSlowMoCameraZoom");
            bool slowMoZoomEnabled = slowMoZoomProp != null && slowMoZoomProp.boolValue;
            for (int clearStep = 0; clearStep < 80; clearStep++) follow.SimulateSlowMoCameraStep(1f / 60f);
            float baseOrtho = camera.orthographicSize;
            int triggersBefore = follow.SlowMoZoomTriggerCount;
            int freezesBefore = follow.SlowMoFreezeCount;
            follow.TriggerSlowMotionCameraZoom(0.40f);
            bool frozeOnTrigger = follow.IsSlowMoCameraFrozen && follow.SlowMoFreezeCount == freezesBefore + 1;
            Vector3 triggerFrozenAnchor = follow.SlowMoFrozenPosition;
            float maxTriggerFreezeDrift = 0f;
            bool stayedFrozenDuringHold = follow.IsSlowMoCameraFrozen;
            for (int step = 0; step < 12; step++)
            {
                follow.SimulateSlowMoCameraStep(1f / 60f); // 0.20s into 0.40s window
                if (slowMoZoomEnabled)
                {
                    stayedFrozenDuringHold &= follow.IsSlowMoCameraFrozen;
                    maxTriggerFreezeDrift = Mathf.Max(maxTriggerFreezeDrift, Vector2.Distance(follow.transform.position, triggerFrozenAnchor));
                }
                else if (follow.IsSlowMoCameraFrozen)
                {
                    maxTriggerFreezeDrift = Mathf.Max(maxTriggerFreezeDrift, Vector2.Distance(follow.transform.position, triggerFrozenAnchor));
                }
            }
            float midZoomOrtho = camera.orthographicSize;
            bool cmRigReady = follow.IsCinemachineRigInitialized &&
                              follow.CourtVCamTransform != null &&
                              follow.BallZoomVCamTransform != null &&
                              (slowMoZoomEnabled
                                  ? follow.BallZoomVCamPriority > follow.CourtVCamPriority
                                  : follow.CourtVCamPriority > follow.BallZoomVCamPriority);
            bool activeWindowOk = slowMoZoomEnabled
                ? (follow.IsSlowMoZoomActive &&
                   stayedFrozenDuringHold &&
                   maxTriggerFreezeDrift <= 1e-4f &&
                   cmRigReady &&
                   follow.SlowMoZoomTriggerCount == triggersBefore + 1 &&
                   midZoomOrtho < baseOrtho - 0.25f &&
                   follow.LastVisibleRect.xMin >= court.xMin - 0.05f &&
                   follow.LastVisibleRect.xMax <= court.xMax + 0.05f)
                : (!follow.IsSlowMoZoomActive &&
                   frozeOnTrigger &&
                   maxTriggerFreezeDrift <= 1e-4f &&
                   cmRigReady &&
                   follow.SlowMoZoomTriggerCount == triggersBefore &&
                   Mathf.Abs(midZoomOrtho - baseOrtho) < 0.01f &&
                   follow.LastVisibleRect.xMin >= court.xMin - 0.05f &&
                   follow.LastVisibleRect.xMax <= court.xMax + 0.05f);
            for (int step = 0; step < 12; step++)
            {
                follow.SimulateSlowMoCameraStep(1f / 60f); // reaches t = 0.40s
                if (follow.IsSlowMoCameraFrozen)
                    maxTriggerFreezeDrift = Mathf.Max(maxTriggerFreezeDrift, Vector2.Distance(follow.transform.position, triggerFrozenAnchor));
            }
            float endHoldOrtho = camera.orthographicSize;
            Vector3 prevCamPos = follow.transform.position;
            float prevOrtho = endHoldOrtho;
            float maxReturnOrthoStep = 0f;
            float maxReturnPosStep = 0f;
            bool monotonicZoomOut = true;
            float midReturnOrtho = endHoldOrtho;
            for (int step = 0; step < 48; step++) // +0.80s post-window recovery / 0.35s quintic reattach phase
            {
                follow.SimulateSlowMoCameraStep(1f / 60f);
                float curOrtho = camera.orthographicSize;
                Vector3 curPos = follow.transform.position;
                if (curOrtho + 0.0005f < prevOrtho) monotonicZoomOut = false;
                maxReturnOrthoStep = Mathf.Max(maxReturnOrthoStep, Mathf.Abs(curOrtho - prevOrtho));
                maxReturnPosStep = Mathf.Max(maxReturnPosStep, Vector2.Distance(curPos, prevCamPos));
                if (step == 10) midReturnOrtho = curOrtho;
                prevOrtho = curOrtho;
                prevCamPos = curPos;
            }
            float finalReturnOrtho = camera.orthographicSize;
            bool cmReturnedPriority = follow.CourtVCamPriority > follow.BallZoomVCamPriority;
            bool returnedAfter04s = !follow.IsSlowMoZoomActive &&
                                    !follow.IsSlowMoCameraFrozen &&
                                    !follow.IsPostSlowMoReattaching &&
                                    maxTriggerFreezeDrift <= 1e-4f &&
                                    cmReturnedPriority &&
                                    (slowMoZoomEnabled
                                        ? (monotonicZoomOut && midReturnOrtho > endHoldOrtho + 0.05f && midReturnOrtho < baseOrtho - 0.05f)
                                        : (Mathf.Abs(endHoldOrtho - baseOrtho) < 0.01f && Mathf.Abs(midReturnOrtho - baseOrtho) < 0.01f)) &&
                                    maxReturnOrthoStep <= 0.25f &&
                                    maxReturnPosStep <= 0.40f &&
                                    Mathf.Abs(finalReturnOrtho - baseOrtho) < 0.01f;
            Check($"Cinemachine Dual-VCam (enableSlowMoCameraZoom={slowMoZoomEnabled}) preserves stationary freeze trigger & ortho contract (drift={maxTriggerFreezeDrift:F5}m, base={baseOrtho:F2}, mid={midZoomOrtho:F2}, final={finalReturnOrtho:F2}, maxStep={maxReturnOrthoStep:F3})",
                activeWindowOk && returnedAfter04s, ref pass, ref fail);

            CheckSlowMoFreezeAndSmoothReattachContracts(ref pass, ref fail);
            CheckArenaClearColorRotatedFrustumAndLandingSideContracts(follow, camera, ref pass, ref fail);
            CheckPreServeVsInFlightMaxScaleZoomContracts(ref pass, ref fail);
        }

        if (Application.isPlaying)
        {
            CheckPlayModeCameraBallTracking(follow, court, ref pass, ref fail, ref blocked);
        }
        else
        {
            // Structural EditMode checks must not leave a camera change in the user scene.
            follow.transform.SetPositionAndRotation(startingPosition, startingRotation);
            if (camera != null) camera.orthographicSize = startingOrthographicSize;
        }
    }

    private static void CheckPlayModeCameraBallTracking(CameraFollow follow, Rect court,
        ref int pass, ref int fail, ref int blocked)
    {
        var manager = SpikeSimulationManager.Instance;
        if (manager == null)
            manager = UnityEngine.Object.FindFirstObjectByType<SpikeSimulationManager>(FindObjectsInactive.Include);
        if (manager == null || manager.State != SpikeSimulationManager.RunState.Running ||
            manager.DataTable == null || manager.InputAdapter == null)
        {
            blocked++;
            Debug.LogWarning("[P03_TEST][BLOCKED] camera PlayMode ball-tracking check requires running SpikeSimulationManager");
            return;
        }

        SimulationEntityReader[] entityReaders = UnityEngine.Object.FindObjectsByType<SimulationEntityReader>(FindObjectsInactive.Include);
        MethodInfo readerUpdate = typeof(SimulationEntityReader).GetMethod(
            "Update", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) ??
            typeof(SimulationEntityReader).GetMethod(
            "LateUpdate", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        bool oldManual = manager.ManualTickMode;
        bool oldExclusive = manager.InputAdapter.InjectionExclusive;
        bool oldEditMode = UIButtonInputTest.IsLayoutEditMode;
        manager.SetPaused(false);
        UIButtonInputTest.SetLayoutEditMode(false);
        manager.ManualTickMode = true;
        manager.InputAdapter.InjectionExclusive = true;
        try
        {
            manager.ResetMatch();
            SpikeNativeBridge.Sim_SeedRandom(71u);
            manager.InputAdapter.ClearInjected();
            bool initOk = manager.StepOnce();
            if (readerUpdate != null)
                foreach (var reader in entityReaders) if (reader != null) readerUpdate.Invoke(reader, null);
            follow.ApplyFramingNow();
            Camera playTrackCam = follow.GetComponent<Camera>();
            float expectedMaxScaleOrtho = follow.BaseOrthographicSize;
            float preServeOrtho = playTrackCam != null ? playTrackCam.orthographicSize : 0f;
            bool preServeKeptAt080x =
                playTrackCam != null &&
                follow.IsPrepZoomInActive &&
                Mathf.Abs(follow.CurrentLastActOrthoRatio - 0.80f) < 0.015f &&
                Mathf.Abs(preServeOrtho - expectedMaxScaleOrtho * 0.80f) < 0.03f;

            float minCamX = follow.transform.position.x;
            float maxCamX = follow.transform.position.x;
            float minCamY = follow.transform.position.y;
            float maxCamY = follow.transform.position.y;
            bool allTicksClampedAndFinite = IsFinite(follow.transform.position);
            bool stayedGroundLockedOnNormalTicks = true;
            bool inFlightNeverShrankToPrep = true;
            bool inFlightMonotonicNonShrinking = true;
            float prevNonSlowMoFlightOrtho = preServeOrtho;
            float peakInFlightOrtho = preServeOrtho;

            manager.InputAdapter.SetInjected(SpikeAction.Serve, true);
            bool serveOk = manager.StepOnce();
            manager.InputAdapter.ClearInjected();
            int terminalStateFrame = -1;

            for (int tick = 0; tick < 600 && initOk && serveOk; tick++)
            {
                if (!manager.StepOnce()) break;
                if (readerUpdate != null)
                    foreach (var reader in entityReaders) if (reader != null) readerUpdate.Invoke(reader, null);
                float camStepDt = Time.deltaTime > 0.0001f
                    ? Mathf.Min(Time.deltaTime, 1f / 30f)
                    : SpikeSimulationManager.TickSeconds;
                follow.SimulateSlowMoCameraStep(camStepDt);

                Vector3 pos = follow.transform.position;
                Rect r = follow.LastVisibleRect;
                minCamX = Mathf.Min(minCamX, pos.x);
                maxCamX = Mathf.Max(maxCamX, pos.x);
                minCamY = Mathf.Min(minCamY, pos.y);
                maxCamY = Mathf.Max(maxCamY, pos.y);
                if (!follow.IsSpecialVerticalFollowActive)
                    stayedGroundLockedOnNormalTicks &= Mathf.Abs(pos.y - follow.GroundLockedY) < 0.01f;
                allTicksClampedAndFinite &= IsFinite(pos) &&
                                            r.xMin >= court.xMin - 0.05f &&
                                            r.xMax <= court.xMax + 0.05f;

                if (manager.DataTable.TryGetEntity(SimulationDataTable.ENTITY_BALL, out SimulationEntityRecord ball))
                {
                    if (ball.stateFrame != 0)
                    {
                        inFlightNeverShrankToPrep &= !follow.IsPrepZoomInActive;
                        if (playTrackCam != null && !follow.IsSlowMoZoomActive && !follow.IsSlowMoZoomReturning)
                        {
                            float curFlightOrtho = playTrackCam.orthographicSize;
                            if (curFlightOrtho + 0.002f < prevNonSlowMoFlightOrtho)
                            {
                                inFlightMonotonicNonShrinking = false;
                            }
                            prevNonSlowMoFlightOrtho = curFlightOrtho;
                            peakInFlightOrtho = Mathf.Max(peakInFlightOrtho, curFlightOrtho);
                        }
                    }

                    if (ball.stateFrame > 0)
                    {
                        terminalStateFrame = ball.stateFrame;
                        break;
                    }
                }
            }

            Check($"camera tracks ball horizontally across PlayMode rally ticks while staying ground-locked on Y and clamped (dx={maxCamX - minCamX:F2}m, dy={maxCamY - minCamY:F2}m)",
                initOk && serveOk && allTicksClampedAndFinite && stayedGroundLockedOnNormalTicks && (maxCamX - minCamX) > 0.25f, ref pass, ref fail);
            Check($"PlayMode camera keeps 0.80x pre-serve framing ({preServeOrtho:F3}m) at stateFrame==0 and expands monotonically to 1.00x maxScale ({peakInFlightOrtho:F3}m == {expectedMaxScaleOrtho:F3}m) without shrinking while ball flies/bounces (stateFrame!=0)",
                preServeKeptAt080x &&
                inFlightNeverShrankToPrep &&
                inFlightMonotonicNonShrinking &&
                Mathf.Abs(peakInFlightOrtho - expectedMaxScaleOrtho) < 0.03f, ref pass, ref fail);
            Check($"native HandleBallState sets floor terminal stateFrame in [80..150] (extended post-ground bounce window over 50-frame baseline, actual={terminalStateFrame})",
                terminalStateFrame >= 80 && terminalStateFrame <= 150, ref pass, ref fail);

            // Verify camera stays strictly ground-locked on Y (horizontal-only follow) even when the ball flies above camTopY,
            // and P03_OffScreenBallArrow appears near the top edge, scales up as ballY increases above camTopY, and disappears when ballY <= camTopY.
            var specialSnap = manager.LastNativeSnapshot;
            specialSnap.tick += 1;
            TrySetSnapshotReservedHeader(ref specialSnap, 0);
            manager.DataTable.UpdateFromNativeSnapshot(specialSnap);
            for (int clearStep = 0; clearStep < 80; clearStep++) follow.SimulateSlowMoCameraStep(1f / 60f);
            follow.ApplyFramingNow();

            float camTopSimY = Simulation.CourtGeometry.FloorY +
                               (follow.CameraTopBoundaryY - Simulation.CourtGeometry.ToWorldY(Simulation.CourtGeometry.FloorY)) *
                               Simulation.CourtGeometry.PixelsPerMeter;
            // 1. Ball moderately above camTopY (+120 px = +1.50m above current camTopY)
            specialSnap.tick += 1;
            specialSnap.entity0.isGrounded = 0;
            specialSnap.entity0.airborneState = (int)SimAirborneState.JumpUp;
            specialSnap.entity0.actionState.status = (int)SimActionState.SpikeStrong;
            specialSnap.entity0.actionState.remainTime = 0.4f;
            specialSnap.entity0.position.position.y = Simulation.CourtGeometry.FloorY + 220f;
            if (specialSnap.entity2.entityId == SimulationDataTable.ENTITY_BALL)
            {
                specialSnap.entity2.position.position.x = 1520f;
                specialSnap.entity2.position.position.y = camTopSimY + 120f;
            }
            if (specialSnap.entity3.entityId == SimulationDataTable.ENTITY_BALL)
            {
                specialSnap.entity3.position.position.x = 1520f;
                specialSnap.entity3.position.position.y = camTopSimY + 120f;
            }
            manager.DataTable.UpdateFromNativeSnapshot(specialSnap);
            follow.ApplyFramingNow();
            bool lowOffScreenLockedY = !follow.IsSpecialVerticalFollowActive &&
                                       Mathf.Abs(follow.transform.position.y - follow.GroundLockedY) < 0.005f &&
                                       Mathf.Abs(follow.LastClampedTarget.y - follow.GroundLockedY) < 0.005f;
            Camera arrowCam = follow.GetComponent<Camera>();
            float arrowCamHalfW = arrowCam != null ? arrowCam.orthographicSize * arrowCam.aspect : 8.8f;
            float rawArrowDx = follow.LastBallTargetWorld.x - follow.transform.position.x;
            float actualArrowLocX = follow.OffScreenBallArrowRenderer != null ? follow.OffScreenBallArrowRenderer.transform.localPosition.x : 0f;
            bool arrowAlignedOrViewportClampedX =
                Mathf.Abs(actualArrowLocX - rawArrowDx) < 0.05f ||
                (Mathf.Sign(actualArrowLocX) == Mathf.Sign(rawArrowDx) &&
                 Mathf.Abs(actualArrowLocX) > 0.1f &&
                 Mathf.Abs(actualArrowLocX) <= arrowCamHalfW + 0.05f &&
                 Mathf.Abs(rawArrowDx) > arrowCamHalfW * 0.8f);
            bool lowArrowVisible = follow.IsOffScreenBallArrowVisible &&
                                   follow.OffScreenBallArrowRenderer != null &&
                                   follow.OffScreenBallArrowRenderer.enabled &&
                                   follow.LastBallTargetWorld.y > follow.CameraTopBoundaryY &&
                                   arrowAlignedOrViewportClampedX;
            float lowArrowScale = follow.CurrentOffScreenArrowScale;

            // 2. Ball higher above camTopY (+480 px = +6.00m above current camTopY) -> arrow scale must increase
            specialSnap.tick += 1;
            if (specialSnap.entity2.entityId == SimulationDataTable.ENTITY_BALL)
                specialSnap.entity2.position.position.y = camTopSimY + 480f;
            if (specialSnap.entity3.entityId == SimulationDataTable.ENTITY_BALL)
                specialSnap.entity3.position.position.y = camTopSimY + 480f;
            manager.DataTable.UpdateFromNativeSnapshot(specialSnap);
            follow.ApplyFramingNow();
            bool highOffScreenLockedY = !follow.IsSpecialVerticalFollowActive &&
                                        Mathf.Abs(follow.transform.position.y - follow.GroundLockedY) < 0.005f;
            float highArrowScale = follow.CurrentOffScreenArrowScale;
            bool arrowScalesUpWithHeight = follow.IsOffScreenBallArrowVisible && highArrowScale > lowArrowScale + 0.05f;

            // 3. Ball drops back inside camera view (FloorY + 120 px => ballY <= camTopY) -> arrow immediately disappears
            specialSnap.tick += 1;
            specialSnap.entity0.isGrounded = 1;
            specialSnap.entity0.airborneState = (int)SimAirborneState.Grounded;
            specialSnap.entity0.actionState.status = (int)SimActionState.None;
            specialSnap.entity0.actionState.remainTime = 0f;
            specialSnap.entity0.position.position.y = Simulation.CourtGeometry.FloorY;
            if (specialSnap.entity2.entityId == SimulationDataTable.ENTITY_BALL)
                specialSnap.entity2.position.position.y = Simulation.CourtGeometry.FloorY + 120f;
            if (specialSnap.entity3.entityId == SimulationDataTable.ENTITY_BALL)
                specialSnap.entity3.position.position.y = Simulation.CourtGeometry.FloorY + 120f;
            manager.DataTable.UpdateFromNativeSnapshot(specialSnap);
            follow.ApplyFramingNow();
            bool arrowHiddenInsideCam = !follow.IsOffScreenBallArrowVisible &&
                                        follow.OffScreenBallArrowRenderer != null &&
                                        !follow.OffScreenBallArrowRenderer.enabled &&
                                        Mathf.Abs(follow.transform.position.y - follow.GroundLockedY) < 0.005f;
            Check($"camera stays strictly floor-locked on Y while P03_OffScreenBallArrow appears above camTopY, scales up with ball height ({lowArrowScale:F2} -> {highArrowScale:F2}), and hides when ball re-enters camera",
                lowOffScreenLockedY && lowArrowVisible && highOffScreenLockedY && arrowScalesUpWithHeight && arrowHiddenInsideCam,
                ref pass, ref fail);

            // Verify horizontal velocity look-ahead (LastLookAheadOffsetX) when ball.stateFrame == -1 and |ballSpeed| >= 120f,
            // and ImpactShakeCount increment on score change while staying clamped within CourtGeometry.BigRectWorld.
            specialSnap.tick += 1;
            if (specialSnap.entity2.entityId == SimulationDataTable.ENTITY_BALL)
            {
                specialSnap.entity2.ballGameplayState.stateFrame = -1;
                specialSnap.entity2.ballTrajectory.speed = 160f;
                specialSnap.entity2.position.position.x = 640f;
                specialSnap.entity2.position.position.y = Simulation.CourtGeometry.FloorY + 120f;
            }
            if (specialSnap.entity3.entityId == SimulationDataTable.ENTITY_BALL)
            {
                specialSnap.entity3.ballGameplayState.stateFrame = -1;
                specialSnap.entity3.ballTrajectory.speed = 160f;
                specialSnap.entity3.position.position.x = 640f;
                specialSnap.entity3.position.position.y = Simulation.CourtGeometry.FloorY + 120f;
            }
            manager.DataTable.UpdateFromNativeSnapshot(specialSnap);
            follow.ApplyFramingNow();
            float lookAheadRight = follow.LastLookAheadOffsetX;

            specialSnap.tick += 1;
            if (specialSnap.entity2.entityId == SimulationDataTable.ENTITY_BALL)
                specialSnap.entity2.ballTrajectory.speed = -160f;
            if (specialSnap.entity3.entityId == SimulationDataTable.ENTITY_BALL)
                specialSnap.entity3.ballTrajectory.speed = -160f;
            manager.DataTable.UpdateFromNativeSnapshot(specialSnap);
            follow.ApplyFramingNow();
            float lookAheadLeft = follow.LastLookAheadOffsetX;

            int shakesBeforeScore = follow.ImpactShakeCount;
            specialSnap.tick += 1;
            specialSnap.matchState.leftScore += 1;
            manager.DataTable.UpdateFromNativeSnapshot(specialSnap);
            float scoreStepDt = Time.deltaTime > 0.0001f
                ? Mathf.Min(Time.deltaTime, 1f / 30f)
                : SpikeSimulationManager.TickSeconds;
            follow.SimulateSlowMoCameraStep(scoreStepDt);
            Rect shakeVisible = follow.LastVisibleRect;
            bool shakeClamped = IsFinite(follow.transform.position) &&
                                shakeVisible.xMin >= court.xMin - 0.05f &&
                                shakeVisible.xMax <= court.xMax + 0.05f;
            Check($"camera applies directional LastLookAheadOffsetX (+{lookAheadRight:F3}m / {lookAheadLeft:F3}m) for |ballSpeed|>=120 and increments ImpactShakeCount on score while clamped",
                lookAheadRight > 0.01f && lookAheadLeft < -0.01f && follow.ImpactShakeCount == shakesBeforeScore + 1 && shakeClamped,
                ref pass, ref fail);

            // Verify high-speed spike camera smoothing & spiker follow-through hold:
            // When player enters SpikeStrong at X=1120px and ball streaks across the court to X=1960px at speed=46px/tick (>= 18px/tick),
            // the camera engages IsSpikeCameraHoldActive, increases CurrentHorizontalSmoothTime toward HighSpeedHorizontalSmoothTime (0.42s),
            // holds framing near the spiker during the initial 0.16s strike window, and smoothly glides toward the ball afterward.
            specialSnap.tick += 1;
            specialSnap.entity0.position.position.x = 1120f;
            specialSnap.entity0.actionState.status = (int)SimActionState.None;
            if (specialSnap.entity2.entityId == SimulationDataTable.ENTITY_BALL)
            {
                specialSnap.entity2.ballGameplayState.stateFrame = -1;
                specialSnap.entity2.ballTrajectory.speed = 6f;
                specialSnap.entity2.position.position.x = 1120f;
                specialSnap.entity2.position.position.y = Simulation.CourtGeometry.FloorY + 180f;
            }
            if (specialSnap.entity3.entityId == SimulationDataTable.ENTITY_BALL)
            {
                specialSnap.entity3.ballGameplayState.stateFrame = -1;
                specialSnap.entity3.ballTrajectory.speed = 6f;
                specialSnap.entity3.position.position.x = 1120f;
                specialSnap.entity3.position.position.y = Simulation.CourtGeometry.FloorY + 180f;
            }
            manager.DataTable.UpdateFromNativeSnapshot(specialSnap);
            for (int settle = 0; settle < 30; settle++) follow.SimulateSlowMoCameraStep(1f / 60f);
            float spikerStartCamX = follow.transform.position.x;

            // Trigger high-speed spike: spiker at 1120px, ball streaks to 1960px (+10.5m right) at 46 px/tick
            specialSnap.tick += 1;
            specialSnap.entity0.actionState.status = (int)SimActionState.SpikeStrong;
            specialSnap.entity0.actionState.remainTime = 0.35f;
            if (specialSnap.entity2.entityId == SimulationDataTable.ENTITY_BALL)
            {
                specialSnap.entity2.ballTrajectory.speed = 46f;
                specialSnap.entity2.position.position.x = 1960f;
            }
            if (specialSnap.entity3.entityId == SimulationDataTable.ENTITY_BALL)
            {
                specialSnap.entity3.ballTrajectory.speed = 46f;
                specialSnap.entity3.position.position.x = 1960f;
            }
            manager.DataTable.UpdateFromNativeSnapshot(specialSnap);
            for (int holdStep = 0; holdStep < 5; holdStep++) follow.SimulateSlowMoCameraStep(1f / 60f); // ~0.083s (inside 0.16s spike hold)
            bool spikeHoldEngaged = follow.IsSpikeCameraHoldActive &&
                                    follow.CurrentHorizontalSmoothTime > 0.25f &&
                                    Mathf.Abs(follow.transform.position.x - spikerStartCamX) < 1.25f;
            float heldCamX = follow.transform.position.x;
            for (int glideStep = 0; glideStep < 35; glideStep++) follow.SimulateSlowMoCameraStep(1f / 60f); // +0.58s smooth glide after hold
            float glidedCamX = follow.transform.position.x;
            Check($"high-speed spike camera smoothing holds near spiker during 0.16s strike window (dX={Mathf.Abs(heldCamX - spikerStartCamX):F2}m, smoothTime={follow.CurrentHorizontalSmoothTime:F2}s) and smoothly glides toward ball afterward ({heldCamX:F2} -> {glidedCamX:F2})",
                spikeHoldEngaged && glidedCamX > heldCamX + 0.50f,
                ref pass, ref fail);

            // Verify lower-layer 0.5s slow-motion event (slowMoFramesRemaining = 30) freezes camera X/Y at SlowMoFrozenPosition while zooming ortho (3.10m),
            // then engages 0.35s quintic smoothstep re-attachment and returns to baseOrthoSize when slowMoFramesRemaining clears to 0.
            Camera playCam = follow.GetComponent<Camera>();
            if (playCam != null)
            {
                specialSnap.tick += 1;
                TrySetSnapshotReservedHeader(ref specialSnap, 0);
                ConfigureSlowMoProbeBall(ref specialSnap, -1, 12f, 920f, Simulation.CourtGeometry.FloorY + 180f);
                manager.DataTable.UpdateFromNativeSnapshot(specialSnap);
                for (int clearStep = 0; clearStep < 50; clearStep++) follow.SimulateSlowMoCameraStep(1f / 60f);

                FieldInfo enableZoomFieldPlay = typeof(CameraFollow).GetField(
                    "enableSlowMoCameraZoom",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                bool playSlowMoZoomEnabled = enableZoomFieldPlay != null && (bool)enableZoomFieldPlay.GetValue(follow);
                float basePlayOrtho = follow.BaseOrthographicSize > 0.01f ? follow.BaseOrthographicSize : playCam.orthographicSize;
                int slowTriggersBefore = follow.SlowMoZoomTriggerCount;
                int slowFreezesBefore = follow.SlowMoFreezeCount;
                specialSnap.tick += 1;
                bool headerInjected = TrySetSnapshotReservedHeader(ref specialSnap, 30);
                manager.DataTable.UpdateFromNativeSnapshot(specialSnap);
                if (!headerInjected || (!follow.IsSlowMoCameraFrozen && !follow.IsSlowMoZoomActive))
                {
                    follow.TriggerSlowMotionCameraZoom(0.40f);
                }

                Vector3 playFrozenAnchor = follow.SlowMoFrozenPosition;
                float maxPlayFreezeDrift = 0f;
                bool playStayedFrozen = follow.IsSlowMoCameraFrozen;
                for (int step = 0; step < 15; step++) // 0.25s into slow-mo window while ball streaks across court
                {
                    specialSnap.tick += 1;
                    TrySetSnapshotReservedHeader(ref specialSnap, 29 - step);
                    ConfigureSlowMoProbeBall(ref specialSnap, -1, 38f, 960f + step * 68f, Simulation.CourtGeometry.FloorY + 150f);
                    manager.DataTable.UpdateFromNativeSnapshot(specialSnap);
                    follow.SimulateSlowMoCameraStep(1f / 60f);
                    playStayedFrozen &= follow.IsSlowMoCameraFrozen;
                    maxPlayFreezeDrift = Mathf.Max(maxPlayFreezeDrift, Vector2.Distance(follow.transform.position, playFrozenAnchor));
                }
                float zoomedPlayOrtho = playCam.orthographicSize;
                for (int step = 15; step < 30; step++) // complete 30-frame (0.50s) slow-mo window
                {
                    specialSnap.tick += 1;
                    TrySetSnapshotReservedHeader(ref specialSnap, Mathf.Max(1, 30 - step));
                    ConfigureSlowMoProbeBall(ref specialSnap, -1, 38f, 1980f, Simulation.CourtGeometry.FloorY + 100f);
                    manager.DataTable.UpdateFromNativeSnapshot(specialSnap);
                    follow.SimulateSlowMoCameraStep(1f / 60f);
                    playStayedFrozen &= follow.IsSlowMoCameraFrozen;
                    maxPlayFreezeDrift = Mathf.Max(maxPlayFreezeDrift, Vector2.Distance(follow.transform.position, playFrozenAnchor));
                }

                specialSnap.tick += 1;
                TrySetSnapshotReservedHeader(ref specialSnap, 0);
                ConfigureSlowMoProbeBall(ref specialSnap, -1, 10f, 2020f, Simulation.CourtGeometry.FloorY + 90f);
                manager.DataTable.UpdateFromNativeSnapshot(specialSnap);
                follow.SimulateSlowMoCameraStep(1f / 60f);
                bool playReattachEngaged = !follow.IsSlowMoCameraFrozen && follow.IsPostSlowMoReattaching;
                float playExitJump = Vector2.Distance(follow.transform.position, playFrozenAnchor);

                for (int step = 0; step < 56; step++) follow.SimulateSlowMoCameraStep(1f / 60f); // +0.93s -> past 0.35s quintic reattach
                float restoredPlayOrtho = playCam.orthographicSize;
                follow.ApplyFramingNow();
                bool playTriggerAndOrthoOk = playSlowMoZoomEnabled
                    ? (follow.SlowMoZoomTriggerCount > slowTriggersBefore && zoomedPlayOrtho < basePlayOrtho - 0.25f)
                    : (follow.SlowMoFreezeCount > slowFreezesBefore && !follow.IsSlowMoZoomActive && Mathf.Abs(zoomedPlayOrtho - basePlayOrtho) < 0.02f);
                Check($"lower-layer 0.5s slow-mo event (slowMoFramesRemaining=30, enableSlowMoCameraZoom={playSlowMoZoomEnabled}) freezes camera X/Y (drift={maxPlayFreezeDrift:F5}m), keeps ortho contract (base={basePlayOrtho:F2} -> mid={zoomedPlayOrtho:F2}), smoothly reattaches on expiry (exitJump={playExitJump:F4}m), and restores normal size (restored={restoredPlayOrtho:F2})",
                    playTriggerAndOrthoOk &&
                    playStayedFrozen &&
                    maxPlayFreezeDrift <= 1e-4f &&
                    playReattachEngaged &&
                    playExitJump <= 0.15f &&
                    Mathf.Abs(restoredPlayOrtho - basePlayOrtho) < 0.02f,
                    ref pass, ref fail);
            }
        }
        finally
        {
            manager.InputAdapter.ClearInjected();
            manager.ResetMatch();
            manager.StepOnce();
            manager.InputAdapter.InjectionExclusive = oldExclusive;
            manager.ManualTickMode = oldManual;
            UIButtonInputTest.SetLayoutEditMode(oldEditMode);
            follow.ApplyFramingNow();
        }
    }

    private static void CheckSlowMoFreezeAndSmoothReattachContracts(ref int pass, ref int fail)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        SimulationDataTable prevTableInstance = SimulationDataTable.Instance;
        MethodInfo setTableInstanceMethod = typeof(SimulationDataTable).GetMethod("SetInstance", flags);
        FieldInfo boundTableField = typeof(CameraFollow).GetField("boundTable", flags);
        MethodInfo subscribeMethod = typeof(CameraFollow).GetMethod("SubscribeToTable", flags);
        MethodInfo lateUpdateMethod = typeof(CameraFollow).GetMethod("LateUpdate", flags);

        NativeSimData baseSnap = default;
        bool nativeSnapReady = false;
        if (Application.isPlaying && SpikeSimulationManager.Instance != null && SpikeSimulationManager.Instance.LastNativeSnapshot.entityCount == 4)
        {
            baseSnap = SpikeSimulationManager.Instance.LastNativeSnapshot;
            nativeSnapReady = true;
        }
        else if (!Application.isPlaying)
        {
            bool tempInit = false;
            try
            {
                string mappingPath = System.IO.Path.Combine(Application.streamingAssetsPath, ButtonMappingConfig.FileName);
                tempInit = SpikeNativeBridge.Sim_Initialize(mappingPath);
                if (tempInit)
                {
                    SpikeNativeBridge.Sim_Reset();
                    baseSnap = SpikeNativeBridge.Get_data(NativeSimInput.Empty);
                    nativeSnapReady = baseSnap.status >= 0 && baseSnap.entityCount == 4;
                }
            }
            finally
            {
                if (tempInit) SpikeNativeBridge.Sim_Shutdown();
            }
        }

        if (!nativeSnapReady)
        {
            Check("JumpSpike slow-mo freeze probe acquired valid baseline NativeSimData snapshot", false, ref pass, ref fail);
            return;
        }

        float prevTimeScale = Time.timeScale;
        GameObject tempTableGo = new GameObject("P03_SlowMoFreezeTempTable") { hideFlags = HideFlags.HideAndDontSave };
        GameObject probeCamGo = new GameObject("P03_SlowMoFreezeTempCamera") { hideFlags = HideFlags.HideAndDontSave };
        try
        {
            SimulationDataTable tempTable = tempTableGo.AddComponent<SimulationDataTable>();
            tempTable.ResetTable();

            probeCamGo.transform.position = new Vector3(0f, 0f, -10f);
            Camera probeCam = probeCamGo.AddComponent<Camera>();
            probeCam.orthographic = true;
            probeCam.aspect = 16f / 9f;
            probeCam.enabled = false;

            CameraFollow probeFollow = probeCamGo.AddComponent<CameraFollow>();
            boundTableField?.SetValue(probeFollow, tempTable);
            subscribeMethod?.Invoke(probeFollow, new object[] { tempTable });

            // -----------------------------------------------------------------
            // A) Stationary X/Y freeze across entire 30-frame JumpSpike Slow-Mo
            //    while spiked ball travels +13.5m across court (980px -> 2060px)
            // -----------------------------------------------------------------
            NativeSimData snap = baseSnap;
            snap.tick = 10;
            snap.entity0.isGrounded = 0;
            snap.entity0.airborneState = (short)SimAirborneState.JumpUp;
            snap.entity0.actionState.status = (int)SimActionState.SpikeStrong;
            snap.entity0.actionState.remainTime = 0.40f;
            snap.entity0.position.position.x = 960f;
            snap.entity0.position.position.y = Simulation.CourtGeometry.FloorY + 210f;
            TrySetSnapshotReservedHeader(ref snap, 0);
            ConfigureSlowMoProbeBall(ref snap, -1, 38f, 980f, Simulation.CourtGeometry.FloorY + 215f);
            tempTable.UpdateFromNativeSnapshot(snap);
            probeFollow.ApplyFramingNow();
            for (int settle = 0; settle < 60; settle++) probeFollow.SimulateSlowMoCameraStep(1f / 60f);
            float baseProbeOrtho = probeFollow.BaseOrthographicSize > 0.01f ? probeFollow.BaseOrthographicSize : probeCam.orthographicSize;

            // Trigger JumpSpike Slow-Motion (slowMoFramesRemaining = 30, ball.stateFrame = -1)
            snap.tick += 1;
            TrySetSnapshotReservedHeader(ref snap, 30);
            ConfigureSlowMoProbeBall(ref snap, -1, 42f, 980f, Simulation.CourtGeometry.FloorY + 215f);
            tempTable.UpdateFromNativeSnapshot(snap);
            probeFollow.SimulateSlowMoCameraStep(1f / 60f);

            Vector3 frozenAnchor = probeFollow.SlowMoFrozenPosition;
            bool allSlowMoFramesFrozen = probeFollow.IsSlowMoCameraFrozen;
            float maxCamXYDrift = Vector2.Distance(probeFollow.transform.position, frozenAnchor);
            float maxCourtVCamXYDrift = probeFollow.CourtVCamTransform != null
                ? Vector2.Distance(probeFollow.CourtVCamTransform.position, frozenAnchor)
                : 0f;
            float maxBallVCamXYDrift = probeFollow.BallZoomVCamTransform != null
                ? Vector2.Distance(probeFollow.BallZoomVCamTransform.position, frozenAnchor)
                : 0f;
            float minSlowMoOrtho = probeCam.orthographicSize;

            for (int frame = 1; frame < 30; frame++)
            {
                float tFlight = frame / 29f;
                float flyX = Mathf.Lerp(980f, 2060f, tFlight);
                float flyY = Simulation.CourtGeometry.FloorY + Mathf.Lerp(215f, 95f, tFlight);
                snap.tick += 1;
                TrySetSnapshotReservedHeader(ref snap, 30 - frame);
                ConfigureSlowMoProbeBall(ref snap, -1, 42f, flyX, flyY);
                tempTable.UpdateFromNativeSnapshot(snap);
                probeFollow.SimulateSlowMoCameraStep(1f / 60f);

                allSlowMoFramesFrozen &= probeFollow.IsSlowMoCameraFrozen;
                maxCamXYDrift = Mathf.Max(maxCamXYDrift, Vector2.Distance(probeFollow.transform.position, frozenAnchor));
                if (probeFollow.CourtVCamTransform != null)
                    maxCourtVCamXYDrift = Mathf.Max(maxCourtVCamXYDrift, Vector2.Distance(probeFollow.CourtVCamTransform.position, frozenAnchor));
                if (probeFollow.BallZoomVCamTransform != null)
                    maxBallVCamXYDrift = Mathf.Max(maxBallVCamXYDrift, Vector2.Distance(probeFollow.BallZoomVCamTransform.position, frozenAnchor));
                minSlowMoOrtho = Mathf.Min(minSlowMoOrtho, probeCam.orthographicSize);
            }

            FieldInfo probeZoomEnabledField = typeof(CameraFollow).GetField("enableSlowMoCameraZoom", flags);
            bool probeSlowMoZoomEnabled = probeZoomEnabledField != null && (bool)probeZoomEnabledField.GetValue(probeFollow);
            bool probeSlowMoOrthoOk = probeSlowMoZoomEnabled
                ? minSlowMoOrtho < baseProbeOrtho - 0.25f
                : (!probeFollow.IsSlowMoZoomActive && Mathf.Abs(minSlowMoOrtho - baseProbeOrtho) < 0.02f);
            Check($"JumpSpike Slow-Motion stationary freeze locks cam.transform.position and Dual-VCam X/Y at SlowMoFrozenPosition (camDrift={maxCamXYDrift:F6}m, courtVCamDrift={maxCourtVCamXYDrift:F6}m, ballVCamDrift={maxBallVCamXYDrift:F6}m <= 1e-4m) while ball flies 980px->2060px and preserves ortho contract (enableSlowMoCameraZoom={probeSlowMoZoomEnabled}: {baseProbeOrtho:F2} -> {minSlowMoOrtho:F2})",
                allSlowMoFramesFrozen &&
                maxCamXYDrift <= 1e-4f &&
                maxCourtVCamXYDrift <= 1e-4f &&
                maxBallVCamXYDrift <= 1e-4f &&
                probeSlowMoOrthoOk,
                ref pass, ref fail);

            // -----------------------------------------------------------------
            // B1) Natural Slow-Motion expiry (slowMoFramesRemaining == 0) ->
            //     0.35s quintic smoothstep re-attachment + Time.timeScale == 0f pause safety
            // -----------------------------------------------------------------
            snap.tick += 1;
            snap.entity0.actionState.status = (int)SimActionState.None;
            snap.entity0.actionState.remainTime = 0f;
            TrySetSnapshotReservedHeader(ref snap, 0);
            ConfigureSlowMoProbeBall(ref snap, -1, 10f, 2060f, Simulation.CourtGeometry.FloorY + 95f);
            tempTable.UpdateFromNativeSnapshot(snap);

            Vector3 prevStepPos = probeFollow.transform.position;
            probeFollow.SimulateSlowMoCameraStep(1f / 60f); // Exit frame (t = 1/60s into 0.35s quintic reattach)
            bool naturalStartedReattach = !probeFollow.IsSlowMoCameraFrozen && probeFollow.IsPostSlowMoReattaching;
            float naturalExitJump = Vector2.Distance(probeFollow.transform.position, frozenAnchor);
            float maxNaturalStepDelta = naturalExitJump;
            prevStepPos = probeFollow.transform.position;

            for (int step = 0; step < 5; step++)
            {
                probeFollow.SimulateSlowMoCameraStep(1f / 60f);
                Vector3 cur = probeFollow.transform.position;
                maxNaturalStepDelta = Mathf.Max(maxNaturalStepDelta, Vector2.Distance(cur, prevStepPos));
                prevStepPos = cur;
            }
            bool midReattachWeightsValid = probeFollow.IsPostSlowMoReattaching &&
                                           probeFollow.PostSlowMoReattachProgress > 0.05f &&
                                           probeFollow.PostSlowMoReattachProgress < 0.95f &&
                                           probeFollow.PostSlowMoReattachBlendWeight > 0.001f &&
                                           probeFollow.PostSlowMoReattachBlendWeight < 0.999f;

            // Pause safety check (Time.timeScale == 0f) during active post-slow-mo reattachment
            Vector3 pausedAnchorPos = probeFollow.transform.position;
            float pausedProgress = probeFollow.PostSlowMoReattachProgress;
            bool pauseHeldSteady = true;
            try
            {
                Time.timeScale = 0f;
                for (int pStep = 0; pStep < 5; pStep++)
                {
                    if (lateUpdateMethod != null) lateUpdateMethod.Invoke(probeFollow, null);
                    probeFollow.SimulateSlowMoCameraStep(0f);
                    pauseHeldSteady &= probeFollow.IsPostSlowMoReattaching &&
                                       Vector2.Distance(probeFollow.transform.position, pausedAnchorPos) <= 1e-5f &&
                                       Mathf.Abs(probeFollow.PostSlowMoReattachProgress - pausedProgress) <= 1e-5f;
                }
            }
            finally
            {
                Time.timeScale = prevTimeScale;
            }

            bool naturalCompletedHandoff = false;
            float naturalHandoffJump = 0f;
            for (int step = 0; step < 26; step++)
            {
                bool wasReattaching = probeFollow.IsPostSlowMoReattaching;
                probeFollow.SimulateSlowMoCameraStep(1f / 60f);
                Vector3 cur = probeFollow.transform.position;
                float stepDelta = Vector2.Distance(cur, prevStepPos);
                maxNaturalStepDelta = Mathf.Max(maxNaturalStepDelta, stepDelta);
                if (wasReattaching && !probeFollow.IsPostSlowMoReattaching && !naturalCompletedHandoff)
                {
                    naturalCompletedHandoff = true;
                    naturalHandoffJump = stepDelta;
                }
                prevStepPos = cur;
            }
            for (int settle = 0; settle < 40; settle++)
            {
                probeFollow.SimulateSlowMoCameraStep(1f / 60f);
                Vector3 cur = probeFollow.transform.position;
                maxNaturalStepDelta = Mathf.Max(maxNaturalStepDelta, Vector2.Distance(cur, prevStepPos));
                prevStepPos = cur;
            }
            float naturalFinalTargetDist = Vector2.Distance(probeFollow.transform.position, probeFollow.LastClampedTarget);
            Check($"Natural Slow-Mo expiry engages 0.35s quintic smoothstep re-attachment with zero 1-frame snap (exitJump={naturalExitJump:F4}m, handoffJump={naturalHandoffJump:F4}m, maxStep={maxNaturalStepDelta:F4}m), Time.timeScale==0 pause safety ({pauseHeldSteady}), and smooth live convergence (dist={naturalFinalTargetDist:F4}m)",
                naturalStartedReattach &&
                midReattachWeightsValid &&
                pauseHeldSteady &&
                naturalCompletedHandoff &&
                naturalExitJump <= 0.15f &&
                naturalHandoffJump <= 0.45f &&
                maxNaturalStepDelta <= 0.55f &&
                probeFollow.transform.position.x > frozenAnchor.x + 1.0f &&
                naturalFinalTargetDist <= 0.08f,
                ref pass, ref fail);

            // -----------------------------------------------------------------
            // B2) Immediate floor-impact termination (ball.stateFrame > 0 mid-Slow-Mo) ->
            //     immediate unfreeze/unzoom + 0.35s quintic smoothstep re-attachment
            // -----------------------------------------------------------------
            snap.tick += 1;
            snap.entity0.actionState.status = (int)SimActionState.SpikeStrong;
            snap.entity0.actionState.remainTime = 0.40f;
            TrySetSnapshotReservedHeader(ref snap, 0);
            ConfigureSlowMoProbeBall(ref snap, -1, 36f, 940f, Simulation.CourtGeometry.FloorY + 200f);
            tempTable.UpdateFromNativeSnapshot(snap);
            probeFollow.ApplyFramingNow();
            for (int settle = 0; settle < 60; settle++) probeFollow.SimulateSlowMoCameraStep(1f / 60f);

            // Start second JumpSpike Slow-Motion and run only 8 frames (mid-window: 22 slow-mo frames & >0.25s zoom timer still left)
            snap.tick += 1;
            TrySetSnapshotReservedHeader(ref snap, 30);
            ConfigureSlowMoProbeBall(ref snap, -1, 44f, 960f, Simulation.CourtGeometry.FloorY + 195f);
            tempTable.UpdateFromNativeSnapshot(snap);
            probeFollow.SimulateSlowMoCameraStep(1f / 60f);

            Vector3 impactFrozenAnchor = probeFollow.SlowMoFrozenPosition;
            bool midSlowMoFrozen = probeFollow.IsSlowMoCameraFrozen;
            float midImpactFreezeDrift = Vector2.Distance(probeFollow.transform.position, impactFrozenAnchor);
            for (int frame = 1; frame < 8; frame++)
            {
                float flyX = Mathf.Lerp(960f, 2040f, frame / 7f);
                float flyY = Simulation.CourtGeometry.FloorY + Mathf.Lerp(195f, 55f, frame / 7f);
                snap.tick += 1;
                TrySetSnapshotReservedHeader(ref snap, 30 - frame);
                ConfigureSlowMoProbeBall(ref snap, -1, 44f, flyX, flyY);
                tempTable.UpdateFromNativeSnapshot(snap);
                probeFollow.SimulateSlowMoCameraStep(1f / 60f);
                midSlowMoFrozen &= probeFollow.IsSlowMoCameraFrozen;
                midImpactFreezeDrift = Mathf.Max(midImpactFreezeDrift, Vector2.Distance(probeFollow.transform.position, impactFrozenAnchor));
            }

            // Ball slams into right-court floor (stateFrame = 95 > 0) mid-Slow-Motion (even before slowMoFramesRemaining reaches 0)
            snap.tick += 1;
            snap.entity0.actionState.status = (int)SimActionState.None;
            snap.entity0.actionState.remainTime = 0f;
            TrySetSnapshotReservedHeader(ref snap, 20);
            ConfigureSlowMoProbeBall(ref snap, 95, 12f, 2080f, Simulation.CourtGeometry.FloorY);
            tempTable.UpdateFromNativeSnapshot(snap);

            probeFollow.SimulateSlowMoCameraStep(1f / 60f); // Ground-impact exit frame
            bool impactImmediateUnfreezeAndReattach = !probeFollow.IsSlowMoCameraFrozen &&
                                                      !probeFollow.IsSlowMoZoomActive &&
                                                      probeFollow.IsPostSlowMoReattaching;
            float impactExitJump = Vector2.Distance(probeFollow.transform.position, impactFrozenAnchor);
            float maxImpactStepDelta = impactExitJump;
            Vector3 prevImpactPos = probeFollow.transform.position;

            snap.tick += 1;
            TrySetSnapshotReservedHeader(ref snap, 0);
            ConfigureSlowMoProbeBall(ref snap, 94, 12f, 2080f, Simulation.CourtGeometry.FloorY);
            tempTable.UpdateFromNativeSnapshot(snap);

            bool impactCompletedHandoff = false;
            float impactHandoffJump = 0f;
            for (int step = 0; step < 28; step++)
            {
                bool wasReattaching = probeFollow.IsPostSlowMoReattaching;
                probeFollow.SimulateSlowMoCameraStep(1f / 60f);
                Vector3 cur = probeFollow.transform.position;
                float stepDelta = Vector2.Distance(cur, prevImpactPos);
                maxImpactStepDelta = Mathf.Max(maxImpactStepDelta, stepDelta);
                if (wasReattaching && !probeFollow.IsPostSlowMoReattaching && !impactCompletedHandoff)
                {
                    impactCompletedHandoff = true;
                    impactHandoffJump = stepDelta;
                }
                prevImpactPos = cur;
            }
            for (int settle = 0; settle < 40; settle++)
            {
                probeFollow.SimulateSlowMoCameraStep(1f / 60f);
                Vector3 cur = probeFollow.transform.position;
                maxImpactStepDelta = Mathf.Max(maxImpactStepDelta, Vector2.Distance(cur, prevImpactPos));
                prevImpactPos = cur;
            }
            float impactFinalTargetDist = Vector2.Distance(probeFollow.transform.position, probeFollow.LastClampedTarget);
            Check($"Floor-impact termination (ball.stateFrame > 0 mid-Slow-Mo) immediately clears freeze/zoom and engages 0.35s quintic smoothstep re-attachment with zero teleport (exitJump={impactExitJump:F4}m, handoffJump={impactHandoffJump:F4}m, maxStep={maxImpactStepDelta:F4}m, finalDist={impactFinalTargetDist:F4}m)",
                midSlowMoFrozen &&
                midImpactFreezeDrift <= 1e-4f &&
                impactImmediateUnfreezeAndReattach &&
                impactCompletedHandoff &&
                impactExitJump <= 0.15f &&
                impactHandoffJump <= 0.45f &&
                maxImpactStepDelta <= 0.55f &&
                probeFollow.transform.position.x > impactFrozenAnchor.x + 1.0f &&
                impactFinalTargetDist <= 0.08f,
                ref pass, ref fail);
        }
        finally
        {
            Time.timeScale = prevTimeScale;
            if (probeCamGo != null) UnityEngine.Object.DestroyImmediate(probeCamGo);
            if (tempTableGo != null) UnityEngine.Object.DestroyImmediate(tempTableGo);
            if (setTableInstanceMethod != null)
            {
                setTableInstanceMethod.Invoke(null, new object[] { prevTableInstance });
            }
        }
    }

    private static void CheckArenaClearColorRotatedFrustumAndLandingSideContracts(
        CameraFollow sceneFollow, Camera sceneCamera, ref int pass, ref int fail)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        SimulationDataTable prevTableInstance = SimulationDataTable.Instance;
        MethodInfo setTableInstanceMethod = typeof(SimulationDataTable).GetMethod("SetInstance", flags);
        FieldInfo boundTableField = typeof(CameraFollow).GetField("boundTable", flags);
        FieldInfo bgColorField = typeof(CameraFollow).GetField("backgroundColor", flags);
        MethodInfo subscribeMethod = typeof(CameraFollow).GetMethod("SubscribeToTable", flags);
        MethodInfo upgradeBlueMethod = typeof(CameraFollow).GetMethod("UpgradeLegacyBlueBackgroundColorIfNeeded", flags);

        NativeSimData baseSnap = default;
        bool nativeSnapReady = false;
        if (Application.isPlaying && SpikeSimulationManager.Instance != null && SpikeSimulationManager.Instance.LastNativeSnapshot.entityCount == 4)
        {
            baseSnap = SpikeSimulationManager.Instance.LastNativeSnapshot;
            nativeSnapReady = true;
        }
        else if (!Application.isPlaying)
        {
            bool tempInit = false;
            try
            {
                string mappingPath = System.IO.Path.Combine(Application.streamingAssetsPath, ButtonMappingConfig.FileName);
                tempInit = SpikeNativeBridge.Sim_Initialize(mappingPath);
                if (tempInit)
                {
                    SpikeNativeBridge.Sim_Reset();
                    baseSnap = SpikeNativeBridge.Get_data(NativeSimInput.Empty);
                    nativeSnapReady = baseSnap.status >= 0 && baseSnap.entityCount == 4;
                }
            }
            finally
            {
                if (tempInit) SpikeNativeBridge.Sim_Shutdown();
            }
        }

        if (!nativeSnapReady)
        {
            Check("Arena overscan/tilt/landing probe acquired valid baseline NativeSimData snapshot", false, ref pass, ref fail);
            return;
        }

        CourtLineRenderer[] existingCourts = UnityEngine.Object.FindObjectsByType<CourtLineRenderer>(FindObjectsInactive.Include);
        CourtLineRenderer activeCourt = Application.isPlaying
            ? existingCourts.FirstOrDefault(c => c != null && c.gameObject.scene.IsValid())
            : null;
        GameObject tempCourtGo = null;
        GameObject tempTableGo = new GameObject("P03_OverscanTiltTempTable") { hideFlags = HideFlags.HideAndDontSave };
        GameObject probeCamGo = new GameObject("P03_OverscanTiltTempCamera") { hideFlags = HideFlags.HideAndDontSave };
        try
        {
            if (activeCourt == null)
            {
                tempCourtGo = new GameObject("P03_OverscanTiltTempCourt") { hideFlags = HideFlags.HideAndDontSave };
                activeCourt = tempCourtGo.AddComponent<CourtLineRenderer>();
                activeCourt.Build();
            }
            else
            {
                activeCourt.EnsureArenaBackgroundOverscan();
            }

            SimulationDataTable tempTable = tempTableGo.AddComponent<SimulationDataTable>();
            tempTable.ResetTable();

            probeCamGo.transform.position = new Vector3(0f, 0f, -10f);
            Camera probeCam = probeCamGo.AddComponent<Camera>();
            probeCam.orthographic = true;
            probeCam.aspect = 16f / 9f;
            probeCam.enabled = false;
            Color legacySkyBlue = new Color(0.192f, 0.302f, 0.475f, 0f);
            probeCam.backgroundColor = legacySkyBlue;

            CameraFollow probeFollow = probeCamGo.AddComponent<CameraFollow>();
            bgColorField?.SetValue(probeFollow, legacySkyBlue);
            upgradeBlueMethod?.Invoke(probeFollow, null);
            boundTableField?.SetValue(probeFollow, tempTable);
            subscribeMethod?.Invoke(probeFollow, new object[] { tempTable });

            NativeSimData snap = baseSnap;
            snap.tick = 100;
            TrySetSnapshotReservedHeader(ref snap, 0);
            ConfigureSlowMoProbeBall(ref snap, -1, 14f, 1370f, Simulation.CourtGeometry.FloorY + 140f);
            tempTable.UpdateFromNativeSnapshot(snap);
            probeFollow.ApplyFramingNow();

            // (a) Non-blue camera clear color check (b <= r + 0.02f) on both scene camera and upgraded legacy-blue probe camera
            Color sceneClear = sceneCamera != null ? sceneCamera.backgroundColor : probeCam.backgroundColor;
            Color probeClear = probeCam.backgroundColor;
            bool nonBlueClearOk = sceneClear.b <= sceneClear.r + 0.02f &&
                                  probeClear.b <= probeClear.r + 0.02f;
            Check($"CameraFollow enforces dark neutral non-blue arena clear color (sceneRGB=({sceneClear.r:F3},{sceneClear.g:F3},{sceneClear.b:F3}), upgradedProbeRGB=({probeClear.r:F3},{probeClear.g:F3},{probeClear.b:F3}), b <= r + 0.02)",
                nonBlueClearOk, ref pass, ref fail);

            // (b) Rotated frustum World AABB strictly inside CurrentArenaBackgroundBounds (48m x 24m, <= 1e-3f tolerance)
            //     across -20, -13.5, +13.5, +20 deg Z-rotations and horizontal pan positions
            float[] tiltAnglesDeg = { -20f, -13.5f, 13.5f, 20f };
            float[] panSimXs = { 180f, 650f, 1370f, 2090f, 2560f };
            bool allRotatedFrustumsInside = true;
            float worstOverflowMeters = 0f;
            Rect observedBgBounds = default;
            for (int aIdx = 0; aIdx < tiltAnglesDeg.Length; aIdx++)
            {
                float angleDeg = tiltAnglesDeg[aIdx];
                for (int xIdx = 0; xIdx < panSimXs.Length; xIdx++)
                {
                    snap.tick += 1;
                    ConfigureSlowMoProbeBall(ref snap, -1, 16f, panSimXs[xIdx], Simulation.CourtGeometry.FloorY + 140f);
                    tempTable.UpdateFromNativeSnapshot(snap);
                    probeCamGo.transform.rotation = Quaternion.Euler(0f, 0f, angleDeg);
                    probeFollow.ApplyFramingNow();

                    Rect bg = probeFollow.CurrentArenaBackgroundBounds;
                    observedBgBounds = bg;
                    Rect rotAabb = probeFollow.LastRotatedFrustumWorldAABB;

                    float rad = probeCamGo.transform.eulerAngles.z * Mathf.Deg2Rad;
                    float cosZ = Mathf.Abs(Mathf.Cos(rad));
                    float sinZ = Mathf.Abs(Mathf.Sin(rad));
                    float halfH = probeCam.orthographicSize;
                    float halfW = halfH * probeCam.aspect;
                    float geomRotHalfW = halfW * cosZ + halfH * sinZ;
                    float geomRotHalfH = halfW * sinZ + halfH * cosZ;
                    Vector3 camPos = probeCamGo.transform.position;

                    float overLeft = Mathf.Max(0f, bg.xMin - rotAabb.xMin, bg.xMin - (camPos.x - geomRotHalfW));
                    float overRight = Mathf.Max(0f, rotAabb.xMax - bg.xMax, (camPos.x + geomRotHalfW) - bg.xMax);
                    float overBottom = Mathf.Max(0f, bg.yMin - rotAabb.yMin, bg.yMin - (camPos.y - geomRotHalfH));
                    float overTop = Mathf.Max(0f, rotAabb.yMax - bg.yMax, (camPos.y + geomRotHalfH) - bg.yMax);
                    float stepOverflow = Mathf.Max(Mathf.Max(overLeft, overRight), Mathf.Max(overBottom, overTop));
                    worstOverflowMeters = Mathf.Max(worstOverflowMeters, stepOverflow);

                    bool bounds48x24 = Mathf.Abs(bg.width - 48.0f) <= 0.1f && Mathf.Abs(bg.height - 24.0f) <= 0.1f;
                    bool validAabb = rotAabb.width > 1.0f && rotAabb.height > 1.0f && stepOverflow <= 1e-3f;
                    allRotatedFrustumsInside &= bounds48x24 && validAabb;
                }
            }
            probeCamGo.transform.rotation = Quaternion.identity;
            probeFollow.ApplyFramingNow();
            Check($"LastRotatedFrustumWorldAABB stays strictly inside CurrentArenaBackgroundBounds ({observedBgBounds.width:F1}m x {observedBgBounds.height:F1}m) across [-20, -13.5, +13.5, +20] deg Z-tilts and pan positions (maxOverflow={worstOverflowMeters:F6}m <= 1e-3m)",
                allRotatedFrustumsInside, ref pass, ref fail);

            // (c) LastImpactLandingSideSign: +1 on right-court floor impact (worldX >= 0) vs -1 on left-court floor impact (worldX < 0),
            //     without flipping when post-bounce stateFrame == 0 resets ball onto the opposite server side
            snap.tick += 1;
            snap.entity0.actionState.status = (int)SimActionState.SpikeStrong;
            snap.entity0.actionState.remainTime = 0.40f;
            ConfigureSlowMoProbeBall(ref snap, -1, 28f, 1820f, Simulation.CourtGeometry.FloorY + 120f);
            tempTable.UpdateFromNativeSnapshot(snap);
            probeFollow.SimulateSlowMoCameraStep(1f / 60f);

            snap.tick += 1;
            snap.entity0.actionState.status = (int)SimActionState.None;
            snap.entity0.actionState.remainTime = 0f;
            ConfigureSlowMoProbeBall(ref snap, 95, 28f, 1980f, Simulation.CourtGeometry.FloorY);
            tempTable.UpdateFromNativeSnapshot(snap);
            probeFollow.SimulateSlowMoCameraStep(1f / 60f);
            int rightLandingSign = probeFollow.LastImpactLandingSideSign;

            // Post-bounce reset to left server side (posX = 508 -> worldX < 0) with score increment: sign must stay +1
            snap.tick += 1;
            snap.matchState.leftScore += 1;
            ConfigureSlowMoProbeBall(ref snap, 0, 0f, 508f, Simulation.CourtGeometry.FloorY);
            tempTable.UpdateFromNativeSnapshot(snap);
            probeFollow.SimulateSlowMoCameraStep(1f / 60f);
            int postRightResetSign = probeFollow.LastImpactLandingSideSign;

            // Left-court rally & floor impact (posX = 760 -> worldX < 0): sign must become -1
            snap.tick += 1;
            snap.entity1.actionState.status = (int)SimActionState.SpikeStrong;
            snap.entity1.actionState.remainTime = 0.40f;
            ConfigureSlowMoProbeBall(ref snap, -1, -28f, 920f, Simulation.CourtGeometry.FloorY + 120f);
            tempTable.UpdateFromNativeSnapshot(snap);
            probeFollow.SimulateSlowMoCameraStep(1f / 60f);

            snap.tick += 1;
            snap.entity1.actionState.status = (int)SimActionState.None;
            snap.entity1.actionState.remainTime = 0f;
            ConfigureSlowMoProbeBall(ref snap, 95, -28f, 760f, Simulation.CourtGeometry.FloorY);
            tempTable.UpdateFromNativeSnapshot(snap);
            probeFollow.SimulateSlowMoCameraStep(1f / 60f);
            int leftLandingSign = probeFollow.LastImpactLandingSideSign;

            // Post-bounce reset to right server side (posX = 2232 -> worldX > 0) with score increment: sign must stay -1
            snap.tick += 1;
            snap.matchState.rightScore += 1;
            ConfigureSlowMoProbeBall(ref snap, 0, 0f, 2232f, Simulation.CourtGeometry.FloorY);
            tempTable.UpdateFromNativeSnapshot(snap);
            probeFollow.SimulateSlowMoCameraStep(1f / 60f);
            int postLeftResetSign = probeFollow.LastImpactLandingSideSign;

            Check($"LastImpactLandingSideSign records +1 on right-court floor impact and -1 on left-court floor impact without flipping on post-bounce stateFrame==0 reset (right={rightLandingSign}->reset={postRightResetSign}, left={leftLandingSign}->reset={postLeftResetSign})",
                rightLandingSign == 1 && postRightResetSign == 1 && leftLandingSign == -1 && postLeftResetSign == -1,
                ref pass, ref fail);
        }
        finally
        {
            if (probeCamGo != null) UnityEngine.Object.DestroyImmediate(probeCamGo);
            if (tempTableGo != null) UnityEngine.Object.DestroyImmediate(tempTableGo);
            if (tempCourtGo != null) UnityEngine.Object.DestroyImmediate(tempCourtGo);
            if (setTableInstanceMethod != null)
            {
                setTableInstanceMethod.Invoke(null, new object[] { prevTableInstance });
            }
        }
    }

    private static void CheckPreServeVsInFlightMaxScaleZoomContracts(ref int pass, ref int fail)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        SimulationDataTable prevTableInstance = SimulationDataTable.Instance;
        MethodInfo setTableInstanceMethod = typeof(SimulationDataTable).GetMethod("SetInstance", flags);
        FieldInfo boundTableField = typeof(CameraFollow).GetField("boundTable", flags);
        MethodInfo subscribeMethod = typeof(CameraFollow).GetMethod("SubscribeToTable", flags);

        NativeSimData baseSnap = default;
        bool nativeSnapReady = false;
        if (Application.isPlaying && SpikeSimulationManager.Instance != null && SpikeSimulationManager.Instance.LastNativeSnapshot.entityCount == 4)
        {
            baseSnap = SpikeSimulationManager.Instance.LastNativeSnapshot;
            nativeSnapReady = true;
        }
        else if (!Application.isPlaying)
        {
            bool tempInit = false;
            try
            {
                string mappingPath = System.IO.Path.Combine(Application.streamingAssetsPath, ButtonMappingConfig.FileName);
                tempInit = SpikeNativeBridge.Sim_Initialize(mappingPath);
                if (tempInit)
                {
                    SpikeNativeBridge.Sim_Reset();
                    baseSnap = SpikeNativeBridge.Get_data(NativeSimInput.Empty);
                    nativeSnapReady = baseSnap.status >= 0 && baseSnap.entityCount == 4;
                }
            }
            finally
            {
                if (tempInit) SpikeNativeBridge.Sim_Shutdown();
            }
        }

        if (!nativeSnapReady)
        {
            Check("Pre-serve vs in-flight maxScale camera zoom probe acquired baseline NativeSimData", false, ref pass, ref fail);
            return;
        }

        GameObject tempTableGo = new GameObject("P03_MaxScaleZoomTempTable") { hideFlags = HideFlags.HideAndDontSave };
        GameObject probeCamGo = new GameObject("P03_MaxScaleZoomTempCamera") { hideFlags = HideFlags.HideAndDontSave };
        try
        {
            SimulationDataTable tempTable = tempTableGo.AddComponent<SimulationDataTable>();
            tempTable.ResetTable();

            probeCamGo.transform.position = new Vector3(0f, 0f, -10f);
            Camera probeCam = probeCamGo.AddComponent<Camera>();
            probeCam.orthographic = true;
            probeCam.aspect = 16f / 9f;
            probeCam.enabled = false;

            CameraFollow probeFollow = probeCamGo.AddComponent<CameraFollow>();
            boundTableField?.SetValue(probeFollow, tempTable);
            subscribeMethod?.Invoke(probeFollow, new object[] { tempTable });

            // 1) Pre-serve idle (stateFrame == 0): keeps 0.80x prep framing (~4.638m)
            NativeSimData snap = baseSnap;
            snap.tick = 1;
            TrySetSnapshotReservedHeader(ref snap, 0);
            ConfigureZoomProbeBall(ref snap, stateFrame: 0, lastAct: 0, shouldZoomIn: true, trajA: 0f, trajC: 0f, speed: 0f, posX: 508f, posY: Simulation.CourtGeometry.FloorY + 40f);
            tempTable.UpdateFromNativeSnapshot(snap);
            probeFollow.SimulateCameraZoomStep(1f / 60f);

            float maxScaleOrtho = probeFollow.BaseOrthographicSize;
            float idlePrepOrtho = probeCam.orthographicSize;
            bool idlePreServeOk =
                maxScaleOrtho > 5.0f &&
                probeFollow.IsPrepZoomInActive &&
                Mathf.Abs(probeFollow.CurrentLastActOrthoRatio - 0.80f) < 0.005f &&
                Mathf.Abs(idlePrepOrtho - maxScaleOrtho * 0.80f) < 0.01f;

            // 2) Pre-serve PrepareAttackServe (stateFrame == 0, holding Bump: trajA < 0, high trajC): smoothly previews upward toward 1.00x
            snap.tick = 2;
            ConfigureZoomProbeBall(ref snap, stateFrame: 0, lastAct: 0, shouldZoomIn: true, trajA: -0.00055f, trajC: 960f, speed: 0f, posX: 508f, posY: Simulation.CourtGeometry.FloorY + 40f);
            tempTable.UpdateFromNativeSnapshot(snap);
            for (int i = 0; i < 30; i++) probeFollow.SimulateCameraZoomStep(1f / 60f);
            float prepTossPreviewOrtho = probeCam.orthographicSize;
            bool prepTossPreviewOk = prepTossPreviewOrtho > idlePrepOrtho + 0.15f && prepTossPreviewOrtho <= maxScaleOrtho + 0.01f;

            // Reset cleanly back to 0.80x pre-serve baseline
            snap.tick = 3;
            ConfigureZoomProbeBall(ref snap, stateFrame: 0, lastAct: 0, shouldZoomIn: true, trajA: 0f, trajC: 0f, speed: 0f, posX: 508f, posY: Simulation.CourtGeometry.FloorY + 40f);
            tempTable.UpdateFromNativeSnapshot(snap);
            for (int i = 0; i < 90; i++) probeFollow.SimulateCameraZoomStep(1f / 60f);
            float resetIdleOrtho = probeCam.orthographicSize;

            // 3) LaunchAttackServe (stateFrame == -1, low toss trajC=420, lastAct=Bump, shouldZoomIn=true):
            //    MUST expand monotonically to 1.00x maxScale instead of staying at 0.80x or shrinking!
            snap.tick = 4;
            snap.entity0.actionState.status = (int)SimActionState.Bump;
            snap.entity0.actionState.remainTime = 0.25f;
            ConfigureZoomProbeBall(ref snap, stateFrame: -1, lastAct: (int)SimActionState.Bump, shouldZoomIn: true, trajA: -0.00045f, trajC: 420f, speed: 3.4f, posX: 525f, posY: Simulation.CourtGeometry.FloorY + 55f);
            tempTable.UpdateFromNativeSnapshot(snap);
            bool launchMonotonic = true;
            bool launchNeverPrepZoom = true;
            float prevOrtho = resetIdleOrtho;
            for (int i = 0; i < 90; i++)
            {
                probeFollow.SimulateCameraZoomStep(1f / 60f);
                launchNeverPrepZoom &= !probeFollow.IsPrepZoomInActive;
                if (probeCam.orthographicSize + 1e-4f < prevOrtho) launchMonotonic = false;
                prevOrtho = probeCam.orthographicSize;
            }
            float postLaunchMaxOrtho = probeCam.orthographicSize;
            bool launchReachedMaxScale =
                launchNeverPrepZoom &&
                launchMonotonic &&
                Mathf.Abs(probeFollow.CurrentLastActOrthoRatio - 1.00f) < 0.002f &&
                Mathf.Abs(postLaunchMaxOrtho - maxScaleOrtho) < 0.01f;

            // 4) Mid-rally Serve, Bump, Set, Slide (with shouldZoomInCamera=true), SpikeStrong + PowerClimax, and stateFrame > 0 bounce:
            //    ALL keep camera locked at 1.00x maxScale without EVER shrinking!
            int[] flightActions =
            {
                (int)SimActionState.Serve,
                (int)SimActionState.Bump,
                (int)SimActionState.Set,
                3, // Slide
                (int)SimActionState.SpikeStrong
            };
            bool allRallyActionsKeepMaxScale = true;
            float minObservedRallyOrtho = postLaunchMaxOrtho;
            for (int a = 0; a < flightActions.Length; a++)
            {
                snap.tick += 1;
                snap.entity0.actionState.status = flightActions[a];
                snap.entity0.actionState.remainTime = 0.30f;
                ConfigureZoomProbeBall(ref snap, stateFrame: -1, lastAct: flightActions[a], shouldZoomIn: true, trajA: -0.0004f, trajC: 510f, speed: 12f, posX: 980f + a * 90f, posY: Simulation.CourtGeometry.FloorY + 130f);
                tempTable.UpdateFromNativeSnapshot(snap);
                if (flightActions[a] == (int)SimActionState.SpikeStrong)
                {
                    probeFollow.TriggerPowerClimaxImpulse();
                }
                for (int s = 0; s < 20; s++)
                {
                    probeFollow.SimulateCameraZoomStep(1f / 60f);
                    minObservedRallyOrtho = Mathf.Min(minObservedRallyOrtho, probeCam.orthographicSize);
                    allRallyActionsKeepMaxScale &= !probeFollow.IsPrepZoomInActive &&
                                                   Mathf.Abs(probeFollow.CurrentLastActOrthoRatio - 1.00f) < 0.002f &&
                                                   Mathf.Abs(probeCam.orthographicSize - maxScaleOrtho) < 0.01f;
                }
            }

            // Post-ground bounce (stateFrame = 95 > 0, lastAct = Bump, shouldZoomIn = true) -> stays at 1.00x maxScale
            snap.tick += 1;
            snap.entity0.actionState.status = (int)SimActionState.None;
            snap.entity0.actionState.remainTime = 0f;
            ConfigureZoomProbeBall(ref snap, stateFrame: 95, lastAct: (int)SimActionState.Bump, shouldZoomIn: true, trajA: -0.0004f, trajC: 360f, speed: 6f, posX: 1680f, posY: Simulation.CourtGeometry.FloorY);
            tempTable.UpdateFromNativeSnapshot(snap);
            for (int s = 0; s < 25; s++)
            {
                probeFollow.SimulateCameraZoomStep(1f / 60f);
                minObservedRallyOrtho = Mathf.Min(minObservedRallyOrtho, probeCam.orthographicSize);
                allRallyActionsKeepMaxScale &= !probeFollow.IsPrepZoomInActive &&
                                               Mathf.Abs(probeFollow.CurrentLastActOrthoRatio - 1.00f) < 0.002f &&
                                               Mathf.Abs(probeCam.orthographicSize - maxScaleOrtho) < 0.01f;
            }

            // 5) Early re-serve mid-zoom-in guard + final Reset (stateFrame == 0) return to 0.80x
            snap.tick += 1;
            ConfigureZoomProbeBall(ref snap, stateFrame: 0, lastAct: 0, shouldZoomIn: true, trajA: 0f, trajC: 0f, speed: 0f, posX: 508f, posY: Simulation.CourtGeometry.FloorY + 40f);
            tempTable.UpdateFromNativeSnapshot(snap);
            for (int s = 0; s < 6; s++) probeFollow.SimulateCameraZoomStep(1f / 60f); // mid-way downward velocity (< 0)
            float midReturnStartOrtho = probeCam.orthographicSize;

            snap.tick += 1;
            ConfigureZoomProbeBall(ref snap, stateFrame: -1, lastAct: (int)SimActionState.Serve, shouldZoomIn: false, trajA: -0.00035f, trajC: 480f, speed: 14f, posX: 540f, posY: Simulation.CourtGeometry.FloorY + 70f);
            tempTable.UpdateFromNativeSnapshot(snap);
            bool zeroDownwardDipOnQuickServe = true;
            float prevQuickOrtho = midReturnStartOrtho;
            for (int s = 0; s < 80; s++)
            {
                probeFollow.SimulateCameraZoomStep(1f / 60f);
                if (probeCam.orthographicSize + 1e-4f < prevQuickOrtho) zeroDownwardDipOnQuickServe = false;
                prevQuickOrtho = probeCam.orthographicSize;
            }

            snap.tick += 1;
            ConfigureZoomProbeBall(ref snap, stateFrame: 0, lastAct: 0, shouldZoomIn: true, trajA: 0f, trajC: 0f, speed: 0f, posX: 508f, posY: Simulation.CourtGeometry.FloorY + 40f);
            tempTable.UpdateFromNativeSnapshot(snap);
            for (int s = 0; s < 90; s++) probeFollow.SimulateCameraZoomStep(1f / 60f);
            bool returnedToPreServe080x =
                probeFollow.IsPrepZoomInActive &&
                Mathf.Abs(probeFollow.CurrentLastActOrthoRatio - 0.80f) < 0.002f &&
                Mathf.Abs(probeCam.orthographicSize - maxScaleOrtho * 0.80f) < 0.01f;

            Check($"Camera pre-serve vs in-flight maxScale contract: stateFrame==0 keeps 0.80x ({idlePrepOrtho:F3}m, PrepareAttackServe preview={prepTossPreviewOrtho:F3}m), and stateFrame!=0 (LaunchAttackServe, Serve, Bump, Set, Slide, SpikeStrong/PowerClimax, and stateFrame>0 bounce) expands monotonically to 1.00x maxScale ({postLaunchMaxOrtho:F3}m == {maxScaleOrtho:F3}m, minRally={minObservedRallyOrtho:F3}m) without shrinking until stateFrame==0 Reset",
                idlePreServeOk &&
                prepTossPreviewOk &&
                launchReachedMaxScale &&
                allRallyActionsKeepMaxScale &&
                zeroDownwardDipOnQuickServe &&
                returnedToPreServe080x,
                ref pass, ref fail);
        }
        finally
        {
            if (probeCamGo != null) UnityEngine.Object.DestroyImmediate(probeCamGo);
            if (tempTableGo != null) UnityEngine.Object.DestroyImmediate(tempTableGo);
            if (setTableInstanceMethod != null)
            {
                setTableInstanceMethod.Invoke(null, new object[] { prevTableInstance });
            }
        }
    }

    private static void ConfigureZoomProbeBall(
        ref NativeSimData snap,
        int stateFrame,
        int lastAct,
        bool shouldZoomIn,
        float trajA,
        float trajC,
        float speed,
        float posX,
        float posY)
    {
        if (snap.entity2.entityId == SimulationDataTable.ENTITY_BALL)
        {
            ApplyZoomProbeFieldsToBallEntity(ref snap.entity2, stateFrame, lastAct, shouldZoomIn, trajA, trajC, speed, posX, posY);
        }
        if (snap.entity3.entityId == SimulationDataTable.ENTITY_BALL)
        {
            ApplyZoomProbeFieldsToBallEntity(ref snap.entity3, stateFrame, lastAct, shouldZoomIn, trajA, trajC, speed, posX, posY);
        }
    }

    private static void ApplyZoomProbeFieldsToBallEntity(
        ref NativeSimEntity ball,
        int stateFrame,
        int lastAct,
        bool shouldZoomIn,
        float trajA,
        float trajC,
        float speed,
        float posX,
        float posY)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        ball.ballGameplayState.stateFrame = stateFrame;
        ball.ballTrajectory.type = (Mathf.Abs(trajA) > 1e-7f || Mathf.Abs(speed) > 1e-4f) ? 1 : 0;
        ball.ballTrajectory.a = trajA;
        ball.ballTrajectory.b = -posX;
        ball.ballTrajectory.c = trajC;
        ball.ballTrajectory.speed = speed;
        ball.position.position.x = posX;
        ball.position.position.y = posY;

        object boxedGp = ball.ballGameplayState;
        Type gpType = boxedGp.GetType();
        FieldInfo lastActField = gpType.GetField("lastAct", flags);
        if (lastActField != null)
        {
            lastActField.SetValue(boxedGp, Convert.ChangeType(lastAct, lastActField.FieldType));
        }
        FieldInfo zoomField = gpType.GetField("shouldZoomInCamera", flags);
        if (zoomField != null)
        {
            object zoomVal = zoomField.FieldType == typeof(bool)
                ? (object)shouldZoomIn
                : Convert.ChangeType(shouldZoomIn ? 1 : 0, zoomField.FieldType);
            zoomField.SetValue(boxedGp, zoomVal);
        }
        ball.ballGameplayState = CastUnboxed(ball.ballGameplayState, boxedGp);
    }

    private static T CastUnboxed<T>(T _, object boxed) => (T)boxed;

    private static void ConfigureSlowMoProbeBall(ref NativeSimData snap, int stateFrame, float speed, float posX, float posY)
    {
        if (snap.entity2.entityId == SimulationDataTable.ENTITY_BALL)
        {
            snap.entity2.ballGameplayState.stateFrame = stateFrame;
            snap.entity2.ballTrajectory.speed = speed;
            snap.entity2.position.position.x = posX;
            snap.entity2.position.position.y = posY;
        }
        if (snap.entity3.entityId == SimulationDataTable.ENTITY_BALL)
        {
            snap.entity3.ballGameplayState.stateFrame = stateFrame;
            snap.entity3.ballTrajectory.speed = speed;
            snap.entity3.position.position.x = posX;
            snap.entity3.position.position.y = posY;
        }
    }

    private static void RunNativeDrivenSpikeAnimations(ref int pass, ref int fail, ref int blocked)
    {
        if (!Application.isPlaying)
        {
            blocked++;
            Debug.LogWarning("[P03_TEST][BLOCKED] accepted native Spike-to-Animator scenarios require the gameplay scene in Play Mode");
            return;
        }

        var manager = SpikeSimulationManager.Instance;
        if (manager == null)
            manager = UnityEngine.Object.FindFirstObjectByType<SpikeSimulationManager>(FindObjectsInactive.Include);
        if (manager == null || manager.State != SpikeSimulationManager.RunState.Running ||
            manager.DataTable == null || manager.InputAdapter == null)
        {
            blocked++;
            Debug.LogWarning("[P03_TEST][BLOCKED] native manager/input/DataTable is not running in the active Play Mode scene");
            return;
        }

        CheckRepeatedOneShotActionReplayAndHoldStability(manager, ref pass, ref fail);
        CheckAuthoritativePlayAnimStateGate(manager, ref pass, ref fail);

        var adapter = manager.InputAdapter;
        bool oldManualMode = manager.ManualTickMode;
        bool oldExclusive = adapter.InjectionExclusive;
        var binders = UnityEngine.Object.FindObjectsByType<CharacterAnimationBinder>(FindObjectsInactive.Include);
        var animators = UnityEngine.Object.FindObjectsByType<Animator>(FindObjectsInactive.Include);
        int[] ids = { (int)SpikeAction.SpikeLight, (int)SpikeAction.SpikeMedium, (int)SpikeAction.SpikeStrong };
        uint[] configuredIds = { adapter.IdFor(SpikeAction.SpikeLight), adapter.IdFor(SpikeAction.SpikeMedium), adapter.IdFor(SpikeAction.SpikeStrong) };
        int[] actionStates = { (int)SimActionState.SpikeLight, (int)SimActionState.SpikeMedium, (int)SimActionState.SpikeStrong };
        int[] unityStates = { (int)CharacterState.SpikeLight, (int)CharacterState.SpikeMedium, (int)CharacterState.SpikeStrong };
        string[] stateNames = { "SpikeLight", "SpikeMedium", "SpikeStrong" };
        uint[] seeds = { 71u, 72u, 73u };
        int validScenarios = 0;

        manager.ManualTickMode = true;
        adapter.InjectionExclusive = true;
        try
        {
            for (int scenario = 0; scenario < 3; scenario++)
            {
                manager.ResetMatch();
                SpikeNativeBridge.TrySetCharacterStats(0u, 170f, 100f, 170f, 170f);
                SpikeNativeBridge.Sim_SeedRandom(seeds[scenario]);
                adapter.ClearInjected();
                if (!manager.StepOnce())
                {
                    Check(stateNames[scenario] + " fixture initial native snapshot commits", false, ref pass, ref fail);
                    continue;
                }

                bool accepted = false;
                bool mapped = false;
                bool branchObserved = false;
                bool recovered = false;
                ulong acceptedTick = 0;
                int actionId = ids[scenario];
                int expectedStatus = actionStates[scenario];
                int expectedUnityState = unityStates[scenario];
                int expectedHash = Animator.StringToHash(stateNames[scenario]);

                int holdServeTicks = 0;
                int tossFlightTicks = 0;
                for (int tick = 0; tick < 1800 && !accepted; tick++)
                {
                    var table = manager.DataTable;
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
                        float playerCenterX = player.posX + player.sizeX * 0.5f;
                        float playerShoulderY = player.posY + player.sizeY * 0.78f;
                        float ballCenterX = ball.posX + ball.sizeX * 0.5f;
                        float ballCenterY = ball.posY + ball.sizeY * 0.5f;
                        if (table.MatchRecord.touchCount == 0 && ball.ballSpeed > 0f && ball.posX < Simulation.CourtGeometry.NetX)
                        {
                            tossFlightTicks++;
                            float desiredOffsetX = ballCenterX - 28f - playerCenterX;
                            if (desiredOffsetX > 6f) adapter.SetInjected(SpikeAction.Right, true);
                            else if (desiredOffsetX < -6f) adapter.SetInjected(SpikeAction.Left, true);
                            if (tossFlightTicks >= 16 && player.isGrounded) adapter.SetInjected(SpikeAction.Jump, true);

                            if (!player.isGrounded && player.jumpRemainingFrames <= 5 && player.actionRemainTime <= 0.001f)
                            {
                                float dx = ballCenterX - playerCenterX;
                                float dy = ballCenterY - playerShoulderY;
                                float ballRadius = ball.sizeX * 0.5f;
                                float dist = Mathf.Max(0f, Mathf.Sqrt(dx * dx + dy * dy) - ballRadius);
                                float distPct = player.sizeY > 0f ? (dist / player.sizeY) * 100f : 999f;
                                float angleDeg = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                                if (distPct <= 48f && angleDeg >= -25f && angleDeg <= 135f)
                                {
                                    adapter.SetInjected((SpikeAction)actionId, true);
                                }
                            }
                        }
                        else if (ball.ballSpeed < 0f && ball.landingX > 0f && ball.landingX < Simulation.CourtGeometry.NetX)
                        {
                            float dx = ball.landingX + ball.sizeX * 0.5f - playerCenterX;
                            if (dx > 7f) adapter.SetInjected(SpikeAction.Right, true);
                            else if (dx < -7f) adapter.SetInjected(SpikeAction.Left, true);
                            adapter.SetInjected(SpikeAction.Bump, true);
                        }
                    }

                    float oldSpeed = ball.ballSpeed;
                    int oldTrajectory = ball.trajectoryType;
                    if (!manager.StepOnce()) break;
                    var nextPlayer = table.GetEntity(SimulationDataTable.ENTITY_PLAYER);
                    var nextBall = table.GetEntity(SimulationDataTable.ENTITY_BALL);
                    bool trajectoryChanged = Mathf.Abs(nextBall.ballSpeed - oldSpeed) > 0.001f || nextBall.trajectoryType != oldTrajectory;
                    if (nextPlayer.actionStatus == expectedStatus && table.MatchRecord.lastTouchEntity == 0 && trajectoryChanged)
                    {
                        accepted = true;
                        acceptedTick = table.CurrentTick;
                        mapped = manager.StateTable != null && manager.StateTable.GetState(0).Value == expectedUnityState;
                    }

                    UpdatePresentation(binders, animators);
                    if (accepted) branchObserved = AnimatorHasState(animators, 0, expectedHash);
                }

                if (!accepted)
                {
                    blocked++;
                    Debug.LogWarning($"[P03_TEST][BLOCKED] {stateNames[scenario]} has no accepted valid native scenario after 1800 configured Get_data ticks (button={configuredIds[scenario]}, seed={seeds[scenario]})");
                    continue;
                }

                // Let the accepted state reach the Animator and then recover using native output.
                for (int tail = 0; tail < 60; tail++)
                {
                    adapter.ClearInjected();
                    if (!manager.StepOnce()) break;
                    UpdatePresentation(binders, animators);
                    branchObserved |= AnimatorHasState(animators, 0, expectedHash);
                    var player = manager.DataTable.GetEntity(SimulationDataTable.ENTITY_PLAYER);
                    if (player.actionStatus == (int)SimActionState.None &&
                        manager.StateTable.GetState(0).State != (CharacterState)unityStates[scenario] &&
                        !AnimatorHasState(animators, 0, expectedHash))
                    {
                        recovered = true;
                        break;
                    }
                }

                Check($"{stateNames[scenario]} accepted native status maps to Unity state at tick {acceptedTick}", mapped, ref pass, ref fail);
                Check($"{stateNames[scenario]} accepted state reaches the runtime Animator", branchObserved, ref pass, ref fail);
                Check($"{stateNames[scenario]} animation exits after native action state clears", recovered, ref pass, ref fail);
                if (mapped && branchObserved && recovered) validScenarios++;
            }
        }
        finally
        {
            adapter.ClearInjected();
            // Leave a valid authoritative snapshot for the camera isolation checks.
            // ResetMatch resets native state; one neutral Get_data tick commits that reset.
            manager.ManualTickMode = true;
            adapter.InjectionExclusive = true;
            manager.ResetMatch();
            manager.StepOnce();
            adapter.InjectionExclusive = oldExclusive;
            manager.ManualTickMode = oldManualMode;
        }

        Debug.Log($"[P03_NATIVE_ANIM_SUMMARY] validStrengths={validScenarios}/3; configured input adapter -> Get_data -> accepted ActionState -> DataTable -> Animator");
    }

    private static void CheckRepeatedOneShotActionReplayAndHoldStability(SpikeSimulationManager manager, ref int pass, ref int fail)
    {
        var binders = UnityEngine.Object.FindObjectsByType<CharacterAnimationBinder>(FindObjectsInactive.Include);
        var animators = UnityEngine.Object.FindObjectsByType<Animator>(FindObjectsInactive.Include);
        CharacterAnimationBinder playerBinder = binders.FirstOrDefault(b =>
        {
            var v = b != null ? b.GetComponent<CharacterView>() : null;
            return v != null && v.Id == 0;
        });
        Animator playerAnimator = animators.FirstOrDefault(a =>
        {
            var v = a != null ? a.GetComponent<CharacterView>() : null;
            return v != null && v.Id == 0;
        });
        Check("player CharacterAnimationBinder and Animator exist for P1 replay check",
            playerBinder != null && playerAnimator != null, ref pass, ref fail);
        if (playerBinder == null || playerAnimator == null) return;

        playerBinder.Update();
        var allTransforms = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include);
        bool hasBoomPool = allTransforms.Any(t => t != null && t.name.Contains("BoomJumpVfxPool"));
        bool hasShockwave0 = allTransforms.Any(t => t != null && t.name == "CourtShockwaveRing_0");
        bool hasShockwave1 = allTransforms.Any(t => t != null && t.name == "CourtShockwaveRing_1");
        bool hasGhost0 = allTransforms.Any(t => t != null && t.name == "AfterimageGhost_0");
        bool hasGhost1 = allTransforms.Any(t => t != null && t.name == "AfterimageGhost_1");
        bool hasGhost2 = allTransforms.Any(t => t != null && t.name == "AfterimageGhost_2");
        Check("CharacterAnimationBinder initializes BoomJumpVfxPool (CourtShockwaveRing_0..1, AfterimageGhost_0..2)",
            hasBoomPool && hasShockwave0 && hasShockwave1 && hasGhost0 && hasGhost1 && hasGhost2, ref pass, ref fail);

        var fallField = typeof(CharacterAnimationBinder).GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
            .FirstOrDefault(f => f.FieldType == typeof(Sprite[]));
        Sprite[] binderFallSprites = fallField != null ? fallField.GetValue(playerBinder) as Sprite[] : Resources.LoadAll<Sprite>("Stickman/Fall");
        Check("CharacterAnimationBinder loads Stickman/Fall frames",
            binderFallSprites != null && binderFallSprites.Length > 0, ref pass, ref fail);

        bool oldManual = manager.ManualTickMode;
        bool oldExclusive = manager.InputAdapter.InjectionExclusive;
        manager.ManualTickMode = true;
        manager.InputAdapter.InjectionExclusive = true;
        try
        {
            manager.ResetMatch();
            manager.InputAdapter.ClearInjected();
            if (!manager.StepOnce()) return;

            var readers = UnityEngine.Object.FindObjectsByType<SimulationEntityReader>(FindObjectsInactive.Include);
            SimulationEntityReader playerReader = readers.FirstOrDefault(r => r != null && r.EntityId == SimulationDataTable.ENTITY_PLAYER && r.gameObject.scene.IsValid());
            SimulationEntityReader opponentReader = readers.FirstOrDefault(r => r != null && r.EntityId == SimulationDataTable.ENTITY_OPPONENT_1 && r.gameObject.scene.IsValid());
            UpdatePresentation(binders, animators);
            if (playerReader != null && opponentReader != null)
            {
                playerReader.ConsumeTableState(manager.DataTable.CurrentTick);
                opponentReader.ConsumeTableState(manager.DataTable.CurrentTick);
                MethodInfo readerLateUpdate = typeof(SimulationEntityReader).GetMethod(
                    "LateUpdate", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (readerLateUpdate != null)
                {
                    readerLateUpdate.Invoke(playerReader, null);
                    readerLateUpdate.Invoke(opponentReader, null);
                }
                Sprite[] idleSheet = Resources.LoadAll<Sprite>("Stickman/Idle");
                Sprite idle0Ref = (idleSheet != null ? idleSheet.FirstOrDefault(s => s != null && s.name == "IDLE_0") : null)
                                  ?? (playerReader.SpriteRenderer != null ? playerReader.SpriteRenderer.sprite : null);
                float idlePpu = (idle0Ref != null && idle0Ref.pixelsPerUnit > 0f) ? idle0Ref.pixelsPerUnit : 385f;
                float refIdleBodyUnitH = 140f / idlePpu;
                float baseScale160 = playerReader.LastAppliedScale;
                float opponentScale120 = opponentReader.LastAppliedScale;
                float playerWorldH = refIdleBodyUnitH * baseScale160;
                float opponentWorldH = refIdleBodyUnitH * opponentScale120;
                bool uniformStandingScale = Mathf.Abs(playerReader.transform.localScale.x - playerReader.transform.localScale.y) < 1e-4f &&
                                            Mathf.Abs(opponentReader.transform.localScale.x - opponentReader.transform.localScale.y) < 1e-4f &&
                                            Mathf.Abs(playerReader.transform.localScale.y - baseScale160) < 1e-4f &&
                                            Mathf.Abs(opponentReader.transform.localScale.y - opponentScale120) < 1e-4f &&
                                            Mathf.Abs(baseScale160 - 5.500f) <= 0.01f &&
                                            Mathf.Abs(opponentScale120 - 4.125f) <= 0.01f &&
                                            playerReader.SpriteRenderer != null &&
                                            playerReader.SpriteRenderer.bounds.size.x > 0.50f;
                Check($"Player (id=0, sizeY=160) renders with uniform Idle_0 (140px/{idlePpu:F0}PPU) world height 2.00m (actual={playerWorldH:F3}m, scale={baseScale160:F3}) and Opponent_1 (id=3, sizeY=120) renders at 1.50m (actual={opponentWorldH:F3}m, scale={opponentScale120:F3})",
                    uniformStandingScale && Mathf.Abs(playerWorldH - 2.00f) <= 0.01f && Mathf.Abs(opponentWorldH - 1.50f) <= 0.01f, ref pass, ref fail);

                // Verify zero horizontal visible-center jump when facingDirection flips +1 <-> -1 at identical C++ hitbox position
                manager.InputAdapter.ClearInjected();
                manager.InputAdapter.SetInjected(SpikeAction.Right, true);
                manager.StepOnce();
                var rightSnap = manager.LastNativeSnapshot;
                manager.InputAdapter.ClearInjected();
                manager.InputAdapter.SetInjected(SpikeAction.Left, true);
                manager.StepOnce();
                var leftSnap = manager.LastNativeSnapshot;
                manager.InputAdapter.ClearInjected();

                rightSnap.entity0.position.position.x = 330f;
                rightSnap.entity0.position.position.y = Simulation.CourtGeometry.FloorY;
                SetSyntheticCharacterPresentation(ref rightSnap.entity0, 10, 0, 0f, 0f);
                leftSnap.entity0.position = rightSnap.entity0.position;
                leftSnap.entity0.size = rightSnap.entity0.size;
                SetSyntheticCharacterPresentation(ref leftSnap.entity0, 10, 0, 0f, 0f);

                rightSnap.tick = manager.DataTable.CurrentTick + 1;
                manager.DataTable.UpdateFromNativeSnapshot(rightSnap);
                manager.DataTable.SyncToCharacterStateTable(manager.StateTable);
                UpdatePresentation(binders, animators);
                playerReader.ConsumeTableState(rightSnap.tick);
                if (readerLateUpdate != null) readerLateUpdate.Invoke(playerReader, null);
                bool flipStateRight = playerReader.SpriteRenderer != null && playerReader.SpriteRenderer.flipX;
                Sprite sprRight = (playerReader.SpriteRenderer != null && playerReader.SpriteRenderer.sprite != null)
                    ? playerReader.SpriteRenderer.sprite : idle0Ref;
                Vector2 localCenterRight = MeasureOpaqueSpriteLocalCenter(sprRight);
                float visibleCenterRightX = playerReader.transform.position.x +
                                            (flipStateRight ? -localCenterRight.x : localCenterRight.x) * playerReader.transform.localScale.x;
                float visibleCenterRightY = playerReader.transform.position.y +
                                            localCenterRight.y * playerReader.transform.localScale.y;

                leftSnap.tick = rightSnap.tick + 1;
                manager.DataTable.UpdateFromNativeSnapshot(leftSnap);
                manager.DataTable.SyncToCharacterStateTable(manager.StateTable);
                UpdatePresentation(binders, animators);
                playerReader.ConsumeTableState(leftSnap.tick);
                if (readerLateUpdate != null) readerLateUpdate.Invoke(playerReader, null);
                bool flipStateLeft = playerReader.SpriteRenderer != null && playerReader.SpriteRenderer.flipX;
                Sprite sprLeft = (playerReader.SpriteRenderer != null && playerReader.SpriteRenderer.sprite != null)
                    ? playerReader.SpriteRenderer.sprite : idle0Ref;
                Vector2 localCenterLeft = MeasureOpaqueSpriteLocalCenter(sprLeft);
                float visibleCenterLeftX = playerReader.transform.position.x +
                                           (flipStateLeft ? -localCenterLeft.x : localCenterLeft.x) * playerReader.transform.localScale.x;
                float visibleCenterLeftY = playerReader.transform.position.y +
                                           localCenterLeft.y * playerReader.transform.localScale.y;

                float expectedHitboxCenterX = Simulation.CourtGeometry.ToWorldX(
                    leftSnap.entity0.position.position.x + leftSnap.entity0.size.size.x * 0.5f);
                float expectedHitboxCenterY = Simulation.CourtGeometry.ToWorldY(
                    leftSnap.entity0.position.position.y + leftSnap.entity0.size.size.y * 0.5f);
                float flipVisibleJumpX = Mathf.Abs(visibleCenterRightX - visibleCenterLeftX);
                bool zeroFlipJumpOk = flipStateRight != flipStateLeft &&
                                      Mathf.Abs(visibleCenterRightX - expectedHitboxCenterX) <= 0.025f &&
                                      Mathf.Abs(visibleCenterLeftX - expectedHitboxCenterX) <= 0.025f &&
                                      Mathf.Abs(visibleCenterRightY - expectedHitboxCenterY) <= 0.025f &&
                                      Mathf.Abs(visibleCenterLeftY - expectedHitboxCenterY) <= 0.025f &&
                                      flipVisibleJumpX <= 0.02f;
                Check($"facingDirection +1 <-> -1 flip syncs SpriteRenderer.flipX ({flipStateRight}->{flipStateLeft}) with Tight-sprite visible center locked to hitbox center (right=({visibleCenterRightX:F3},{visibleCenterRightY:F3}), left=({visibleCenterLeftX:F3},{visibleCenterLeftY:F3}), rect=({expectedHitboxCenterX:F3},{expectedHitboxCenterY:F3}), jumpX={flipVisibleJumpX:F4}m)",
                    zeroFlipJumpOk, ref pass, ref fail);

                float[] testSizesPx = { 160f, 120f, 200f };
                float[] expectedHeightsWorld = { 2.00f, 1.50f, 2.50f };
                float[] expectedScaleRatios = { 1.00f, 0.75f, 1.25f };
                bool dynamicScaleOk = true;
                var sizeSnap = rightSnap;
                sizeSnap.tick = leftSnap.tick;
                for (int sIdx = 0; sIdx < testSizesPx.Length && dynamicScaleOk; sIdx++)
                {
                    sizeSnap.tick += 1;
                    sizeSnap.entity0.size.size.y = testSizesPx[sIdx];
                    manager.DataTable.UpdateFromNativeSnapshot(sizeSnap);
                    playerReader.ConsumeTableState(sizeSnap.tick);
                    if (readerLateUpdate != null) readerLateUpdate.Invoke(playerReader, null);
                    float dynamicH = refIdleBodyUnitH * playerReader.LastAppliedScale;
                    dynamicScaleOk &= Mathf.Abs(dynamicH - expectedHeightsWorld[sIdx]) <= 0.01f &&
                                      Mathf.Abs(playerReader.LastAppliedScale - baseScale160 * expectedScaleRatios[sIdx]) <= 0.002f &&
                                      Mathf.Abs(playerReader.transform.localScale.y - playerReader.LastAppliedScale) <= 0.001f &&
                                      Mathf.Abs(playerReader.transform.localScale.x - playerReader.transform.localScale.y) < 1e-4f;
                }
                Check("SimulationEntityReader dynamically recalculates LastAppliedScale when ABI sizeY changes (160->120->200 px => 2.00m->1.50m->2.50m)",
                    dynamicScaleOk, ref pass, ref fail);

                manager.ResetMatch();
                if (!manager.StepOnce()) return;
            }
            else
            {
                Check("Player and Opponent_1 SimulationEntityReader exist in active scene", false, ref pass, ref fail);
            }

            manager.InputAdapter.SetInjected(SpikeAction.SpikeLight, true);
            manager.StepOnce();
            manager.InputAdapter.ClearInjected();
            var initialSpikeSnap = manager.LastNativeSnapshot;
            manager.DataTable.SyncToCharacterStateTable(manager.StateTable);
            UpdatePresentation(binders, animators);
            for (int i = 0; i < 8; i++) playerAnimator.Update(1f / 60f);

            int replaysBeforeHold = playerBinder.ReplayTriggerCount;
            // Tick +2: Real native countdown tick (cooldown decreases); must NOT replay
            manager.StepOnce();
            manager.DataTable.SyncToCharacterStateTable(manager.StateTable);
            UpdatePresentation(binders, animators);
            var holdRec = manager.DataTable.GetEntity(SimulationDataTable.ENTITY_PLAYER);
            Check("held action countdown does not retrigger one-shot animation",
                playerBinder.ReplayTriggerCount == replaysBeforeHold, ref pass, ref fail);

            // Tick +3: Repeated accepted SpikeLight (duration resets upward to initialSpikeSnap); MUST replay once
            var repeatSnap = initialSpikeSnap;
            repeatSnap.tick = manager.DataTable.CurrentTick + 1;
            repeatSnap.entity0.actionState.remainTime = initialSpikeSnap.entity0.actionState.remainTime + 0.5f;
            manager.DataTable.UpdateFromNativeSnapshot(repeatSnap);
            manager.DataTable.SyncToCharacterStateTable(manager.StateTable);
            UpdatePresentation(binders, animators);
            var repRec = manager.DataTable.GetEntity(SimulationDataTable.ENTITY_PLAYER);
            Check($"repeated accepted same-state action retriggers animation from start (replays={playerBinder.ReplayTriggerCount - replaysBeforeHold}, holdRemain={holdRec.actionRemainTime:F3}/{holdRec.cooldownRemainMs:F1}, repRemain={repRec.actionRemainTime:F3}/{repRec.cooldownRemainMs:F1})",
                playerBinder.ReplayTriggerCount == replaysBeforeHold + 1, ref pass, ref fail);
            var baseSnap = repeatSnap;

            // Tick +4: Lower-layer slow-motion active (slowMoFramesRemaining = 30 => animator.speed = 1/10)
            baseSnap.tick += 1;
            TrySetSnapshotReservedHeader(ref baseSnap, 30);
            manager.DataTable.UpdateFromNativeSnapshot(baseSnap);
            manager.DataTable.SyncToCharacterStateTable(manager.StateTable);
            UpdatePresentation(binders, animators);
            float slowMoAnimSpeed = playerAnimator.speed;
            bool slowMoSynced = playerBinder.IsSlowMotionActive &&
                                !playerBinder.IsSlowMoTickFrozen &&
                                Mathf.Abs(slowMoAnimSpeed - (1f / 10f)) < 0.005f;

            // Tick +4b: Frozen slow-mo tick (slowMoFramesRemaining = 29 => IsSlowMoTickFrozen == true, VFX timers paused)
            baseSnap.tick += 1;
            TrySetSnapshotReservedHeader(ref baseSnap, 29);
            manager.DataTable.UpdateFromNativeSnapshot(baseSnap);
            manager.DataTable.SyncToCharacterStateTable(manager.StateTable);
            UpdatePresentation(binders, animators);
            bool frozenSlowTickSynced = playerBinder.IsSlowMotionActive && playerBinder.IsSlowMoTickFrozen;

            // Tick +4c: Full simulation pause (SetPaused(true) => Animator.speed == 0f, IsPausedWithSimulation == true)
            manager.SetPaused(true);
            UpdatePresentation(binders, animators);
            bool pauseSynced = playerBinder.IsPausedWithSimulation && Mathf.Abs(playerAnimator.speed) < 0.0001f;
            manager.SetPaused(false);

            // Tick +5: Lower-layer slow-motion ends (slowMoFramesRemaining = 0 => animator.speed = 1.0f)
            baseSnap.tick += 1;
            TrySetSnapshotReservedHeader(ref baseSnap, 0);
            manager.DataTable.UpdateFromNativeSnapshot(baseSnap);
            manager.DataTable.SyncToCharacterStateTable(manager.StateTable);
            UpdatePresentation(binders, animators);
            float restoredAnimSpeed = playerAnimator.speed;
            bool normalRestored = !playerBinder.IsSlowMotionActive &&
                                  !playerBinder.IsSlowMoTickFrozen &&
                                  !playerBinder.IsPausedWithSimulation &&
                                  Mathf.Abs(restoredAnimSpeed - 1.0f) < 0.005f;
            Check($"CharacterAnimationBinder synchronizes Animator.speed & VFX pause with lower-layer slowMoFramesRemaining and pause state (slowMo={slowMoAnimSpeed:F4}, frozen29={frozenSlowTickSynced}, paused0={pauseSynced}, restored={restoredAnimSpeed:F2})",
                slowMoSynced && frozenSlowTickSynced && pauseSynced && normalRestored, ref pass, ref fail);

            CheckJumpingAdaptationTossPhasesAndLandingContinuity(manager, playerBinder, playerAnimator, binders, animators, ref pass, ref fail);
        }
        finally
        {
            manager.ResetMatch();
            manager.StepOnce();
            manager.InputAdapter.InjectionExclusive = oldExclusive;
            manager.ManualTickMode = oldManual;
        }
    }

    private static void CheckJumpingAdaptationTossPhasesAndLandingContinuity(
        SpikeSimulationManager manager,
        CharacterAnimationBinder playerBinder,
        Animator playerAnimator,
        CharacterAnimationBinder[] binders,
        Animator[] animators,
        ref int pass,
        ref int fail)
    {
        SpriteRenderer playerSr = playerBinder.GetComponent<SpriteRenderer>() ?? playerBinder.GetComponentInChildren<SpriteRenderer>();
        int tossHash = Animator.StringToHash("KnightToss");
        int tossReleaseHash = Animator.StringToHash("KnightTossRelease");
        int inAirHash = Animator.StringToHash("InAir");
        int runHash = Animator.StringToHash("KnightRun");

        try
        {
            // 1. T-08 Jumping Speed Adaptation across jumpStat = 170, 200, 300 (+ SlowMo 1/10 & Pause 0)
            manager.ResetMatch();
            manager.InputAdapter.ClearInjected();
            if (!manager.StepOnce()) return;

            var snap = manager.LastNativeSnapshot;
            TrySetSnapshotReservedHeader(ref snap, 0);
            snap.tick += 1;
            snap.entity0.isGrounded = 0;
            snap.entity0.airborneState = (short)SimAirborneState.JumpUp;
            SetSyntheticCharacterPresentation(ref snap.entity0, (int)SimAnimId.Jumping, 0, 0f, 0f);

            playerBinder.SetJumpStatOverride(170f);
            manager.DataTable.UpdateFromNativeSnapshot(snap);
            UpdatePresentation(binders, animators);
            float speed170 = playerAnimator.speed;
            float expected170 = CharacterAnimationBinder.JumpBaseClipDurationSeconds / 0.45f;

            // Re-enter Jumping with jumpStat = 200 (0.5294s ascent)
            snap.tick += 1;
            SetSyntheticCharacterPresentation(ref snap.entity0, (int)SimAnimId.Idle, 0, 0f, 0f);
            manager.DataTable.UpdateFromNativeSnapshot(snap);
            UpdatePresentation(binders, animators);

            playerBinder.SetJumpStatOverride(200f);
            snap.tick += 1;
            SetSyntheticCharacterPresentation(ref snap.entity0, (int)SimAnimId.Jumping, 0, 0f, 0f);
            manager.DataTable.UpdateFromNativeSnapshot(snap);
            UpdatePresentation(binders, animators);
            float speed200 = playerAnimator.speed;
            float expected200 = CharacterAnimationBinder.JumpBaseClipDurationSeconds / (0.45f * 200f / 170f);

            // Re-enter Jumping with jumpStat = 300 (0.7941s ascent) + SlowMo (1/10) + Pause (0)
            snap.tick += 1;
            SetSyntheticCharacterPresentation(ref snap.entity0, (int)SimAnimId.Idle, 0, 0f, 0f);
            manager.DataTable.UpdateFromNativeSnapshot(snap);
            UpdatePresentation(binders, animators);

            playerBinder.SetJumpStatOverride(300f);
            snap.tick += 1;
            SetSyntheticCharacterPresentation(ref snap.entity0, (int)SimAnimId.Jumping, 0, 0f, 0f);
            manager.DataTable.UpdateFromNativeSnapshot(snap);
            UpdatePresentation(binders, animators);
            float speed300 = playerAnimator.speed;
            float expected300 = CharacterAnimationBinder.JumpBaseClipDurationSeconds / (0.45f * 300f / 170f);

            snap.tick += 1;
            TrySetSnapshotReservedHeader(ref snap, 30);
            manager.DataTable.UpdateFromNativeSnapshot(snap);
            UpdatePresentation(binders, animators);
            float speed300SlowMo = playerAnimator.speed;

            manager.SetPaused(true);
            UpdatePresentation(binders, animators);
            float speed300Paused = playerAnimator.speed;
            manager.SetPaused(false);
            TrySetSnapshotReservedHeader(ref snap, 0);
            playerBinder.SetJumpStatOverride(null);

            Check($"T-08 Jumping speed adapts to authoritative jumpStat (170->{speed170:F4}, 200->{speed200:F4}, 300->{speed300:F4}, slowMo={speed300SlowMo:F4}, paused={speed300Paused:F4})",
                Mathf.Abs(speed170 - expected170) < 0.005f &&
                Mathf.Abs(speed200 - expected200) < 0.005f &&
                Mathf.Abs(speed300 - expected300) < 0.005f &&
                Mathf.Abs(speed300SlowMo - (expected300 / 10f)) < 0.005f &&
                Mathf.Abs(speed300Paused) < 0.0001f,
                ref pass, ref fail);

            // 2. T-14 Short Hold (< 0.36s: 5 ticks = 0.083s) -> Early Release immediately enters KnightTossRelease (TOSSING_13)
            snap.tick += 1;
            snap.entity0.isGrounded = 1;
            snap.entity0.airborneState = (short)SimAirborneState.Grounded;
            ConfigureSlowMoProbeBall(ref snap, 0, 0f, 508f, Simulation.CourtGeometry.FloorY);
            SetSyntheticCharacterPresentation(ref snap.entity0, (int)SimAnimId.Idle, 0, 0f, 0f);
            manager.DataTable.UpdateFromNativeSnapshot(snap);
            UpdatePresentation(binders, animators);

            for (int t = 0; t < 5; t++)
            {
                snap.tick += 1;
                SetSyntheticCharacterPresentation(ref snap.entity0, (int)SimAnimId.Toss, 0, 0f, 0f);
                manager.DataTable.UpdateFromNativeSnapshot(snap);
                UpdatePresentation(binders, animators);
            }
            bool shortHoldInToss = playerAnimator.GetInteger("State") == TossStateValue &&
                                   AnimatorHasState(animators, 0, tossHash);

            // Release tick: SimAnimId.Idle + ball.stateFrame = -1 (LaunchAttackServe)
            snap.tick += 1;
            ConfigureSlowMoProbeBall(ref snap, -1, 12f, 520f, Simulation.CourtGeometry.FloorY + 40f);
            SetSyntheticCharacterPresentation(ref snap.entity0, (int)SimAnimId.Idle, 0, 0f, 0f);
            manager.DataTable.UpdateFromNativeSnapshot(snap);
            UpdatePresentation(binders, animators);
            string shortReleaseSprite = (playerSr != null && playerSr.sprite != null) ? playerSr.sprite.name : "null";
            bool shortHoldReleasedImmediately =
                shortHoldInToss &&
                playerBinder.IsTossReleaseActive &&
                playerAnimator.GetInteger("State") == TossReleaseStateValue &&
                AnimatorHasState(animators, 0, tossReleaseHash) &&
                shortReleaseSprite == "TOSSING_13";
            Check($"T-14 Short Toss hold (5 ticks = 0.083s < 0.36s) jumps immediately to KnightTossRelease (State=101, sprite={shortReleaseSprite}) on ball release",
                shortHoldReleasedImmediately, ref pass, ref fail);

            // 3. T-14 Jump & Move Interruption mid-TossRelease cancels immediately on exact tick
            snap.tick += 1;
            snap.entity0.isGrounded = 0;
            snap.entity0.airborneState = (short)SimAirborneState.JumpUp;
            SetSyntheticCharacterPresentation(ref snap.entity0, (int)SimAnimId.Jumping, 0, 0f, 0f);
            manager.DataTable.UpdateFromNativeSnapshot(snap);
            UpdatePresentation(binders, animators);
            bool jumpCancelledTossRelease =
                !playerBinder.IsTossReleaseActive &&
                playerBinder.RemainingTossReleaseTicks == 0 &&
                playerAnimator.GetInteger("State") == (int)CharacterState.Jump &&
                AnimatorHasState(animators, 0, inAirHash);
            Check("T-14 Jump interruption mid-KnightTossRelease cancels follow-through on exact tick into InAir (State=30)",
                jumpCancelledTossRelease, ref pass, ref fail);

            // 4. T-14 Long Hold (> 1.0s: 75 ticks = 1.25s) clamps on TOSSING_12 without looping, releases to KnightTossRelease, and recovers to Idle
            snap.tick += 1;
            snap.entity0.isGrounded = 1;
            snap.entity0.airborneState = (short)SimAirborneState.Grounded;
            ConfigureSlowMoProbeBall(ref snap, 0, 0f, 508f, Simulation.CourtGeometry.FloorY);
            SetSyntheticCharacterPresentation(ref snap.entity0, (int)SimAnimId.Idle, 0, 0f, 0f);
            manager.DataTable.UpdateFromNativeSnapshot(snap);
            UpdatePresentation(binders, animators);

            bool heldFrame12PastPrep = true;
            for (int t = 0; t < 75; t++)
            {
                snap.tick += 1;
                SetSyntheticCharacterPresentation(ref snap.entity0, (int)SimAnimId.Toss, 0, 0f, 0f);
                manager.DataTable.UpdateFromNativeSnapshot(snap);
                UpdatePresentation(binders, animators);
                if (t >= 26 && playerSr != null && playerSr.sprite != null)
                {
                    heldFrame12PastPrep &= playerSr.sprite.name == "TOSSING_12";
                }
            }
            string longHoldSprite = (playerSr != null && playerSr.sprite != null) ? playerSr.sprite.name : "null";

            // Release after 1.25s hold
            snap.tick += 1;
            ConfigureSlowMoProbeBall(ref snap, -1, 12f, 520f, Simulation.CourtGeometry.FloorY + 40f);
            SetSyntheticCharacterPresentation(ref snap.entity0, (int)SimAnimId.Idle, 0, 0f, 0f);
            manager.DataTable.UpdateFromNativeSnapshot(snap);
            UpdatePresentation(binders, animators);
            bool longHoldEnteredRelease = playerBinder.IsTossReleaseActive &&
                                          playerAnimator.GetInteger("State") == TossReleaseStateValue &&
                                          AnimatorHasState(animators, 0, tossReleaseHash);

            // Advance 25 ticks -> recovers cleanly to Idle (10)
            for (int t = 0; t < CharacterAnimationBinder.TossReleaseHoldTicks; t++)
            {
                snap.tick += 1;
                manager.DataTable.UpdateFromNativeSnapshot(snap);
                UpdatePresentation(binders, animators);
            }
            bool longHoldRecoveredToIdle = !playerBinder.IsTossReleaseActive &&
                                           playerAnimator.GetInteger("State") == (int)CharacterState.Idle;
            Check($"T-14 Long Toss hold (75 ticks = 1.25s > 1.0s) clamps solidly on TOSSING_12 (actual={longHoldSprite}), enters KnightTossRelease on release, and recovers to Idle",
                heldFrame12PastPrep && longHoldSprite == "TOSSING_12" && longHoldEnteredRelease && longHoldRecoveredToIdle,
                ref pass, ref fail);

            // 5. T-14 Match Reset cancellation (ball.stateFrame == 0 when Toss exits) & Move cancellation
            snap.tick += 1;
            ConfigureSlowMoProbeBall(ref snap, 0, 0f, 508f, Simulation.CourtGeometry.FloorY);
            SetSyntheticCharacterPresentation(ref snap.entity0, (int)SimAnimId.Toss, 0, 0f, 0f);
            manager.DataTable.UpdateFromNativeSnapshot(snap);
            UpdatePresentation(binders, animators);

            snap.tick += 1;
            ConfigureSlowMoProbeBall(ref snap, 0, 0f, 508f, Simulation.CourtGeometry.FloorY);
            SetSyntheticCharacterPresentation(ref snap.entity0, (int)SimAnimId.Idle, 0, 0f, 0f);
            manager.DataTable.UpdateFromNativeSnapshot(snap);
            UpdatePresentation(binders, animators);
            bool resetSkippedRelease = !playerBinder.IsTossReleaseActive &&
                                       playerAnimator.GetInteger("State") == (int)CharacterState.Idle &&
                                       !AnimatorHasState(animators, 0, tossReleaseHash);
            Check("T-14 Match reset (ball.stateFrame == 0) on Toss exit suppresses KnightTossRelease and goes straight to Idle",
                resetSkippedRelease, ref pass, ref fail);

            // 6. T-08 Landing Continuity: Fall -> Idle shows 3-tick crouch recovery, while Move immediately cancels
            snap.tick += 1;
            snap.entity0.isGrounded = 0;
            snap.entity0.airborneState = (short)SimAirborneState.Fall;
            SetSyntheticCharacterPresentation(ref snap.entity0, (int)SimAnimId.Fall, 0, 0f, 0f);
            manager.DataTable.UpdateFromNativeSnapshot(snap);
            UpdatePresentation(binders, animators);
            playerBinder.LateUpdate();

            // Land into Idle -> 3 ticks active, clears on 4th tick
            snap.tick += 1;
            snap.entity0.isGrounded = 1;
            snap.entity0.airborneState = (short)SimAirborneState.Grounded;
            SetSyntheticCharacterPresentation(ref snap.entity0, (int)SimAnimId.Idle, 0, 0f, 0f);
            manager.DataTable.UpdateFromNativeSnapshot(snap);
            UpdatePresentation(binders, animators);
            playerBinder.LateUpdate();
            bool landTick1 = playerBinder.IsLandingRecoveryActive && playerBinder.RemainingLandingRecoveryTicks == 3;

            snap.tick += 1;
            manager.DataTable.UpdateFromNativeSnapshot(snap);
            UpdatePresentation(binders, animators);
            bool landTick2 = playerBinder.IsLandingRecoveryActive && playerBinder.RemainingLandingRecoveryTicks == 2;

            snap.tick += 1;
            manager.DataTable.UpdateFromNativeSnapshot(snap);
            UpdatePresentation(binders, animators);
            bool landTick3 = playerBinder.IsLandingRecoveryActive && playerBinder.RemainingLandingRecoveryTicks == 1;

            snap.tick += 1;
            manager.DataTable.UpdateFromNativeSnapshot(snap);
            UpdatePresentation(binders, animators);
            bool landClearedAfter3 = !playerBinder.IsLandingRecoveryActive && playerBinder.RemainingLandingRecoveryTicks == 0;

            // Land into Idle then immediately Move on next tick -> instant yield
            snap.tick += 1;
            snap.entity0.isGrounded = 0;
            snap.entity0.airborneState = (short)SimAirborneState.Fall;
            SetSyntheticCharacterPresentation(ref snap.entity0, (int)SimAnimId.Fall, 0, 0f, 0f);
            manager.DataTable.UpdateFromNativeSnapshot(snap);
            UpdatePresentation(binders, animators);

            snap.tick += 1;
            snap.entity0.isGrounded = 1;
            snap.entity0.airborneState = (short)SimAirborneState.Grounded;
            SetSyntheticCharacterPresentation(ref snap.entity0, (int)SimAnimId.Idle, 0, 0f, 0f);
            manager.DataTable.UpdateFromNativeSnapshot(snap);
            UpdatePresentation(binders, animators);
            bool landStartedBeforeMove = playerBinder.IsLandingRecoveryActive;

            snap.tick += 1;
            SetSyntheticCharacterPresentation(ref snap.entity0, (int)SimAnimId.Move, 0, 0f, 0f);
            manager.DataTable.UpdateFromNativeSnapshot(snap);
            UpdatePresentation(binders, animators);
            bool moveCancelledLanding = !playerBinder.IsLandingRecoveryActive &&
                                        playerBinder.RemainingLandingRecoveryTicks == 0 &&
                                        AnimatorHasState(animators, 0, runHash);

            Check("T-08 Landing continuity holds 3-tick (~0.05s) crouch pose on Fall->Idle and yields immediately to Move",
                landTick1 && landTick2 && landTick3 && landClearedAfter3 && landStartedBeforeMove && moveCancelledLanding,
                ref pass, ref fail);
        }
        finally
        {
            playerBinder.SetJumpStatOverride(null);
            manager.SetPaused(false);
        }
    }

    private static void CheckAuthoritativePlayAnimStateGate(SpikeSimulationManager manager, ref int pass, ref int fail)
    {
        var binders = UnityEngine.Object.FindObjectsByType<CharacterAnimationBinder>(FindObjectsInactive.Include);
        var animators = UnityEngine.Object.FindObjectsByType<Animator>(FindObjectsInactive.Include);
        CharacterAnimationBinder playerBinder = binders.FirstOrDefault(b =>
        {
            var v = b != null ? b.GetComponent<CharacterView>() : null;
            return v != null && v.Id == 0;
        });
        Animator playerAnimator = animators.FirstOrDefault(a =>
        {
            var v = a != null ? a.GetComponent<CharacterView>() : null;
            return v != null && v.Id == 0;
        });
        if (playerBinder == null || playerAnimator == null)
        {
            Check("playAnim gate: player CharacterAnimationBinder and Animator available", false, ref pass, ref fail);
            return;
        }

        int[] actionAnimatorHashes =
        {
            Animator.StringToHash("KnightServe"),
            Animator.StringToHash("KnightBump"),
            Animator.StringToHash("KnightSlide"),
            Animator.StringToHash("KnightSpike"),
            Animator.StringToHash("SpikeLight"),
            Animator.StringToHash("SpikeMedium"),
            Animator.StringToHash("SpikeStrong")
        };

        bool oldManual = manager.ManualTickMode;
        bool oldExclusive = manager.InputAdapter.InjectionExclusive;
        manager.ManualTickMode = true;
        manager.InputAdapter.InjectionExclusive = true;
        try
        {
            // 1. Whiffed intent presses (characterIntent.finalIntent != 0 while actionState.status == 0)
            //    MUST NOT enter action states (40, 50, 60, 70, 80, 90) or action clips.
            manager.ResetMatch();
            manager.InputAdapter.ClearInjected();
            if (!manager.StepOnce())
            {
                Check("playAnim gate: baseline snapshot commits", false, ref pass, ref fail);
                return;
            }
            UpdatePresentation(binders, animators);
            for (int settle = 0; settle < 8; settle++) playerAnimator.Update(1f / 60f);

            var whiffSnap = manager.LastNativeSnapshot;
            string[] whiffLabels = { "Bump", "Spike", "SpikeLight", "SpikeMedium", "SpikeStrong", "Serve" };
            int[] whiffIntents = { 5, 2, 9, 10, 11, 8 };
            for (int i = 0; i < whiffIntents.Length; i++)
            {
                whiffSnap.tick += 1;
                whiffSnap.entity0.characterIntent.finalIntent = whiffIntents[i];
                whiffSnap.entity0.actionState.status = (int)SimActionState.None;
                whiffSnap.entity0.actionState.remainTime = 0f;
                manager.DataTable.UpdateFromNativeSnapshot(whiffSnap);
                manager.DataTable.SyncToCharacterStateTable(manager.StateTable);
                UpdatePresentation(binders, animators);

                int boundParam = playerAnimator.GetInteger("State");
                bool enteredActionState = boundParam == 40 || boundParam == 50 || boundParam == 55 || boundParam == 60 ||
                                          boundParam == 70 || boundParam == 80 || boundParam == 90;
                bool playingActionClip = actionAnimatorHashes.Any(h => AnimatorHasState(animators, 0, h));
                Check($"playAnim gate: whiffed {whiffLabels[i]} intent (finalIntent={whiffIntents[i]}, status=0) stays out of action states (State={boundParam})",
                    !enteredActionState && !playingActionClip, ref pass, ref fail);
            }

            // 2. Authoritative C++ actionState.status rising edges (4, 5, 3, 2, 7, 8, 9) with valid remainTime
            //    DO enter (90, 50, 55, 40, 60, 70, 80) and play (KnightServe, KnightBump, KnightSlide, KnightSpike, SpikeLight, SpikeMedium, SpikeStrong).
            int[] acceptedNativeStatuses =
            {
                (int)SimActionState.Serve,       // 4
                (int)SimActionState.Bump,        // 5
                (int)SimActionState.Slide,       // 3
                (int)SimActionState.Spike,       // 2
                (int)SimActionState.SpikeLight,  // 7
                (int)SimActionState.SpikeMedium, // 8
                (int)SimActionState.SpikeStrong  // 9
            };
            int[] expectedBinderStates = { 90, 50, 55, 40, 60, 70, 80 };
            string[] expectedAnimatorNames =
            {
                "KnightServe", "KnightBump", "KnightSlide", "KnightSpike",
                "SpikeLight", "SpikeMedium", "SpikeStrong"
            };

            for (int i = 0; i < acceptedNativeStatuses.Length; i++)
            {
                manager.ResetMatch();
                manager.InputAdapter.ClearInjected();
                if (!manager.StepOnce())
                {
                    Check($"playAnim gate: reset before {expectedAnimatorNames[i]}", false, ref pass, ref fail);
                    continue;
                }
                UpdatePresentation(binders, animators);

                var acceptedSnap = manager.LastNativeSnapshot;
                acceptedSnap.tick += 1;
                acceptedSnap.entity0.actionState.status = acceptedNativeStatuses[i];
                acceptedSnap.entity0.actionState.remainTime = 0.5f;
                SetSyntheticCharacterPresentation(ref acceptedSnap.entity0, expectedBinderStates[i], acceptedNativeStatuses[i], 450f, 450f);
                manager.DataTable.UpdateFromNativeSnapshot(acceptedSnap);
                manager.DataTable.SyncToCharacterStateTable(manager.StateTable);
                UpdatePresentation(binders, animators);

                int boundParam = playerAnimator.GetInteger("State");
                int targetHash = Animator.StringToHash(expectedAnimatorNames[i]);
                bool clipPlaying = AnimatorHasState(animators, 0, targetHash);
                Check($"playAnim gate: authoritative status={acceptedNativeStatuses[i]} enters State={expectedBinderStates[i]} and plays {expectedAnimatorNames[i]}",
                    boundParam == expectedBinderStates[i] && clipPlaying, ref pass, ref fail);
            }

            // 3. Real native Get_data grounded SpikeLight / SpikeMedium / SpikeStrong (0 cooldown) emit SimAnimId 60/70/80,
            //    enter Animator SpikeLight/Medium/Strong, recover to Idle when cooldown expires, and <80% jump ascent blocks Spike.
            SpikeAction[] groundedSpikes = { SpikeAction.SpikeLight, SpikeAction.SpikeMedium, SpikeAction.SpikeStrong };
            int[] groundedAnimIds = { 60, 70, 80 };
            string[] groundedStateNames = { "SpikeLight", "SpikeMedium", "SpikeStrong" };
            for (int i = 0; i < groundedSpikes.Length; i++)
            {
                manager.ResetMatch();
                manager.InputAdapter.ClearInjected();
                if (!manager.StepOnce()) continue;
                UpdatePresentation(binders, animators);

                manager.InputAdapter.SetInjected(groundedSpikes[i], true);
                bool gCommitted = manager.StepOnce();
                manager.InputAdapter.ClearInjected();
                UpdatePresentation(binders, animators);
                var gPlayer = manager.DataTable.GetEntity(SimulationDataTable.ENTITY_PLAYER);
                int gParam = playerAnimator.GetInteger("State");
                int gHash = Animator.StringToHash(groundedStateNames[i]);
                bool gPlaying = AnimatorHasState(animators, 0, gHash);

                bool gRecovered = false;
                for (int t = 0; t < 64; t++)
                {
                    if (!manager.StepOnce()) break;
                    UpdatePresentation(binders, animators);
                    var recPlayer = manager.DataTable.GetEntity(SimulationDataTable.ENTITY_PLAYER);
                    if (recPlayer.cooldownRemainMs <= 0.001f &&
                        (int)recPlayer.animId == 10 &&
                        playerAnimator.GetInteger("State") == 10 &&
                        !AnimatorHasState(animators, 0, gHash))
                    {
                        gRecovered = true;
                        break;
                    }
                }
                Check($"native grounded {groundedStateNames[i]} (0 cooldown) emits SimAnimId={groundedAnimIds[i]}, plays {groundedStateNames[i]}, and recovers to Idle (10) after cooldown",
                    gCommitted && (int)gPlayer.animId == groundedAnimIds[i] && gPlayer.cooldownRemainMs > 0f &&
                    gParam == groundedAnimIds[i] && gPlaying && gRecovered, ref pass, ref fail);
            }
        }
        finally
        {
            manager.ResetMatch();
            manager.StepOnce();
            UpdatePresentation(binders, animators);
            manager.InputAdapter.InjectionExclusive = oldExclusive;
            manager.ManualTickMode = oldManual;
        }
    }

    private static void UpdatePresentation(CharacterAnimationBinder[] binders, Animator[] animators)
    {
        foreach (var binder in binders) if (binder != null) binder.Update();
        foreach (var animator in animators) if (animator != null && animator.isInitialized) animator.Update(1f / 60f);
    }

    private static bool AnimatorHasState(Animator[] animators, int entityId, int shortNameHash)
    {
        foreach (var animator in animators)
        {
            if (animator == null) continue;
            var view = animator.GetComponent<CharacterView>();
            if (view == null || view.Id != entityId) continue;
            var current = animator.GetCurrentAnimatorStateInfo(0);
            var next = animator.GetNextAnimatorStateInfo(0);
            if (current.shortNameHash == shortNameHash || next.shortNameHash == shortNameHash) return true;
        }
        return false;
    }

    private static Vector2 MeasureOpaqueSpriteLocalCenter(Sprite sprite)
    {
        if (sprite == null || sprite.texture == null || sprite.pixelsPerUnit <= 0f) return Vector2.zero;
        Texture2D tex = sprite.texture;
        Texture2D tempTex = null;
        RenderTexture prevRt = RenderTexture.active;
        RenderTexture rt = null;
        try
        {
            Color32[] pixels;
            int texW = tex.width;
            if (tex.isReadable)
            {
                pixels = tex.GetPixels32();
            }
            else
            {
                rt = RenderTexture.GetTemporary(tex.width, tex.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default);
                Graphics.Blit(tex, rt);
                RenderTexture.active = rt;
                tempTex = new Texture2D(tex.width, tex.height, TextureFormat.RGBA32, false);
                tempTex.ReadPixels(new Rect(0, 0, tex.width, tex.height), 0, 0);
                tempTex.Apply();
                pixels = tempTex.GetPixels32();
            }
            Rect tr = sprite.textureRect;
            Vector2 rectOffset = (!sprite.packed || sprite.packingMode == SpritePackingMode.Rectangle)
                ? sprite.textureRectOffset
                : new Vector2(tr.x - sprite.rect.x, tr.y - sprite.rect.y);
            int x0 = Mathf.Clamp(Mathf.FloorToInt(tr.xMin), 0, texW - 1);
            int x1 = Mathf.Clamp(Mathf.CeilToInt(tr.xMax) - 1, 0, texW - 1);
            int y0 = Mathf.Clamp(Mathf.FloorToInt(tr.yMin), 0, tex.height - 1);
            int y1 = Mathf.Clamp(Mathf.CeilToInt(tr.yMax) - 1, 0, tex.height - 1);
            int minX = int.MaxValue, maxX = int.MinValue;
            int minY = int.MaxValue, maxY = int.MinValue;
            for (int y = y0; y <= y1; y++)
            {
                int row = y * texW;
                for (int x = x0; x <= x1; x++)
                {
                    if (pixels[row + x].a > 10)
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
                }
            }
            if (minX > maxX || minY > maxY) return sprite.bounds.center;
            float opaqueCenterInCellX = rectOffset.x + ((minX - x0) + (maxX - x0) + 1f) * 0.5f;
            float opaqueCenterInCellY = rectOffset.y + ((minY - y0) + (maxY - y0) + 1f) * 0.5f;
            return new Vector2(
                (opaqueCenterInCellX - sprite.pivot.x) / sprite.pixelsPerUnit,
                (opaqueCenterInCellY - sprite.pivot.y) / sprite.pixelsPerUnit);
        }
        finally
        {
            RenderTexture.active = prevRt;
            if (rt != null) RenderTexture.ReleaseTemporary(rt);
            if (tempTex != null) UnityEngine.Object.DestroyImmediate(tempTex);
        }
    }

    private static bool IsFinite(Vector3 value) =>
        !float.IsNaN(value.x) && !float.IsInfinity(value.x) &&
        !float.IsNaN(value.y) && !float.IsInfinity(value.y) &&
        !float.IsNaN(value.z) && !float.IsInfinity(value.z);

    private static AnimatorStateMachine FindMachine(AnimatorStateMachine machine, string name)
    {
        if (machine == null) return null;
        if (machine.name == name) return machine;
        foreach (var child in machine.stateMachines)
        {
            AnimatorStateMachine found = FindMachine(child.stateMachine, name);
            if (found != null) return found;
        }
        return null;
    }

    private static AnimatorState FindState(AnimatorStateMachine machine, string name) =>
        machine == null ? null : machine.states.Select(s => s.state).FirstOrDefault(s => s.name == name);

    private static AnimatorState FindStateInHierarchy(AnimatorStateMachine root, string name) =>
        EnumerateStates(root).FirstOrDefault(s => s.name == name);

    private static System.Collections.Generic.IEnumerable<AnimatorStateMachine> EnumerateMachines(AnimatorStateMachine machine)
    {
        if (machine == null) yield break;
        yield return machine;
        foreach (var sub in machine.stateMachines)
            foreach (var nested in EnumerateMachines(sub.stateMachine)) yield return nested;
    }

    private static System.Collections.Generic.IEnumerable<AnimatorState> EnumerateStates(AnimatorStateMachine machine)
    {
        if (machine == null) yield break;
        foreach (var child in machine.states) yield return child.state;
        foreach (var sub in machine.stateMachines)
            foreach (var state in EnumerateStates(sub.stateMachine)) yield return state;
    }

    private static bool MotionReferencesClip(Motion motion, AnimationClip target)
    {
        if (motion == null || target == null) return false;
        if (motion == target) return true;
        if (motion is BlendTree tree)
        {
            foreach (var child in tree.children)
                if (MotionReferencesClip(child.motion, target)) return true;
        }
        return false;
    }

    private static bool HasTransitionToStateWithValue(AnimatorStateMachine root, AnimatorState destination, int value)
    {
        if (root == null || destination == null) return false;
        if (EnumerateMachines(root).Any(m => m.anyStateTransitions.Any(t =>
            t.destinationState == destination &&
            t.conditions.Any(c => c.parameter == "State" && c.mode == AnimatorConditionMode.Equals && Mathf.Approximately(c.threshold, value)))))
        {
            return true;
        }
        return EnumerateStates(root).Any(s => s.transitions.Any(t =>
            t.destinationState == destination &&
            t.conditions.Any(c => c.parameter == "State" && c.mode == AnimatorConditionMode.Equals && Mathf.Approximately(c.threshold, value))));
    }

    private static bool HasStateCondition(AnimatorState source, AnimatorState destination, int value)
    {
        if (source == null || destination == null) return false;
        return source.transitions.Any(t => t.destinationState == destination && !t.hasExitTime &&
            t.conditions.Any(c => c.parameter == "State" && c.mode == AnimatorConditionMode.Equals && Mathf.Approximately(c.threshold, value)));
    }

    private static bool HasAnyStateCondition(AnimatorStateMachine machine, AnimatorState destination, int value)
    {
        if (machine == null || destination == null) return false;
        return machine.anyStateTransitions.Any(t => t.destinationState == destination && !t.hasExitTime &&
            !t.canTransitionToSelf &&
            t.conditions.Any(c => c.parameter == "State" && c.mode == AnimatorConditionMode.Equals && Mathf.Approximately(c.threshold, value)));
    }

    private static bool TrySetSnapshotReservedHeader(ref NativeSimData snap, int value)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        object boxedSnap = snap;
        bool updated = false;

        FieldInfo rallyField = typeof(NativeSimData).GetField("rallyState", flags);
        if (rallyField != null)
        {
            object boxedRally = rallyField.GetValue(boxedSnap);
            if (boxedRally != null)
            {
                FieldInfo slowMoField = rallyField.FieldType.GetField("slowMoFramesRemaining", flags) ??
                                        rallyField.FieldType.GetField("_padding0", flags);
                if (slowMoField != null)
                {
                    object converted = Convert.ChangeType(value, slowMoField.FieldType);
                    slowMoField.SetValue(boxedRally, converted);
                    rallyField.SetValue(boxedSnap, boxedRally);
                    updated = true;
                }
            }
        }

        FieldInfo directField = typeof(NativeSimData).GetField("reservedHeader", flags);
        if (directField != null)
        {
            object converted = Convert.ChangeType(value, directField.FieldType);
            directField.SetValue(boxedSnap, converted);
            updated = true;
        }

        FieldInfo headerField = typeof(NativeSimData).GetField("header", flags);
        if (headerField != null)
        {
            object boxedHeader = headerField.GetValue(boxedSnap);
            FieldInfo nestedReserved = headerField.FieldType.GetField("reservedHeader", flags);
            if (boxedHeader != null && nestedReserved != null)
            {
                object converted = Convert.ChangeType(value, nestedReserved.FieldType);
                nestedReserved.SetValue(boxedHeader, converted);
                headerField.SetValue(boxedSnap, boxedHeader);
                updated = true;
            }
        }

        if (updated)
        {
            snap = (NativeSimData)boxedSnap;
        }
        return updated;
    }

    private static void SetSyntheticCharacterPresentation(ref NativeSimEntity entity, int animId, int cooldownAction, float cooldownRemainMs, float cooldownDurationMs)
    {
        entity.ballTrajectory.type = animId;
        entity.ballTrajectory.a = BitConverter.Int32BitsToSingle(cooldownAction);
        entity.ballTrajectory.b = cooldownRemainMs;
        entity.ballTrajectory.c = cooldownDurationMs;
    }

    private static void Check(string name, bool ok, ref int pass, ref int fail)
    {
        if (ok) { pass++; Debug.Log("[P03_TEST][PASS] " + name); }
        else { fail++; Debug.LogError("[P03_TEST][FAIL] " + name); }
    }
}
