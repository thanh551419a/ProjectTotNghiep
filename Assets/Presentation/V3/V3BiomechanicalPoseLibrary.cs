using UnityEngine;

namespace Presentation.V3
{
    /// <summary>
    /// V3.5 Reference-Grounded Biomechanical 2D Volleyball Pose & Motion Curve Library.
    /// Grounded in Novacheck (1998) running spring-mass mechanics, Coleman et al. (1993) 3-phase volleyball spike
    /// kinetic chain (C-bow -> overhead reach -> abdominal C-crunch whip), and Legacy Stickman contact-first impact sync.
    /// </summary>
    public static class V3BiomechanicalPoseLibrary
    {
        public static V3SkeletalPose EvaluateIdleReady(float clockSec, float ballLookPitchDeg)
        {
            return EvaluatePreServeIdle(clockSec, ballLookPitchDeg);
        }

        public static V3SkeletalPose EvaluatePreServeIdle(float clockSec, float ballLookPitchDeg)
        {
            // Phase-lagged relaxed breathing before serve (chest lags pelvis by 0.55 rad; arms lag chest by 0.85 rad)
            float breathPelvis = Mathf.Sin(clockSec * 2.1f);
            float breathThorax = Mathf.Sin(clockSec * 2.1f - 0.55f);
            float breathArms = Mathf.Sin(clockSec * 2.1f - 1.15f);

            var p = V3SkeletalPose.DefaultReady();
            p.pelvisZ = -2.5f + breathPelvis * 0.8f;
            p.torsoZ = -5.0f + breathThorax * 1.3f;
            p.thoraxZ = -1.0f + breathThorax * 1.0f;
            p.headZ = Mathf.Clamp(4.5f + ballLookPitchDeg * 0.40f - breathThorax * 0.9f, -10f, 24f);

            p.fThighZ = 11f + breathPelvis * 0.8f;
            p.fShinZ = -11f - breathPelvis * 1.0f;
            p.fFootZ = 0f;

            p.bThighZ = -9f - breathPelvis * 0.7f;
            p.bShinZ = -9f - breathPelvis * 0.9f;
            p.bFootZ = 18f;

            p.fUArmZ = 12f + breathArms * 2.2f;
            p.fFArmZ = 34f - breathArms * 1.8f;
            p.bUArmZ = 22f + breathArms * 2.0f;
            p.bFArmZ = 30f - breathArms * 1.6f;

            p.expression = V3Expression.Neutral;
            p.frontHand = V3HandMode.Open;
            p.backHand = V3HandMode.Open;
            p.floorMode = V3FloorContactMode.PinFeetToFloor;
            return p;
        }

        public static V3SkeletalPose EvaluateLiveDefensiveReady(float clockSec, float ballLookPitchDeg, float splitStepDip01)
        {
            // Athletic lowered volleyball defensive split-step ready stance during live rally (ball.stateFrame == -1)
            float pulse = Mathf.Sin(clockSec * 4.4f);
            float pulseLag = Mathf.Sin(clockSec * 4.4f - 0.65f);
            float split = Mathf.Clamp01(splitStepDip01);

            var p = V3SkeletalPose.DefaultReady();
            p.pelvisZ = -13f - split * 4f + pulse * 0.9f;
            p.torsoZ = -27f - split * 6f + pulseLag * 1.4f;
            p.thoraxZ = -5f - split * 2f;
            p.clavicleProtract = 0.04f;
            p.headZ = Mathf.Clamp(22f + ballLookPitchDeg * 0.55f + split * 4f, -6f, 34f);

            p.fThighZ = 42f + split * 8f + pulse * 1.5f;
            p.fShinZ = -54f - split * 10f - pulse * 2.0f;
            p.fFootZ = 12f;

            p.bThighZ = -18f - split * 4f - pulse * 1.2f;
            p.bShinZ = -44f - split * 8f - pulse * 1.6f;
            p.bFootZ = 62f;

            // Forearms open and poised low in front of knees ready to form instant bump platform or overhead set
            p.fUArmZ = 24f + pulseLag * 2.2f;
            p.fFArmZ = 34f - pulseLag * 1.8f;
            p.bUArmZ = 32f + pulseLag * 2.0f;
            p.bFArmZ = 30f - pulseLag * 1.6f;

            p.expression = V3Expression.Focused;
            p.frontHand = V3HandMode.Open;
            p.backHand = V3HandMode.Open;
            p.floorMode = V3FloorContactMode.PinFeetToFloor;
            return p;
        }

        public static V3SkeletalPose EvaluatePreServeWalkWithBall(float cycle01)
        {
            // Calm, controlled lower-body approach walk before serving while upper body cradles ENTITY_BALL
            float rad = cycle01 * Mathf.PI * 2f;
            float s1 = Mathf.Sin(rad);
            float c1 = Mathf.Cos(rad);

            float fSwing = Mathf.Clamp01(c1);
            float bSwing = Mathf.Clamp01(-c1);

            var p = V3SkeletalPose.DefaultReady();
            p.pelvisZ = -4f;
            p.torsoZ = -7f;
            p.thoraxZ = -2f;
            p.headZ = 6f;

            p.fThighZ = 22f * s1 + 3f;
            p.fShinZ = Mathf.Lerp(-14f, -46f, fSwing);
            p.fFootZ = -(p.fThighZ + p.fShinZ) * 0.85f;

            p.bThighZ = -22f * s1 + 3f;
            p.bShinZ = Mathf.Lerp(-14f, -46f, bSwing);
            p.bFootZ = -(p.bThighZ + p.bShinZ) * 0.85f;

            p.fUArmZ = 32f;
            p.fFArmZ = 28f;
            p.bUArmZ = 38f;
            p.bFArmZ = 24f;
            p.expression = V3Expression.Focused;
            p.frontHand = V3HandMode.Open;
            p.backHand = V3HandMode.Open;
            p.floorMode = V3FloorContactMode.PinFeetToFloor;
            return p;
        }

        public static V3SkeletalPose EvaluateDefensiveBackpedal(float cycle01, float ballLookPitchDeg)
        {
            // Live-rally net-facing defensive shuffle/backpedal: low CoM, eyes locked on ball, Open dig-ready hands!
            float rad = cycle01 * Mathf.PI * 2f;
            float s1 = Mathf.Sin(rad);
            float c1 = Mathf.Cos(rad);

            float fLift = Mathf.Clamp01(-c1);
            float bLift = Mathf.Clamp01(c1);

            var p = V3SkeletalPose.DefaultReady();
            p.pelvisZ = -12f;
            p.torsoZ = -25f;
            p.thoraxZ = -5f;
            p.clavicleProtract = 0.04f;
            p.headZ = Mathf.Clamp(20f + ballLookPitchDeg * 0.55f, -6f, 32f);

            p.fThighZ = 30f + 22f * s1;
            p.fShinZ = -48f - 28f * fLift;
            p.fFootZ = -(p.fThighZ + p.fShinZ) * 0.90f;

            p.bThighZ = -8f - 22f * s1;
            p.bShinZ = -42f - 28f * bLift;
            p.bFootZ = -(p.bThighZ + p.bShinZ) * 0.90f;

            p.fUArmZ = 22f - 10f * s1;
            p.fFArmZ = 38f;
            p.bUArmZ = 32f + 10f * s1;
            p.bFArmZ = 34f;

            p.hipY = -0.04f;
            p.expression = V3Expression.Focused;
            p.frontHand = V3HandMode.Open;
            p.backHand = V3HandMode.Open;
            p.floorMode = V3FloorContactMode.PinFeetToFloor;
            return p;
        }

        public static V3SkeletalPose EvaluateSprint(float cycle01, float forwardFactor, float accelLeanBoost)
        {
            if (forwardFactor < -0.05f)
            {
                return EvaluateDefensiveBackpedal(cycle01, 4f);
            }

            // Novacheck (1998) Spring-Mass Asymmetric Running Cycle:
            // - cycle = 0.00: Front-leg Midstance Absorption (fThigh ~ +4 deg, stance knee flexes -50 deg -> LOW pelvis ~2.21u)
            //                 while Back-leg folds tightly (-104 deg) high off the floor!
            // - cycle = 0.25: Split / Push-Off Float (fThigh = +42 deg forward reach, bThigh = -26 deg extended push-off -8 deg
            //                 + plantarflexed ankle push + float lift -> HIGH pelvis ~2.43u!)
            // - cycle = 0.50: Back-leg Midstance Absorption (bThigh ~ +4 deg, stance knee flexes -50 deg -> LOW pelvis ~2.21u)
            //                 while Front-leg folds tightly (-104 deg) high off the floor!
            // - cycle = 0.75: Split / Push-Off Float (fThigh = -26 deg extended push-off, bThigh = +42 deg forward reach -> HIGH pelvis ~2.43u!)
            float rad = cycle01 * Mathf.PI * 2f;
            float s1 = Mathf.Sin(rad);
            float c1 = Mathf.Cos(rad);
            float c2 = Mathf.Cos(rad * 2f); // +1 at midstances (0.0, 0.5), -1 at splits (0.25, 0.75)

            // Phase weights for front leg (stance centered at c1=+1, push-off at s1=-1, high swing fold at c1=-1)
            float fMidstance = Mathf.Pow(Mathf.Clamp01(c1), 1.35f);
            float fSwingFold = Mathf.Pow(Mathf.Clamp01(-c1), 1.15f);
            float fPushOff = Mathf.Pow(Mathf.Clamp01(-s1), 1.4f);
            float fReach = Mathf.Pow(Mathf.Clamp01(s1), 1.3f);

            // Phase weights for back leg (opposite phase: stance centered at c1=-1, push-off at s1=+1, high swing fold at c1=+1)
            float bMidstance = Mathf.Pow(Mathf.Clamp01(-c1), 1.35f);
            float bSwingFold = Mathf.Pow(Mathf.Clamp01(c1), 1.15f);
            float bPushOff = Mathf.Pow(Mathf.Clamp01(s1), 1.4f);
            float bReach = Mathf.Pow(Mathf.Clamp01(-s1), 1.3f);

            var p = V3SkeletalPose.DefaultReady();
            float accel = Mathf.Clamp(accelLeanBoost, 0f, 1.5f);

            p.pelvisZ = -11f - accel * 4f - c2 * 1.8f;
            p.torsoZ = -22f - accel * 10f - c2 * 2.0f;
            p.thoraxZ = -4f - accel * 3f;
            p.headZ = 18f + accel * 6f + c2 * 1.2f;

            // Forward-biased hip swing (+43 deg forward reach vs -25 deg rear extension = +9 deg athletic forward bias)
            p.fThighZ = 34f * s1 + 9f - 3f * fMidstance;
            p.fShinZ = -8f * fPushOff - 58f * fMidstance - 106f * fSwingFold - 26f * fReach;
            // Stance foot sole flat on court during midstance; dorsiflexed (+12 deg) on reach; plantarflexed (-16 deg) on push-off; tucked high on swing!
            float fFlatFoot = -(p.fThighZ + p.fShinZ);
            p.fFootZ = Mathf.Lerp(fFlatFoot, fFlatFoot - 16f, fPushOff) * (1f - fSwingFold) + (-14f) * fSwingFold;
            p.fToeZ = 26f * fPushOff;

            p.bThighZ = -34f * s1 + 9f - 4f * bMidstance;
            p.bShinZ = -10f * bPushOff - 50f * bMidstance - 104f * bSwingFold - 28f * bReach;
            float bFlatFoot = -(p.bThighZ + p.bShinZ);
            p.bFootZ = Mathf.Lerp(bFlatFoot, bFlatFoot - 16f, bPushOff) * (1f - bSwingFold) + (-14f) * bSwingFold;
            p.bToeZ = 26f * bPushOff;

            // Opposite arm counter-rotation with dynamic elbow pump (tighter 96 deg fold forward, 58 deg back)
            p.fUArmZ = -50f * s1 + 6f;
            p.fFArmZ = Mathf.Lerp(56f, 96f, Mathf.Clamp01(-s1));
            p.bUArmZ = 52f * s1 + 8f;
            p.bFArmZ = Mathf.Lerp(54f, 94f, Mathf.Clamp01(s1));

            // Authored Spring-Mass Pelvis Vertical Oscillation:
            // Lowest (~2.20u) at midstance (c2 = +1); Highest (~2.44u) at push-off/float split (c2 = -1)!
            float floatPhase = Mathf.Clamp01(-c2);
            p.hipY = floatPhase * 0.085f;

            p.expression = V3Expression.Focused;
            p.frontHand = V3HandMode.Fist;
            p.backHand = V3HandMode.Fist;
            p.floorMode = V3FloorContactMode.VelocityRunFeet;
            return p;
        }

        public static V3SkeletalPose EvaluateRunStopBrake(float t01)
        {
            // Deceleration bracing vector: lead leg planted well ahead while CoM shifts BACKWARD behind plant foot!
            float u = Mathf.Clamp01(t01);
            float e = u < 0.35f ? Mathf.SmoothStep(0f, 1f, u / 0.35f) : Mathf.SmoothStep(1f, 0f, (u - 0.35f) / 0.65f);

            var p = V3SkeletalPose.DefaultReady();
            p.hipX = -0.15f * e;
            p.pelvisZ = Mathf.Lerp(-5f, 3f, e);
            p.torsoZ = Mathf.Lerp(-12f, -4f, e);
            p.thoraxZ = Mathf.Lerp(-2f, 3f, e);
            p.headZ = Mathf.Lerp(8f, 6f, e);

            p.fThighZ = Mathf.Lerp(20f, 48f, e);
            p.fShinZ = Mathf.Lerp(-22f, -52f, e);
            p.fFootZ = -(p.fThighZ + p.fShinZ);

            p.bThighZ = Mathf.Lerp(-14f, -26f, e);
            p.bShinZ = Mathf.Lerp(-14f, -38f, e);
            p.bFootZ = -(p.bThighZ + p.bShinZ);

            p.fUArmZ = Mathf.Lerp(-4f, -32f, e);
            p.fFArmZ = 48f;
            p.bUArmZ = Mathf.Lerp(24f, 52f, e);
            p.bFArmZ = 42f;
            p.expression = V3Expression.Focused;
            p.frontHand = V3HandMode.Open;
            p.backHand = V3HandMode.Open;
            p.floorMode = V3FloorContactMode.PinFeetToFloor;
            return p;
        }

        public static V3SkeletalPose EvaluateOffensiveJump(float ascent01, float horizMomentumFactor = 0f)
        {
            float t = Mathf.Clamp01(ascent01);
            float hLean = Mathf.Clamp(horizMomentumFactor, -1f, 1f) * 6f;

            // Phase 1 (0.00..0.18): Explosive Forward-Chest Double-Arm Upswing (100% POSITIVE angle path +24 -> +92 deg!
            // Eliminates the -34 -> +172 DeltaAngle(-154) backward shoulder dislocation!)
            var takeoffThrust = new V3SkeletalPose
            {
                hipX = 0.02f,
                hipY = -0.02f,
                pelvisZ = -8f - hLean * 0.5f,
                torsoZ = -14f - hLean,
                thoraxZ = -4f,
                headZ = 18f,
                clavicleLift = 0.04f,
                clavicleProtract = 0.04f,
                fThighZ = 20f,
                fShinZ = -24f,
                fFootZ = -22f,
                fToeZ = 24f,
                bThighZ = -16f,
                bShinZ = -20f,
                bFootZ = -24f,
                bToeZ = 24f,
                fUArmZ = 28f,
                fFArmZ = 46f,
                bUArmZ = 56f,
                bFArmZ = 38f,
                scaleX = 0.97f,
                scaleY = 1.04f,
                expression = V3Expression.Focused,
                frontHand = V3HandMode.Open,
                backHand = V3HandMode.Open,
                floorMode = V3FloorContactMode.FreeAirborne
            };

            // Phase 2 (0.18..0.42): Forward-Overhead Arm Drive (+104 -> +166 deg in front of chest, clavicle elevated!)
            var midRiseDraw = new V3SkeletalPose
            {
                hipX = 0.0f,
                hipY = 0.03f,
                pelvisZ = 6f - hLean * 0.4f,
                torsoZ = 10f - hLean * 0.6f,
                thoraxZ = 6f,
                headZ = 8f,
                clavicleLift = 0.14f,
                clavicleProtract = 0.02f,
                fThighZ = -12f,
                fShinZ = -48f,
                fFootZ = -18f,
                bThighZ = -24f,
                bShinZ = -56f,
                bFootZ = -20f,
                fUArmZ = 154f,
                fFArmZ = -18f,
                bUArmZ = 136f,
                bFArmZ = 18f,
                scaleX = 0.99f,
                scaleY = 1.02f,
                expression = V3Expression.Focused,
                frontHand = V3HandMode.Open,
                backHand = V3HandMode.Open,
                floorMode = V3FloorContactMode.FreeAirborne
            };

            // Phase 3 (0.42..1.00): Loaded 2-Segment C-Bow Arch (torso +18, thorax +12 = smooth +30 deg bow!
            // Hitting elbow drawn high behind crown at +206 deg via continuous forward-overhead path!)
            var bowstring = new V3SkeletalPose
            {
                hipX = -0.05f,
                hipY = 0.05f,
                pelvisZ = 14f,
                torsoZ = 18f - hLean * 0.4f,
                thoraxZ = 12f,
                headZ = -6f,
                clavicleLift = 0.16f,
                clavicleProtract = -0.03f,
                fThighZ = -26f,
                fShinZ = -72f,
                fFootZ = -20f,
                bThighZ = -38f,
                bShinZ = -80f,
                bFootZ = -22f,
                fUArmZ = 204f,
                fFArmZ = -74f,
                bUArmZ = 138f,
                bFArmZ = 16f,
                scaleX = 1.0f,
                scaleY = 1.0f,
                expression = V3Expression.Fierce,
                frontHand = V3HandMode.Open,
                backHand = V3HandMode.Open,
                floorMode = V3FloorContactMode.FreeAirborne
            };

            if (t < 0.20f)
            {
                return V3SkeletalPose.Lerp(in takeoffThrust, in midRiseDraw, Mathf.SmoothStep(0f, 1f, t / 0.20f));
            }
            if (t < 0.46f)
            {
                return V3SkeletalPose.Lerp(in midRiseDraw, in bowstring, Mathf.SmoothStep(0f, 1f, (t - 0.20f) / 0.26f));
            }
            float hang = Mathf.SmoothStep(0f, 1f, (t - 0.46f) / 0.54f);
            bowstring.thoraxZ += 3f * hang;
            bowstring.fUArmZ += 4f * hang;
            bowstring.fShinZ -= 5f * hang;
            return bowstring;
        }

        public static V3SkeletalPose EvaluateDefensiveNetBlock(float air01)
        {
            float t = Mathf.Clamp01(air01);

            var blockDrive = new V3SkeletalPose
            {
                hipX = -0.02f,
                hipY = -0.02f,
                pelvisZ = -6f,
                torsoZ = -12f,
                thoraxZ = -3f,
                headZ = 14f,
                clavicleLift = 0.08f,
                clavicleProtract = 0.04f,
                fThighZ = 26f,
                fShinZ = -44f,
                fFootZ = -14f,
                bThighZ = -10f,
                bShinZ = -36f,
                bFootZ = -18f,
                fUArmZ = 98f,
                fFArmZ = 44f,
                fHandZ = 6f,
                bUArmZ = 104f,
                bFArmZ = 40f,
                bHandZ = 6f,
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
                thoraxZ = -2f,
                headZ = 10f,
                clavicleLift = 0.16f,
                clavicleProtract = 0.05f,
                fThighZ = 8f,
                fShinZ = -12f,
                fFootZ = -18f,
                bThighZ = -6f,
                bShinZ = -12f,
                bFootZ = -20f,
                fUArmZ = 166f,
                fFArmZ = 6f,
                fHandZ = 12f,
                bUArmZ = 172f,
                bFArmZ = 5f,
                bHandZ = 12f,
                scaleX = 0.98f,
                scaleY = 1.04f,
                expression = V3Expression.Fierce,
                frontHand = V3HandMode.Open,
                backHand = V3HandMode.Open,
                floorMode = V3FloorContactMode.FreeAirborne
            };

            // Peak Net-Plane Roof Seal: clavicle shrugged +0.17u, wrists pressed FORWARD (+24 deg) over the net tape!
            var peakPikeSeal = new V3SkeletalPose
            {
                hipX = 0.05f,
                hipY = 0.02f,
                pelvisZ = -10f,
                torsoZ = -16f,
                thoraxZ = -8f,
                headZ = 18f,
                clavicleLift = 0.17f,
                clavicleProtract = 0.08f,
                fThighZ = 24f,
                fShinZ = -14f,
                fFootZ = -12f,
                bThighZ = 10f,
                bShinZ = -12f,
                bFootZ = -14f,
                fUArmZ = 148f,
                fFArmZ = -6f,
                fHandZ = 24f,
                bUArmZ = 154f,
                bFArmZ = -5f,
                bHandZ = 24f,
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

        public static V3SkeletalPose EvaluateFall(float fall01, float horizMomentumFactor = 0f)
        {
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(fall01));
            float hLean = Mathf.Clamp(horizMomentumFactor, -1f, 1f) * 5f;
            var start = new V3SkeletalPose
            {
                pelvisZ = 3f - hLean * 0.4f,
                torsoZ = 5f - hLean,
                thoraxZ = 2f,
                headZ = -2f,
                clavicleLift = 0.05f,
                fThighZ = -6f,
                fShinZ = -42f,
                fFootZ = -14f,
                bThighZ = -20f,
                bShinZ = -48f,
                bFootZ = -16f,
                fUArmZ = 46f,
                fFArmZ = 30f,
                bUArmZ = 64f,
                bFArmZ = 26f,
                scaleX = 1f,
                scaleY = 1f,
                expression = V3Expression.Focused,
                frontHand = V3HandMode.Open,
                backHand = V3HandMode.Open,
                floorMode = V3FloorContactMode.FreeAirborne
            };
            var prepareLand = new V3SkeletalPose
            {
                pelvisZ = -6f,
                torsoZ = -14f - hLean * 0.6f,
                thoraxZ = -3f,
                headZ = 10f,
                fThighZ = 20f,
                fShinZ = -22f,
                fFootZ = -8f,
                bThighZ = -10f,
                bShinZ = -18f,
                bFootZ = -10f,
                fUArmZ = -12f,
                fFArmZ = 38f,
                bUArmZ = 24f,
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

        public static float EvaluateLandingCompressionDip01(float t01)
        {
            float u = Mathf.Clamp01(t01);
            return u < 0.34f ? Mathf.SmoothStep(0f, 1f, u / 0.34f) : Mathf.SmoothStep(1f, 0f, (u - 0.34f) / 0.66f);
        }

        public static V3SkeletalPose EvaluateLanding(float t01)
        {
            float dip = EvaluateLandingCompressionDip01(t01);

            var p = V3SkeletalPose.DefaultReady();
            p.pelvisZ = Mathf.Lerp(-6f, -16f, dip);
            p.torsoZ = Mathf.Lerp(-12f, -28f, dip);
            p.thoraxZ = Mathf.Lerp(-2f, -7f, dip);
            p.headZ = Mathf.Lerp(8f, 22f, dip);

            p.fThighZ = Mathf.Lerp(20f, 48f, dip);
            p.fShinZ = Mathf.Lerp(-22f, -64f, dip);
            p.fFootZ = -(p.fThighZ + p.fShinZ);

            p.bThighZ = Mathf.Lerp(-15f, -22f, dip);
            p.bShinZ = Mathf.Lerp(-14f, -54f, dip);
            p.bFootZ = -(p.bThighZ + p.bShinZ);

            p.fUArmZ = Mathf.Lerp(-4f, -26f, dip);
            p.fFArmZ = Mathf.Lerp(44f, 56f, dip);
            p.bUArmZ = Mathf.Lerp(24f, 40f, dip);
            p.bFArmZ = Mathf.Lerp(38f, 48f, dip);

            p.scaleX = Mathf.Lerp(1f, 1.03f, dip);
            p.scaleY = Mathf.Lerp(1f, 0.97f, dip);
            p.expression = V3Expression.Focused;
            p.floorMode = V3FloorContactMode.PinFeetToFloor;
            return p;
        }

        public static V3SkeletalPose EvaluateAerialSpike(float t01, int tier)
        {
            return EvaluateContactFirstAerialSpike(t01, tier, didContactBall: true);
        }

        /// <summary>
        /// Contact-First Aerial Spike:
        /// Because jump ascent (0..80% height) already loaded the full C-bow bowstring, when C++ commits a spike
        /// ball contact on tick 0 (t01 = 0.00), the hitting arm snaps IMMEDIATELY into high forward-overhead contact
        /// (+128..+144 deg) with tier-distinct contact hold & biomechanics:
        /// - Tier 1 (Light): Arrested high-elbow finesse tip/roll (+144 deg arm, +38 deg wrist dink, stays high at +98 deg!)
        /// - Tier 2 (Medium): Crisp controlled drive (+132 deg arm, -18 deg torso, diagonal follow-through to +46 deg)
        /// - Tier 3 (Strong): Explosive abdominal C-crunch pike whip (+128 deg contact -> -30/-14 deg 2-segment pike -> +14 deg cross-waist whip!)
        /// When didContactBall == false (whiff/miss), executes a fast unarrested empty-air whiff without contact hold!
        /// </summary>
        public static V3SkeletalPose EvaluateContactFirstAerialSpike(float t01, int tier, bool didContactBall)
        {
            float t = Mathf.Clamp01(t01);

            if (!didContactBall)
            {
                // Empty-air whiff: fast unarrested swing past the ball zone with off-balance recovery
                var whiffStart = new V3SkeletalPose
                {
                    hipX = 0.02f,
                    hipY = 0.03f,
                    pelvisZ = 2f,
                    torsoZ = -6f,
                    thoraxZ = -2f,
                    headZ = 10f,
                    clavicleLift = 0.14f,
                    fThighZ = 6f,
                    fShinZ = -48f,
                    fFootZ = -18f,
                    bThighZ = -20f,
                    bShinZ = -58f,
                    bFootZ = -20f,
                    fUArmZ = 158f,
                    fFArmZ = -10f,
                    bUArmZ = 56f,
                    bFArmZ = 38f,
                    scaleX = 1f,
                    scaleY = 1f,
                    expression = V3Expression.Focused,
                    frontHand = V3HandMode.Open,
                    backHand = V3HandMode.Fist,
                    floorMode = V3FloorContactMode.FreeAirborne
                };
                var whiffFinish = new V3SkeletalPose
                {
                    hipX = 0.05f,
                    hipY = -0.01f,
                    pelvisZ = -14f,
                    torsoZ = -26f,
                    thoraxZ = -10f,
                    headZ = 14f,
                    fThighZ = 18f,
                    fShinZ = -28f,
                    fFootZ = -14f,
                    bThighZ = -16f,
                    bShinZ = -34f,
                    bFootZ = -16f,
                    fUArmZ = 20f,
                    fFArmZ = 34f,
                    fHandZ = 18f,
                    bUArmZ = -24f,
                    bFArmZ = 52f,
                    scaleX = 1f,
                    scaleY = 1f,
                    expression = V3Expression.Defeat,
                    frontHand = V3HandMode.Open,
                    backHand = V3HandMode.Fist,
                    floorMode = V3FloorContactMode.FreeAirborne
                };
                return V3SkeletalPose.Lerp(in whiffStart, in whiffFinish, Mathf.SmoothStep(0f, 1f, t));
            }

            if (tier == 1)
            {
                // Tier 1: Finesse Tip / Off-Speed Roll Shot (high arrested elbow, soft wrist roll, minimal torso pike)
                var tipContact = new V3SkeletalPose
                {
                    hipX = 0.03f,
                    hipY = 0.03f,
                    pelvisZ = -4f,
                    torsoZ = -8f,
                    thoraxZ = -3f,
                    headZ = 14f,
                    clavicleLift = 0.16f,
                    clavicleProtract = 0.06f,
                    fThighZ = 10f,
                    fShinZ = -34f,
                    fFootZ = -14f,
                    bThighZ = -14f,
                    bShinZ = -44f,
                    bFootZ = -16f,
                    fUArmZ = 144f,
                    fFArmZ = -16f,
                    fHandZ = 38f,
                    bUArmZ = 48f,
                    bFArmZ = 42f,
                    scaleX = 1.0f,
                    scaleY = 1.01f,
                    expression = V3Expression.Focused,
                    frontHand = V3HandMode.Open,
                    backHand = V3HandMode.Open,
                    floorMode = V3FloorContactMode.FreeAirborne
                };
                var tipArrestedFollow = tipContact;
                tipArrestedFollow.torsoZ = -12f;
                tipArrestedFollow.fUArmZ = 98f;
                tipArrestedFollow.fFArmZ = 12f;
                tipArrestedFollow.fHandZ = 44f;
                tipArrestedFollow.bUArmZ = 24f;
                tipArrestedFollow.clavicleLift = 0.08f;

                if (t <= 0.14f) return tipContact;
                return V3SkeletalPose.Lerp(in tipContact, in tipArrestedFollow, Mathf.SmoothStep(0f, 1f, (t - 0.14f) / 0.86f));
            }

            float power = tier == 3 ? 1.18f : 0.92f;
            float holdEnd = tier == 3 ? 0.20f : 0.14f;

            var contactPose = new V3SkeletalPose
            {
                hipX = 0.06f,
                hipY = 0.03f,
                pelvisZ = -10f * power,
                torsoZ = -18f * power,
                thoraxZ = -9f * power,
                headZ = 18f,
                clavicleLift = 0.16f,
                clavicleProtract = 0.08f,
                fThighZ = 22f * power,
                fShinZ = -32f,
                fFootZ = -14f,
                bThighZ = -10f,
                bShinZ = -46f,
                bFootZ = -18f,
                fUArmZ = tier == 3 ? 128f : 134f,
                fFArmZ = -5f,
                fHandZ = tier == 3 ? 36f : 24f,
                bUArmZ = 24f,
                bFArmZ = 52f,
                scaleX = tier == 3 ? 1.03f : 1.01f,
                scaleY = tier == 3 ? 0.98f : 0.99f,
                expression = V3Expression.Fierce,
                frontHand = V3HandMode.Open,
                backHand = V3HandMode.Fist,
                floorMode = V3FloorContactMode.FreeAirborne
            };

            var pikeFollowThrough = new V3SkeletalPose
            {
                hipX = 0.05f,
                hipY = 0f,
                pelvisZ = -15f * power,
                torsoZ = -26f * power,
                thoraxZ = -13f * power,
                headZ = 22f,
                clavicleLift = 0.02f,
                clavicleProtract = 0.05f,
                fThighZ = 26f * power,
                fShinZ = -22f,
                fFootZ = -10f,
                bThighZ = -12f,
                bShinZ = -30f,
                bFootZ = -14f,
                fUArmZ = tier == 3 ? 16f : 44f,
                fFArmZ = tier == 3 ? 34f : 24f,
                fHandZ = tier == 3 ? 28f : 18f,
                bUArmZ = -28f,
                bFArmZ = 58f,
                scaleX = 1f,
                scaleY = 1f,
                expression = tier == 3 ? V3Expression.Fierce : V3Expression.Focused,
                frontHand = V3HandMode.Open,
                backHand = V3HandMode.Fist,
                floorMode = V3FloorContactMode.FreeAirborne
            };

            if (t <= holdEnd)
            {
                return contactPose;
            }
            return V3SkeletalPose.Lerp(in contactPose, in pikeFollowThrough, Mathf.SmoothStep(0f, 1f, (t - holdEnd) / (1f - holdEnd)));
        }

        public static V3SkeletalPose EvaluateGroundedSpike(float t01, int tier)
        {
            float t = Mathf.Clamp01(t01);
            float power = tier == 3 ? 1.12f : (tier == 1 ? 0.82f : 1.0f);

            var strike = new V3SkeletalPose
            {
                pelvisZ = -10f,
                torsoZ = -18f * power,
                thoraxZ = -7f * power,
                headZ = 16f,
                clavicleLift = 0.14f,
                clavicleProtract = 0.06f,
                fThighZ = 28f,
                fShinZ = -28f,
                fFootZ = 0f,
                bThighZ = -24f,
                bShinZ = -16f,
                bFootZ = 40f,
                fUArmZ = tier == 1 ? 138f : 126f,
                fFArmZ = -6f,
                fHandZ = tier == 1 ? 34f : 24f,
                bUArmZ = 20f,
                bFArmZ = 48f,
                scaleX = 1.01f,
                scaleY = 0.99f,
                expression = tier >= 2 ? V3Expression.Fierce : V3Expression.Focused,
                frontHand = V3HandMode.Open,
                backHand = V3HandMode.Fist,
                floorMode = V3FloorContactMode.PinFeetToFloor
            };

            var follow = V3SkeletalPose.DefaultReady();
            follow.torsoZ = -18f;
            follow.thoraxZ = -5f;
            follow.fUArmZ = tier == 1 ? 88f : 26f;
            follow.fFArmZ = 30f;
            follow.bUArmZ = -16f;
            follow.bFArmZ = 48f;
            follow.expression = V3Expression.Focused;

            if (t < 0.18f)
            {
                return strike;
            }
            return V3SkeletalPose.Lerp(in strike, in follow, Mathf.SmoothStep(0f, 1f, (t - 0.18f) / 0.82f));
        }

        public static V3SkeletalPose EvaluateOverhandServe(float t01)
        {
            // Contact-first Overhand Serve: tick 0 starts right at high open-palm strike (+134 deg), then follows through!
            float t = Mathf.Clamp01(t01);
            var hit = new V3SkeletalPose
            {
                pelvisZ = -9f,
                torsoZ = -16f,
                thoraxZ = -6f,
                headZ = 16f,
                clavicleLift = 0.15f,
                clavicleProtract = 0.06f,
                fThighZ = 26f,
                fShinZ = -24f,
                fFootZ = -2f,
                bThighZ = -26f,
                bShinZ = -14f,
                bFootZ = 40f,
                fUArmZ = 134f,
                fFArmZ = 4f,
                fHandZ = 18f,
                bUArmZ = 26f,
                bFArmZ = 44f,
                scaleX = 1f,
                scaleY = 1.02f,
                expression = V3Expression.Fierce,
                frontHand = V3HandMode.Open,
                backHand = V3HandMode.Open,
                floorMode = V3FloorContactMode.PinFeetToFloor
            };
            var recover = V3SkeletalPose.DefaultReady();
            recover.torsoZ = -14f;
            recover.fUArmZ = 30f;
            recover.fFArmZ = 34f;

            if (t < 0.18f) return hit;
            return V3SkeletalPose.Lerp(in hit, in recover, Mathf.SmoothStep(0f, 1f, (t - 0.18f) / 0.82f));
        }

        public static V3SkeletalPose EvaluateAttackServeTossPrep(float clockSec)
        {
            float coil = Mathf.Sin(clockSec * 3.6f);
            var p = V3SkeletalPose.DefaultReady();
            p.pelvisZ = -9f + coil * 1.0f;
            p.torsoZ = -16f + coil * 1.6f;
            p.thoraxZ = -4f;
            p.headZ = 14f - coil * 1.2f;
            p.fThighZ = 26f;
            p.fShinZ = -30f;
            p.fFootZ = 4f;
            p.bThighZ = -18f;
            p.bShinZ = -22f;
            p.bFootZ = 40f;
            p.fUArmZ = 36f + coil * 2.5f;
            p.fFArmZ = 30f - coil * 1.8f;
            p.bUArmZ = 42f + coil * 2.5f;
            p.bFArmZ = 26f - coil * 1.8f;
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
                pelvisZ = 3f,
                torsoZ = 6f,
                thoraxZ = 4f,
                headZ = 22f,
                clavicleLift = 0.12f,
                fThighZ = 14f,
                fShinZ = -14f,
                fFootZ = 0f,
                bThighZ = -16f,
                bShinZ = -12f,
                bFootZ = 28f,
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
            float t = Mathf.Clamp01(t01);
            var mode = isAirborne ? V3FloorContactMode.FreeAirborne : V3FloorContactMode.PinFeetToFloor;

            var platformContact = V3SkeletalPose.DefaultReady();
            platformContact.pelvisZ = -14f;
            platformContact.torsoZ = -32f;
            platformContact.thoraxZ = -8f;
            platformContact.clavicleProtract = 0.08f;
            platformContact.headZ = 26f;
            platformContact.fThighZ = 48f;
            platformContact.fShinZ = -64f;
            platformContact.fFootZ = 16f;
            platformContact.bThighZ = -18f;
            platformContact.bShinZ = -48f;
            platformContact.bFootZ = 66f;
            platformContact.fUArmZ = 62f;
            platformContact.fFArmZ = 8f;
            platformContact.bUArmZ = 65f;
            platformContact.bFArmZ = 7f;
            platformContact.expression = V3Expression.Focused;
            platformContact.frontHand = V3HandMode.BumpPlatform;
            platformContact.backHand = V3HandMode.BumpPlatform;
            platformContact.floorMode = mode;

            var upwardShrug = V3SkeletalPose.DefaultReady();
            upwardShrug.pelvisZ = -8f;
            upwardShrug.torsoZ = -18f;
            upwardShrug.thoraxZ = -4f;
            upwardShrug.clavicleLift = 0.07f;
            upwardShrug.clavicleProtract = 0.08f;
            upwardShrug.headZ = 20f;
            upwardShrug.fThighZ = 26f;
            upwardShrug.fShinZ = -28f;
            upwardShrug.fFootZ = 2f;
            upwardShrug.bThighZ = -14f;
            upwardShrug.bShinZ = -20f;
            upwardShrug.bFootZ = 34f;
            upwardShrug.fUArmZ = 88f;
            upwardShrug.fFArmZ = 8f;
            upwardShrug.bUArmZ = 91f;
            upwardShrug.bFArmZ = 7f;
            upwardShrug.expression = V3Expression.Fierce;
            upwardShrug.frontHand = V3HandMode.BumpPlatform;
            upwardShrug.backHand = V3HandMode.BumpPlatform;
            upwardShrug.floorMode = mode;

            var recover = EvaluateLiveDefensiveReady(0f, 6f, 0f);
            recover.floorMode = mode;

            if (t < 0.36f)
            {
                return V3SkeletalPose.Lerp(in platformContact, in upwardShrug, Mathf.SmoothStep(0f, 1f, t / 0.36f));
            }
            return V3SkeletalPose.Lerp(in upwardShrug, in recover, Mathf.SmoothStep(0f, 1f, (t - 0.36f) / 0.64f));
        }

        public static V3SkeletalPose EvaluateOverheadFingerSet(float t01, bool isAirborne)
        {
            float t = Mathf.Clamp01(t01);
            var mode = isAirborne ? V3FloorContactMode.FreeAirborne : V3FloorContactMode.PinFeetToFloor;

            var receiveWindow = new V3SkeletalPose
            {
                pelvisZ = 2f,
                torsoZ = 5f,
                thoraxZ = 4f,
                headZ = 22f,
                clavicleLift = 0.14f,
                clavicleProtract = 0.04f,
                fThighZ = 26f,
                fShinZ = -34f,
                fFootZ = 8f,
                bThighZ = -18f,
                bShinZ = -28f,
                bFootZ = 46f,
                fUArmZ = 124f,
                fFArmZ = 32f,
                fHandZ = -14f,
                bUArmZ = 132f,
                bFArmZ = 28f,
                bHandZ = -12f,
                scaleX = 1f,
                scaleY = 1f,
                expression = V3Expression.Focused,
                frontHand = V3HandMode.Open,
                backHand = V3HandMode.Open,
                floorMode = mode
            };

            var pushExtension = new V3SkeletalPose
            {
                pelvisZ = 4f,
                torsoZ = 8f,
                thoraxZ = 6f,
                headZ = 24f,
                clavicleLift = 0.17f,
                clavicleProtract = 0.05f,
                fThighZ = 12f,
                fShinZ = -12f,
                fFootZ = 0f,
                bThighZ = -14f,
                bShinZ = -12f,
                bFootZ = 26f,
                fUArmZ = 146f,
                fFArmZ = 12f,
                fHandZ = 10f,
                bUArmZ = 152f,
                bFArmZ = 10f,
                bHandZ = 12f,
                scaleX = 0.98f,
                scaleY = 1.02f,
                expression = V3Expression.Focused,
                frontHand = V3HandMode.Open,
                backHand = V3HandMode.Open,
                floorMode = mode
            };

            if (t < 0.36f)
            {
                return V3SkeletalPose.Lerp(in receiveWindow, in pushExtension, Mathf.SmoothStep(0f, 1f, t / 0.36f));
            }
            var recover = EvaluateLiveDefensiveReady(0f, 8f, 0f);
            recover.floorMode = mode;
            return V3SkeletalPose.Lerp(in pushExtension, in recover, Mathf.SmoothStep(0f, 1f, (t - 0.36f) / 0.64f));
        }

        public static V3SkeletalPose EvaluateFloorSkimmingSlide(float t01)
        {
            // 4-Phase Ground-Planted Pancake Dive -> 3-Point Sprinter Floor Palm Push-Up:
            // - Zero underground toe digging (trailing ankles angled parallel to court!)
            // - True 3-point sprinter crouch during t = 0.42..0.84 (front knee pulled under chest, front sneaker flat 0 deg,
            //   shoulders lowered to ~0.58m so 2-bone Arm IK plants both palms flush on FloorY!)
            float t = Mathf.Clamp01(t01);

            var divePlunge = new V3SkeletalPose
            {
                hipX = 0.08f,
                pelvisZ = -62f,
                torsoZ = -70f,
                thoraxZ = -6f,
                headZ = 52f,
                clavicleProtract = 0.06f,
                fThighZ = -54f,
                fShinZ = -26f,
                fFootZ = 80f,
                bThighZ = -66f,
                bShinZ = -18f,
                bFootZ = 84f,
                fUArmZ = 72f,
                fFArmZ = 14f,
                fHandZ = 8f,
                bUArmZ = -58f,
                bFArmZ = 22f,
                scaleX = 1.02f,
                scaleY = 0.98f,
                expression = V3Expression.Focused,
                frontHand = V3HandMode.Open,
                backHand = V3HandMode.Open,
                floorMode = V3FloorContactMode.FloorSkimSlide
            };

            var pancakeStretch = new V3SkeletalPose
            {
                hipX = 0.28f,
                pelvisZ = -82f,
                torsoZ = -85f,
                thoraxZ = -2f,
                headZ = 68f,
                clavicleLift = 0.06f,
                clavicleProtract = 0.08f,
                fThighZ = -84f,
                fShinZ = -4f,
                fFootZ = 88f,
                bThighZ = -87f,
                bShinZ = -3f,
                bFootZ = 90f,
                fUArmZ = 82f,
                fFArmZ = 5f,
                fHandZ = 4f,
                bUArmZ = -84f,
                bFArmZ = 4f,
                scaleX = 1.04f,
                scaleY = 0.96f,
                expression = V3Expression.Fierce,
                frontHand = V3HandMode.Open,
                backHand = V3HandMode.Open,
                floorMode = V3FloorContactMode.FloorSkimSlide
            };

            // Low Prone Plank / Cobra Floor Palm Push-Up:
            // Knees and thighs remain low near FloorY (-76 deg) with ankles extended (+86 deg -> 0 toe clipping!)
            // so shoulders sit at ~0.52m above FloorY — well within 0.64m 2-bone Arm-IK reach to plant both palms flat on FloorY!
            var floorPalmPushUp = new V3SkeletalPose
            {
                hipX = 0.14f,
                pelvisZ = -68f,
                torsoZ = -54f,
                thoraxZ = 8f,
                headZ = 42f,
                clavicleProtract = 0.08f,
                fThighZ = -76f,
                fShinZ = -10f,
                fFootZ = 88f,
                bThighZ = -82f,
                bShinZ = -6f,
                bFootZ = 90f,
                fUArmZ = 8f,
                fFArmZ = 22f,
                fHandZ = 62f,
                bUArmZ = 4f,
                bFArmZ = 26f,
                bHandZ = 58f,
                scaleX = 1.01f,
                scaleY = 0.99f,
                expression = V3Expression.Focused,
                frontHand = V3HandMode.Open,
                backHand = V3HandMode.Open,
                floorMode = V3FloorContactMode.FloorSkimSlide
            };

            var standRecover = EvaluateLiveDefensiveReady(0f, 8f, 0.5f);

            if (t < 0.16f)
            {
                return V3SkeletalPose.Lerp(in divePlunge, in pancakeStretch, Mathf.SmoothStep(0f, 1f, t / 0.16f));
            }
            if (t < 0.36f)
            {
                float g = Mathf.SmoothStep(0f, 1f, (t - 0.16f) / 0.20f);
                return V3SkeletalPose.Lerp(in divePlunge, in pancakeStretch, Mathf.Lerp(0.82f, 1.0f, g));
            }
            if (t < 0.50f)
            {
                return V3SkeletalPose.Lerp(in pancakeStretch, in floorPalmPushUp, Mathf.SmoothStep(0f, 1f, (t - 0.36f) / 0.14f));
            }
            if (t < 0.84f)
            {
                // Hold & press through the 3-point palm push-up before driving up
                float press = Mathf.SmoothStep(0f, 1f, (t - 0.50f) / 0.34f);
                var p = floorPalmPushUp;
                p.torsoZ = Mathf.Lerp(-58f, -48f, press);
                return p;
            }
            return V3SkeletalPose.Lerp(in floorPalmPushUp, in standRecover, Mathf.SmoothStep(0f, 1f, (t - 0.84f) / 0.16f));
        }

        public static V3SkeletalPose EvaluateCelebrate(float clockSec)
        {
            float cycle = clockSec * 5.4f;
            float pump = Mathf.Abs(Mathf.Sin(cycle));
            float hop = Mathf.Max(0f, Mathf.Sin(cycle * 0.5f));
            var p = V3SkeletalPose.DefaultReady();
            p.hipY = hop * 0.08f;
            p.pelvisZ = 4f;
            p.torsoZ = 7f + pump * 5f;
            p.thoraxZ = 4f + pump * 3f;
            p.headZ = 10f;
            p.clavicleLift = 0.08f + pump * 0.06f;
            p.fThighZ = 16f - hop * 6f;
            p.fShinZ = -14f - (1f - hop) * 6f;
            p.fFootZ = -(p.fThighZ + p.fShinZ);
            p.bThighZ = -12f;
            p.bShinZ = -12f;
            p.bFootZ = 24f;
            p.fUArmZ = 122f + pump * 28f;
            p.fFArmZ = 42f - pump * 22f;
            p.bUArmZ = 112f + pump * 26f;
            p.bFArmZ = 48f - pump * 20f;
            p.expression = V3Expression.Joy;
            p.frontHand = V3HandMode.Fist;
            p.backHand = V3HandMode.Fist;
            p.floorMode = V3FloorContactMode.PinFeetToFloor;
            return p;
        }

        public static V3SkeletalPose EvaluateSlump(float clockSec)
        {
            float sigh = Mathf.Sin(clockSec * 2.2f);
            var p = V3SkeletalPose.DefaultReady();
            p.pelvisZ = -16f;
            p.torsoZ = -34f + sigh * 2.2f;
            p.thoraxZ = -10f + sigh * 1.5f;
            p.headZ = -14f + sigh * 1.8f;
            p.fThighZ = 38f;
            p.fShinZ = -48f;
            p.fFootZ = 10f;
            p.bThighZ = -14f;
            p.bShinZ = -34f;
            p.bFootZ = 48f;
            // Exhausted hands resting toward knees
            p.fUArmZ = -12f;
            p.fFArmZ = 24f;
            p.bUArmZ = -4f;
            p.bFArmZ = 22f;
            p.expression = V3Expression.Defeat;
            p.frontHand = V3HandMode.Open;
            p.backHand = V3HandMode.Open;
            p.floorMode = V3FloorContactMode.PinFeetToFloor;
            return p;
        }
    }
}
