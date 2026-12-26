using UnityEngine;

namespace Presentation.Character
{
    public enum AthleteExpression : byte
    {
        Neutral = 0,
        Focused = 1,
        Fierce = 2,
        Joy = 3
    }

    public enum AthleteHandPose : byte
    {
        Open = 0,
        Fist = 1
    }

    public struct AthleteSkeletalPose
    {
        public float hipX;
        public float hipY;
        public float pelvisZ;
        public float torsoZ;
        public float headZ;

        public float bThighZ;
        public float bShinZ;
        public float bFootZ;

        public float fThighZ;
        public float fShinZ;
        public float fFootZ;

        public float bUArmZ;
        public float bFArmZ;

        public float fUArmZ;
        public float fFArmZ;

        public float scaleX;
        public float scaleY;
        public AthleteExpression expr;
        public AthleteHandPose frontHand;
        public AthleteHandPose backHand;

        public static AthleteSkeletalPose Lerp(in AthleteSkeletalPose a, in AthleteSkeletalPose b, float t)
        {
            float u = Mathf.Clamp01(t);
            return new AthleteSkeletalPose
            {
                hipX = Mathf.Lerp(a.hipX, b.hipX, u),
                hipY = Mathf.Lerp(a.hipY, b.hipY, u),
                pelvisZ = Mathf.Lerp(a.pelvisZ, b.pelvisZ, u),
                torsoZ = Mathf.Lerp(a.torsoZ, b.torsoZ, u),
                headZ = Mathf.Lerp(a.headZ, b.headZ, u),

                bThighZ = Mathf.Lerp(a.bThighZ, b.bThighZ, u),
                bShinZ = Mathf.Lerp(a.bShinZ, b.bShinZ, u),
                bFootZ = Mathf.Lerp(a.bFootZ, b.bFootZ, u),

                fThighZ = Mathf.Lerp(a.fThighZ, b.fThighZ, u),
                fShinZ = Mathf.Lerp(a.fShinZ, b.fShinZ, u),
                fFootZ = Mathf.Lerp(a.fFootZ, b.fFootZ, u),

                bUArmZ = Mathf.Lerp(a.bUArmZ, b.bUArmZ, u),
                bFArmZ = Mathf.Lerp(a.bFArmZ, b.bFArmZ, u),

                fUArmZ = Mathf.Lerp(a.fUArmZ, b.fUArmZ, u),
                fFArmZ = Mathf.Lerp(a.fFArmZ, b.fFArmZ, u),

                scaleX = Mathf.Lerp(a.scaleX <= 0f ? 1f : a.scaleX, b.scaleX <= 0f ? 1f : b.scaleX, u),
                scaleY = Mathf.Lerp(a.scaleY <= 0f ? 1f : a.scaleY, b.scaleY <= 0f ? 1f : b.scaleY, u),
                expr = u < 0.5f ? a.expr : b.expr,
                frontHand = u < 0.5f ? a.frontHand : b.frontHand,
                backHand = u < 0.5f ? a.backHand : b.backHand
            };
        }

        public static AthleteSkeletalPose Make(
            float hipX, float hipY, float pelvisZ, float torsoZ, float headZ,
            float bThigh, float bShin, float bFoot,
            float fThigh, float fShin, float fFoot,
            float bUArm, float bFArm,
            float fUArm, float fFArm,
            AthleteExpression expr = AthleteExpression.Neutral,
            AthleteHandPose fHand = AthleteHandPose.Open,
            AthleteHandPose bHand = AthleteHandPose.Open,
            float sx = 1f, float sy = 1f)
        {
            return new AthleteSkeletalPose
            {
                hipX = hipX, hipY = hipY, pelvisZ = pelvisZ, torsoZ = torsoZ, headZ = headZ,
                bThighZ = bThigh, bShinZ = bShin, bFootZ = bFoot,
                fThighZ = fThigh, fShinZ = fShin, fFootZ = fFoot,
                bUArmZ = bUArm, bFArmZ = bFArm,
                fUArmZ = fUArm, fFArmZ = fFArm,
                scaleX = sx, scaleY = sy,
                expr = expr, frontHand = fHand, backHand = bHand
            };
        }
    }

    public static class AthleteSkeletalPoseLibrary
    {
        public struct Keyframe
        {
            public float t;
            public AthleteSkeletalPose pose;
            public Keyframe(float time, AthleteSkeletalPose p) { t = time; pose = p; }
        }

        private static AthleteSkeletalPose EvaluateTrack(Keyframe[] keys, float normalizedTime, bool loop, bool smoothEase = true)
        {
            if (keys == null || keys.Length == 0) return default;
            if (keys.Length == 1) return keys[0].pose;

            float t = loop ? Mathf.Repeat(normalizedTime, 1f) : Mathf.Clamp01(normalizedTime);
            for (int i = 0; i < keys.Length - 1; i++)
            {
                if (t <= keys[i + 1].t)
                {
                    float span = Mathf.Max(0.0001f, keys[i + 1].t - keys[i].t);
                    float localT = Mathf.Clamp01((t - keys[i].t) / span);
                    if (smoothEase)
                    {
                        localT = localT * localT * (3f - 2f * localT);
                    }
                    return AthleteSkeletalPose.Lerp(in keys[i].pose, in keys[i + 1].pose, localT);
                }
            }
            return keys[keys.Length - 1].pose;
        }

        private static readonly Keyframe[] IdleTrack =
        {
            new Keyframe(0.00f, AthleteSkeletalPose.Make(0f,  0.00f, -4f, -10f,  8f,  -16f, -14f,  16f,  22f, -24f,  8f,  22f, 44f,  -8f, 42f, AthleteExpression.Neutral, AthleteHandPose.Open, AthleteHandPose.Open, 1.00f, 1.00f)),
            new Keyframe(0.25f, AthleteSkeletalPose.Make(0f, -0.05f, -6f, -13f, 10f,  -19f, -20f,  22f,  26f, -30f, 10f,  26f, 48f,  -4f, 48f, AthleteExpression.Neutral, AthleteHandPose.Open, AthleteHandPose.Open, 1.015f, 0.985f)),
            new Keyframe(0.50f, AthleteSkeletalPose.Make(0f, -0.07f, -7f, -14f, 11f,  -20f, -22f,  24f,  28f, -32f, 12f,  28f, 50f,  -2f, 50f, AthleteExpression.Neutral, AthleteHandPose.Open, AthleteHandPose.Open, 1.02f, 0.98f)),
            new Keyframe(0.75f, AthleteSkeletalPose.Make(0f, -0.02f, -5f, -11f,  9f,  -17f, -16f,  18f,  24f, -26f,  9f,  24f, 46f,  -6f, 44f, AthleteExpression.Neutral, AthleteHandPose.Open, AthleteHandPose.Open, 1.005f, 0.995f)),
            new Keyframe(1.00f, AthleteSkeletalPose.Make(0f,  0.00f, -4f, -10f,  8f,  -16f, -14f,  16f,  22f, -24f,  8f,  22f, 44f,  -8f, 42f, AthleteExpression.Neutral, AthleteHandPose.Open, AthleteHandPose.Open, 1.00f, 1.00f)),
        };

        private static readonly Keyframe[] RunTrack =
        {
            new Keyframe(0.000f, AthleteSkeletalPose.Make(0.03f, -0.06f, -8f, -18f, 14f,  -42f, -34f,  28f,  46f, -22f,  6f,  50f, 64f, -44f, 76f, AthleteExpression.Focused, AthleteHandPose.Fist, AthleteHandPose.Fist, 1.02f, 0.98f)),
            new Keyframe(0.125f, AthleteSkeletalPose.Make(0.02f, -0.11f, -9f, -20f, 15f,  -20f, -76f,  24f,  28f, -42f, 18f,  24f, 74f, -20f, 82f, AthleteExpression.Focused, AthleteHandPose.Fist, AthleteHandPose.Fist, 1.03f, 0.97f)),
            new Keyframe(0.250f, AthleteSkeletalPose.Make(0.01f, -0.02f, -7f, -16f, 12f,   14f, -86f,  18f,  -8f, -22f, 20f, -10f, 80f,  16f, 74f, AthleteExpression.Focused, AthleteHandPose.Fist, AthleteHandPose.Fist, 0.99f, 1.02f)),
            new Keyframe(0.375f, AthleteSkeletalPose.Make(0.02f,  0.07f, -6f, -15f, 12f,   46f, -46f,   8f, -40f, -28f, 24f, -40f, 72f,  48f, 64f, AthleteExpression.Focused, AthleteHandPose.Fist, AthleteHandPose.Fist, 0.97f, 1.04f)),
            new Keyframe(0.500f, AthleteSkeletalPose.Make(0.03f, -0.06f, -8f, -18f, 14f,   46f, -22f,   6f, -42f, -34f, 28f, -44f, 76f,  50f, 64f, AthleteExpression.Focused, AthleteHandPose.Fist, AthleteHandPose.Fist, 1.02f, 0.98f)),
            new Keyframe(0.625f, AthleteSkeletalPose.Make(0.02f, -0.11f, -9f, -20f, 15f,   28f, -42f,  18f, -20f, -76f, 24f, -20f, 82f,  24f, 74f, AthleteExpression.Focused, AthleteHandPose.Fist, AthleteHandPose.Fist, 1.03f, 0.97f)),
            new Keyframe(0.750f, AthleteSkeletalPose.Make(0.01f, -0.02f, -7f, -16f, 12f,   -8f, -22f,  20f,  14f, -86f, 18f,  16f, 74f, -10f, 80f, AthleteExpression.Focused, AthleteHandPose.Fist, AthleteHandPose.Fist, 0.99f, 1.02f)),
            new Keyframe(0.875f, AthleteSkeletalPose.Make(0.02f,  0.07f, -6f, -15f, 12f,  -40f, -28f,  24f,  46f, -46f,  8f,  48f, 64f, -40f, 72f, AthleteExpression.Focused, AthleteHandPose.Fist, AthleteHandPose.Fist, 0.97f, 1.04f)),
            new Keyframe(1.000f, AthleteSkeletalPose.Make(0.03f, -0.06f, -8f, -18f, 14f,  -42f, -34f,  28f,  46f, -22f,  6f,  50f, 64f, -44f, 76f, AthleteExpression.Focused, AthleteHandPose.Fist, AthleteHandPose.Fist, 1.02f, 0.98f)),
        };

        private static readonly Keyframe[] JumpTrack =
        {
            new Keyframe(0.00f, AthleteSkeletalPose.Make(-0.04f, -0.24f, -14f, -28f, 22f,  24f, -68f, 38f,  42f, -72f, 32f, -66f, 22f, -76f, 18f, AthleteExpression.Focused, AthleteHandPose.Open, AthleteHandPose.Open, 1.06f, 0.93f)),
            new Keyframe(0.14f, AthleteSkeletalPose.Make(-0.02f, -0.26f, -15f, -30f, 24f,  28f, -74f, 40f,  46f, -78f, 34f, -72f, 26f, -84f, 22f, AthleteExpression.Focused, AthleteHandPose.Open, AthleteHandPose.Open, 1.07f, 0.92f)),
            new Keyframe(0.28f, AthleteSkeletalPose.Make( 0.02f, -0.06f,  -6f, -12f, 10f,  -8f, -22f, 14f,  16f, -24f,  6f,  54f, 34f,  42f, 36f, AthleteExpression.Focused, AthleteHandPose.Open, AthleteHandPose.Open, 0.95f, 1.07f)),
            new Keyframe(0.42f, AthleteSkeletalPose.Make( 0.02f,  0.04f,   4f,   4f, -2f, -18f, -14f, -16f,  6f, -12f, -18f, 138f, 18f, 126f, 22f, AthleteExpression.Focused, AthleteHandPose.Open, AthleteHandPose.Open, 0.93f, 1.08f)),
            new Keyframe(0.62f, AthleteSkeletalPose.Make( 0.00f,  0.06f,  10f,  14f, -8f, -12f, -58f, -22f,  8f, -52f, -20f, 152f, 16f,  86f, 76f, AthleteExpression.Focused, AthleteHandPose.Open, AthleteHandPose.Open, 0.97f, 1.03f)),
            new Keyframe(0.84f, AthleteSkeletalPose.Make(-0.02f,  0.06f,  14f,  20f, -12f, -16f, -74f, -26f, 14f, -64f, -22f, 158f, 14f, -126f, 68f, AthleteExpression.Fierce, AthleteHandPose.Open, AthleteHandPose.Open, 0.98f, 1.02f)),
            new Keyframe(1.00f, AthleteSkeletalPose.Make(-0.02f,  0.05f,  12f,  18f, -10f, -14f, -70f, -24f, 12f, -60f, -20f, 154f, 16f, -122f, 64f, AthleteExpression.Fierce, AthleteHandPose.Open, AthleteHandPose.Open, 0.99f, 1.01f)),
        };

        private static readonly Keyframe[] FallTrack =
        {
            new Keyframe(0.00f, AthleteSkeletalPose.Make(0f,  0.04f,  6f,   6f, -4f, -10f, -50f, -18f, 14f, -46f, -14f, 118f, 26f,  68f, 44f, AthleteExpression.Focused, AthleteHandPose.Open, AthleteHandPose.Open, 0.98f, 1.02f)),
            new Keyframe(0.35f, AthleteSkeletalPose.Make(0f,  0.01f, -2f,  -6f,  6f, -12f, -32f, -10f, 18f, -28f,  -8f,  78f, 36f,  34f, 46f, AthleteExpression.Focused, AthleteHandPose.Open, AthleteHandPose.Open, 0.99f, 1.01f)),
            new Keyframe(0.70f, AthleteSkeletalPose.Make(0f, -0.02f, -5f, -12f, 10f, -14f, -20f,  -4f, 22f, -18f,  -4f,  52f, 42f,  16f, 44f, AthleteExpression.Focused, AthleteHandPose.Open, AthleteHandPose.Open, 1.00f, 1.00f)),
            new Keyframe(1.00f, AthleteSkeletalPose.Make(0f, -0.04f, -6f, -14f, 12f, -14f, -18f,   0f, 24f, -20f,   2f,  42f, 44f,  10f, 46f, AthleteExpression.Focused, AthleteHandPose.Open, AthleteHandPose.Open, 1.00f, 1.00f)),
        };

        private static readonly Keyframe[] LandingTrack =
        {
            new Keyframe(0.00f, AthleteSkeletalPose.Make(0f, -0.22f, -12f, -24f, 18f, -22f, -52f, 34f, 36f, -64f, 28f, -26f, 36f, -32f, 42f, AthleteExpression.Focused, AthleteHandPose.Open, AthleteHandPose.Open, 1.10f, 0.89f)),
            new Keyframe(0.45f, AthleteSkeletalPose.Make(0f, -0.14f,  -9f, -18f, 14f, -20f, -36f, 26f, 30f, -46f, 20f,   4f, 44f, -16f, 46f, AthleteExpression.Neutral, AthleteHandPose.Open, AthleteHandPose.Open, 1.05f, 0.95f)),
            new Keyframe(1.00f, AthleteSkeletalPose.Make(0f,  0.00f,  -4f, -10f,  8f, -16f, -14f, 16f, 22f, -24f,  8f,  22f, 44f,  -8f, 42f, AthleteExpression.Neutral, AthleteHandPose.Open, AthleteHandPose.Open, 1.00f, 1.00f)),
        };

        private static readonly Keyframe[] TossPrepTrack =
        {
            new Keyframe(0.00f, AthleteSkeletalPose.Make(0.02f, -0.10f, -8f, -16f, 12f, -18f, -26f, 22f, 28f, -38f, 16f, 64f, 24f, 52f, 32f, AthleteExpression.Focused, AthleteHandPose.Open, AthleteHandPose.Open, 1.01f, 0.99f)),
            new Keyframe(0.50f, AthleteSkeletalPose.Make(0.03f, -0.14f, -10f, -20f, 15f, -20f, -32f, 26f, 32f, -44f, 18f, 70f, 22f, 58f, 28f, AthleteExpression.Focused, AthleteHandPose.Open, AthleteHandPose.Open, 1.02f, 0.98f)),
            new Keyframe(1.00f, AthleteSkeletalPose.Make(0.02f, -0.10f, -8f, -16f, 12f, -18f, -26f, 22f, 28f, -38f, 16f, 64f, 24f, 52f, 32f, AthleteExpression.Focused, AthleteHandPose.Open, AthleteHandPose.Open, 1.01f, 0.99f)),
        };

        private static readonly Keyframe[] TossReleaseTrack =
        {
            new Keyframe(0.00f, AthleteSkeletalPose.Make(0.02f, -0.16f, -10f, -22f, 14f, -20f, -36f, 26f, 32f, -48f, 20f,  44f, 26f,  38f, 24f, AthleteExpression.Focused, AthleteHandPose.Open, AthleteHandPose.Open, 1.03f, 0.96f)),
            new Keyframe(0.22f, AthleteSkeletalPose.Make(0.04f, -0.08f,  -6f, -12f,  6f, -16f, -20f, 18f, 26f, -28f, 10f,  84f, 14f,  82f, 16f, AthleteExpression.Focused, AthleteHandPose.Open, AthleteHandPose.Open, 0.99f, 1.02f)),
            new Keyframe(0.46f, AthleteSkeletalPose.Make(0.05f,  0.02f,   2f,   4f, -16f, -14f, -10f,  8f, 20f, -12f,  4f, 142f, 10f, 146f, 12f, AthleteExpression.Focused, AthleteHandPose.Open, AthleteHandPose.Open, 0.96f, 1.05f)),
            new Keyframe(0.72f, AthleteSkeletalPose.Make(0.03f,  0.00f,   0f,   0f, -14f, -14f, -12f, 12f, 20f, -16f,  6f, 126f, 18f, 134f, 18f, AthleteExpression.Neutral, AthleteHandPose.Open, AthleteHandPose.Open, 0.98f, 1.02f)),
            new Keyframe(1.00f, AthleteSkeletalPose.Make(0.00f,  0.00f,  -4f, -10f,   8f, -16f, -14f, 16f, 22f, -24f,  8f,  22f, 44f,  -8f, 42f, AthleteExpression.Neutral, AthleteHandPose.Open, AthleteHandPose.Open, 1.00f, 1.00f)),
        };

        private static readonly Keyframe[] ServeTrack =
        {
            new Keyframe(0.00f, AthleteSkeletalPose.Make(-0.04f, -0.04f,   6f,  14f, -12f, -20f, -18f, 14f, 24f, -18f,  6f, 144f, 14f, -112f, 68f, AthleteExpression.Focused, AthleteHandPose.Open, AthleteHandPose.Open, 0.98f, 1.02f)),
            new Keyframe(0.24f, AthleteSkeletalPose.Make(-0.02f,  0.02f,  10f,  22f, -16f, -24f, -22f, 16f, 26f, -14f,  4f, 152f, 12f, -138f, 54f, AthleteExpression.Fierce,  AthleteHandPose.Open, AthleteHandPose.Open, 0.96f, 1.05f)),
            new Keyframe(0.46f, AthleteSkeletalPose.Make( 0.06f,  0.03f,  -4f, -10f,   4f, -26f, -14f, 18f, 30f, -16f,  6f,  42f, 38f,  132f, 10f, AthleteExpression.Fierce,  AthleteHandPose.Open, AthleteHandPose.Fist, 1.04f, 0.98f)),
            new Keyframe(0.68f, AthleteSkeletalPose.Make( 0.08f, -0.06f, -10f, -22f,  14f, -28f, -22f, 24f, 34f, -32f, 12f, -16f, 42f,   32f, 24f, AthleteExpression.Focused, AthleteHandPose.Open, AthleteHandPose.Open, 1.03f, 0.97f)),
            new Keyframe(1.00f, AthleteSkeletalPose.Make( 0.00f,  0.00f,  -4f, -10f,   8f, -16f, -14f, 16f, 22f, -24f,  8f,  22f, 44f,   -8f, 42f, AthleteExpression.Neutral, AthleteHandPose.Open, AthleteHandPose.Open, 1.00f, 1.00f)),
        };

        private static readonly Keyframe[] BumpTrack =
        {
            new Keyframe(0.00f, AthleteSkeletalPose.Make(0.02f, -0.18f, -12f, -26f, 18f, -24f, -44f, 32f, 38f, -56f, 26f, 58f,  8f, 52f, 12f, AthleteExpression.Focused, AthleteHandPose.Fist, AthleteHandPose.Fist, 1.04f, 0.95f)),
            new Keyframe(0.22f, AthleteSkeletalPose.Make(0.05f, -0.26f, -16f, -34f, 24f, -28f, -54f, 38f, 46f, -68f, 30f, 64f,  4f, 60f,  6f, AthleteExpression.Focused, AthleteHandPose.Fist, AthleteHandPose.Fist, 1.06f, 0.92f)),
            new Keyframe(0.44f, AthleteSkeletalPose.Make(0.08f, -0.12f,  -8f, -20f, 12f, -20f, -28f, 24f, 32f, -38f, 18f, 94f,  2f, 90f,  4f, AthleteExpression.Fierce,  AthleteHandPose.Fist, AthleteHandPose.Fist, 0.97f, 1.05f)),
            new Keyframe(0.68f, AthleteSkeletalPose.Make(0.05f, -0.04f,  -6f, -14f,  8f, -18f, -18f, 18f, 26f, -26f, 12f, 82f, 14f, 76f, 18f, AthleteExpression.Focused, AthleteHandPose.Open, AthleteHandPose.Open, 0.99f, 1.01f)),
            new Keyframe(1.00f, AthleteSkeletalPose.Make(0.00f,  0.00f,  -4f, -10f,  8f, -16f, -14f, 16f, 22f, -24f,  8f, 22f, 44f, -8f, 42f, AthleteExpression.Neutral, AthleteHandPose.Open, AthleteHandPose.Open, 1.00f, 1.00f)),
        };

        private static readonly Keyframe[] SlideTrack =
        {
            new Keyframe(0.00f, AthleteSkeletalPose.Make(0.06f, -0.26f, -28f, -44f, 30f, -38f, -34f, 20f,  42f, -66f, 24f,  88f, 12f,  96f,  8f, AthleteExpression.Fierce, AthleteHandPose.Open, AthleteHandPose.Open, 1.06f, 0.94f)),
            new Keyframe(0.16f, AthleteSkeletalPose.Make(0.12f, -0.58f, -68f, -76f, 52f, -66f, -22f, -24f, -48f, -34f, -22f, 126f, 14f, 152f,  6f, AthleteExpression.Fierce, AthleteHandPose.Open, AthleteHandPose.Open, 1.12f, 0.90f)),
            new Keyframe(0.45f, AthleteSkeletalPose.Make(0.14f, -0.60f, -72f, -78f, 56f, -74f, -26f, -28f, -56f, -38f, -24f, 122f, 18f, 158f,  4f, AthleteExpression.Fierce, AthleteHandPose.Open, AthleteHandPose.Open, 1.12f, 0.90f)),
            new Keyframe(0.68f, AthleteSkeletalPose.Make(0.10f, -0.54f, -62f, -68f, 48f, -62f, -34f, -18f, -42f, -46f, -16f, 102f, 28f, 134f, 18f, AthleteExpression.Focused, AthleteHandPose.Open, AthleteHandPose.Open, 1.08f, 0.93f)),
            new Keyframe(0.84f, AthleteSkeletalPose.Make(0.04f, -0.26f, -24f, -36f, 24f, -28f, -54f, 32f,  34f, -68f, 28f,  46f, 36f,  32f, 44f, AthleteExpression.Focused, AthleteHandPose.Open, AthleteHandPose.Open, 1.03f, 0.97f)),
            new Keyframe(1.00f, AthleteSkeletalPose.Make(0.00f,  0.00f,  -4f, -10f,  8f, -16f, -14f, 16f,  22f, -24f,  8f,  22f, 44f,  -8f, 42f, AthleteExpression.Neutral, AthleteHandPose.Open, AthleteHandPose.Open, 1.00f, 1.00f)),
        };

        private static readonly Keyframe[] SpikeLightTrack =
        {
            new Keyframe(0.00f, AthleteSkeletalPose.Make(-0.02f, 0.04f,  12f,  18f, -10f, -12f, -60f, -20f, 10f, -54f, -18f, 148f, 18f, -124f, 66f, AthleteExpression.Focused, AthleteHandPose.Open, AthleteHandPose.Open, 0.97f, 1.03f)),
            new Keyframe(0.24f, AthleteSkeletalPose.Make( 0.00f, 0.05f,  16f,  24f, -14f, -18f, -68f, -22f,  8f, -62f, -20f, 154f, 14f, -148f, 56f, AthleteExpression.Focused, AthleteHandPose.Open, AthleteHandPose.Open, 0.96f, 1.05f)),
            new Keyframe(0.44f, AthleteSkeletalPose.Make( 0.05f, 0.03f,  -4f, -10f,   4f,  14f, -38f, -10f, 28f, -32f, -10f,  58f, 44f,  136f, 12f, AthleteExpression.Fierce,  AthleteHandPose.Open, AthleteHandPose.Fist, 1.04f, 0.98f)),
            new Keyframe(0.68f, AthleteSkeletalPose.Make( 0.06f, 0.00f, -10f, -18f,  10f,  16f, -34f,  -8f, 24f, -28f,  -8f,  12f, 48f,   54f, 26f, AthleteExpression.Focused, AthleteHandPose.Open, AthleteHandPose.Open, 1.02f, 0.99f)),
            new Keyframe(1.00f, AthleteSkeletalPose.Make( 0.00f, -0.02f, -4f, -10f,   8f, -10f, -28f,  -6f, 18f, -26f,  -6f,  42f, 42f,   16f, 42f, AthleteExpression.Focused, AthleteHandPose.Open, AthleteHandPose.Open, 1.00f, 1.00f)),
        };

        private static readonly Keyframe[] SpikeMediumTrack =
        {
            new Keyframe(0.00f, AthleteSkeletalPose.Make(-0.04f, 0.05f,  18f,  28f, -16f, -22f, -76f, -26f,  6f, -68f, -24f, 156f, 14f, -138f, 64f, AthleteExpression.Fierce, AthleteHandPose.Open, AthleteHandPose.Open, 0.95f, 1.06f)),
            new Keyframe(0.24f, AthleteSkeletalPose.Make(-0.06f, 0.06f,  22f,  34f, -20f, -28f, -84f, -28f,  2f, -76f, -26f, 162f, 10f, -158f, 52f, AthleteExpression.Fierce, AthleteHandPose.Open, AthleteHandPose.Open, 0.94f, 1.07f)),
            new Keyframe(0.42f, AthleteSkeletalPose.Make( 0.08f, 0.04f, -10f, -18f,   8f,  22f, -34f, -12f, 40f, -26f, -10f,  28f, 52f,  122f,  8f, AthleteExpression.Fierce, AthleteHandPose.Open, AthleteHandPose.Fist, 1.08f, 0.95f)),
            new Keyframe(0.64f, AthleteSkeletalPose.Make( 0.09f, -0.01f,-18f, -30f,  16f,  24f, -32f, -10f, 38f, -24f,  -8f, -26f, 46f,   18f, 22f, AthleteExpression.Fierce, AthleteHandPose.Fist, AthleteHandPose.Open, 1.05f, 0.96f)),
            new Keyframe(0.84f, AthleteSkeletalPose.Make( 0.04f, -0.02f,-10f, -18f,  12f,   6f, -30f,  -8f, 24f, -26f,  -6f,   8f, 44f,   12f, 36f, AthleteExpression.Focused, AthleteHandPose.Open, AthleteHandPose.Open, 1.01f, 0.99f)),
            new Keyframe(1.00f, AthleteSkeletalPose.Make( 0.00f, -0.02f, -4f, -10f,   8f, -10f, -26f,  -6f, 18f, -24f,  -6f,  42f, 42f,   16f, 42f, AthleteExpression.Focused, AthleteHandPose.Open, AthleteHandPose.Open, 1.00f, 1.00f)),
        };

        private static readonly Keyframe[] SpikeStrongTrack =
        {
            new Keyframe(0.00f, AthleteSkeletalPose.Make(-0.06f, 0.06f,  24f,  36f, -22f, -32f, -88f, -30f,  -2f, -82f, -28f, 162f, 10f, -148f, 58f, AthleteExpression.Fierce, AthleteHandPose.Open, AthleteHandPose.Open, 0.93f, 1.09f)),
            new Keyframe(0.24f, AthleteSkeletalPose.Make(-0.09f, 0.08f,  28f,  42f, -26f, -38f, -94f, -32f,  -6f, -88f, -30f, 168f,  8f, -168f, 46f, AthleteExpression.Fierce, AthleteHandPose.Open, AthleteHandPose.Open, 0.92f, 1.11f)),
            new Keyframe(0.36f, AthleteSkeletalPose.Make( 0.04f, 0.06f,   2f,  -2f,  -4f,   8f, -54f, -18f,  26f, -46f, -16f,  84f, 38f,  166f,  6f, AthleteExpression.Fierce, AthleteHandPose.Open, AthleteHandPose.Fist, 1.04f, 1.02f)),
            new Keyframe(0.46f, AthleteSkeletalPose.Make( 0.12f, 0.04f, -16f, -26f,  12f,  32f, -28f, -14f,  52f, -20f, -12f,  12f, 56f,  106f,  6f, AthleteExpression.Fierce, AthleteHandPose.Open, AthleteHandPose.Fist, 1.12f, 0.92f)),
            new Keyframe(0.66f, AthleteSkeletalPose.Make( 0.11f, -0.02f,-24f, -38f,  20f,  30f, -28f, -10f,  46f, -22f, -10f, -38f, 48f,   -6f, 24f, AthleteExpression.Fierce, AthleteHandPose.Fist, AthleteHandPose.Open, 1.07f, 0.95f)),
            new Keyframe(0.86f, AthleteSkeletalPose.Make( 0.04f, -0.02f,-12f, -20f,  12f,   6f, -30f,  -8f,  24f, -26f,  -6f,  10f, 44f,    8f, 38f, AthleteExpression.Focused, AthleteHandPose.Open, AthleteHandPose.Open, 1.01f, 0.99f)),
            new Keyframe(1.00f, AthleteSkeletalPose.Make( 0.00f, -0.02f, -4f, -10f,   8f, -10f, -26f,  -6f,  18f, -24f,  -6f,  42f, 42f,   16f, 42f, AthleteExpression.Focused, AthleteHandPose.Open, AthleteHandPose.Open, 1.00f, 1.00f)),
        };

        private static readonly Keyframe[] CelebrateTrack =
        {
            new Keyframe(0.00f, AthleteSkeletalPose.Make(0f, -0.14f, -6f, -12f,  6f, -16f, -34f, 22f, 24f, -38f, 16f,  38f, 64f,  22f, 72f, AthleteExpression.Joy, AthleteHandPose.Fist, AthleteHandPose.Fist, 1.05f, 0.95f)),
            new Keyframe(0.32f, AthleteSkeletalPose.Make(0f,  0.14f,  6f,  10f, -10f, -10f, -28f, -12f, 14f, -24f, -12f, 152f, 22f, 162f, 18f, AthleteExpression.Joy, AthleteHandPose.Fist, AthleteHandPose.Fist, 0.95f, 1.07f)),
            new Keyframe(0.64f, AthleteSkeletalPose.Make(0f,  0.02f,  2f,   4f,  -6f, -14f, -16f,  12f, 20f, -20f,   8f, 134f, 34f, 148f, 28f, AthleteExpression.Joy, AthleteHandPose.Fist, AthleteHandPose.Fist, 1.00f, 1.01f)),
            new Keyframe(1.00f, AthleteSkeletalPose.Make(0f, -0.14f, -6f, -12f,  6f, -16f, -34f, 22f, 24f, -38f, 16f,  38f, 64f,  22f, 72f, AthleteExpression.Joy, AthleteHandPose.Fist, AthleteHandPose.Fist, 1.05f, 0.95f)),
        };

        private static readonly Keyframe[] SlumpTrack =
        {
            new Keyframe(0.00f, AthleteSkeletalPose.Make(0f, -0.12f, -14f, -32f, -14f, -18f, -28f, 20f, 26f, -34f, 16f, 28f, 20f, 22f, 18f, AthleteExpression.Focused, AthleteHandPose.Open, AthleteHandPose.Open, 1.02f, 0.98f)),
            new Keyframe(0.50f, AthleteSkeletalPose.Make(0f, -0.16f, -16f, -38f, -18f, -18f, -34f, 24f, 28f, -40f, 20f, 32f, 18f, 26f, 16f, AthleteExpression.Focused, AthleteHandPose.Open, AthleteHandPose.Open, 1.03f, 0.97f)),
            new Keyframe(1.00f, AthleteSkeletalPose.Make(0f, -0.12f, -14f, -32f, -14f, -18f, -28f, 20f, 26f, -34f, 16f, 28f, 20f, 22f, 18f, AthleteExpression.Focused, AthleteHandPose.Open, AthleteHandPose.Open, 1.02f, 0.98f)),
        };

        public static AthleteSkeletalPose EvaluateIdle(float t) => EvaluateTrack(IdleTrack, t, true);
        public static AthleteSkeletalPose EvaluateRun(float t) => EvaluateTrack(RunTrack, t, true, false);
        public static AthleteSkeletalPose EvaluateJump(float t) => EvaluateTrack(JumpTrack, t, false);
        public static AthleteSkeletalPose EvaluateFall(float t) => EvaluateTrack(FallTrack, t, false);
        public static AthleteSkeletalPose EvaluateLanding(float t) => EvaluateTrack(LandingTrack, t, false);
        public static AthleteSkeletalPose EvaluateTossPrep(float t) => EvaluateTrack(TossPrepTrack, t, true);
        public static AthleteSkeletalPose EvaluateTossRelease(float t) => EvaluateTrack(TossReleaseTrack, t, false);
        public static AthleteSkeletalPose EvaluateServe(float t) => EvaluateTrack(ServeTrack, t, false);
        public static AthleteSkeletalPose EvaluateBump(float t) => EvaluateTrack(BumpTrack, t, false);
        public static AthleteSkeletalPose EvaluateSlide(float t) => EvaluateTrack(SlideTrack, t, false);
        public static AthleteSkeletalPose EvaluateSpikeLight(float t) => EvaluateTrack(SpikeLightTrack, t, false);
        public static AthleteSkeletalPose EvaluateSpikeMedium(float t) => EvaluateTrack(SpikeMediumTrack, t, false);
        public static AthleteSkeletalPose EvaluateSpikeStrong(float t) => EvaluateTrack(SpikeStrongTrack, t, false);
        public static AthleteSkeletalPose EvaluateCelebrate(float t) => EvaluateTrack(CelebrateTrack, t, true);
        public static AthleteSkeletalPose EvaluateSlump(float t) => EvaluateTrack(SlumpTrack, t, true);
    }
}

