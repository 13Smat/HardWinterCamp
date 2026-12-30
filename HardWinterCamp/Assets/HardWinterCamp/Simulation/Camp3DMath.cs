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
                    faceX = 0f;
                    faceZ = 0f;
                    break;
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
            float speed = isChild ? 1.68f : 1.92f;
            if (injured) speed *= 0.68f;
            else if (cold) speed *= 0.88f;
            return speed;
        }

        public static float StrideLengthMeters(bool isChild)
        {
            return isChild ? 0.84f : 1.18f;
        }

        /// <summary>
        /// Advances stride phase in [0, 1) strictly from ground distance traveled
        /// so feet never slide across snow regardless of movement speed.
        /// </summary>
        public static float AdvanceStridePhase(float currentPhase, float horizontalDistMeters, float strideLengthMeters)
        {
            if (horizontalDistMeters <= 0f || strideLengthMeters <= 0.05f)
            {
                return currentPhase;
            }
            float next = (currentPhase + horizontalDistMeters / strideLengthMeters) % 1f;
            if (next < 0f) next += 1f;
            return next;
        }

        /// <summary>
        /// Deterministic per-survivor start delay so family members don't walk in robotic lockstep.
        /// </summary>
        public static float StaggerDelaySeconds(int survivorId)
        {
            int idx = ((survivorId % 6) + 6) % 6;
            return 0.06f + idx * 0.075f;
        }

        public const float WalkClipNaturalSpeedMps = 1.42f;
        public const float RunClipNaturalSpeedMps = 3.63f;

        /// <summary>
        /// Computes Animator Walk/Run playback speed multiplier so foot stride matches NavMesh velocity
        /// without foot sliding, accounting for Milo's shorter child stride and injured/cold slowdown.
        /// </summary>
        public static float ComputeAnimatorWalkRate(float speedMps, bool isChild, bool injured, bool cold)
        {
            if (speedMps <= WalkThresholdMps) return 1.0f;
            float strideRatio = isChild ? (StrideLengthMeters(true) / StrideLengthMeters(false)) : 1.0f;
            float clipBase = WalkClipNaturalSpeedMps * strideRatio;
            float rate = speedMps / Math.Max(0.4f, clipBase);
            if (injured) rate *= 0.86f;
            else if (cold) rate *= 0.94f;
            return Camp3DCoords.Clamp(rate, 0.55f, 1.95f);
        }

        /// <summary>
        /// Normalized locomotion Speed parameter (0 = Idle, 1 = Walk, 2 = Run) for Animator BlendTrees.
        /// </summary>
        public static float ComputeLocomotionBlend(float speedMps, bool isChild)
        {
            if (speedMps <= WalkThresholdMps) return 0f;
            float strideRatio = isChild ? (StrideLengthMeters(true) / StrideLengthMeters(false)) : 1.0f;
            float walkRef = WalkClipNaturalSpeedMps * strideRatio;
            float runRef = RunClipNaturalSpeedMps * strideRatio;
            if (speedMps <= walkRef)
                return Camp3DCoords.Clamp(speedMps / Math.Max(0.35f, walkRef), 0f, 1f);
            float t = (speedMps - walkRef) / Math.Max(0.5f, runRef - walkRef);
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
