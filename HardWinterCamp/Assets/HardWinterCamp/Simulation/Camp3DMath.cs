using System;

namespace HardWinterCamp.Simulation
{
    public enum CampAnimState
    {
        Idle = 0,
        Walk = 1,
        Run = 2,
        Chop = 3,
        Forage = 4,
        TendFire = 5,
        Scout = 6,
        Rest = 7,
        SickRest = 8
    }

    public struct OrbitCameraState
    {
        public float YawDeg;
        public float PitchDeg;
        public float Distance;
        public float TargetX;
        public float TargetZ;

        public static OrbitCameraState DefaultOverview()
        {
            return new OrbitCameraState
            {
                YawDeg = 18f,
                PitchDeg = 34f,
                Distance = 26f,
                TargetX = 0f,
                TargetZ = 1.2f
            };
        }

        public static OrbitCameraState CloseUpFire()
        {
            return new OrbitCameraState
            {
                YawDeg = 28f,
                PitchDeg = 24f,
                Distance = 10.5f,
                TargetX = 0f,
                TargetZ = 0.2f
            };
        }

        public static OrbitCameraState OrbitAngle()
        {
            return new OrbitCameraState
            {
                YawDeg = -58f,
                PitchDeg = 30f,
                Distance = 24f,
                TargetX = -1.0f,
                TargetZ = 1.5f
            };
        }

        public static OrbitCameraState HighOverview()
        {
            return new OrbitCameraState
            {
                YawDeg = 0f,
                PitchDeg = 54f,
                Distance = 34f,
                TargetX = 0f,
                TargetZ = 1.5f
            };
        }
    }

    public struct GaitPose
    {
        public float LeftThighDeg;
        public float RightThighDeg;
        public float LeftKneeDeg;
        public float RightKneeDeg;
        public float LeftArmDeg;
        public float RightArmDeg;
        public float PelvisBobM;
        public float PelvisRollDeg;
        public float SpineLeanDeg;
    }

    /// <summary>
    /// Pure-C# coordinate mapping between the 2D CampSceneLayout (320x210)
    /// and the 3D world-space camp clearing (in meters, centered at the firepit).
    /// </summary>
    public static class Camp3DCoords
    {
        public const float MetersPerSceneUnit = 0.14f;
        public const float FireSceneX = 160f;
        public const float FireSceneY = 124f;

        // Landmarks in 3D world meters (X = east, Z = north)
        public const float MainCabinX = -7.4f;
        public const float MainCabinZ = 5.4f;
        public const float SecondCabinX = 7.6f;
        public const float SecondCabinZ = 5.4f;
        public const float SmokehouseX = 10.2f;
        public const float SmokehouseZ = -1.6f;
        public const float MedicalTentX = -10.2f;
        public const float MedicalTentZ = -1.8f;
        public const float LookoutX = 0.0f;
        public const float LookoutZ = 12.2f;
        public const float WoodpileX = -15.4f;
        public const float WoodpileZ = 1.6f;
        public const float ForageEdgeX = 16.0f;
        public const float ForageEdgeZ = 2.0f;
        public const float GateX = 0.0f;
        public const float GateZ = -8.6f;

        public static void SceneToWorld(float sceneX, float sceneY, out float worldX, out float worldZ)
        {
            worldX = (sceneX - FireSceneX) * MetersPerSceneUnit;
            worldZ = (FireSceneY - sceneY) * MetersPerSceneUnit;
        }

        /// <summary>
        /// Computes a survivor's 3D job destination and the world point they should face
        /// once they arrive (e.g. firepit for Tend, woodpile for Chop, north for Scout).
        /// </summary>
        public static void ResolveJobTarget(MapPerson person, out float wx, out float wz, out float faceX, out float faceZ)
        {
            if (person == null)
            {
                wx = 0f; wz = 0f; faceX = 0f; faceZ = 1f;
                return;
            }

            SceneToWorld(person.X, person.Y, out wx, out wz);
            // Clamp to navigable camp clearing
            wx = Clamp(wx, -18.5f, 18.5f);
            wz = Clamp(wz, -10.5f, 13.5f);

            switch (person.Pose)
            {
                case MapPose.Chop:
                    faceX = WoodpileX;
                    faceZ = WoodpileZ;
                    break;
                case MapPose.Forage:
                    faceX = ForageEdgeX + 3.0f;
                    faceZ = ForageEdgeZ;
                    break;
                case MapPose.Tend:
                {
                    // Gather around the firepit stone ring (1.42m radius) and spread multiple tenders evenly
                    float[] ringAnglesDeg = { -135f, -55f, 20f, 110f, 175f };
                    int slot = Math.Abs(person.Id) % ringAnglesDeg.Length;
                    double rad = ringAnglesDeg[slot] * (Math.PI / 180.0);
                    const float fireRingRadius = 1.42f;
                    wx = (float)Math.Cos(rad) * fireRingRadius;
                    wz = (float)Math.Sin(rad) * fireRingRadius;
                    faceX = 0f;
                    faceZ = 0f;
                    break;
                }
                case MapPose.Scout:
                    faceX = LookoutX;
                    faceZ = LookoutZ + 8.0f;
                    break;
                case MapPose.Sleep:
                    faceX = wx < 0f ? MainCabinX : SecondCabinX;
                    faceZ = MainCabinZ;
                    break;
                case MapPose.SickTent:
                    faceX = MedicalTentX;
                    faceZ = MedicalTentZ;
                    break;
                default:
                    faceX = 0f;
                    faceZ = 0f;
                    break;
            }
        }

        internal static float Clamp(float v, float min, float max)
        {
            if (v < min) return min;
            if (v > max) return max;
            return v;
        }
    }

    /// <summary>
    /// Pure-C# orbit, zoom, pan, clamping, and exponential smoothing for the 3D camp camera.
    /// </summary>
    public static class OrbitCameraMath
    {
        public const float MinPitchDeg = 18f;
        public const float MaxPitchDeg = 66f;
        public const float MinDistance = 9f;
        public const float MaxDistance = 44f;
        public const float MaxTargetX = 16f;
        public const float MinTargetZ = -12f;
        public const float MaxTargetZ = 14f;

        public static OrbitCameraState ClampState(OrbitCameraState s)
        {
            s.YawDeg = WrapAngle(s.YawDeg);
            s.PitchDeg = Camp3DCoords.Clamp(s.PitchDeg, MinPitchDeg, MaxPitchDeg);
            s.Distance = Camp3DCoords.Clamp(s.Distance, MinDistance, MaxDistance);
            s.TargetX = Camp3DCoords.Clamp(s.TargetX, -MaxTargetX, MaxTargetX);
            s.TargetZ = Camp3DCoords.Clamp(s.TargetZ, MinTargetZ, MaxTargetZ);
            return s;
        }

        public static OrbitCameraState ApplyOrbit(OrbitCameraState s, float deltaYawDeg, float deltaPitchDeg)
        {
            s.YawDeg += deltaYawDeg;
            s.PitchDeg += deltaPitchDeg;
            return ClampState(s);
        }

        public static OrbitCameraState ApplyZoom(OrbitCameraState s, float scrollDelta, float zoomStep = 2.6f)
        {
            s.Distance -= scrollDelta * zoomStep;
            return ClampState(s);
        }

        public static OrbitCameraState ApplyPan(OrbitCameraState s, float rightInput, float forwardInput, float speedMps, float dt)
        {
            if (dt <= 0f || (Math.Abs(rightInput) < 1e-4f && Math.Abs(forwardInput) < 1e-4f))
            {
                return ClampState(s);
            }
            double yawRad = s.YawDeg * (Math.PI / 180.0);
            float sinY = (float)Math.Sin(yawRad);
            float cosY = (float)Math.Cos(yawRad);
            // Camera forward projected onto XZ plane (eye is at -sinY, -cosY from target)
            float fwdX = sinY;
            float fwdZ = cosY;
            float rightX = cosY;
            float rightZ = -sinY;

            float scale = speedMps * dt * (s.Distance / 24f);
            s.TargetX += (rightX * rightInput + fwdX * forwardInput) * scale;
            s.TargetZ += (rightZ * rightInput + fwdZ * forwardInput) * scale;
            return ClampState(s);
        }

        public static OrbitCameraState StepSmooth(OrbitCameraState current, OrbitCameraState target, float dt, float smoothRate = 8.5f)
        {
            if (dt <= 0f) return current;
            float t = 1f - (float)Math.Exp(-smoothRate * dt);
            if (t > 1f) t = 1f;

            float yawDiff = ShortestAngleDelta(current.YawDeg, target.YawDeg);
            return new OrbitCameraState
            {
                YawDeg = WrapAngle(current.YawDeg + yawDiff * t),
                PitchDeg = current.PitchDeg + (target.PitchDeg - current.PitchDeg) * t,
                Distance = current.Distance + (target.Distance - current.Distance) * t,
                TargetX = current.TargetX + (target.TargetX - current.TargetX) * t,
                TargetZ = current.TargetZ + (target.TargetZ - current.TargetZ) * t
            };
        }

        public static void ComputeEyePosition(OrbitCameraState s, out float eyeX, out float eyeY, out float eyeZ)
        {
            double yawRad = s.YawDeg * (Math.PI / 180.0);
            double pitchRad = s.PitchDeg * (Math.PI / 180.0);
            float horiz = s.Distance * (float)Math.Cos(pitchRad);
            eyeX = s.TargetX - horiz * (float)Math.Sin(yawRad);
            eyeY = 1.2f + s.Distance * (float)Math.Sin(pitchRad);
            eyeZ = s.TargetZ - horiz * (float)Math.Cos(yawRad);
        }

        public static float WrapAngle(float deg)
        {
            float a = deg % 360f;
            if (a > 180f) a -= 360f;
            if (a <= -180f) a += 360f;
            return a;
        }

        public static float ShortestAngleDelta(float fromDeg, float toDeg)
        {
            return WrapAngle(toDeg - fromDeg);
        }
    }

    /// <summary>
    /// Pure-C# job-to-animation mapping, speed-matched stride advancement,
    /// stagger delays, and articulated human gait kinematics.
    /// </summary>
    public static class Camp3DMovement
    {
        public const float WalkThresholdMps = 0.14f;
        public const float RunThresholdMps = 2.60f;

        public static CampAnimState MapPoseToAnimState(MapPose pose, float speedMps, bool sick, bool injured)
        {
            if (speedMps >= RunThresholdMps) return CampAnimState.Run;
            if (speedMps >= WalkThresholdMps) return CampAnimState.Walk;

            if (sick || pose == MapPose.SickTent) return CampAnimState.SickRest;

            switch (pose)
            {
                case MapPose.Chop: return CampAnimState.Chop;
                case MapPose.Forage: return CampAnimState.Forage;
                case MapPose.Tend: return CampAnimState.TendFire;
                case MapPose.Scout: return CampAnimState.Scout;
                case MapPose.Sleep: return CampAnimState.Rest;
                default: return CampAnimState.Idle;
            }
        }

        public static float WalkSpeedMps(bool isChild, bool injured, bool cold)
        {
            // Grounded, weighty winter snow-walking speeds (no frantic power-walking)
            float speed = (isChild ? 0.74f : 1.0f) * WalkClipNaturalSpeedMps;
            if (injured) speed = (isChild ? 0.74f : 1.0f) * InjuredWalkClipNaturalSpeedMps;
            else if (cold) speed *= 0.92f;
            return speed;
        }

        public static float StrideLengthMeters(bool isChild)
        {
            // Matches retargeted CMU 02_01 two-step stride (1.32m adult; shorter quicker steps for Milo)
            return isChild ? 0.98f : 1.32f;
        }

        public static float StaggerDelaySeconds(int survivorId)
        {
            // Small deterministic offset (0.0 .. 0.45s) so people don't march in unison
            return ((Math.Abs(survivorId) * 37) % 10) * 0.05f;
        }

        public static float AdvanceStridePhase(float currentPhase, float distanceMeters, float strideLengthMeters)
        {
            if (strideLengthMeters <= 0.05f || distanceMeters <= 0f)
            {
                return currentPhase;
            }
            float next = (currentPhase + distanceMeters / strideLengthMeters) % 1.0f;
            return next < 0f ? next + 1.0f : next;
        }

        /// <summary>
        /// Natural horizontal speed (m/s) baked into our retargeted CMU mocap walk/injured/run clips.
        /// </summary>
        public const float WalkClipNaturalSpeedMps = 1.616f;
        public const float InjuredWalkClipNaturalSpeedMps = 1.225f;
        public const float RunClipNaturalSpeedMps = 3.665f;

        /// <summary>
        /// Yaw rate for locomotion turns. A 180 degree reversal takes about 0.45-0.6 s,
        /// fast enough to follow the path but slow enough that the turn is visible while stepping.
        /// </summary>
        public const float TurnClipMinAngleDeg = 70f;
        public const float TurnClipReversalAngleDeg = 140f;

        /// <summary>
        /// Animator state for a large heading change, or null when the change is small enough
        /// to stay on procedural rotation. Positive signed angles turn right.
        /// Right turns mirror the left Mixamo clips.
        /// </summary>
        public static string SelectTurnClipState(float angleToPathDeg, float signedAngleDeg)
        {
            return SelectTurnClipState(angleToPathDeg, signedAngleDeg, false);
        }

        /// <summary>
        /// Same selection, but a reversal that starts while already walking uses Walking Turn 180
        /// so the feet step through the turn. A reversal that starts from idle keeps the standing turn.
        /// </summary>
        public static string SelectTurnClipState(float angleToPathDeg, float signedAngleDeg, bool walking)
        {
            float absAngle = Math.Abs(angleToPathDeg);
            if (absAngle < TurnClipMinAngleDeg) return null;
            bool right = signedAngleDeg > 0f;
            if (absAngle >= TurnClipReversalAngleDeg)
            {
                if (walking) return right ? "WalkTurnRight180" : "WalkTurnLeft180";
                return right ? "TurnRight180" : "TurnLeft180";
            }
            return right ? "TurnRight90" : "TurnLeft90";
        }

        public static float TurnClipDurationSeconds(string state)
        {
            if (state == "WalkTurnLeft180" || state == "WalkTurnRight180") return 1.000f;
            if (state == "TurnLeft180" || state == "TurnRight180") return 1.633f;
            return 0.933f;
        }

        public static bool IsWalkingTurnState(string state)
        {
            return state == "WalkTurnLeft180" || state == "WalkTurnRight180";
        }

        /// <summary>Hurried walk cycle length (26 frames at 30 fps).</summary>
        public const float HurriedWalkCycleSeconds = 26f / 30f;

        // Foot phase of the hurried walk (0..1) that best matches the Walking Turn 180 clip.
        // Right turns play the clip mirrored, which swaps the feet and shifts the phase by half a cycle.
        // turn time 0.00 / 0.067 / 0.133 / 0.20 s -> left: 0.269 / 0.346 / 0.385 / 0.385, right: 0.769 / 0.846 / 0.885 / 0.885.
        static readonly float[] WalkingTurnEntryOffsets = { 0f, 0.067f, 0.133f, 0.20f };
        static readonly float[] WalkingTurnEntryPhasesLeft = { 0.269f, 0.346f, 0.385f, 0.385f };
        static readonly float[] WalkingTurnEntryPhasesRight = { 0.769f, 0.846f, 0.885f, 0.885f };
        public const float WalkingTurnMaxEntryOffsetSeconds = 0.20f;

        static float CircularPhaseDistance(float a, float b)
        {
            float d = Math.Abs(a - b) % 1f;
            return d > 0.5f ? 1f - d : d;
        }

        /// <summary>
        /// Picks how far into the walking 180 turn clip to start so its feet match the walk phase
        /// the character is currently in. Starting at a fixed offset regardless of phase made the
        /// feet snap at the start of the turn. Later offsets are preferred on ties so the clip's
        /// forward prelude is skipped when it can be skipped without a foot pop.
        /// </summary>
        public static float WalkingTurnEntryOffsetSeconds(string state, float walkPhase01)
        {
            bool right = state == "WalkTurnRight180";
            float[] phases = right ? WalkingTurnEntryPhasesRight : WalkingTurnEntryPhasesLeft;
            float phase = walkPhase01 - (float)Math.Floor(walkPhase01);
            int best = 0;
            float bestDist = float.MaxValue;
            for (int i = 0; i < phases.Length; i++)
            {
                float d = CircularPhaseDistance(phase, phases[i]);
                if (d <= bestDist + 0.0001f)
                {
                    bestDist = d;
                    best = i;
                }
            }
            return WalkingTurnEntryOffsets[best];
        }

        /// <summary>Walk phase distance (0..0.5) between the current walk and the chosen turn entry.</summary>
        public static float WalkingTurnEntryPhaseError(string state, float walkPhase01, float offsetSeconds)
        {
            bool right = state == "WalkTurnRight180";
            float[] phases = right ? WalkingTurnEntryPhasesRight : WalkingTurnEntryPhasesLeft;
            int idx = 0;
            for (int i = 0; i < WalkingTurnEntryOffsets.Length; i++)
                if (Math.Abs(WalkingTurnEntryOffsets[i] - offsetSeconds) < 0.001f) idx = i;
            float phase = walkPhase01 - (float)Math.Floor(walkPhase01);
            return CircularPhaseDistance(phase, phases[idx]);
        }

        /// <summary>
        /// Seconds into the locomotion state to resume after a walking 180 turn. The turn ends on
        /// walk phase 0.269 (left) or 0.769 (right, mirrored).
        /// </summary>
        public static float WalkingTurnExitLocomotionOffsetSeconds(string state)
        {
            float phase = state == "WalkTurnRight180" ? 0.769f : 0.269f;
            return phase * HurriedWalkCycleSeconds;
        }

        public static float TurnRateDegPerSec(float angleToPathDeg)
        {
            float absAngle = Math.Abs(angleToPathDeg);
            if (absAngle >= 70f) return 340f;
            if (absAngle <= 20f) return 200f;
            float t = (absAngle - 20f) / 50f;
            return 200f + t * 140f;
        }

        /// <summary>
        /// Hysteresis gate for in-place pivoting on sharp reversals: enters pivot above 65 deg
        /// and exits once aligned below 25 deg, preventing corner chatter and sideways foot drag.
        /// </summary>
        public static bool ShouldPivotInPlace(bool wasPivoting, float angleToPathDeg)
        {
            float absAngle = Math.Abs(angleToPathDeg);
            return wasPivoting ? absAngle >= 25f : absAngle > 65f;
        }

        public static float ComputeTurnSpeedScale(float angleToPathDeg)
        {
            float absAngle = Math.Abs(angleToPathDeg);
            if (absAngle <= 15f) return 1.0f;
            if (absAngle >= 85f) return 0.08f;
            float t = (absAngle - 15f) / 70f;
            return 1.0f - t * 0.92f;
        }

        /// <summary>
        /// Computes Animator playback rate so foot contact matches NavMeshAgent ground speed
        /// without sliding, while reflecting child stride ratio and injured/cold cadence.
        /// </summary>
        public static float ComputeAnimatorWalkRate(float speedMps, bool isChild, bool injured, bool cold)
        {
            if (speedMps <= WalkThresholdMps) return 1.0f;
            float strideRatio = isChild ? (StrideLengthMeters(true) / StrideLengthMeters(false)) : 1.0f;
            float baseClip = injured ? InjuredWalkClipNaturalSpeedMps : WalkClipNaturalSpeedMps;
            float clipSpeed = baseClip * strideRatio;
            float rate = speedMps / Math.Max(0.4f, clipSpeed);
            if (injured) rate *= 0.92f;
            else if (cold) rate *= 0.95f;
            return Camp3DCoords.Clamp(rate, 0.65f, 1.55f);
        }

        /// <summary>
        /// Normalized locomotion Speed parameter (0 = Idle, 1 = Walk, 2 = Run) for Animator BlendTrees.
        /// Holds cleanly at 1.0 across normal walking speeds so normal walking never bleeds into Anim_Run.
        /// </summary>
        public static float ComputeLocomotionBlend(float speedMps, bool isChild)
        {
            if (speedMps <= WalkThresholdMps) return 0f;
            float strideRatio = isChild ? (StrideLengthMeters(true) / StrideLengthMeters(false)) : 1.0f;
            float walkRef = WalkClipNaturalSpeedMps * strideRatio;
            float runRef = RunClipNaturalSpeedMps * strideRatio;
            float fullWalkSpeed = walkRef * 0.72f;
            float runStartSpeed = walkRef * 1.40f;
            if (speedMps <= fullWalkSpeed)
                return Camp3DCoords.Clamp(speedMps / Math.Max(0.30f, fullWalkSpeed), 0f, 1f);
            if (speedMps <= runStartSpeed)
                return 1f;
            float t = (speedMps - runStartSpeed) / Math.Max(0.45f, runRef - runStartSpeed);
            return 1f + Camp3DCoords.Clamp(t, 0f, 1f);
        }

        /// <summary>
        /// Computes Animator playback rate for job work animations (injured/cold work visibly slower).
        /// </summary>
        public static float ComputeWorkSpeedMultiplier(bool injured, bool cold)
        {
            if (injured) return 0.72f;
            if (cold) return 0.88f;
            return 1.0f;
        }

        public static GaitPose ComputeGait(float phase, float walkBlend, bool injured)
        {
            float b = Camp3DCoords.Clamp(walkBlend, 0f, 1f);
            double rad = phase * Math.PI * 2.0;
            float s = (float)Math.Sin(rad);
            float c = (float)Math.Cos(rad);

            float limpScale = injured ? 0.72f : 1.0f;
            float leftSwing = s * 28f * b * limpScale;
            float rightSwing = -s * 28f * b * (injured ? 0.55f : 1.0f);

            // Knee bends primarily during the forward swing recovery phase
            float leftKnee = Math.Max(0f, -c) * 34f * b * limpScale + 6f * b;
            float rightKnee = Math.Max(0f, c) * 34f * b * (injured ? 0.65f : 1.0f) + 6f * b;

            // Arms swing opposite to legs
            float leftArm = -s * 22f * b * limpScale;
            float rightArm = s * 22f * b * limpScale;

            // Double-frequency vertical bob (highest at mid-stance, lowest at heel-strike)
            float bob = (float)Math.Abs(Math.Cos(rad)) * 0.045f * b;
            float roll = s * (injured ? 5.2f : 2.6f) * b;
            float lean = (injured ? 9.5f : 5.5f) * b;

            return new GaitPose
            {
                LeftThighDeg = leftSwing,
                RightThighDeg = rightSwing,
                LeftKneeDeg = leftKnee,
                RightKneeDeg = rightKnee,
                LeftArmDeg = leftArm,
                RightArmDeg = rightArm,
                PelvisBobM = bob,
                PelvisRollDeg = roll,
                SpineLeanDeg = lean
            };
        }
    }
}
