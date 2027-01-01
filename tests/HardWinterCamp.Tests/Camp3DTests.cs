using System;
using HardWinterCamp.Simulation;
using Xunit;

namespace HardWinterCamp.Tests
{
    public sealed class Camp3DTests
    {
        [Fact]
        public void SceneToWorld_MapsFirepitToOrigin_AndPreservesDirections()
        {
            Camp3DCoords.SceneToWorld(160f, 124f, out float fx, out float fz);
            Assert.Equal(0f, fx, 4);
            Assert.Equal(0f, fz, 4);

            // West (smaller X) maps to negative world X; North (smaller Y) maps to positive world Z
            Camp3DCoords.SceneToWorld(60f, 54f, out float wx, out float wz);
            Assert.True(wx < 0f);
            Assert.True(wz > 0f);
        }

        [Fact]
        public void ResolveJobTarget_FacesExpectedLandmarks()
        {
            var chopper = new MapPerson { Id = 1, X = 34f, Y = 90f, Pose = MapPose.Chop };
            Camp3DCoords.ResolveJobTarget(chopper, out float wx, out float wz, out float fx, out float fz);
            Assert.Equal(Camp3DCoords.WoodpileX, fx, 3);
            Assert.Equal(Camp3DCoords.WoodpileZ, fz, 3);
            Assert.InRange(wx, -18.5f, 18.5f);
            Assert.InRange(wz, -10.5f, 13.5f);

            var tender1 = new MapPerson { Id = 2, X = 122f, Y = 120f, Pose = MapPose.Tend };
            Camp3DCoords.ResolveJobTarget(tender1, out float tx1, out float tz1, out float tfx, out float tfz);
            Assert.Equal(0f, tfx, 3);
            Assert.Equal(0f, tfz, 3);
            float dist1 = (float)Math.Sqrt(tx1 * tx1 + tz1 * tz1);
            Assert.InRange(dist1, 1.0f, 1.6f);

            var tender2 = new MapPerson { Id = 3, X = 122f, Y = 120f, Pose = MapPose.Tend };
            Camp3DCoords.ResolveJobTarget(tender2, out float tx2, out float tz2, out _, out _);
            float sep = (float)Math.Sqrt((tx1 - tx2) * (tx1 - tx2) + (tz1 - tz2) * (tz1 - tz2));
            Assert.True(sep > 0.8f);
        }

        [Fact]
        public void OrbitCamera_ClampsPitchDistanceAndPan()
        {
            var s = OrbitCameraState.DefaultOverview();
            s = OrbitCameraMath.ApplyOrbit(s, 725f, 200f);
            Assert.InRange(s.YawDeg, -180f, 180f);
            Assert.Equal(OrbitCameraMath.MaxPitchDeg, s.PitchDeg, 3);

            s = OrbitCameraMath.ApplyOrbit(s, 0f, -200f);
            Assert.Equal(OrbitCameraMath.MinPitchDeg, s.PitchDeg, 3);

            s = OrbitCameraMath.ApplyZoom(s, 50f);
            Assert.Equal(OrbitCameraMath.MinDistance, s.Distance, 3);

            s = OrbitCameraMath.ApplyZoom(s, -50f);
            Assert.Equal(OrbitCameraMath.MaxDistance, s.Distance, 3);

            s = OrbitCameraMath.ApplyPan(s, 100f, 100f, 10f, 5f);
            Assert.InRange(s.TargetX, -OrbitCameraMath.MaxTargetX, OrbitCameraMath.MaxTargetX);
            Assert.InRange(s.TargetZ, OrbitCameraMath.MinTargetZ, OrbitCameraMath.MaxTargetZ);
        }

        [Fact]
        public void OrbitCamera_StepSmooth_UsesShortestYawWrapAndConverges()
        {
            var cur = new OrbitCameraState { YawDeg = 170f, PitchDeg = 30f, Distance = 20f };
            var tgt = new OrbitCameraState { YawDeg = -170f, PitchDeg = 40f, Distance = 28f };
            var step = OrbitCameraMath.StepSmooth(cur, tgt, 0.1f, 8.5f);
            // Shortest delta from 170 to -170 is +20 deg, so it should cross 180/-180 rather than going back toward 0
            Assert.True(Math.Abs(step.YawDeg) > 165f);
            Assert.True(step.PitchDeg > 30f && step.PitchDeg < 40f);
            Assert.True(step.Distance > 20f && step.Distance < 28f);
        }

        [Fact]
        public void OrbitCamera_ComputeEyePosition_StaysAboveGroundAtExpectedDistance()
        {
            var s = OrbitCameraState.DefaultOverview();
            OrbitCameraMath.ComputeEyePosition(s, out float ex, out float ey, out float ez);
            Assert.True(ey > 5f);
            float dx = ex - s.TargetX;
            float dy = ey - 1.2f;
            float dz = ez - s.TargetZ;
            float dist = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
            Assert.Equal(s.Distance, dist, 2);
        }

        [Fact]
        public void AnimationMapping_MatchesSpeedAndPose()
        {
            Assert.Equal(CampAnimState.Walk, Camp3DMovement.MapPoseToAnimState(MapPose.Chop, 1.4f, false, false));
            Assert.Equal(CampAnimState.Run, Camp3DMovement.MapPoseToAnimState(MapPose.Scout, 3.0f, false, false));
            Assert.Equal(CampAnimState.Chop, Camp3DMovement.MapPoseToAnimState(MapPose.Chop, 0.0f, false, false));
            Assert.Equal(CampAnimState.Forage, Camp3DMovement.MapPoseToAnimState(MapPose.Forage, 0.0f, false, false));
            Assert.Equal(CampAnimState.TendFire, Camp3DMovement.MapPoseToAnimState(MapPose.Tend, 0.0f, false, false));
            Assert.Equal(CampAnimState.Scout, Camp3DMovement.MapPoseToAnimState(MapPose.Scout, 0.0f, false, false));
            Assert.Equal(CampAnimState.SickRest, Camp3DMovement.MapPoseToAnimState(MapPose.Chop, 0.0f, true, false));
            Assert.Equal(CampAnimState.Idle, Camp3DMovement.MapPoseToAnimState(MapPose.Idle, 0.0f, false, false));
        }

        [Fact]
        public void StridePhaseAndGait_PreventFootSlidingAndStaggerSurvivors()
        {
            float stride = Camp3DMovement.StrideLengthMeters(false);
            float p = Camp3DMovement.AdvanceStridePhase(0f, stride * 0.5f, stride);
            Assert.Equal(0.5f, p, 3);
            p = Camp3DMovement.AdvanceStridePhase(p, stride * 0.75f, stride);
            Assert.Equal(0.25f, p, 3);

            var gait = Camp3DMovement.ComputeGait(0.25f, 1f, false);
            Assert.True(gait.LeftThighDeg > 20f);
            Assert.True(gait.RightThighDeg < -20f);
            // Counter-phase arm swing
            Assert.True(gait.LeftArmDeg < -10f);
            Assert.True(gait.RightArmDeg > 10f);

            // Stagger delays differ for David, Clara, Milo
            float d1 = Camp3DMovement.StaggerDelaySeconds(1);
            float d2 = Camp3DMovement.StaggerDelaySeconds(2);
            float d3 = Camp3DMovement.StaggerDelaySeconds(3);
            Assert.NotEqual(d1, d2);
            Assert.NotEqual(d2, d3);
        }

        [Fact]
        public void AnimatorHelpers_MatchStrideSpeedAndConditionSlowdown()
        {
            // Standing still returns neutral 1x rate and 0 locomotion blend
            Assert.Equal(1.0f, Camp3DMovement.ComputeAnimatorWalkRate(0f, false, false, false), 3);
            Assert.Equal(0f, Camp3DMovement.ComputeLocomotionBlend(0f, false), 3);

            // Adult walking at natural clip speed gives ~1.0x playback and 1.0 blend
            float adultRate = Camp3DMovement.ComputeAnimatorWalkRate(Camp3DMovement.WalkClipNaturalSpeedMps, false, false, false);
            Assert.Equal(1.0f, adultRate, 2);
            Assert.Equal(1.0f, Camp3DMovement.ComputeLocomotionBlend(Camp3DMovement.WalkClipNaturalSpeedMps, false), 2);

            // Child (Milo) at same world speed needs faster stride cadence because legs are shorter
            float childRate = Camp3DMovement.ComputeAnimatorWalkRate(Camp3DMovement.WalkClipNaturalSpeedMps, true, false, false);
            Assert.True(childRate > adultRate);

            // Normal walking speed never bleeds into Anim_Run (> 1.0)
            float adultWalkSpeed = Camp3DMovement.WalkSpeedMps(false, false, false);
            Assert.Equal(1.0f, Camp3DMovement.ComputeLocomotionBlend(adultWalkSpeed, false), 3);

            // Sharp turns slow down movement cleanly so characters pivot rather than skating sideways
            Assert.Equal(1.0f, Camp3DMovement.ComputeTurnSpeedScale(15f), 3);
            Assert.True(Camp3DMovement.ComputeTurnSpeedScale(90f) < 0.6f);
            Assert.True(Camp3DMovement.ComputeTurnSpeedScale(140f) < 0.3f);

            // Pivot-in-place hysteresis: enter above 65 deg, stay pivoting until below 25 deg
            Assert.False(Camp3DMovement.ShouldPivotInPlace(false, 50f));
            Assert.True(Camp3DMovement.ShouldPivotInPlace(false, 70f));
            Assert.True(Camp3DMovement.ShouldPivotInPlace(true, 40f));
            Assert.False(Camp3DMovement.ShouldPivotInPlace(true, 20f));
            // Turns are rate-limited: a 180 deg reversal takes roughly 0.45-0.6 s, not one frame
            Assert.Equal(340f, Camp3DMovement.TurnRateDegPerSec(180f), 2);
            Assert.Equal(200f, Camp3DMovement.TurnRateDegPerSec(10f), 2);
            Assert.True(180f / Camp3DMovement.TurnRateDegPerSec(180f) >= 0.45f);
            Assert.True(180f / Camp3DMovement.TurnRateDegPerSec(180f) <= 0.65f);

            // Sagittal arm swing amplitude and cadence/speed consistency catch a rigid or skating walk
            var swing = new System.Collections.Generic.List<float> { -20f, -10f, 0f, 10f, 20f, 15f, 5f, -5f, -15f };
            Assert.True(WalkMetricsTracker.PeakToPeakDeg(swing) > 30f);
            var stiff = new System.Collections.Generic.List<float> { -2f, -1f, 0f, 1f, 2f, 1f, 0f, -1f };
            Assert.True(WalkMetricsTracker.PeakToPeakDeg(stiff) < 8f);
            float matched = WalkMetricsTracker.CadenceSpeedRatio(1.32f, 1.32f / WalkMetricsTracker.AdultWalkStepLengthM, WalkMetricsTracker.AdultWalkStepLengthM);
            Assert.Equal(1.0f, matched, 2);
            float lagging = WalkMetricsTracker.CadenceSpeedRatio(1.20f, 1.32f / WalkMetricsTracker.AdultWalkStepLengthM, WalkMetricsTracker.AdultWalkStepLengthM);
            Assert.True(lagging < 0.95f);

            // Arm-swing zero crossings count steps even when stance detection misses them.
            var osc = new System.Collections.Generic.List<float>();
            for (int i = 0; i < 48; i++) osc.Add((float)Math.Sin(i * Math.PI / 4.0) * 18f);
            int swingSteps = WalkMetricsTracker.CountArmSwingSteps(osc);
            Assert.True(swingSteps >= 10 && swingSteps <= 14);
            Assert.Equal(0, WalkMetricsTracker.CountArmSwingSteps(new System.Collections.Generic.List<float> { 1f, 1f, 1f }));

            // Travel/root ratio catches the old 0.915 root-motion scale that made the body lag the feet.
            Assert.Equal(1.0f, WalkMetricsTracker.TravelRootRatio(10f, 10f), 2);
            Assert.True(WalkMetricsTracker.TravelRootRatio(9.15f, 10f) < 0.95f);

            // Agent speed follows each Mixamo clip's natural root speed. The injured clip is not slower than the healthy walk.
            Assert.Equal(Camp3DMovement.WalkClipNaturalSpeedMps, Camp3DMovement.WalkSpeedMps(false, false, false), 3);
            Assert.Equal(Camp3DMovement.InjuredWalkClipNaturalSpeedMps, Camp3DMovement.WalkSpeedMps(false, true, false), 3);
            Assert.Equal(0.74f * Camp3DMovement.WalkClipNaturalSpeedMps, Camp3DMovement.WalkSpeedMps(true, false, false), 3);
            Assert.True(Camp3DMovement.WalkSpeedMps(false, false, true) < Camp3DMovement.WalkSpeedMps(false, false, false));
            Assert.True(Camp3DMovement.ComputeWorkSpeedMultiplier(true, false) < Camp3DMovement.ComputeWorkSpeedMultiplier(false, true));
            Assert.True(Camp3DMovement.ComputeWorkSpeedMultiplier(false, true) < Camp3DMovement.ComputeWorkSpeedMultiplier(false, false));
        }

        [Fact]
        public void SelectTurnClipState_UsesNinetyDegreeTurnsAndMirroredReversals()
        {
            Assert.Null(Camp3DMovement.SelectTurnClipState(69f, -69f));
            Assert.Equal("TurnLeft90", Camp3DMovement.SelectTurnClipState(70f, -70f));
            Assert.Equal("TurnRight90", Camp3DMovement.SelectTurnClipState(90f, 90f));
            Assert.Equal("TurnLeft90", Camp3DMovement.SelectTurnClipState(139f, -139f));
            Assert.Equal("TurnLeft180", Camp3DMovement.SelectTurnClipState(140f, -180f));
            Assert.Equal("TurnRight180", Camp3DMovement.SelectTurnClipState(180f, 180f));
        }

        [Fact]
        public void SelectTurnClipState_WalkingReversalUsesSteppingTurn_IdleReversalUsesStandingTurn()
        {
            Assert.Equal("WalkTurnLeft180", Camp3DMovement.SelectTurnClipState(140f, -180f, true));
            Assert.Equal("WalkTurnRight180", Camp3DMovement.SelectTurnClipState(180f, 180f, true));
            Assert.Equal("TurnLeft180", Camp3DMovement.SelectTurnClipState(140f, -180f, false));
            Assert.Equal("TurnRight180", Camp3DMovement.SelectTurnClipState(180f, 180f, false));
            Assert.Equal("TurnLeft90", Camp3DMovement.SelectTurnClipState(90f, -90f, true));
            Assert.Equal("TurnRight90", Camp3DMovement.SelectTurnClipState(90f, 90f, true));
            Assert.Null(Camp3DMovement.SelectTurnClipState(40f, -40f, true));
            Assert.Equal(1.000f, Camp3DMovement.TurnClipDurationSeconds("WalkTurnLeft180"), 3);
            Assert.Equal(1.633f, Camp3DMovement.TurnClipDurationSeconds("TurnRight180"), 3);
            Assert.True(Camp3DMovement.IsWalkingTurnState("WalkTurnRight180"));
            Assert.False(Camp3DMovement.IsWalkingTurnState("TurnLeft180"));
        }

        [Fact]
        public void WalkingTurnEntryOffset_FollowsCurrentWalkPhase()
        {
            // Left (unmirrored): walk phase 0.269 matches the clip start, 0.385 matches the post-prelude pose.
            Assert.Equal(0f, Camp3DMovement.WalkingTurnEntryOffsetSeconds("WalkTurnLeft180", 0.269f), 3);
            Assert.Equal(0.20f, Camp3DMovement.WalkingTurnEntryOffsetSeconds("WalkTurnLeft180", 0.40f), 3);
            Assert.Equal(0.067f, Camp3DMovement.WalkingTurnEntryOffsetSeconds("WalkTurnLeft180", 0.34f), 3);
            // Phase wraps around 1.
            Assert.Equal(0f, Camp3DMovement.WalkingTurnEntryOffsetSeconds("WalkTurnLeft180", 1.27f), 3);
            // Right turns are mirrored: phases shift by half a cycle.
            Assert.Equal(0f, Camp3DMovement.WalkingTurnEntryOffsetSeconds("WalkTurnRight180", 0.769f), 3);
            Assert.Equal(0.20f, Camp3DMovement.WalkingTurnEntryOffsetSeconds("WalkTurnRight180", 0.90f), 3);
            Assert.Equal(0f, Camp3DMovement.WalkingTurnEntryOffsetSeconds("WalkTurnRight180", 1.77f), 3);
        }

        [Fact]
        public void WalkingTurnExitOffset_ResumesWalkOnThePhaseTheTurnEndsOn()
        {
            float cycle = Camp3DMovement.HurriedWalkCycleSeconds;
            Assert.Equal(0.269f * cycle, Camp3DMovement.WalkingTurnExitLocomotionOffsetSeconds("WalkTurnLeft180"), 3);
            Assert.Equal(0.769f * cycle, Camp3DMovement.WalkingTurnExitLocomotionOffsetSeconds("WalkTurnRight180"), 3);
        }

        [Fact]
        public void PlaytestCommandParser_Parses3DViewCameraAndNightCommands()
        {
            Assert.True(PlaytestCommandParser.TryParse("view 3d", out var c1, out _));
            Assert.Equal(PlaytestVerb.ViewMode, c1.Verb);
            Assert.Equal("3d", c1.Argument1);

            Assert.True(PlaytestCommandParser.TryParse("cam -45 30 22", out var c2, out _));
            Assert.Equal(PlaytestVerb.Camera, c2.Verb);
            Assert.Equal("-45 30 22", c2.Argument1);

            Assert.True(PlaytestCommandParser.TryParse("night 0.95", out var c3, out _));
            Assert.Equal(PlaytestVerb.NightPreview, c3.Verb);
        }

        [Fact]
        public void WalkMetricsTracker_MeasuresFootSlideFacingAndArmAbduction()
        {
            var tracker = new WalkMetricsTracker("David");
            // Simulate 20 frames (1.0s) walking along +Z at 1.2 m/s with planted left foot (0 slide) then right foot (4 cm slide)
            for (int i = 0; i < 10; i++)
            {
                tracker.Record(new WalkMetricsSample
                {
                    Dt = 0.05f,
                    VelX = 0f, VelZ = 1.2f,
                    RootFwdX = 0f, RootFwdZ = 1f,
                    BodyFwdX = 0.1736f, BodyFwdZ = 0.9848f, // ~10 deg off
                    LeftFootX = -0.1f, LeftFootRelY = 0.08f, LeftFootZ = 0.0f, // planted, 0 slide
                    RightFootX = 0.1f, RightFootRelY = 0.22f, RightFootZ = i * 0.06f,
                    LeftArmAbductionDeg = 14f, RightArmAbductionDeg = 16f
                });
            }
            for (int i = 0; i < 10; i++)
            {
                tracker.Record(new WalkMetricsSample
                {
                    Dt = 0.05f,
                    VelX = 0f, VelZ = 1.2f,
                    RootFwdX = 0f, RootFwdZ = 1f,
                    BodyFwdX = 0.1736f, BodyFwdZ = 0.9848f,
                    LeftFootX = -0.1f, LeftFootRelY = 0.22f, LeftFootZ = i * 0.06f,
                    RightFootX = 0.1f, RightFootRelY = 0.08f, RightFootZ = 0.60f + i * (0.04f / 9f), // 4 cm slide
                    LeftArmAbductionDeg = 14f, RightArmAbductionDeg = 16f
                });
            }

            var sum = tracker.Summarize();
            Assert.Equal(2, sum.Steps);
            Assert.Equal(1.2f, sum.AvgSpeedMps, 2);
            Assert.Equal(2.0f, sum.StepsPerSec, 2);
            Assert.InRange(sum.FootSlideMedianCm, 1.5f, 2.5f); // median of 0 and 4 is 2 cm
            Assert.InRange(sum.FootSlideP95Cm, 3.5f, 4.1f);
            Assert.Equal(0f, sum.RootFacingP95Deg, 2);
            Assert.InRange(sum.BodyFacingP95Deg, 9.5f, 10.5f);
            Assert.Equal(15f, sum.ArmAbductionMeanDeg, 2);
        }
    }
}
