using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace HardWinterCamp.Simulation
{
    public struct WalkMetricsSample
    {
        public float Dt;
        public float VelX;
        public float VelZ;
        public float RootFwdX;
        public float RootFwdZ;
        public float BodyFwdX;
        public float BodyFwdZ;
        public float LeftFootX;
        public float LeftFootRelY;
        public float LeftFootZ;
        public float RightFootX;
        public float RightFootRelY;
        public float RightFootZ;
        public float LeftArmAbductionDeg;
        public float RightArmAbductionDeg;
    }

    public sealed class WalkMetricsSummary
    {
        public string Name;
        public float WalkingSeconds;
        public float WalkingDistanceM;
        public float AvgSpeedMps;
        public int Steps;
        public float StepsPerSec;
        public float ImpliedStrideM;
        public int StanceSamples;
        public float FootSlideMedianCm;
        public float FootSlideP95Cm;
        public float RootFacingMedianDeg;
        public float RootFacingP95Deg;
        public float BodyFacingMedianDeg;
        public float BodyFacingP95Deg;
        public float ArmAbductionMeanDeg;
        public float ArmAbductionP95Deg;

        public string ToJson()
        {
            var sb = new StringBuilder();
            sb.Append("{");
            sb.Append("\"name\":\"").Append(Escape(Name)).Append("\",");
            sb.Append("\"walkingSeconds\":").Append(F(WalkingSeconds)).Append(",");
            sb.Append("\"walkingDistanceM\":").Append(F(WalkingDistanceM)).Append(",");
            sb.Append("\"avgSpeedMps\":").Append(F(AvgSpeedMps)).Append(",");
            sb.Append("\"steps\":").Append(Steps).Append(",");
            sb.Append("\"stepsPerSec\":").Append(F(StepsPerSec)).Append(",");
            sb.Append("\"impliedStrideM\":").Append(F(ImpliedStrideM)).Append(",");
            sb.Append("\"stanceSamples\":").Append(StanceSamples).Append(",");
            sb.Append("\"footSlideMedianCm\":").Append(F(FootSlideMedianCm)).Append(",");
            sb.Append("\"footSlideP95Cm\":").Append(F(FootSlideP95Cm)).Append(",");
            sb.Append("\"rootFacingMedianDeg\":").Append(F(RootFacingMedianDeg)).Append(",");
            sb.Append("\"rootFacingP95Deg\":").Append(F(RootFacingP95Deg)).Append(",");
            sb.Append("\"bodyFacingMedianDeg\":").Append(F(BodyFacingMedianDeg)).Append(",");
            sb.Append("\"bodyFacingP95Deg\":").Append(F(BodyFacingP95Deg)).Append(",");
            sb.Append("\"armAbductionMeanDeg\":").Append(F(ArmAbductionMeanDeg)).Append(",");
            sb.Append("\"armAbductionP95Deg\":").Append(F(ArmAbductionP95Deg));
            sb.Append("}");
            return sb.ToString();
        }

        static string F(float v) { return v.ToString("0.###", CultureInfo.InvariantCulture); }
        static string Escape(string s) { return (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\""); }
    }

    /// <summary>
    /// Playtest-only locomotion telemetry accumulator. Measures stance-phase foot sliding,
    /// root and visual-body facing error, step cadence, and upper-arm abduction angle.
    /// </summary>
    public sealed class WalkMetricsTracker
    {
        public const float MinWalkSpeedMps = 0.30f;
        public const float StanceAboveMinM = 0.022f;
        public const float StanceMaxAbsRelYM = 0.20f;
        public const float MinStanceDurationSec = 0.08f;
        public const int MinStanceFrames = 3;

        public string Name { get; private set; }

        readonly List<float> _footSlideCm = new List<float>();
        readonly List<float> _rootFacingDeg = new List<float>();
        readonly List<float> _bodyFacingDeg = new List<float>();
        readonly List<float> _armAbductionDeg = new List<float>();
        readonly List<string> _trace = new List<string>();
        float _traceTime;
        public IList<string> TraceLines { get { return _trace; } }

        float _walkingSeconds;
        float _walkingDistanceM;
        float _minLeftFootRelY = float.MaxValue;
        float _minRightFootRelY = float.MaxValue;

        struct FootStance
        {
            public bool Active;
            public float PlantX;
            public float PlantZ;
            public float LastX;
            public float LastZ;
            public float Duration;
            public int Frames;
        }

        FootStance _leftStance;
        FootStance _rightStance;

        public WalkMetricsTracker(string name)
        {
            Name = name ?? "Unknown";
        }

        public void Reset()
        {
            _footSlideCm.Clear();
            _rootFacingDeg.Clear();
            _bodyFacingDeg.Clear();
            _armAbductionDeg.Clear();
            _trace.Clear();
            _traceTime = 0f;
            _walkingSeconds = 0f;
            _walkingDistanceM = 0f;
            _minLeftFootRelY = float.MaxValue;
            _minRightFootRelY = float.MaxValue;
            _leftStance = default(FootStance);
            _rightStance = default(FootStance);
        }

        public void Record(WalkMetricsSample s)
        {
            if (s.Dt <= 0f || s.Dt > 0.25f) return;

            if (s.LeftFootRelY < _minLeftFootRelY) _minLeftFootRelY = s.LeftFootRelY;
            if (s.RightFootRelY < _minRightFootRelY) _minRightFootRelY = s.RightFootRelY;

            float speed = (float)Math.Sqrt(s.VelX * s.VelX + s.VelZ * s.VelZ);
            if (speed < MinWalkSpeedMps)
            {
                CloseStance(ref _leftStance);
                CloseStance(ref _rightStance);
                return;
            }

            _walkingSeconds += s.Dt;
            _traceTime += s.Dt;
            if (_trace.Count < 80)
            {
                _trace.Add(string.Format(CultureInfo.InvariantCulture,
                    "{0:0.000},{1:0.000},{2:0.000},{3:0.000},{4:0.000},{5:0.000},{6:0.000},{7:0.000}",
                    _traceTime, speed, s.LeftFootX, s.LeftFootRelY, s.LeftFootZ, s.RightFootX, s.RightFootRelY, s.RightFootZ));
            }
            _walkingDistanceM += speed * s.Dt;

            float vx = s.VelX / speed;
            float vz = s.VelZ / speed;

            float rootErr = Angle2DDeg(s.RootFwdX, s.RootFwdZ, vx, vz);
            if (rootErr >= 0f) _rootFacingDeg.Add(rootErr);

            float bodyErr = Angle2DDeg(s.BodyFwdX, s.BodyFwdZ, vx, vz);
            if (bodyErr >= 0f) _bodyFacingDeg.Add(bodyErr);

            if (s.LeftArmAbductionDeg >= 0f) _armAbductionDeg.Add(s.LeftArmAbductionDeg);
            if (s.RightArmAbductionDeg >= 0f) _armAbductionDeg.Add(s.RightArmAbductionDeg);

            float leftThresh = Math.Min(_minLeftFootRelY + StanceAboveMinM, StanceMaxAbsRelYM);
            float rightThresh = Math.Min(_minRightFootRelY + StanceAboveMinM, StanceMaxAbsRelYM);

            bool leftLower = s.LeftFootRelY <= s.RightFootRelY + 0.005f;
            bool rightLower = s.RightFootRelY <= s.LeftFootRelY + 0.005f;

            bool leftInStance = leftLower && s.LeftFootRelY <= leftThresh;
            bool rightInStance = rightLower && s.RightFootRelY <= rightThresh;

            UpdateStance(ref _leftStance, leftInStance, s.LeftFootX, s.LeftFootZ, s.Dt);
            UpdateStance(ref _rightStance, rightInStance, s.RightFootX, s.RightFootZ, s.Dt);
        }

        void UpdateStance(ref FootStance st, bool inStance, float fx, float fz, float dt)
        {
            if (inStance)
            {
                if (!st.Active)
                {
                    st.Active = true;
                    st.PlantX = fx;
                    st.PlantZ = fz;
                    st.LastX = fx;
                    st.LastZ = fz;
                    st.Duration = dt;
                    st.Frames = 1;
                }
                else
                {
                    st.LastX = fx;
                    st.LastZ = fz;
                    st.Duration += dt;
                    st.Frames++;
                }
            }
            else
            {
                CloseStance(ref st);
            }
        }

        void CloseStance(ref FootStance st)
        {
            if (st.Active && st.Frames >= MinStanceFrames && st.Duration >= MinStanceDurationSec)
            {
                float dx = st.LastX - st.PlantX;
                float dz = st.LastZ - st.PlantZ;
                float driftCm = (float)Math.Sqrt(dx * dx + dz * dz) * 100f;
                _footSlideCm.Add(driftCm);
            }
            st.Active = false;
            st.Duration = 0f;
            st.Frames = 0;
        }

        public WalkMetricsSummary Summarize()
        {
            var slides = new List<float>(_footSlideCm);
            if (_leftStance.Active && _leftStance.Frames >= MinStanceFrames && _leftStance.Duration >= MinStanceDurationSec)
            {
                float dx = _leftStance.LastX - _leftStance.PlantX;
                float dz = _leftStance.LastZ - _leftStance.PlantZ;
                slides.Add((float)Math.Sqrt(dx * dx + dz * dz) * 100f);
            }
            if (_rightStance.Active && _rightStance.Frames >= MinStanceFrames && _rightStance.Duration >= MinStanceDurationSec)
            {
                float dx = _rightStance.LastX - _rightStance.PlantX;
                float dz = _rightStance.LastZ - _rightStance.PlantZ;
                slides.Add((float)Math.Sqrt(dx * dx + dz * dz) * 100f);
            }

            float avgSpeed = _walkingSeconds > 0.01f ? _walkingDistanceM / _walkingSeconds : 0f;
            int steps = slides.Count;
            float stepsPerSec = _walkingSeconds > 0.01f ? steps / _walkingSeconds : 0f;
            float impliedStride = stepsPerSec > 0.1f ? (2f * avgSpeed / stepsPerSec) : 0f;

            return new WalkMetricsSummary
            {
                Name = Name,
                WalkingSeconds = _walkingSeconds,
                WalkingDistanceM = _walkingDistanceM,
                AvgSpeedMps = avgSpeed,
                Steps = steps,
                StepsPerSec = stepsPerSec,
                ImpliedStrideM = impliedStride,
                StanceSamples = slides.Count,
                FootSlideMedianCm = Percentile(slides, 0.50f),
                FootSlideP95Cm = Percentile(slides, 0.95f),
                RootFacingMedianDeg = Percentile(_rootFacingDeg, 0.50f),
                RootFacingP95Deg = Percentile(_rootFacingDeg, 0.95f),
                BodyFacingMedianDeg = Percentile(_bodyFacingDeg, 0.50f),
                BodyFacingP95Deg = Percentile(_bodyFacingDeg, 0.95f),
                ArmAbductionMeanDeg = Mean(_armAbductionDeg),
                ArmAbductionP95Deg = Percentile(_armAbductionDeg, 0.95f)
            };
        }

        public static WalkMetricsSummary Aggregate(string name, IList<WalkMetricsTracker> trackers)
        {
            var slides = new List<float>();
            var rootFaces = new List<float>();
            var bodyFaces = new List<float>();
            var arms = new List<float>();
            float walkSec = 0f;
            float walkDist = 0f;

            if (trackers != null)
            {
                for (int i = 0; i < trackers.Count; i++)
                {
                    var t = trackers[i];
                    if (t == null) continue;
                    walkSec += t._walkingSeconds;
                    walkDist += t._walkingDistanceM;
                    slides.AddRange(t._footSlideCm);
                    rootFaces.AddRange(t._rootFacingDeg);
                    bodyFaces.AddRange(t._bodyFacingDeg);
                    arms.AddRange(t._armAbductionDeg);
                }
            }

            float avgSpeed = walkSec > 0.01f ? walkDist / walkSec : 0f;
            int steps = slides.Count;
            float stepsPerSec = walkSec > 0.01f ? steps / walkSec : 0f;
            float impliedStride = stepsPerSec > 0.1f ? (2f * avgSpeed / stepsPerSec) : 0f;

            return new WalkMetricsSummary
            {
                Name = name ?? "All",
                WalkingSeconds = walkSec,
                WalkingDistanceM = walkDist,
                AvgSpeedMps = avgSpeed,
                Steps = steps,
                StepsPerSec = stepsPerSec,
                ImpliedStrideM = impliedStride,
                StanceSamples = slides.Count,
                FootSlideMedianCm = Percentile(slides, 0.50f),
                FootSlideP95Cm = Percentile(slides, 0.95f),
                RootFacingMedianDeg = Percentile(rootFaces, 0.50f),
                RootFacingP95Deg = Percentile(rootFaces, 0.95f),
                BodyFacingMedianDeg = Percentile(bodyFaces, 0.50f),
                BodyFacingP95Deg = Percentile(bodyFaces, 0.95f),
                ArmAbductionMeanDeg = Mean(arms),
                ArmAbductionP95Deg = Percentile(arms, 0.95f)
            };
        }

        public static float Angle2DDeg(float ax, float az, float bx, float bz)
        {
            float la = (float)Math.Sqrt(ax * ax + az * az);
            float lb = (float)Math.Sqrt(bx * bx + bz * bz);
            if (la < 1e-4f || lb < 1e-4f) return -1f;
            float dot = (ax * bx + az * bz) / (la * lb);
            if (dot > 1f) dot = 1f;
            if (dot < -1f) dot = -1f;
            return (float)(Math.Acos(dot) * (180.0 / Math.PI));
        }

        public static float Percentile(IList<float> values, float p)
        {
            if (values == null || values.Count == 0) return 0f;
            var sorted = new List<float>(values);
            sorted.Sort();
            float idx = Camp3DCoords.Clamp(p, 0f, 1f) * (sorted.Count - 1);
            int lo = (int)Math.Floor(idx);
            int hi = (int)Math.Ceiling(idx);
            if (lo == hi) return sorted[lo];
            float t = idx - lo;
            return sorted[lo] + (sorted[hi] - sorted[lo]) * t;
        }

        public static float Mean(IList<float> values)
        {
            if (values == null || values.Count == 0) return 0f;
            double sum = 0.0;
            for (int i = 0; i < values.Count; i++) sum += values[i];
            return (float)(sum / values.Count);
        }
    }
}
