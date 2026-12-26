using UnityEngine;

namespace Presentation.V3
{
    /// <summary>
    /// Complete biomechanical 2D volleyball pose & motion curve library for V3.
    /// Every continuous action uses genuine multi-phase cyclic articulation; every discrete volleyball
    /// skill models real anticipation -> kinetic chain whip -> contact -> follow-through -> recovery.
    /// Strictly distinguishes:
    /// - Forearm Bump Dig (shared_hand_bump platform) vs. Overhead Finger Set (actionStatus == 6 diamond hands)
    /// - Offensive Jump Bowstring Arch vs. Defensive Net-Block Two-Handed Vertical Seal
    /// - Aerial Tucked/Pike Boom Spike vs. Grounded Standing Drive Spike (feet planted on floor!)
    /// - Floor-Skimming Pancake Dive Slide (chest/knee/lead-palm skimming FloorY with zero hovering!)
    /// </summary>
    public static class V3BiomechanicalPoseLibrary
    {
        public static V3SkeletalPose EvaluateIdleReady(float clockSec, float ballLookPitchDeg)
        {
            float breath = Mathf.Sin(clockSec * 2.8f);
            float microBounce = Mathf.Sin(clockSec * 5.6f);

            var p = V3SkeletalPose.DefaultReady();
            p.pelvisZ = -5f + breath * 1.0f;
            p.torsoZ = -10f + breath * 1.8f;
            p.headZ = Mathf.Clamp(7f + ballLookPitchDeg * 0.45f - breath * 1.2f, -12f, 26f);

            p.fThighZ = 20f + microBounce * 1.6f;
            p.fShinZ = -22f - microBounce * 2.2f;
            p.fFootZ = 2f;

            p.bThighZ = -15f - microBounce * 1.4f;
            p.bShinZ = -14f - microBounce * 1.8f;
            p.bFootZ = 8f;

            p.fUArmZ = -4f + breath * 2.8f;
            p.fFArmZ = 44f - breath * 2.4f;
            p.bUArmZ = 24f - breath * 2.2f;
            p.bFArmZ = 38f + breath * 2.0f;

            p.expression = V3Expression.Neutral;
            p.frontHand = V3HandMode.Open;
            p.backHand = V3HandMode.Open;
            p.floorMode = V3FloorContactMode.PinFeetToFloor;
            return p;
        }

        public static V3SkeletalPose EvaluateSprint(float cycle01, float forwardFactor, float accelLeanBoost)
        {
            // Genuine 4-keyframe asymmetric running biomechanics:
            // Contact (0.0) -> Down/Recoil (0.18) -> Push-Off/Flight (0.38) -> Opposite Contact (0.50)
            float rad = cycle01 * Mathf.PI * 2f;
            float s1 = Mathf.Sin(rad);
            float c1 = Mathf.Cos(rad);
            float s2 = Mathf.Sin(rad * 2f);

            // Asymmetric knee fold during recovery swing (leg folds tightly -72 deg coming forward, extends -14 deg on drive!)
            float fRecovery = Mathf.Clamp01(-c1);
            float bRecovery = Mathf.Clamp01(c1);

            var p = V3SkeletalPose.DefaultReady();
            float dirLean = forwardFactor >= 0f ? 1f : -0.55f;
            p.pelvisZ = -10f * dirLean + s2 * 2.5f;
            p.torsoZ = -21f * dirLean - accelLeanBoost * 8f + s2 * 2.2f;
            p.headZ = 16f * dirLean + accelLeanBoost * 5f;

            p.fThighZ = 46f * s1 + 4f;
            p.fShinZ = Mathf.Lerp(-16f, -74f, fRecovery * fRecovery) - Mathf.Clamp01(s1) * 12f;
            p.fFootZ = Mathf.Lerp(10f, -22f, fRecovery);

            p.bThighZ = -46f * s1 + 4f;
            p.bShinZ = Mathf.Lerp(-16f, -74f, bRecovery * bRecovery) - Mathf.Clamp01(-s1) * 12f;
            p.bFootZ = Mathf.Lerp(10f, -22f, bRecovery);

            // Opposite arm counter-drive (front arm drives back when front leg drives forward!)
            p.fUArmZ = -48f * s1 + 4f;
            p.fFArmZ = Mathf.Lerp(58f, 88f, Mathf.Clamp01(-s1));
            p.bUArmZ = 52f * s1 + 6f;
            p.bFArmZ = Mathf.Lerp(56f, 86f, Mathf.Clamp01(s1));

            // Flight lift at push-off peaks (cycle ~0.22 and ~0.72)
            p.hipY = Mathf.Max(0f, -s2) * 0.085f;
            p.expression = V3Expression.Focused;
            p.frontHand = V3HandMode.Fist;
            p.backHand = V3HandMode.Fist;
            p.floorMode = V3FloorContactMode.VelocityRunFeet;
            return p;
        }

        public static V3SkeletalPose EvaluateRunStopBrake(float t01)
        {
            float e = Mathf.Sin(Mathf.Clamp01(t01) * Mathf.PI);
            var p = V3SkeletalPose.DefaultReady();
            p.hipX = -0.06f * e;
            p.pelvisZ = -8f - 8f * e;
            p.torsoZ = -14f - 12f * e;
            p.headZ = 14f + 8f * e;
            p.fThighZ = 38f * e + 18f * (1f - e);
            p.fShinZ = -44f * e - 18f * (1f - e);
            p.fFootZ = 12f * e;
            p.bThighZ = -24f * e - 14f * (1f - e);
            p.bShinZ = -28f * e - 12f * (1f - e);
            p.fUArmZ = -24f * e - 6f * (1f - e);
            p.fFArmZ = 52f;
            p.bUArmZ = 38f * e + 24f * (1f - e);
            p.bFArmZ = 44f;
            p.expression = V3Expression.Focused;
            p.frontHand = V3HandMode.Open;
            p.backHand = V3HandMode.Open;
            p.floorMode = V3FloorContactMode.PinFeetToFloor;
            return p;
        }

        public static V3SkeletalPose EvaluateOffensiveJump(float ascent01)
        {
            float t = Mathf.Clamp01(ascent01);

            // Phase 1 (0.00..0.14): Explosive Takeoff Leg-Drive Thrust (arms driving up from back-swing, knees extending!)
            var takeoffThrust = new V3SkeletalPose
            {
                hipX = 0.02f,
                hipY = -0.04f,
                pelvisZ = -10f,
                torsoZ = -16f,
                headZ = 18f,
                fThighZ = 22f,
                fShinZ = -28f,
                fFootZ = -24f,
                bThighZ = -18f,
                bShinZ = -22f,
                bFootZ = -26f,
                fUArmZ = -34f,
                fFArmZ = 52f,
                bUArmZ = 78f,
                bFArmZ = 34f,
                scaleX = 0.96f,
                scaleY = 1.05f,
                expression = V3Expression.Focused,
                frontHand = V3HandMode.Open,
                backHand = V3HandMode.Open,
                floorMode = V3FloorContactMode.FreeAirborne
            };

            // Phase 2 (0.14..0.38): Rising Elbow-Draw Transition (guide arm locks onto ball, hitting elbow pulls past ear!)
            var midRiseDraw = new V3SkeletalPose
            {
                hipX = -0.02f,
                hipY = 0.02f,
                pelvisZ = 6f,
                torsoZ = 12f,
                headZ = 4f,
                fThighZ = -10f,
                fShinZ = -48f,
                fFootZ = -20f,
                bThighZ = -26f,
                bShinZ = -58f,
                bFootZ = -22f,
                fUArmZ = 172f,
                fFArmZ = -38f,
                bUArmZ = 122f,
                bFArmZ = 20f,
                scaleX = 0.99f,
                scaleY = 1.02f,
                expression = V3Expression.Focused,
                frontHand = V3HandMode.Open,
                backHand = V3HandMode.Open,
                floorMode = V3FloorContactMode.FreeAirborne
            };

            // Phase 3 (0.38..1.00): Full Loaded C-Arch Bowstring (elbow HIGH behind head, forearm cocked up above crown!)
            var bowstring = new V3SkeletalPose
            {
                hipX = -0.05f,
                hipY = 0.05f,
                pelvisZ = 16f,
                torsoZ = 25f,
                headZ = -8f,
                fThighZ = -26f,
                fShinZ = -70f,
                fFootZ = -20f,
                bThighZ = -38f,
                bShinZ = -78f,
                bFootZ = -24f,
                fUArmZ = -146f,
                fFArmZ = -74f,
                bUArmZ = 134f,
                bFArmZ = 16f,
                scaleX = 1.0f,
                scaleY = 1.0f,
                expression = V3Expression.Fierce,
                frontHand = V3HandMode.Open,
                backHand = V3HandMode.Open,
                floorMode = V3FloorContactMode.FreeAirborne
            };

            if (t < 0.16f)
            {
                return V3SkeletalPose.Lerp(in takeoffThrust, in midRiseDraw, Mathf.SmoothStep(0f, 1f, t / 0.16f));
            }
            if (t < 0.42f)
            {
                return V3SkeletalPose.Lerp(in midRiseDraw, in bowstring, Mathf.SmoothStep(0f, 1f, (t - 0.16f) / 0.26f));
            }
            // Subtle breathing/coiling deepening at peak bowstring hang-time so apex never freezes!
            float hang = Mathf.SmoothStep(0f, 1f, (t - 0.42f) / 0.58f);
            bowstring.torsoZ += 4f * hang;
            bowstring.fUArmZ -= 6f * hang;
            bowstring.fShinZ -= 6f * hang;
            return bowstring;
        }

        public static V3SkeletalPose EvaluateDefensiveNetBlock(float air01)
        {
            // Genuine 3-Phase Multi-Keyframe Net Block:
            // Phase 1 (0.00..0.28): Knee-drive takeoff with bent forearms rising past chest
            // Phase 2 (0.28..0.64): Full vertical column rise extending hands high above net tape
            // Phase 3 (0.64..1.00): Aggressive Peak Net-Plane Pike Seal (shoulders, torso & wrists press forward over net!)
            float t = Mathf.Clamp01(air01);

            var blockDrive = new V3SkeletalPose
            {
                hipX = -0.02f,
                hipY = -0.02f,
                pelvisZ = -6f,
                torsoZ = -12f,
                headZ = 14f,
                fThighZ = 28f,
                fShinZ = -48f,
                fFootZ = -14f,
                bThighZ = -10f,
                bShinZ = -38f,
                bFootZ = -18f,
                fUArmZ = 94f,
                fFArmZ = 48f,
                fHandZ = -4f,
                bUArmZ = 102f,
                bFArmZ = 44f,
                bHandZ = -4f,
                scaleX = 0.98f,
                scaleY = 1.03f,
                expression = V3Expression.Focused,
                frontHand = V3HandMode.Open,
                backHand = V3HandMode.Open,
                floorMode = V3FloorContactMode.FreeAirborne
            };

            var verticalReach = new V3SkeletalPose
            {
                hipX = 0.01f,
                hipY = 0.03f,
                pelvisZ = -2f,
                torsoZ = -4f,
                headZ = 12f,
                fThighZ = 8f,
                fShinZ = -12f,
                fFootZ = -18f,
                bThighZ = -6f,
                bShinZ = -12f,
                bFootZ = -20f,
                fUArmZ = 168f,
                fFArmZ = 6f,
                fHandZ = -6f,
                bUArmZ = 174f,
                bFArmZ = 5f,
                bHandZ = -6f,
                scaleX = 0.98f,
                scaleY = 1.04f,
                expression = V3Expression.Fierce,
                frontHand = V3HandMode.Open,
                backHand = V3HandMode.Open,
                floorMode = V3FloorContactMode.FreeAirborne
            };

            var peakPikeSeal = new V3SkeletalPose
            {
                hipX = 0.05f,
                hipY = 0.02f,
                pelvisZ = -10f,
                torsoZ = -20f,
                headZ = 20f,
                fThighZ = 24f,
                fShinZ = -16f,
                fFootZ = -12f,
                bThighZ = 10f,
                bShinZ = -14f,
                bFootZ = -14f,
                fUArmZ = 146f,
                fFArmZ = -10f,
                fHandZ = -18f,
                bUArmZ = 152f,
                bFArmZ = -8f,
                bHandZ = -18f,
                scaleX = 1.01f,
                scaleY = 1.01f,
                expression = V3Expression.Fierce,
                frontHand = V3HandMode.Open,
                backHand = V3HandMode.Open,
                floorMode = V3FloorContactMode.FreeAirborne
            };

            if (t < 0.30f)
            {
                return V3SkeletalPose.Lerp(in blockDrive, in verticalReach, Mathf.SmoothStep(0f, 1f, t / 0.30f));
            }
            return V3SkeletalPose.Lerp(in verticalReach, in peakPikeSeal, Mathf.SmoothStep(0f, 1f, (t - 0.30f) / 0.70f));
        }

        public static V3SkeletalPose EvaluateFall(float fall01)
        {
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(fall01));
            var start = new V3SkeletalPose
            {
                pelvisZ = 4f,
                torsoZ = 6f,
                headZ = -4f,
                fThighZ = -8f,
                fShinZ = -46f,
                fFootZ = -16f,
                bThighZ = -22f,
                bShinZ = -52f,
                bFootZ = -18f,
                fUArmZ = 42f,
                fFArmZ = 32f,
                bUArmZ = 64f,
                bFArmZ = 28f,
                scaleX = 1f,
                scaleY = 1f,
                expression = V3Expression.Focused,
                frontHand = V3HandMode.Open,
                backHand = V3HandMode.Open,
                floorMode = V3FloorContactMode.FreeAirborne
            };
            var prepareLand = new V3SkeletalPose
            {
                pelvisZ = -4f,
                torsoZ = -10f,
                headZ = 8f,
                fThighZ = 16f,
                fShinZ = -18f,
                fFootZ = -10f,
                bThighZ = -10f,
                bShinZ = -16f,
                bFootZ = -12f,
                fUArmZ = -16f,
                fFArmZ = 38f,
                bUArmZ = 22f,
                bFArmZ = 34f,
                scaleX = 0.99f,
                scaleY = 1.02f,
                expression = V3Expression.Focused,
                frontHand = V3HandMode.Open,
                backHand = V3HandMode.Open,
                floorMode = V3FloorContactMode.FreeAirborne
            };
            return V3SkeletalPose.Lerp(in start, in prepareLand, t);
        }

        public static V3SkeletalPose EvaluateLanding(float t01)
        {
            // Shock-absorbing athletic knee bend (peaks at t=0.35, springs cleanly into Ready at t=1.0)
            float u = Mathf.Clamp01(t01);
            float dip = u < 0.35f ? Mathf.SmoothStep(0f, 1f, u / 0.35f) : Mathf.SmoothStep(1f, 0f, (u - 0.35f) / 0.65f);

            var p = V3SkeletalPose.DefaultReady();
            p.pelvisZ = Mathf.Lerp(-5f, -14f, dip);
            p.torsoZ = Mathf.Lerp(-10f, -26f, dip);
            p.headZ = Mathf.Lerp(7f, 20f, dip);

            p.fThighZ = Mathf.Lerp(20f, 44f, dip);
            p.fShinZ = Mathf.Lerp(-22f, -58f, dip);
            p.fFootZ = Mathf.Lerp(2f, 8f, dip);

            p.bThighZ = Mathf.Lerp(-15f, -22f, dip);
            p.bShinZ = Mathf.Lerp(-14f, -48f, dip);
            p.bFootZ = Mathf.Lerp(8f, 14f, dip);

            p.fUArmZ = Mathf.Lerp(-4f, -28f, dip);
            p.fFArmZ = Mathf.Lerp(44f, 54f, dip);
            p.bUArmZ = Mathf.Lerp(24f, 38f, dip);
            p.bFArmZ = Mathf.Lerp(38f, 46f, dip);

            p.scaleX = Mathf.Lerp(1f, 1.03f, dip);
            p.scaleY = Mathf.Lerp(1f, 0.97f, dip);
            p.expression = V3Expression.Focused;
            p.floorMode = V3FloorContactMode.PinFeetToFloor;
            return p;
        }

        public static V3SkeletalPose EvaluateAerialSpike(float t01, int tier)
        {
            // True 4-Keyframe Overhead Mid-Air Volleyball Spike (guarantees clockwise overhead whip 11:00 -> 12:00 -> 1:30 -> 4:30!):
            // 0.00..0.22: High Loaded Bowstring (elbow HIGH behind head -148 deg, forearm cocked above crown -72 deg)
            // 0.22..0.38: Overhead Reach Apex (+176 deg straight overhead 12 o'clock!)
            // 0.38..0.58: Violent Abdominal Pike Contact Whip (+126 deg forward-high strike toward net!)
            // 0.58..1.00: Full Downward Follow-Through (+42 deg across front of waist)
            float t = Mathf.Clamp01(t01);
            float power = tier == 3 ? 1.14f : (tier == 1 ? 0.84f : 1.0f);

            var cocked = new V3SkeletalPose
            {
                hipX = -0.05f,
                hipY = 0.05f,
                pelvisZ = 16f * power,
                torsoZ = 24f * power,
                headZ = -6f,
                fThighZ = -26f,
                fShinZ = -74f,
                fFootZ = -22f,
                bThighZ = -38f,
                bShinZ = -82f,
                bFootZ = -24f,
                fUArmZ = -148f,
                fFArmZ = -72f,
                bUArmZ = 130f,
                bFArmZ = 18f,
                scaleX = 1f,
                scaleY = 1f,
                expression = tier >= 2 ? V3Expression.Fierce : V3Expression.Focused,
                frontHand = V3HandMode.Open,
                backHand = V3HandMode.Open,
                floorMode = V3FloorContactMode.FreeAirborne
            };

            var overheadApex = new V3SkeletalPose
            {
                hipX = 0.01f,
                hipY = 0.04f,
                pelvisZ = 0f,
                torsoZ = -4f,
                headZ = 10f,
                fThighZ = 4f,
                fShinZ = -52f,
                fFootZ = -18f,
                bThighZ = -22f,
                bShinZ = -64f,
                bFootZ = -20f,
                fUArmZ = 174f,
                fFArmZ = -12f,
                bUArmZ = 68f,
                bFArmZ = 36f,
                scaleX = 0.99f,
                scaleY = 1.03f,
                expression = V3Expression.Fierce,
                frontHand = V3HandMode.Open,
                backHand = V3HandMode.Fist,
                floorMode = V3FloorContactMode.FreeAirborne
            };

            var contactWhip = new V3SkeletalPose
            {
                hipX = 0.06f,
                hipY = 0.02f,
                pelvisZ = -12f * power,
                torsoZ = -24f * power,
                headZ = 18f,
                fThighZ = 24f * power,
                fShinZ = -34f,
                fFootZ = -14f,
                bThighZ = -10f,
                bShinZ = -48f,
                bFootZ = -18f,
                fUArmZ = 122f,
                fFArmZ = -6f,
                bUArmZ = 20f,
                bFArmZ = 48f,
                scaleX = 1.03f,
                scaleY = 0.98f,
                expression = V3Expression.Fierce,
                frontHand = V3HandMode.Open,
                backHand = V3HandMode.Fist,
                floorMode = V3FloorContactMode.FreeAirborne
            };

            var followThrough = new V3SkeletalPose
            {
                hipX = 0.04f,
                hipY = 0f,
                pelvisZ = -14f,
                torsoZ = -28f * power,
                headZ = 20f,
                fThighZ = 16f,
                fShinZ = -24f,
                fFootZ = -12f,
                bThighZ = -16f,
                bShinZ = -32f,
                bFootZ = -16f,
                fUArmZ = 42f,
                fFArmZ = 26f,
                bUArmZ = -24f,
                bFArmZ = 54f,
                scaleX = 1f,
                scaleY = 1f,
                expression = tier == 3 ? V3Expression.Fierce : V3Expression.Focused,
                frontHand = V3HandMode.Open,
                backHand = V3HandMode.Fist,
                floorMode = V3FloorContactMode.FreeAirborne
            };

            if (t < 0.22f)
            {
                return V3SkeletalPose.Lerp(in cocked, in overheadApex, Mathf.SmoothStep(0f, 1f, t / 0.22f));
            }
            if (t < 0.48f)
            {
                return V3SkeletalPose.Lerp(in overheadApex, in contactWhip, Mathf.SmoothStep(0f, 1f, (t - 0.22f) / 0.26f));
            }
            return V3SkeletalPose.Lerp(in contactWhip, in followThrough, Mathf.SmoothStep(0f, 1f, (t - 0.48f) / 0.52f));
        }

        public static V3SkeletalPose EvaluateGroundedSpike(float t01, int tier)
        {
            // Dedicated Standing Grounded Drive Attack!
            // Feet remain 100% planted on FloorY (NEVER plays aerial tucked-knee pose on the floor!).
            float t = Mathf.Clamp01(t01);
            float power = tier == 3 ? 1.12f : (tier == 1 ? 0.85f : 1.0f);

            var coil = new V3SkeletalPose
            {
                pelvisZ = 8f,
                torsoZ = 14f * power,
                headZ = 6f,
                fThighZ = 22f,
                fShinZ = -24f,
                fFootZ = 0f,
                bThighZ = -18f,
                bShinZ = -22f,
                bFootZ = 10f,
                fUArmZ = -112f,
                fFArmZ = 94f,
                bUArmZ = 96f,
                bFArmZ = 22f,
                scaleX = 1f,
                scaleY = 1f,
                expression = V3Expression.Focused,
                frontHand = V3HandMode.Open,
                backHand = V3HandMode.Open,
                floorMode = V3FloorContactMode.PinFeetToFloor
            };

            var strike = new V3SkeletalPose
            {
                pelvisZ = -10f,
                torsoZ = -20f * power,
                headZ = 14f,
                fThighZ = 28f,
                fShinZ = -26f,
                fFootZ = 2f,
                bThighZ = -26f,
                bShinZ = -14f,
                bFootZ = 18f,
                fUArmZ = 122f,
                fFArmZ = -6f,
                bUArmZ = 18f,
                bFArmZ = 48f,
                scaleX = 1.02f,
                scaleY = 0.99f,
                expression = tier >= 2 ? V3Expression.Fierce : V3Expression.Focused,
                frontHand = V3HandMode.Open,
                backHand = V3HandMode.Fist,
                floorMode = V3FloorContactMode.PinFeetToFloor
            };

            var follow = V3SkeletalPose.DefaultReady();
            follow.torsoZ = -18f;
            follow.fUArmZ = 26f;
            follow.fFArmZ = 34f;
            follow.bUArmZ = -16f;
            follow.bFArmZ = 48f;
            follow.expression = V3Expression.Focused;

            if (t < 0.38f)
            {
                return V3SkeletalPose.Lerp(in coil, in strike, Mathf.SmoothStep(0f, 1f, t / 0.38f));
            }
            return V3SkeletalPose.Lerp(in strike, in follow, Mathf.SmoothStep(0f, 1f, (t - 0.38f) / 0.62f));
        }

        public static V3SkeletalPose EvaluateOverhandServe(float t01)
        {
            float t = Mathf.Clamp01(t01);
            var prep = new V3SkeletalPose
            {
                pelvisZ = 10f,
                torsoZ = 16f,
                headZ = 10f,
                fThighZ = 20f,
                fShinZ = -16f,
                fFootZ = 0f,
                bThighZ = -20f,
                bShinZ = -18f,
                bFootZ = 10f,
                fUArmZ = -108f,
                fFArmZ = 92f,
                bUArmZ = 104f,
                bFArmZ = 18f,
                scaleX = 1f,
                scaleY = 1f,
                expression = V3Expression.Focused,
                frontHand = V3HandMode.Open,
                backHand = V3HandMode.Open,
                floorMode = V3FloorContactMode.PinFeetToFloor
            };
            var hit = new V3SkeletalPose
            {
                pelvisZ = -10f,
                torsoZ = -18f,
                headZ = 14f,
                fThighZ = 26f,
                fShinZ = -22f,
                fFootZ = 2f,
                bThighZ = -28f,
                bShinZ = -12f,
                bFootZ = 18f,
                fUArmZ = 132f,
                fFArmZ = 6f,
                bUArmZ = 24f,
                bFArmZ = 44f,
                scaleX = 1f,
                scaleY = 1.02f,
                expression = V3Expression.Fierce,
                frontHand = V3HandMode.Open,
                backHand = V3HandMode.Open,
                floorMode = V3FloorContactMode.PinFeetToFloor
            };
            var recover = V3SkeletalPose.DefaultReady();
            recover.fUArmZ = 28f;
            recover.fFArmZ = 36f;

            if (t < 0.42f)
            {
                return V3SkeletalPose.Lerp(in prep, in hit, Mathf.SmoothStep(0f, 1f, t / 0.42f));
            }
            return V3SkeletalPose.Lerp(in hit, in recover, Mathf.SmoothStep(0f, 1f, (t - 0.42f) / 0.58f));
        }

        public static V3SkeletalPose EvaluateAttackServeTossPrep(float clockSec)
        {
            float coil = Mathf.Sin(clockSec * 3.8f);
            var p = V3SkeletalPose.DefaultReady();
            p.pelvisZ = -8f + coil * 1.2f;
            p.torsoZ = -15f + coil * 2.0f;
            p.headZ = 12f - coil * 1.5f;
            p.fThighZ = 24f;
            p.fShinZ = -28f;
            p.bThighZ = -18f;
            p.bShinZ = -20f;
            p.fUArmZ = 34f + coil * 3f;
            p.fFArmZ = 32f - coil * 2f;
            p.bUArmZ = 40f + coil * 3f;
            p.bFArmZ = 28f - coil * 2f;
            p.expression = V3Expression.Focused;
            p.frontHand = V3HandMode.Open;
            p.backHand = V3HandMode.Open;
            p.floorMode = V3FloorContactMode.PinFeetToFloor;
            return p;
        }

        public static V3SkeletalPose EvaluateAttackServeTossRelease(float t01)
        {
            float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t01));
            var lowHold = EvaluateAttackServeTossPrep(0f);
            var highRelease = new V3SkeletalPose
            {
                pelvisZ = 4f,
                torsoZ = 8f,
                headZ = 22f,
                fThighZ = 14f,
                fShinZ = -14f,
                fFootZ = 0f,
                bThighZ = -16f,
                bShinZ = -12f,
                bFootZ = 12f,
                fUArmZ = 122f,
                fFArmZ = 14f,
                bUArmZ = 128f,
                bFArmZ = 12f,
                scaleX = 0.99f,
                scaleY = 1.02f,
                expression = V3Expression.Focused,
                frontHand = V3HandMode.Open,
                backHand = V3HandMode.Open,
                floorMode = V3FloorContactMode.PinFeetToFloor
            };
            return V3SkeletalPose.Lerp(in lowHold, in highRelease, u);
        }

        public static V3SkeletalPose EvaluateForearmBump(float t01, bool isAirborne)
        {
            // Genuine 3-Phase Forearm Dig:
            // Phase 1 (0.00..0.24): Low wide cushion absorb (deep knee bend -72 deg, lowered 44 deg platform)
            // Phase 2 (0.24..0.62): Dynamic upward leg-and-shoulder platform shrug (legs extend to -22 deg, platform lifts to 88 deg!)
            // Phase 3 (0.62..1.00): Unclasp into split-step ready stance
            float t = Mathf.Clamp01(t01);
            var mode = isAirborne ? V3FloorContactMode.FreeAirborne : V3FloorContactMode.PinFeetToFloor;

            var lowAbsorb = V3SkeletalPose.DefaultReady();
            lowAbsorb.pelvisZ = -16f;
            lowAbsorb.torsoZ = -38f;
            lowAbsorb.headZ = 28f;
            lowAbsorb.fThighZ = 52f;
            lowAbsorb.fShinZ = -70f;
            lowAbsorb.fFootZ = 8f;
            lowAbsorb.bThighZ = -20f;
            lowAbsorb.bShinZ = -52f;
            lowAbsorb.bFootZ = 12f;
            lowAbsorb.fUArmZ = 44f;
            lowAbsorb.fFArmZ = 8f;
            lowAbsorb.bUArmZ = 47f;
            lowAbsorb.bFArmZ = 7f;
            lowAbsorb.expression = V3Expression.Focused;
            lowAbsorb.frontHand = V3HandMode.BumpPlatform;
            lowAbsorb.backHand = V3HandMode.BumpPlatform;
            lowAbsorb.floorMode = mode;

            var upwardShrug = V3SkeletalPose.DefaultReady();
            upwardShrug.pelvisZ = -6f;
            upwardShrug.torsoZ = -16f;
            upwardShrug.headZ = 18f;
            upwardShrug.fThighZ = 22f;
            upwardShrug.fShinZ = -24f;
            upwardShrug.fFootZ = -4f;
            upwardShrug.bThighZ = -14f;
            upwardShrug.bShinZ = -18f;
            upwardShrug.bFootZ = 14f;
            upwardShrug.fUArmZ = 88f;
            upwardShrug.fFArmZ = 10f;
            upwardShrug.bUArmZ = 91f;
            upwardShrug.bFArmZ = 9f;
            upwardShrug.expression = V3Expression.Fierce;
            upwardShrug.frontHand = V3HandMode.BumpPlatform;
            upwardShrug.backHand = V3HandMode.BumpPlatform;
            upwardShrug.floorMode = mode;

            var recover = V3SkeletalPose.DefaultReady();
            recover.floorMode = mode;

            if (t < 0.20f)
            {
                return V3SkeletalPose.Lerp(in recover, in lowAbsorb, Mathf.SmoothStep(0f, 1f, t / 0.20f));
            }
            if (t < 0.58f)
            {
                return V3SkeletalPose.Lerp(in lowAbsorb, in upwardShrug, Mathf.SmoothStep(0f, 1f, (t - 0.20f) / 0.38f));
            }
            return V3SkeletalPose.Lerp(in upwardShrug, in recover, Mathf.SmoothStep(0f, 1f, (t - 0.58f) / 0.42f));
        }

        public static V3SkeletalPose EvaluateOverheadFingerSet(float t01, bool isAirborne)
        {
            // Dedicated Setter Action (SimActionState.Set == 6)!
            // Hands raised high above forehead forming diamond window -> soft knee & wrist skyward extension!
            float t = Mathf.Clamp01(t01);

            var receiveWindow = new V3SkeletalPose
            {
                pelvisZ = 2f,
                torsoZ = 6f,
                headZ = 22f,
                fThighZ = 26f,
                fShinZ = -34f,
                fFootZ = 4f,
                bThighZ = -18f,
                bShinZ = -28f,
                bFootZ = 8f,
                fUArmZ = 122f,
                fFArmZ = 36f,
                fHandZ = -16f,
                bUArmZ = 130f,
                bFArmZ = 32f,
                bHandZ = -14f,
                scaleX = 1f,
                scaleY = 1f,
                expression = V3Expression.Focused,
                frontHand = V3HandMode.Open,
                backHand = V3HandMode.Open,
                floorMode = isAirborne ? V3FloorContactMode.FreeAirborne : V3FloorContactMode.PinFeetToFloor
            };

            var pushExtension = new V3SkeletalPose
            {
                pelvisZ = 5f,
                torsoZ = 10f,
                headZ = 24f,
                fThighZ = 14f,
                fShinZ = -14f,
                fFootZ = -4f,
                bThighZ = -14f,
                bShinZ = -12f,
                bFootZ = 10f,
                fUArmZ = 142f,
                fFArmZ = 16f,
                fHandZ = 6f,
                bUArmZ = 148f,
                bFArmZ = 14f,
                bHandZ = 8f,
                scaleX = 0.98f,
                scaleY = 1.02f,
                expression = V3Expression.Focused,
                frontHand = V3HandMode.Open,
                backHand = V3HandMode.Open,
                floorMode = isAirborne ? V3FloorContactMode.FreeAirborne : V3FloorContactMode.PinFeetToFloor
            };

            if (t < 0.42f)
            {
                return V3SkeletalPose.Lerp(in receiveWindow, in pushExtension, Mathf.SmoothStep(0f, 1f, t / 0.42f));
            }
            var finish = V3SkeletalPose.Lerp(in pushExtension, V3SkeletalPose.DefaultReady(), Mathf.SmoothStep(0f, 0.75f, (t - 0.42f) / 0.58f));
            finish.floorMode = isAirborne ? V3FloorContactMode.FreeAirborne : V3FloorContactMode.PinFeetToFloor;
            return finish;
        }

        public static V3SkeletalPose EvaluateFloorSkimmingSlide(float t01)
        {
            // Continuous 4-Phase Living Pancake Dive Slide (100% FLUSH ON FloorY — ZERO Mid-Air Hovering!):
            // Phase 1 (0.00..0.22): Low forward dive-plunge onto court floor (knees bending low, chest dropping to FloorY)
            // Phase 2 (0.22..0.62): Extended horizontal torpedo pancake reach (torso -86 deg flush on FloorY, arm stretching forward!)
            // Phase 3 (0.62..0.88): Low ground-contact shin-kneel & two-palm floor push-up (horizontal shin -90 deg ON FloorY, palms planted ON FloorY!)
            // Phase 4 (0.88..1.00): Athletic drive up into Ready stance
            float t = Mathf.Clamp01(t01);

            var divePlunge = new V3SkeletalPose
            {
                hipX = 0.08f,
                pelvisZ = -66f,
                torsoZ = -74f,
                headZ = 52f,
                fThighZ = -58f,
                fShinZ = -28f,
                fFootZ = -18f,
                bThighZ = -70f,
                bShinZ = -20f,
                bFootZ = -20f,
                fUArmZ = 66f,
                fFArmZ = 18f,
                fHandZ = 8f,
                bUArmZ = -62f,
                bFArmZ = 24f,
                scaleX = 1.02f,
                scaleY = 0.98f,
                expression = V3Expression.Focused,
                frontHand = V3HandMode.Open,
                backHand = V3HandMode.Open,
                floorMode = V3FloorContactMode.FloorSkimSlide
            };

            var pancakeStretch = new V3SkeletalPose
            {
                hipX = 0.30f,
                pelvisZ = -84f,
                torsoZ = -87f,
                headZ = 70f,
                fThighZ = -86f,
                fShinZ = -4f,
                fFootZ = -20f,
                bThighZ = -89f,
                bShinZ = -2f,
                bFootZ = -22f,
                fUArmZ = 78f,
                fFArmZ = 6f,
                fHandZ = 4f,
                bUArmZ = -87f,
                bFArmZ = 4f,
                scaleX = 1.04f,
                scaleY = 0.96f,
                expression = V3Expression.Fierce,
                frontHand = V3HandMode.Open,
                backHand = V3HandMode.Open,
                floorMode = V3FloorContactMode.FloorSkimSlide
            };

            // Genuine Low Floor Palm Push-Up: front shin lies HORIZONTAL (-18 + -72 = -90 deg) flat on FloorY,
            // while both hands press straight down (+10 deg) onto FloorY under the shoulders to push the chest up!
            var floorPalmPushUp = new V3SkeletalPose
            {
                hipX = 0.12f,
                pelvisZ = -48f,
                torsoZ = -44f,
                headZ = 34f,
                fThighZ = -18f,
                fShinZ = -72f,
                fFootZ = -10f,
                bThighZ = -58f,
                bShinZ = -32f,
                bFootZ = -14f,
                fUArmZ = 10f,
                fFArmZ = 12f,
                fHandZ = 68f,
                bUArmZ = 4f,
                bFArmZ = 16f,
                bHandZ = 64f,
                scaleX = 1.01f,
                scaleY = 0.99f,
                expression = V3Expression.Focused,
                frontHand = V3HandMode.Open,
                backHand = V3HandMode.Open,
                floorMode = V3FloorContactMode.FloorSkimSlide
            };

            var standRecover = EvaluateLanding(0.35f);

            if (t < 0.18f)
            {
                return V3SkeletalPose.Lerp(in divePlunge, in pancakeStretch, Mathf.SmoothStep(0f, 1f, t / 0.18f));
            }
            if (t < 0.50f)
            {
                float g = Mathf.SmoothStep(0f, 1f, (t - 0.18f) / 0.32f);
                return V3SkeletalPose.Lerp(in divePlunge, in pancakeStretch, Mathf.Lerp(0.76f, 1.0f, g));
            }
            if (t < 0.82f)
            {
                float p = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.50f) / 0.22f));
                return V3SkeletalPose.Lerp(in pancakeStretch, in floorPalmPushUp, p);
            }
            return V3SkeletalPose.Lerp(in floorPalmPushUp, in standRecover, Mathf.SmoothStep(0f, 1f, (t - 0.82f) / 0.18f));
        }

        public static V3SkeletalPose EvaluateCelebrate(float clockSec)
        {
            float pump = Mathf.Abs(Mathf.Sin(clockSec * 5.2f));
            var p = V3SkeletalPose.DefaultReady();
            p.pelvisZ = 4f;
            p.torsoZ = 8f + pump * 6f;
            p.headZ = 8f;
            p.fThighZ = 14f;
            p.fShinZ = -12f;
            p.bThighZ = -12f;
            p.bShinZ = -10f;
            p.fUArmZ = 118f + pump * 26f;
            p.fFArmZ = 46f - pump * 22f;
            p.bUArmZ = 108f + pump * 24f;
            p.bFArmZ = 52f - pump * 20f;
            p.expression = V3Expression.Fierce;
            p.frontHand = V3HandMode.Fist;
            p.backHand = V3HandMode.Fist;
            p.floorMode = V3FloorContactMode.PinFeetToFloor;
            return p;
        }

        public static V3SkeletalPose EvaluateSlump(float clockSec)
        {
            float sigh = Mathf.Sin(clockSec * 2.2f);
            var p = V3SkeletalPose.DefaultReady();
            p.pelvisZ = -14f;
            p.torsoZ = -32f + sigh * 2.5f;
            p.headZ = -12f + sigh * 2.0f;
            p.fThighZ = 34f;
            p.fShinZ = -40f;
            p.bThighZ = -14f;
            p.bShinZ = -28f;
            p.fUArmZ = 22f;
            p.fFArmZ = 20f;
            p.bUArmZ = 28f;
            p.bFArmZ = 18f;
            p.expression = V3Expression.Focused;
            p.frontHand = V3HandMode.Open;
            p.backHand = V3HandMode.Open;
            p.floorMode = V3FloorContactMode.PinFeetToFloor;
            return p;
        }
    }
}
