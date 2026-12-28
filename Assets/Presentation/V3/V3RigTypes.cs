using UnityEngine;

namespace Presentation.V3
{
    public enum V3Expression
    {
        Neutral = 0,
        Focused = 1,
        Fierce = 2,
        Joy = 3,
        Defeat = 4
    }

    public enum V3HandMode
    {
        Open = 0,
        Fist = 1,
        BumpPlatform = 2
    }

    public enum V3FloorContactMode
    {
        PinFeetToFloor = 0,
        VelocityRunFeet = 1,
        FreeAirborne = 2,
        FloorSkimSlide = 3
    }

    /// <summary>
    /// Exact pixel-calibrated skeletal bone metrics for V3 high-resolution illustrated anime rig
    /// (BasePpu = 256, per-part PPU normalized in TextureImporter so every bone Transform uses localScale = 1,1,1).
    /// </summary>
    public static class V3RigMetrics
    {
        public const string ResourcesPrefix = "V3/CharacterRig/";
        public const string RigRootObjectName = "V3IllustratedAnimeRig";

        // Exact bone lengths in unscaled FacingPivot local space
        public const float ThighLen = 1.1025f;          // 392 * 0.72 / 256.0
        public const float ShinLen = 1.0520f;           // seated cleanly inside sneaker ankle collar
        public const float ShoeSoleDrop = 0.345f;       // ankle pivot (0.76) down to rubber outsole bottom
        public const float StandingHipY = ThighLen + ShinLen + ShoeSoleDrop; // 2.4995f

        public const float BackHipOffsetX = -0.035f;
        public const float FrontHipOffsetX = 0.026f;
        public const float HipJointOffsetY = 0.010f;

        public const float TorsoOffsetFromPelvisY = -0.018f;
        public const float TorsoShoulderY = 1.115f;     // concentric side-profile deltoid socket
        public const float BackShoulderY = 1.195f;      // anatomical far-clavicle / acromion height
        public const float BackShoulderOffsetX = 0.155f;
        public const float FrontShoulderOffsetX = -0.175f;

        public const float TorsoNeckOffsetX = 0.045f;
        public const float TorsoNeckOffsetY = 1.318f;   // seated 3% deeper so +30 deg overhead look-up has zero collar gap

        public const float UArmLen = 0.7043f;           // 494 * 0.73 / 512.0
        public const float FArmLen = 0.6350f;           // trimmed bottom notch for clean wrist coupling
        public const float HandTipLen = 0.32f;

        public const float UnscaledStandingHeight = 4.74f;

        // Studio Z-sorting offsets (relative to character baseSort: Opponent=900, Player=960)
        // Spaced so every multi-layer tint overlay (+1/+2) has a unique deterministic sortingOrder with zero ties!
        public const int SortActionVfxBack = -28;
        public const int SortBackThigh = -24;       // +1 shorts primary (-23), +2 shorts accent (-22)
        public const int SortBackShin = -20;        // +1 kneepad (-19)
        public const int SortBackShoe = -16;        // +1 shoe accent (-15)
        public const int SortBackUArm = -12;
        public const int SortBackHand = -10;
        public const int SortBackFArm = -8;         // +1 wristband (-7)
        public const int SortFrontThigh = 2;        // +1 shorts primary (3), +2 shorts accent (4)
        public const int SortPelvis = 6;
        public const int SortTorso = 8;             // +1 torso accent (9)
        public const int SortJerseyNum = 10;
        public const int SortFrontShin = 12;        // +1 kneepad (13)
        public const int SortFrontShoe = 15;        // +1 shoe accent (16)
        public const int SortHead = 18;
        public const int SortFaceExprOverlay = 19;
        public const int SortFrontUArm = 20;
        public const int SortFrontHand = 22;
        public const int SortFrontFArm = 24;        // +1 wristband (25)
        public const int SortActionVfxFront = 28;
    }

    public struct V3SkeletalPose
    {
        public float hipX;
        public float hipY;          // additive vertical offset relative to StandingHipY (when airborne/run/slide)
        public float pelvisZ;       // world-facing Z deg (negative = forward lean, positive = backward arch)
        public float torsoZ;        // lower-torso world-facing Z deg
        public float thoraxZ;       // additive upper-thoracic spine bend deg (+ = C-bow arch, - = C-crunch pike)
        public float headZ;         // relative to upper torso
        public float clavicleLift;      // dynamic shoulder socket elevation (0..0.18u)
        public float clavicleProtract;  // dynamic shoulder forward reach (-0.05..0.10u)

        public float fThighZ;       // world-facing Z deg (positive = swing leg forward/right)
        public float fShinZ;        // relative to fThighZ (negative = knee bend backward)
        public float fFootZ;        // relative to shin
        public float fToeZ;         // forefoot MTP rocker flexion deg

        public float bThighZ;
        public float bShinZ;
        public float bFootZ;
        public float bToeZ;

        public float fUArmZ;        // world-facing Z deg (positive = swing arm forward & overhead)
        public float fFArmZ;        // relative to fUArmZ (positive = bend elbow forward/up)
        public float fHandZ;        // relative to forearm

        public float bUArmZ;
        public float bFArmZ;
        public float bHandZ;

        public float scaleX;
        public float scaleY;

        public V3Expression expression;
        public V3HandMode frontHand;
        public V3HandMode backHand;
        public V3FloorContactMode floorMode;

        public static V3SkeletalPose DefaultReady()
        {
            return new V3SkeletalPose
            {
                hipX = 0f,
                hipY = 0f,
                pelvisZ = -4f,
                torsoZ = -8f,
                headZ = 6f,
                fThighZ = 18f,
                fShinZ = -18f,
                fFootZ = 0f,
                bThighZ = -14f,
                bShinZ = -12f,
                bFootZ = 6f,
                fUArmZ = -6f,
                fFArmZ = 42f,
                fHandZ = 0f,
                bUArmZ = 24f,
                bFArmZ = 36f,
                bHandZ = 0f,
                scaleX = 1f,
                scaleY = 1f,
                expression = V3Expression.Neutral,
                frontHand = V3HandMode.Open,
                backHand = V3HandMode.Open,
                floorMode = V3FloorContactMode.PinFeetToFloor
            };
        }

        public static V3SkeletalPose Lerp(in V3SkeletalPose a, in V3SkeletalPose b, float t)
        {
            t = Mathf.Clamp01(t);
            return new V3SkeletalPose
            {
                hipX = Mathf.Lerp(a.hipX, b.hipX, t),
                hipY = Mathf.Lerp(a.hipY, b.hipY, t),
                pelvisZ = LerpAngleFast(a.pelvisZ, b.pelvisZ, t),
                torsoZ = LerpAngleFast(a.torsoZ, b.torsoZ, t),
                thoraxZ = LerpAngleFast(a.thoraxZ, b.thoraxZ, t),
                headZ = LerpAngleFast(a.headZ, b.headZ, t),
                clavicleLift = Mathf.Lerp(a.clavicleLift, b.clavicleLift, t),
                clavicleProtract = Mathf.Lerp(a.clavicleProtract, b.clavicleProtract, t),
                fThighZ = LerpAngleFast(a.fThighZ, b.fThighZ, t),
                fShinZ = LerpAngleFast(a.fShinZ, b.fShinZ, t),
                fFootZ = LerpAngleFast(a.fFootZ, b.fFootZ, t),
                fToeZ = LerpAngleFast(a.fToeZ, b.fToeZ, t),
                bThighZ = LerpAngleFast(a.bThighZ, b.bThighZ, t),
                bShinZ = LerpAngleFast(a.bShinZ, b.bShinZ, t),
                bFootZ = LerpAngleFast(a.bFootZ, b.bFootZ, t),
                bToeZ = LerpAngleFast(a.bToeZ, b.bToeZ, t),
                fUArmZ = LerpAngleFast(a.fUArmZ, b.fUArmZ, t),
                fFArmZ = LerpAngleFast(a.fFArmZ, b.fFArmZ, t),
                fHandZ = LerpAngleFast(a.fHandZ, b.fHandZ, t),
                bUArmZ = LerpAngleFast(a.bUArmZ, b.bUArmZ, t),
                bFArmZ = LerpAngleFast(a.bFArmZ, b.bFArmZ, t),
                bHandZ = LerpAngleFast(a.bHandZ, b.bHandZ, t),
                scaleX = Mathf.Lerp(a.scaleX, b.scaleX, t),
                scaleY = Mathf.Lerp(a.scaleY, b.scaleY, t),
                expression = t >= 0.45f ? b.expression : a.expression,
                frontHand = t >= 0.40f ? b.frontHand : a.frontHand,
                backHand = t >= 0.40f ? b.backHand : a.backHand,
                floorMode = t >= 0.35f ? b.floorMode : a.floorMode
            };
        }

        private static float LerpAngleFast(float from, float to, float t)
        {
            return from + Mathf.DeltaAngle(from, to) * t;
        }
    }
}
