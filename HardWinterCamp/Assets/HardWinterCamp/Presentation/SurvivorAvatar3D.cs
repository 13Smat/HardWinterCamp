using HardWinterCamp.Simulation;
using UnityEngine;
using UnityEngine.AI;

namespace HardWinterCamp.Presentation
{
    /// <summary>
    /// Articulated 3D humanoid survivor driven by NavMeshAgent pathing and speed-matched
    /// procedural gait + job work animations. Supports dropping in a Mixamo Animator later.
    /// </summary>
    public sealed class SurvivorAvatar3D : MonoBehaviour
    {
        public int SurvivorId { get; private set; }
        public string DisplayName { get; private set; }
        public bool IsSick { get; private set; }
        public bool IsWalking { get; private set; }
        public CampAnimState CurrentAnimState { get; private set; }

        /// <summary>Optional Mixamo Humanoid Animator hook for future FBX drop-in.</summary>
        public Animator ExternalAnimator;

        NavMeshAgent _agent;
        Transform _pelvis;
        Transform _spine;
        Transform _head;
        Transform _leftArm;
        Transform _rightArm;
        Transform _leftForeArm;
        Transform _rightForeArm;
        Transform _leftThigh;
        Transform _rightThigh;
        Transform _leftShin;
        Transform _rightShin;
        GameObject _axeProp;
        GameObject _basketProp;

        Vector3 _targetPos;
        Vector3 _faceTarget;
        bool _hasTarget;
        bool _pendingMove;
        bool _pivotingInPlace;
        bool _activelyNavigating;
        bool _turnStepping;
        float _moveDelayTimer;
        float _stridePhase;
        float _walkBlend;
        float _smoothedSpeed;
        float _workTimer;
        float _idleSeed;
        Vector3 _lastPos;
        bool _isChild;
        bool _injured;
        bool _cold;
        MapPose _pose;
        float _pelvisBaseY;
        float _headHeight;
        bool _useModelRig;
        WalkMetricsTracker _walkMetrics;
        bool _walkMetricsActive;
        Vector3 _metricsLastPos;
        float _lastRootDelta;
        float _heightScale = 1f;
        bool _turning;
        float _turnTimer;
        float _turnCooldown;

        public WalkMetricsTracker WalkMetrics { get { return _walkMetrics; } }

        public void SetWalkMetricsRecording(bool active, bool reset)
        {
            if (_walkMetrics == null) _walkMetrics = new WalkMetricsTracker(DisplayName);
            if (reset) _walkMetrics.Reset();
            _walkMetricsActive = active;
            _metricsLastPos = transform.position;
        }

        public Vector3 HeadWorldPosition
        {
            get { return transform.position + Vector3.up * (_headHeight + 0.35f); }
        }

        public static SurvivorAvatar3D Create(MapPerson person, Camp3DAssets assets, Color coatColor, Transform parent)
        {
            var root = new GameObject("Survivor3D_" + person.Id + "_" + person.Name);
            root.transform.SetParent(parent, false);

            var avatar = root.AddComponent<SurvivorAvatar3D>();
            avatar.Initialize(person, assets, coatColor);
            return avatar;
        }

        void Initialize(MapPerson person, Camp3DAssets assets, Color coatColor)
        {
            SurvivorId = person.Id;
            DisplayName = person.Name;
            _isChild = person.IsChild;
            _idleSeed = (person.Id * 1.73f) % 6.28f;

            float heightScale = ResolveHeightScale(person.Character, person.IsChild);
            _heightScale = heightScale;
            float widthScale = person.Character == CharacterKind.David || person.Character == CharacterKind.Elias ? 1.08f : (person.IsChild ? 0.88f : 0.96f);
            _headHeight = 1.74f * heightScale;

            GameObject modelPrefab = assets.ResolveCharacterPrefab(person.Character);
            if (modelPrefab != null && assets.SurvivorAnimatorController != null)
            {
                BuildHumanoidModelRig(modelPrefab, assets, heightScale);
            }
            else
            {
                BuildPrimitiveFallbackRig(person, assets, coatColor, heightScale, widthScale);
            }

            // Configure NavMeshAgent for natural pathing around buildings & firepit
            _agent = gameObject.AddComponent<NavMeshAgent>();
            _agent.radius = 0.36f;
            _agent.height = _headHeight;
            _agent.speed = MatchedWalkSpeed(false, false);
            _agent.angularSpeed = 0f; // manual smooth RotateTowards turning with turn-slowdown
            _agent.updateRotation = false;
            if (_useModelRig) _agent.updatePosition = false;
            _agent.acceleration = 2.0f;
            _agent.stoppingDistance = 0.30f;
            _agent.autoBraking = true;
            _agent.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;

            // Spawn near the firepit on a valid NavMesh point
            Vector3 spawn = new Vector3(Mathf.Cos(person.Id * 1.4f) * 2.5f, 0f, Mathf.Sin(person.Id * 1.4f) * 2.5f);
            if (NavMesh.SamplePosition(spawn, out NavMeshHit hit, 5f, NavMesh.AllAreas))
            {
                _agent.Warp(hit.position);
            }
            else
            {
                transform.position = spawn;
            }
            _lastPos = transform.position;
        }

        public void SyncFromLayout(MapPerson person, bool snapImmediate)
        {
            DisplayName = person.Name;
            IsSick = person.Sick;
            _isChild = person.IsChild;
            _injured = person.Injured;
            _cold = person.Cold;
            _pose = person.Pose;

            Camp3DCoords.ResolveJobTarget(person, out float wx, out float wz, out float fx, out float fz);
            Vector3 desired = new Vector3(wx, 0f, wz);
            if (NavMesh.SamplePosition(desired, out NavMeshHit hit, 3.5f, NavMesh.AllAreas))
            {
                desired = hit.position;
            }

            _faceTarget = new Vector3(fx, 0f, fz);
            _agent.speed = MatchedWalkSpeed(_injured, _cold);

            if (snapImmediate || !_hasTarget)
            {
                _targetPos = desired;
                _hasTarget = true;
                _pendingMove = false;
                _redirectPending = false;
                _redirectWasWalking = false;
                if (snapImmediate)
                {
                    _agent.Warp(desired);
                    transform.position = desired;
                    _agent.nextPosition = desired;
                    _lastPos = desired;
                    FacePointImmediate(_faceTarget);
                }
                else
                {
                    _moveDelayTimer = Camp3DMovement.StaggerDelaySeconds(SurvivorId);
                    _pendingMove = true;
                }
                return;
            }

            if ((_targetPos - desired).sqrMagnitude > 0.12f)
            {
                _targetPos = desired;
                _moveDelayTimer = Camp3DMovement.StaggerDelaySeconds(SurvivorId);
                _pendingMove = true;
                if (_useModelRig)
                {
                    _redirectWasWalking = (_redirectPending && _redirectWasWalking)
                        || _smoothedSpeed > Camp3DMovement.WalkThresholdMps;
                    _redirectPending = true;
                    // A character already walking should respond without another departure delay.
                    if (_redirectWasWalking) _moveDelayTimer = 0f;
                }
            }
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;

            // Staggered departure so family members don't start walking in lockstep
            if (_pendingMove)
            {
                _moveDelayTimer -= dt;
                if (_moveDelayTimer <= 0f)
                {
                    _pendingMove = false;
                    if (_agent.isOnNavMesh)
                    {
                        _agent.nextPosition = transform.position;
                        _agent.SetDestination(_targetPos);
                    }
                }
            }

            // Compute actual horizontal displacement for zero-foot-sliding gait
            Vector3 curPos = transform.position;
            Vector3 delta = curPos - _lastPos;
            delta.y = 0f;
            float distMoved = delta.magnitude;
            float rawSpeedMps = distMoved / dt;
            _lastPos = curPos;

            // Smooth ground speed to avoid frame-to-frame Animator jitter
            _smoothedSpeed = Mathf.Lerp(_smoothedSpeed, rawSpeedMps, 1f - Mathf.Exp(-9f * dt));
            if (_smoothedSpeed < 0.02f) _smoothedSpeed = 0f;

            bool activelyNavigating = _agent.isOnNavMesh && !_pendingMove && (_agent.pathPending || _agent.remainingDistance > _agent.stoppingDistance + 0.08f);
            // A turn must finish even if the agent briefly loses its desired velocity
            // or the new destination is reached while the turn is playing.
            bool endedTurnThisFrame = false;
            if (_brakingForReversal)
            {
                _reversalBrakeElapsed += dt;
                if (_reversalBrakeElapsed >= ReversalBrakeSeconds)
                {
                    _brakingForReversal = false;
                    BeginTurnClip(_reversalSignedAngle, true, false);
                }
            }

            if (_turning)
            {
                _turnTimer -= Time.deltaTime;
                if (_turnTimer <= 0f)
                {
                    EndTurnClip();
                    endedTurnThisFrame = true;
                }
            }
            if (_holdTurningUntilExitBlend)
            {
                _exitBlendHold -= Time.deltaTime;
                // Any-state transitions return to Locomotion at time 0 when Turning is false.
                // Keep Turning set until the phase-matched exit blend has finished, so that
                // transition cannot replace it and snap the feet.
                if (_exitBlendHold <= 0f)
                {
                    _holdTurningUntilExitBlend = false;
                    if (ExternalAnimator != null) ExternalAnimator.SetBool("Turning", false);
                }
            }
            _activelyNavigating = activelyNavigating;
            IsWalking = activelyNavigating || _smoothedSpeed > Camp3DMovement.WalkThresholdMps;

            // Turn-slowdown + smooth turning: pivot cleanly instead of ice-skating sideways on sharp turns
            float baseSpeed = MatchedWalkSpeed(_injured, _cold);
            bool holdForRedirect = _redirectPending && (_pendingMove || !_agent.isOnNavMesh || _agent.pathPending);
            Vector3 desiredVel = _agent.isOnNavMesh ? _agent.desiredVelocity : Vector3.zero;
            desiredVel.y = 0f;
            if (activelyNavigating && !_agent.pathPending && desiredVel.sqrMagnitude <= 0.02f)
            {
                Vector3 steering = _agent.steeringTarget - transform.position;
                steering.y = 0f;
                if (_agent.hasPath && steering.sqrMagnitude > 0.01f)
                    desiredVel = steering.normalized * 0.2f;
            }
            if (holdForRedirect)
            {
                // Keep facing the previous direction until the new path is ready.
                // Never choose a turn from the previous path's desired velocity.
            }
            else if (activelyNavigating && desiredVel.sqrMagnitude > 0.02f)
            {
                Vector3 desiredDir = desiredVel.normalized;
                float angleToPath = Vector3.Angle(transform.forward, desiredDir);
                _agent.speed = baseSpeed * Camp3DMovement.ComputeTurnSpeedScale(angleToPath);

                Quaternion look = Quaternion.LookRotation(desiredDir, Vector3.up);
                float signedAngle = Vector3.SignedAngle(transform.forward, desiredDir, Vector3.up);
                if (_turnCooldown > 0f) _turnCooldown -= dt;
                if (_turning || endedTurnThisFrame || _brakingForReversal)
                {
                    // Root motion from the turn clip supplies rotation and, for walking turns, translation.
                    // While braking into a reversal, keep the current heading until the standing turn starts.
                }
                else if (_useModelRig && ExternalAnimator != null && !_agent.pathPending && _turnCooldown <= 0f && Camp3DMovement.SelectTurnClipState(angleToPath, signedAngle) != null)
                {
                    bool walking = _smoothedSpeed > Camp3DMovement.WalkThresholdMps
                        || (_redirectPending && _redirectWasWalking);
                    bool reversal = angleToPath >= Camp3DMovement.TurnClipReversalAngleDeg;
                    if (reversal && walking)
                    {
                        // Do not blend a walking 180. Slow to a stop, then use the standing stepping turn.
                        _brakingForReversal = true;
                        _reversalBrakeElapsed = 0f;
                        _reversalSignedAngle = signedAngle;
                    }
                    else
                    {
                        BeginTurnClip(signedAngle, reversal, walking);
                    }
                }
                else
                {
                    // Small heading changes stay procedural. Large changes use the Mixamo turn clips.
                    float maxDegPerSec = Camp3DMovement.TurnRateDegPerSec(angleToPath);
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, look, maxDegPerSec * dt);
                }
            }
            else if (_smoothedSpeed > 0.14f && delta.sqrMagnitude > 1e-5f)
            {
                _agent.speed = baseSpeed;
                Quaternion look = Quaternion.LookRotation(delta.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, look, 1f - Mathf.Exp(-6.5f * dt));
            }
            else if (!activelyNavigating)
            {
                _agent.speed = baseSpeed;
                Vector3 toFace = _faceTarget - curPos;
                toFace.y = 0f;
                if (toFace.sqrMagnitude > 0.04f)
                {
                    Quaternion look = Quaternion.LookRotation(toFace.normalized, Vector3.up);
                    float faceErr = Quaternion.Angle(transform.rotation, look);
                    _turnStepping = faceErr > 28f || (_turnStepping && faceErr > 8f);
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, look, 320f * dt);
                }
                else
                {
                    _turnStepping = false;
                }
            }

            bool redirectedWalking = _redirectPending && _redirectWasWalking;
            if (_redirectPending && !holdForRedirect)
            {
                _redirectPending = false;
                _redirectWasWalking = false;
            }
            // Speed-matched stride phase & smooth walk blend
            float targetBlend = Mathf.Clamp01(_smoothedSpeed / Mathf.Max(0.4f, baseSpeed));
            _walkBlend = Mathf.Lerp(_walkBlend, targetBlend, 1f - Mathf.Exp(-8f * dt));
            _stridePhase = Camp3DMovement.AdvanceStridePhase(_stridePhase, distMoved, Camp3DMovement.StrideLengthMeters(_isChild));

            float stateSpeed = activelyNavigating ? Mathf.Max(_smoothedSpeed, Camp3DMovement.WalkThresholdMps + 0.10f) : _smoothedSpeed;
            if (redirectedWalking || _walkingTurn)
                stateSpeed = Mathf.Max(stateSpeed, Camp3DMovement.WalkThresholdMps + 0.10f);
            CurrentAnimState = Camp3DMovement.MapPoseToAnimState(_pose, stateSpeed, IsSick, _injured);
            _workTimer += dt;

            // Drive Humanoid Animator when using real 3D character models (Root Motion coupled to NavMeshAgent)
            if (ExternalAnimator != null)
            {
                float targetLoc = 0f;
                if (holdForRedirect && redirectedWalking)
                {
                    targetLoc = 1.0f;
                }
                else if (activelyNavigating && desiredVel.sqrMagnitude > 0.01f)
                {
                    float rem = _agent.pathPending ? 2.0f : _agent.remainingDistance;
                    // Keep stepping through turns and reversals; only ease out on arrival.
                    if (rem > _agent.stoppingDistance + 0.12f) targetLoc = 1.0f;
                    _turnStepping = false;
                }
                else if (_turnStepping)
                {
                    // Arrived but still turning to face the job: keep stepping in place instead of snapping.
                    targetLoc = 1.0f;
                }
                if (_brakingForReversal)
                {
                    float u = Mathf.Clamp01(_reversalBrakeElapsed / ReversalBrakeSeconds);
                    targetLoc = 1f - u;
                }

                // True 1:1 mocap cadence (slight cold slowdown); Unity scales root motion by each character's own leg length!
                float walkRate = _cold ? 0.92f : 1.0f;
                float workRate = Camp3DMovement.ComputeWorkSpeedMultiplier(_injured, _cold);
                float curLoc = ExternalAnimator.GetFloat("Speed");
                float damp = targetLoc > curLoc ? 0.05f : 0.08f;
                ExternalAnimator.SetFloat("Speed", targetLoc, damp, dt);
                ExternalAnimator.SetInteger("Pose", (int)CurrentAnimState);
                ExternalAnimator.SetBool("Injured", _injured);
                ExternalAnimator.SetFloat("WalkRate", walkRate, 0.12f, dt);
                ExternalAnimator.SetFloat("WorkRate", workRate);
            }

            if (_useModelRig)
            {
                UpdateModelProps();
            }
            else
            {
                ApplyRigPose(Time.time + _idleSeed);
            }
        }

        // The Mixamo kneel retargets onto Milo's child proportions with one forearm folded back
        // behind the elbow. While he tends the fire, blend both arms toward a natural kneel:
        // upper arms angled down and forward, forearms reaching toward the flames.
        void CorrectChildTendFireArms()
        {
            if (!_isChild || !_useModelRig || ExternalAnimator == null || !ExternalAnimator.isHuman) return;
            if (CurrentAnimState != CampAnimState.TendFire || IsWalking) return;
            CorrectFoldedArm(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand);
            CorrectFoldedArm(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand);
        }

        void CorrectFoldedArm(HumanBodyBones upperBone, HumanBodyBones lowerBone, HumanBodyBones handBone)
        {
            Transform upper = ExternalAnimator.GetBoneTransform(upperBone);
            Transform lower = ExternalAnimator.GetBoneTransform(lowerBone);
            Transform hand = ExternalAnimator.GetBoneTransform(handBone);
            if (upper == null || lower == null || hand == null) return;
            Vector3 fwd = transform.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 1e-5f) return;
            fwd.Normalize();

            Vector3 upperDir = lower.position - upper.position;
            if (upperDir.sqrMagnitude > 1e-6f)
            {
                Vector3 targetUpper = (Vector3.down * 0.80f + fwd * 0.60f).normalized;
                upper.rotation = Quaternion.FromToRotation(upperDir.normalized, targetUpper) * upper.rotation;
            }
            Vector3 fore = hand.position - lower.position;
            if (fore.sqrMagnitude > 1e-6f)
            {
                Vector3 targetFore = (fwd * 0.85f + Vector3.down * 0.50f).normalized;
                lower.rotation = Quaternion.FromToRotation(fore.normalized, targetFore) * lower.rotation;
            }
        }

        void LateUpdate()
        {
            CorrectChildTendFireArms();
            if (!_walkMetricsActive || _walkMetrics == null || ExternalAnimator == null || !ExternalAnimator.isHuman) return;
            float dt = Time.deltaTime;
            if (dt <= 0f || dt > 0.25f) return;

            Vector3 pos = transform.position;
            Vector3 vel = (pos - _metricsLastPos) / dt;
            _metricsLastPos = pos;

            Transform lf = ExternalAnimator.GetBoneTransform(HumanBodyBones.LeftFoot);
            Transform rf = ExternalAnimator.GetBoneTransform(HumanBodyBones.RightFoot);
            Transform lua = ExternalAnimator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            Transform lla = ExternalAnimator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            Transform rua = ExternalAnimator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            Transform rla = ExternalAnimator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            Transform hips = ExternalAnimator.GetBoneTransform(HumanBodyBones.Hips);
            Transform chest = ExternalAnimator.GetBoneTransform(HumanBodyBones.Chest);
            if (chest == null) chest = ExternalAnimator.GetBoneTransform(HumanBodyBones.Spine);

            if (lf == null || rf == null) return;

            Vector3 rootFwd = transform.forward;
            rootFwd.y = 0f;

            Vector3 bodyFwd = rootFwd;
            if (lua != null && rua != null)
            {
                Vector3 rVec = rua.position - lua.position;
                rVec.y = 0f;
                if (rVec.sqrMagnitude > 1e-4f)
                {
                    bodyFwd = Vector3.Cross(rVec, Vector3.up).normalized;
                }
            }

            Vector3 torsoDown = -Vector3.up;
            if (hips != null && chest != null)
            {
                Vector3 td = hips.position - chest.position;
                if (td.sqrMagnitude > 1e-4f) torsoDown = td.normalized;
            }

            float lAbd = -1f;
            if (lua != null && lla != null)
            {
                Vector3 v = lla.position - lua.position;
                if (v.sqrMagnitude > 1e-4f) lAbd = Vector3.Angle(v.normalized, torsoDown);
            }
            float rAbd = -1f;
            if (rua != null && rla != null)
            {
                Vector3 v = rla.position - rua.position;
                if (v.sqrMagnitude > 1e-4f) rAbd = Vector3.Angle(v.normalized, torsoDown);
            }

            float lSag = 0f, rSag = 0f;
            Vector3 fwdFlat = transform.forward; fwdFlat.y = 0f;
            if (fwdFlat.sqrMagnitude > 1e-5f) fwdFlat.Normalize();
            if (lua != null && lla != null)
            {
                Vector3 v = lla.position - lua.position;
                lSag = Mathf.Atan2(Vector3.Dot(v, fwdFlat), -v.y) * Mathf.Rad2Deg;
            }
            if (rua != null && rla != null)
            {
                Vector3 v = rla.position - rua.position;
                rSag = Mathf.Atan2(Vector3.Dot(v, fwdFlat), -v.y) * Mathf.Rad2Deg;
            }
            float shoulderYaw = 0f;
            if (lua != null && rua != null)
            {
                Vector3 across = rua.position - lua.position; across.y = 0f;
                Vector3 side = Vector3.Cross(Vector3.up, fwdFlat);
                if (across.sqrMagnitude > 1e-5f)
                    shoulderYaw = Mathf.Atan2(Vector3.Dot(across.normalized, fwdFlat), Vector3.Dot(across.normalized, side)) * Mathf.Rad2Deg;
            }
            float hipsRelY = hips != null ? hips.position.y - pos.y : 0f;
            float modelOff = 0f;
            if (ExternalAnimator.transform != transform)
            {
                Vector3 off = ExternalAnimator.transform.position - transform.position; off.y = 0f;
                modelOff = off.magnitude;
            }

            _walkMetrics.Record(new WalkMetricsSample
            {
                Dt = dt,
                VelX = vel.x,
                VelZ = vel.z,
                RootFwdX = rootFwd.x,
                RootFwdZ = rootFwd.z,
                BodyFwdX = bodyFwd.x,
                BodyFwdZ = bodyFwd.z,
                LeftFootX = lf.position.x,
                LeftFootRelY = lf.position.y - pos.y,
                LeftFootZ = lf.position.z,
                RightFootX = rf.position.x,
                RightFootRelY = rf.position.y - pos.y,
                RightFootZ = rf.position.z,
                LeftArmAbductionDeg = lAbd,
                RightArmAbductionDeg = rAbd,
                LeftArmSagDeg = lSag,
                RightArmSagDeg = rSag,
                ShoulderYawDeg = shoulderYaw,
                HipsRelY = hipsRelY,
                RootDeltaM = _lastRootDelta,
                AnimSpeed = ExternalAnimator.GetFloat("Speed"),
                ModelOffsetM = modelOff
            });
        }

        void ApplyRigPose(float t)
        {
            GaitPose gait = Camp3DMovement.ComputeGait(_stridePhase, _walkBlend, _injured);
            float idleWeight = 1f - _walkBlend;

            // Subtle breathing & cold shiver
            float breath = Mathf.Sin(t * 2.1f) * 0.012f * idleWeight;
            float shiver = _cold ? Mathf.Sin(t * 24f) * 1.4f * idleWeight : 0f;

            // Base walking kinematics
            float lThigh = gait.LeftThighDeg;
            float rThigh = gait.RightThighDeg;
            float lKnee = gait.LeftKneeDeg;
            float rKnee = gait.RightKneeDeg;
            float lArmX = gait.LeftArmDeg;
            float rArmX = gait.RightArmDeg;
            float lForeX = -12f * _walkBlend;
            float rForeX = -12f * _walkBlend;
            float spineX = gait.SpineLeanDeg + (_cold ? 6f * idleWeight : 0f);
            float spineY = 0f;
            float headY = Mathf.Sin(t * 0.7f) * 12f * idleWeight;
            float headX = 0f;
            float pelvisY = _pelvisBaseY + gait.PelvisBobM + breath;

            bool showAxe = false;
            bool showBasket = false;

            if (idleWeight > 0.15f)
            {
                switch (CurrentAnimState)
                {
                    case CampAnimState.Chop:
                        showAxe = true;
                        // Two-handed overhead chopping swing with crisp impact beat
                        float cycle = (_workTimer * 1.35f + _idleSeed) % 1f;
                        float swing = cycle < 0.45f
                            ? Mathf.SmoothStep(-25f, -128f, cycle / 0.45f)
                            : (cycle < 0.62f
                                ? Mathf.SmoothStep(-128f, -18f, (cycle - 0.45f) / 0.17f)
                                : -18f);
                        rArmX = Mathf.Lerp(rArmX, swing, idleWeight);
                        lArmX = Mathf.Lerp(lArmX, swing * 0.85f, idleWeight);
                        rForeX = Mathf.Lerp(rForeX, -28f, idleWeight);
                        lForeX = Mathf.Lerp(lForeX, -34f, idleWeight);
                        spineX += (swing > -35f ? 14f : -6f) * idleWeight;
                        spineY = Mathf.Sin(cycle * Mathf.PI * 2f) * 10f * idleWeight;
                        break;

                    case CampAnimState.Forage:
                        showBasket = true;
                        float gather = Mathf.Max(0f, Mathf.Sin(_workTimer * 1.4f + _idleSeed));
                        spineX += gather * 30f * idleWeight;
                        lKnee += gather * 26f * idleWeight;
                        rKnee += gather * 20f * idleWeight;
                        pelvisY -= gather * 0.14f * idleWeight;
                        rArmX = Mathf.Lerp(rArmX, -42f * gather - 10f, idleWeight);
                        lArmX = Mathf.Lerp(lArmX, -24f, idleWeight);
                        lForeX = Mathf.Lerp(lForeX, -45f, idleWeight);
                        break;

                    case CampAnimState.TendFire:
                        float warm = Mathf.Sin(_workTimer * 2.6f + _idleSeed) * 6f;
                        spineX += 14f * idleWeight;
                        lArmX = Mathf.Lerp(lArmX, -48f + warm, idleWeight);
                        rArmX = Mathf.Lerp(rArmX, -48f - warm, idleWeight);
                        lForeX = Mathf.Lerp(lForeX, -26f, idleWeight);
                        rForeX = Mathf.Lerp(rForeX, -26f, idleWeight);
                        headX = 12f * idleWeight;
                        break;

                    case CampAnimState.Scout:
                        headY = Mathf.Sin(_workTimer * 0.9f + _idleSeed) * 34f * idleWeight;
                        rArmX = Mathf.Lerp(rArmX, -98f, idleWeight);
                        rForeX = Mathf.Lerp(rForeX, -62f, idleWeight);
                        break;

                    case CampAnimState.Rest:
                    case CampAnimState.SickRest:
                        spineX += 8f * idleWeight;
                        headX = 14f * idleWeight;
                        lArmX = Mathf.Lerp(lArmX, -18f, idleWeight);
                        rArmX = Mathf.Lerp(rArmX, -18f, idleWeight);
                        break;
                }
            }

            _axeProp.SetActive(showAxe);
            _basketProp.SetActive(showBasket);

            _pelvis.localPosition = new Vector3(0f, pelvisY, 0f);
            _pelvis.localRotation = Quaternion.Euler(0f, 0f, gait.PelvisRollDeg);
            _spine.localRotation = Quaternion.Euler(spineX, spineY + shiver, 0f);
            _head.localRotation = Quaternion.Euler(headX, headY, 0f);

            _leftThigh.localRotation = Quaternion.Euler(lThigh, 0f, 0f);
            _rightThigh.localRotation = Quaternion.Euler(rThigh, 0f, 0f);
            _leftShin.localRotation = Quaternion.Euler(lKnee, 0f, 0f);
            _rightShin.localRotation = Quaternion.Euler(rKnee, 0f, 0f);

            _leftArm.localRotation = Quaternion.Euler(lArmX, 0f, 5f);
            _rightArm.localRotation = Quaternion.Euler(rArmX, 0f, -5f);
            _leftForeArm.localRotation = Quaternion.Euler(lForeX, 0f, 0f);
            _rightForeArm.localRotation = Quaternion.Euler(rForeX, 0f, 0f);
        }

        void BuildHumanoidModelRig(GameObject modelPrefab, Camp3DAssets assets, float heightScale)
        {
            _useModelRig = true;
            var model = Instantiate(modelPrefab, transform);
            model.name = "ModelRoot";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;

            // Ensure all skinned meshes cast/receive shadows cleanly
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                r.receiveShadows = true;
            }

            var anim = model.GetComponent<Animator>();
            if (anim == null) anim = model.AddComponent<Animator>();
            anim.runtimeAnimatorController = assets.SurvivorAnimatorController;
            anim.applyRootMotion = true;
            var relay = model.GetComponent<AnimatorRootMotionRelay>();
            if (relay == null) relay = model.AddComponent<AnimatorRootMotionRelay>();
            relay.Owner = this;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            ExternalAnimator = anim;

            // Measure actual head height from Humanoid avatar so name tags sit accurately
            Transform headBone = anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.Head) : null;
            if (headBone != null)
            {
                float measured = headBone.position.y - transform.position.y + 0.22f;
                if (measured > 0.8f && measured < 2.4f) _headHeight = measured;
            }

            // Attach job props directly to humanoid hand bones (fall back to root if unmapped)
            Transform rightHand = anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.RightHand) : null;
            Transform leftHand = anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.LeftHand) : null;

            _axeProp = new GameObject("AxeProp");
            _axeProp.transform.SetParent(rightHand != null ? rightHand : model.transform, false);
            _axeProp.transform.localPosition = rightHand != null ? new Vector3(0.02f, 0.06f, 0.04f) : new Vector3(0.3f, 1.0f, 0.2f);
            _axeProp.transform.localRotation = Quaternion.Euler(0f, 0f, 82f);
            MakePart(PrimitiveType.Cube, "Handle", _axeProp.transform, new Vector3(0f, 0.30f, 0f), Vector3.zero, new Vector3(0.038f, 0.72f, 0.038f), assets.CabinPlanks);
            MakePart(PrimitiveType.Cube, "Blade", _axeProp.transform, new Vector3(0f, 0.60f, 0.07f), Vector3.zero, new Vector3(0.035f, 0.14f, 0.21f), assets.MetalTool);
            _axeProp.SetActive(false);

            _basketProp = new GameObject("BasketProp");
            _basketProp.transform.SetParent(leftHand != null ? leftHand : model.transform, false);
            _basketProp.transform.localPosition = leftHand != null ? new Vector3(0f, 0.12f, 0.04f) : new Vector3(-0.3f, 0.9f, 0.2f);
            MakePart(PrimitiveType.Cylinder, "BasketBody", _basketProp.transform, Vector3.zero, Vector3.zero, new Vector3(0.24f, 0.14f, 0.22f), assets.CabinPlanks);
            _basketProp.SetActive(false);
        }

        void UpdateModelProps()
        {
            bool showAxe = CurrentAnimState == CampAnimState.Chop;
            bool showBasket = CurrentAnimState == CampAnimState.Forage;
            if (_axeProp != null && _axeProp.activeSelf != showAxe) _axeProp.SetActive(showAxe);
            if (_basketProp != null && _basketProp.activeSelf != showBasket) _basketProp.SetActive(showBasket);
        }

        void BuildPrimitiveFallbackRig(MapPerson person, Camp3DAssets assets, Color coatColor, float heightScale, float widthScale)
        {
            _useModelRig = false;
            var coatMat = new Material(assets.FabricBase);
            coatMat.SetColor("_BaseColor", ResolveCoatColor(person.Character, coatColor));
            var pantsMat = new Material(assets.FabricBase);
            pantsMat.SetColor("_BaseColor", new Color(0.18f, 0.20f, 0.24f));
            var hatMat = new Material(assets.FabricBase);
            hatMat.SetColor("_BaseColor", ResolveHatColor(person.Character));
            var scarfMat = new Material(assets.FabricBase);
            scarfMat.SetColor("_BaseColor", ResolveScarfColor(person.Character));

            _pelvisBaseY = 0.92f * heightScale;
            _pelvis = MakeJoint("Pelvis", transform, new Vector3(0f, _pelvisBaseY, 0f));
            _spine = MakeJoint("Spine", _pelvis, new Vector3(0f, 0.06f * heightScale, 0f));
            MakePart(PrimitiveType.Capsule, "TorsoCoat", _spine, new Vector3(0f, 0.24f * heightScale, 0f), Vector3.zero, new Vector3(0.40f * widthScale * heightScale, 0.30f * heightScale, 0.27f * heightScale), coatMat);
            MakePart(PrimitiveType.Cylinder, "Scarf", _spine, new Vector3(0f, 0.48f * heightScale, 0f), Vector3.zero, new Vector3(0.26f * heightScale, 0.07f * heightScale, 0.26f * heightScale), scarfMat);
            _head = MakeJoint("Head", _spine, new Vector3(0f, 0.56f * heightScale, 0f));
            MakePart(PrimitiveType.Sphere, "HeadMesh", _head, new Vector3(0f, 0.11f * heightScale, 0f), Vector3.zero, new Vector3(0.23f * heightScale, 0.26f * heightScale, 0.24f * heightScale), assets.SkinBase);
            MakePart(PrimitiveType.Sphere, "WinterHat", _head, new Vector3(0f, 0.18f * heightScale, -0.01f * heightScale), Vector3.zero, new Vector3(0.25f * heightScale, 0.18f * heightScale, 0.26f * heightScale), hatMat);

            float shoulderX = 0.24f * widthScale * heightScale;
            float shoulderY = 0.44f * heightScale;
            _leftArm = MakeJoint("LeftArm", _spine, new Vector3(-shoulderX, shoulderY, 0f));
            MakePart(PrimitiveType.Capsule, "LUpperArm", _leftArm, new Vector3(0f, -0.15f * heightScale, 0f), Vector3.zero, new Vector3(0.12f * heightScale, 0.16f * heightScale, 0.12f * heightScale), coatMat);
            _leftForeArm = MakeJoint("LeftForeArm", _leftArm, new Vector3(0f, -0.30f * heightScale, 0f));
            MakePart(PrimitiveType.Capsule, "LForeArm", _leftForeArm, new Vector3(0f, -0.13f * heightScale, 0f), Vector3.zero, new Vector3(0.105f * heightScale, 0.14f * heightScale, 0.105f * heightScale), coatMat);
            _rightArm = MakeJoint("RightArm", _spine, new Vector3(shoulderX, shoulderY, 0f));
            MakePart(PrimitiveType.Capsule, "RUpperArm", _rightArm, new Vector3(0f, -0.15f * heightScale, 0f), Vector3.zero, new Vector3(0.12f * heightScale, 0.16f * heightScale, 0.12f * heightScale), coatMat);
            _rightForeArm = MakeJoint("RightForeArm", _rightArm, new Vector3(0f, -0.30f * heightScale, 0f));
            MakePart(PrimitiveType.Capsule, "RForeArm", _rightForeArm, new Vector3(0f, -0.13f * heightScale, 0f), Vector3.zero, new Vector3(0.105f * heightScale, 0.14f * heightScale, 0.105f * heightScale), coatMat);

            _axeProp = new GameObject("AxeProp");
            _axeProp.transform.SetParent(_rightForeArm, false);
            _axeProp.transform.localPosition = new Vector3(0f, -0.28f * heightScale, 0.12f * heightScale);
            _axeProp.transform.localRotation = Quaternion.Euler(75f, 0f, 0f);
            MakePart(PrimitiveType.Cube, "Handle", _axeProp.transform, new Vector3(0f, 0.25f, 0f), Vector3.zero, new Vector3(0.045f, 0.68f, 0.045f), assets.CabinPlanks);
            MakePart(PrimitiveType.Cube, "Blade", _axeProp.transform, new Vector3(0f, 0.54f, 0.07f), Vector3.zero, new Vector3(0.04f, 0.14f, 0.20f), assets.MetalTool);
            _axeProp.SetActive(false);

            _basketProp = new GameObject("BasketProp");
            _basketProp.transform.SetParent(_leftForeArm, false);
            _basketProp.transform.localPosition = new Vector3(0f, -0.32f * heightScale, 0.08f * heightScale);
            MakePart(PrimitiveType.Cylinder, "BasketBody", _basketProp.transform, Vector3.zero, Vector3.zero, new Vector3(0.28f, 0.16f, 0.24f), assets.CabinPlanks);
            _basketProp.SetActive(false);

            float hipX = 0.11f * widthScale * heightScale;
            _leftThigh = MakeJoint("LeftThigh", _pelvis, new Vector3(-hipX, -0.02f * heightScale, 0f));
            MakePart(PrimitiveType.Capsule, "LThigh", _leftThigh, new Vector3(0f, -0.22f * heightScale, 0f), Vector3.zero, new Vector3(0.145f * heightScale, 0.22f * heightScale, 0.145f * heightScale), pantsMat);
            _leftShin = MakeJoint("LeftShin", _leftThigh, new Vector3(0f, -0.44f * heightScale, 0f));
            MakePart(PrimitiveType.Capsule, "LShin", _leftShin, new Vector3(0f, -0.20f * heightScale, 0f), Vector3.zero, new Vector3(0.12f * heightScale, 0.20f * heightScale, 0.12f * heightScale), pantsMat);
            _rightThigh = MakeJoint("RightThigh", _pelvis, new Vector3(hipX, -0.02f * heightScale, 0f));
            MakePart(PrimitiveType.Capsule, "RThigh", _rightThigh, new Vector3(0f, -0.22f * heightScale, 0f), Vector3.zero, new Vector3(0.145f * heightScale, 0.22f * heightScale, 0.145f * heightScale), pantsMat);
            _rightShin = MakeJoint("RightShin", _rightThigh, new Vector3(0f, -0.44f * heightScale, 0f));
            MakePart(PrimitiveType.Capsule, "RShin", _rightShin, new Vector3(0f, -0.20f * heightScale, 0f), Vector3.zero, new Vector3(0.12f * heightScale, 0.20f * heightScale, 0.12f * heightScale), pantsMat);
        }

        void FacePointImmediate(Vector3 target)
        {
            Vector3 dir = target - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
            }
        }

        static Transform MakeJoint(string name, Transform parent, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go.transform;
        }

        static void MakePart(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 euler, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            var r = go.GetComponent<Renderer>();
            if (r != null && mat != null)
            {
                r.sharedMaterial = mat;
                r.receiveShadows = true;
            }
        }

        float MatchedWalkSpeed(bool injured, bool cold)
        {
            // Mixamo root speed, scaled by this character's height so Milo's shorter legs stay planted.
            float speed = (injured ? Camp3DMovement.InjuredWalkClipNaturalSpeedMps : Camp3DMovement.WalkClipNaturalSpeedMps) * _heightScale;
            if (!injured && cold) speed *= 0.92f;
            return speed;
        }

        bool _walkingTurn;
        bool _brakingForReversal;
        float _reversalBrakeElapsed;
        float _reversalSignedAngle;
        const float ReversalBrakeSeconds = 0.30f;
        bool _endedWalkingTurn;
        const float WalkingTurnEnterCrossFadeSeconds = 0.10f;
        const float WalkingTurnEnterCrossFadePoorMatchSeconds = 0.18f;
        const float WalkingTurnExitCrossFadeSeconds = 0.24f;
        string _turnState;
        bool _holdTurningUntilExitBlend;
        float _exitBlendHold;
        bool _redirectPending;
        bool _redirectWasWalking;

        void BeginTurnClip(float signedAngleDeg, bool reversal, bool walking)
        {
            string state = Camp3DMovement.SelectTurnClipState(reversal ? 180f : 90f, signedAngleDeg, walking);
            _turning = true;
            _turnState = state;
            _walkingTurn = Camp3DMovement.IsWalkingTurnState(state);
            _turnTimer = Camp3DMovement.TurnClipDurationSeconds(state);
            _holdTurningUntilExitBlend = false;
            ExternalAnimator.SetBool("Turning", true);
            // Walking Turn 180 spends its first ~0.18 s stepping forward before the yaw starts.
            // Start past that prelude only when the clip's feet there match the current walk phase;
            // otherwise start at the entry whose feet match, so the feet do not snap.
            if (_walkingTurn)
            {
                float phase = CurrentLocomotionPhase();
                float startOffset = Camp3DMovement.WalkingTurnEntryOffsetSeconds(state, phase);
                float mismatch = Camp3DMovement.WalkingTurnEntryPhaseError(state, phase, startOffset);
                float blend = mismatch > 0.12f ? WalkingTurnEnterCrossFadePoorMatchSeconds : WalkingTurnEnterCrossFadeSeconds;
                _turnTimer = Mathf.Max(0.2f, _turnTimer - startOffset);
                ExternalAnimator.CrossFadeInFixedTime(state, blend, 0, startOffset);
            }
            else
            {
                // Standing 180 starts from a stopped pose. A short fade snapped the feet.
                float fade = reversal ? 0.22f : 0.08f;
                ExternalAnimator.CrossFadeInFixedTime(state, fade, 0);
            }
        }

        float CurrentLocomotionPhase()
        {
            if (ExternalAnimator == null) return 0f;
            AnimatorStateInfo info = ExternalAnimator.IsInTransition(0)
                ? ExternalAnimator.GetNextAnimatorStateInfo(0)
                : ExternalAnimator.GetCurrentAnimatorStateInfo(0);
            float n = info.normalizedTime;
            return n - Mathf.Floor(n);
        }

        void EndTurnClip()
        {
            _endedWalkingTurn = _walkingTurn;
            _turning = false;
            _walkingTurn = false;
            _turnCooldown = 0.25f;
            if (_agent != null && _agent.isOnNavMesh)
            {
                _agent.nextPosition = transform.position;
                _agent.speed = MatchedWalkSpeed(_injured, _cold);
                if (!_pendingMove && _hasTarget) _agent.SetDestination(_targetPos);
            }
            if (ExternalAnimator == null) return;
            string loco = _injured ? "LocomotionInjured" : "Locomotion";
            if (_endedWalkingTurn)
            {
                // Resume the walk near the foot phase the turn finishes on, and blend longer so the feet do not pop.
                // Leave Turning set until that blend ends. Clearing it now lets an any-state
                // transition restart Locomotion at time 0 and pop the feet.
                float exitOffset = Camp3DMovement.WalkingTurnExitLocomotionOffsetSeconds(_turnState);
                ExternalAnimator.CrossFadeInFixedTime(loco, WalkingTurnExitCrossFadeSeconds, 0, exitOffset);
                _holdTurningUntilExitBlend = true;
                _exitBlendHold = WalkingTurnExitCrossFadeSeconds + 0.05f;
            }
            else
            {
                ExternalAnimator.SetBool("Turning", false);
                float fade = (_turnState == "TurnLeft180" || _turnState == "TurnRight180") ? 0.22f : 0.12f;
                ExternalAnimator.CrossFadeInFixedTime(loco, fade, 0);
            }
            _endedWalkingTurn = false;
        }

        static float ResolveHeightScale(CharacterKind kind, bool isChild)
        {
            if (isChild || kind == CharacterKind.Milo) return 0.74f;
            if (kind == CharacterKind.David || kind == CharacterKind.Elias) return 1.04f;
            return 0.96f;
        }

        static Color ResolveCoatColor(CharacterKind kind, Color fallback)
        {
            switch (kind)
            {
                case CharacterKind.David: return new Color(0.62f, 0.34f, 0.16f); // weathered rust/amber parka
                case CharacterKind.Clara: return new Color(0.20f, 0.32f, 0.48f); // deep slate-navy winter coat
                case CharacterKind.Milo: return new Color(0.24f, 0.44f, 0.26f);  // forest-green child parka
                case CharacterKind.Elias: return new Color(0.32f, 0.36f, 0.24f); // olive ranger coat
                case CharacterKind.Nora: return new Color(0.48f, 0.20f, 0.22f);  // burgundy wool coat
                default: return fallback * 0.78f;
            }
        }

        static Color ResolveHatColor(CharacterKind kind)
        {
            switch (kind)
            {
                case CharacterKind.David: return new Color(0.22f, 0.20f, 0.18f);
                case CharacterKind.Clara: return new Color(0.16f, 0.24f, 0.36f);
                case CharacterKind.Milo: return new Color(0.68f, 0.30f, 0.16f);
                case CharacterKind.Elias: return new Color(0.28f, 0.22f, 0.16f);
                case CharacterKind.Nora: return new Color(0.24f, 0.22f, 0.26f);
                default: return new Color(0.25f, 0.25f, 0.28f);
            }
        }

        static Color ResolveScarfColor(CharacterKind kind)
        {
            switch (kind)
            {
                case CharacterKind.Clara: return new Color(0.76f, 0.70f, 0.58f);
                case CharacterKind.Milo: return new Color(0.80f, 0.64f, 0.26f);
                default: return new Color(0.36f, 0.32f, 0.28f);
            }
        }

        internal void HandleAnimatorMove(Vector3 deltaPos, Quaternion deltaRot)
        {
            if (!_useModelRig || _agent == null || !_agent.isOnNavMesh) return;
            deltaPos.y = 0f;
            _lastRootDelta = deltaPos.magnitude;

            if (_redirectPending && !_turning)
            {
                // Hold position while the redirected path is calculated.
                _agent.nextPosition = transform.position;
                return;
            }

            if (_turning)
            {
                transform.rotation = transform.rotation * deltaRot;
                // Walking Turn 180 carries the body forward through the steps. Standing turns stay planted.
                bool enteringTurn = ExternalAnimator != null && ExternalAnimator.IsInTransition(0)
                    && !ExternalAnimator.GetCurrentAnimatorStateInfo(0).IsName("WalkTurnLeft180")
                    && !ExternalAnimator.GetCurrentAnimatorStateInfo(0).IsName("WalkTurnRight180");
                // While the walk is still blending out, its forward root motion would carry the body
                // ahead before the turn clip owns the pose.
                // A walking turn that starts at the clip's forward prelude can report one
                // oversized root delta (about 14 cm) and lurch the body ahead of the feet.
                const float WalkingTurnMaxRootStep = 0.075f;
                if (_walkingTurn && deltaPos.magnitude > WalkingTurnMaxRootStep)
                    deltaPos = deltaPos.normalized * WalkingTurnMaxRootStep;
                if (_walkingTurn && !enteringTurn && deltaPos.sqrMagnitude > 1e-8f)
                {
                    Vector3 candidate = transform.position + deltaPos;
                    candidate.y = _agent.nextPosition.y;
                    if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 0.6f, NavMesh.AllAreas))
                    {
                        candidate.x = hit.position.x;
                        candidate.z = hit.position.z;
                    }
                    transform.position = candidate;
                }
                _agent.nextPosition = transform.position;
                return;
            }

            bool inLocomotion = ExternalAnimator != null
                && !ExternalAnimator.IsInTransition(0)
                && (ExternalAnimator.GetCurrentAnimatorStateInfo(0).IsName("Locomotion")
                    || ExternalAnimator.GetCurrentAnimatorStateInfo(0).IsName("LocomotionInjured"));

            // Only translate during full-stride locomotion; keep work poses, crossfades, and idle ramp-up anchored
            float locSpeed = ExternalAnimator != null ? ExternalAnimator.GetFloat("Speed") : 0f;
            // Root motion drives translation at the clip's own speed (no 0.915 scale, which made the body lag the feet).
            // Turn-in-place steps animate the legs but do not translate.
            if (_brakingForReversal)
            {
                float u = Mathf.Clamp01(_reversalBrakeElapsed / ReversalBrakeSeconds);
                deltaPos *= (1f - u);
            }
            bool brakeMoving = _brakingForReversal && deltaPos.sqrMagnitude > 1e-8f;
            if (((_activelyNavigating && IsWalking && inLocomotion && locSpeed >= 0.75f) || brakeMoving) && deltaPos.sqrMagnitude > 1e-8f)
            {
                Vector3 candidate = transform.position + deltaPos;
                candidate.y = _agent.nextPosition.y;
                if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 0.6f, NavMesh.AllAreas))
                {
                    candidate.x = hit.position.x;
                    candidate.z = hit.position.z;
                }
                transform.position = candidate;
            }

            // Lock NavMeshAgent position cleanly to exact Root Motion position (zero artificial pull/slide)
            _agent.nextPosition = transform.position;
        }
    }

    /// <summary>Relays Unity OnAnimatorMove from ModelRoot child Animator to SurvivorAvatar3D.</summary>
    public sealed class AnimatorRootMotionRelay : MonoBehaviour
    {
        public SurvivorAvatar3D Owner;
        Animator _anim;

        void Awake()
        {
            _anim = GetComponent<Animator>();
        }

        void OnAnimatorMove()
        {
            if (Owner != null && _anim != null)
            {
                Owner.HandleAnimatorMove(_anim.deltaPosition, _anim.deltaRotation);
            }
        }
    }
}
