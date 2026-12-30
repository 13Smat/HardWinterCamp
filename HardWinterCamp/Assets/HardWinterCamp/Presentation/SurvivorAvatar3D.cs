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
        float _moveDelayTimer;
        float _stridePhase;
        float _walkBlend;
        float _workTimer;
        float _idleSeed;
        Vector3 _lastPos;
        bool _isChild;
        bool _injured;
        bool _cold;
        MapPose _pose;
        float _pelvisBaseY;
        float _headHeight;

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
            float widthScale = person.Character == CharacterKind.David || person.Character == CharacterKind.Elias ? 1.08f : (person.IsChild ? 0.88f : 0.96f);
            _headHeight = 1.74f * heightScale;

            // Tinted PBR fabric material for this character's coat
            var coatMat = new Material(assets.FabricBase);
            coatMat.SetColor("_BaseColor", ResolveCoatColor(person.Character, coatColor));

            var pantsMat = new Material(assets.FabricBase);
            pantsMat.SetColor("_BaseColor", new Color(0.18f, 0.20f, 0.24f));

            var hatMat = new Material(assets.FabricBase);
            hatMat.SetColor("_BaseColor", ResolveHatColor(person.Character));

            var scarfMat = new Material(assets.FabricBase);
            scarfMat.SetColor("_BaseColor", ResolveScarfColor(person.Character));

            // Build hierarchical articulated rig
            _pelvisBaseY = 0.92f * heightScale;
            _pelvis = MakeJoint("Pelvis", transform, new Vector3(0f, _pelvisBaseY, 0f));

            // Spine & winter parka torso
            _spine = MakeJoint("Spine", _pelvis, new Vector3(0f, 0.06f * heightScale, 0f));
            MakePart(PrimitiveType.Capsule, "TorsoCoat", _spine,
                new Vector3(0f, 0.24f * heightScale, 0f), Vector3.zero,
                new Vector3(0.40f * widthScale * heightScale, 0.30f * heightScale, 0.27f * heightScale), coatMat);
            // Parka lower hem / skirt
            MakePart(PrimitiveType.Cylinder, "CoatHem", _spine,
                new Vector3(0f, 0.02f * heightScale, 0f), Vector3.zero,
                new Vector3(0.41f * widthScale * heightScale, 0.14f * heightScale, 0.28f * heightScale), coatMat);
            // Scarf / fur collar
            MakePart(PrimitiveType.Cylinder, "Scarf", _spine,
                new Vector3(0f, 0.48f * heightScale, 0f), Vector3.zero,
                new Vector3(0.26f * heightScale, 0.07f * heightScale, 0.26f * heightScale), scarfMat);

            // Backpack for Elias / scouts
            if (person.Character == CharacterKind.Elias || person.Character == CharacterKind.David)
            {
                MakePart(PrimitiveType.Cube, "Pack", _spine,
                    new Vector3(0f, 0.26f * heightScale, -0.18f * heightScale), Vector3.zero,
                    new Vector3(0.28f * heightScale, 0.36f * heightScale, 0.15f * heightScale), assets.DarkLeather);
            }

            // Head + winter hat
            _head = MakeJoint("Head", _spine, new Vector3(0f, 0.56f * heightScale, 0f));
            MakePart(PrimitiveType.Sphere, "HeadMesh", _head,
                new Vector3(0f, 0.11f * heightScale, 0f), Vector3.zero,
                new Vector3(0.23f * heightScale, 0.26f * heightScale, 0.24f * heightScale), assets.SkinBase);
            // Knit beanie / winter cap
            MakePart(PrimitiveType.Sphere, "WinterHat", _head,
                new Vector3(0f, 0.18f * heightScale, -0.01f * heightScale), Vector3.zero,
                new Vector3(0.25f * heightScale, 0.18f * heightScale, 0.26f * heightScale), hatMat);
            MakePart(PrimitiveType.Cylinder, "HatRim", _head,
                new Vector3(0f, 0.15f * heightScale, 0f), Vector3.zero,
                new Vector3(0.26f * heightScale, 0.035f * heightScale, 0.26f * heightScale), hatMat);

            // Arms (UpperArm -> ForeArm -> Mitten)
            float shoulderX = 0.24f * widthScale * heightScale;
            float shoulderY = 0.44f * heightScale;
            _leftArm = MakeJoint("LeftArm", _spine, new Vector3(-shoulderX, shoulderY, 0f));
            MakePart(PrimitiveType.Capsule, "LUpperArm", _leftArm,
                new Vector3(0f, -0.15f * heightScale, 0f), Vector3.zero,
                new Vector3(0.12f * heightScale, 0.16f * heightScale, 0.12f * heightScale), coatMat);
            _leftForeArm = MakeJoint("LeftForeArm", _leftArm, new Vector3(0f, -0.30f * heightScale, 0f));
            MakePart(PrimitiveType.Capsule, "LForeArm", _leftForeArm,
                new Vector3(0f, -0.13f * heightScale, 0f), Vector3.zero,
                new Vector3(0.105f * heightScale, 0.14f * heightScale, 0.105f * heightScale), coatMat);
            MakePart(PrimitiveType.Sphere, "LMitten", _leftForeArm,
                new Vector3(0f, -0.27f * heightScale, 0f), Vector3.zero,
                new Vector3(0.09f * heightScale, 0.10f * heightScale, 0.11f * heightScale), assets.DarkLeather);

            _rightArm = MakeJoint("RightArm", _spine, new Vector3(shoulderX, shoulderY, 0f));
            MakePart(PrimitiveType.Capsule, "RUpperArm", _rightArm,
                new Vector3(0f, -0.15f * heightScale, 0f), Vector3.zero,
                new Vector3(0.12f * heightScale, 0.16f * heightScale, 0.12f * heightScale), coatMat);
            _rightForeArm = MakeJoint("RightForeArm", _rightArm, new Vector3(0f, -0.30f * heightScale, 0f));
            MakePart(PrimitiveType.Capsule, "RForeArm", _rightForeArm,
                new Vector3(0f, -0.13f * heightScale, 0f), Vector3.zero,
                new Vector3(0.105f * heightScale, 0.14f * heightScale, 0.105f * heightScale), coatMat);
            MakePart(PrimitiveType.Sphere, "RMitten", _rightForeArm,
                new Vector3(0f, -0.27f * heightScale, 0f), Vector3.zero,
                new Vector3(0.09f * heightScale, 0.10f * heightScale, 0.11f * heightScale), assets.DarkLeather);

            // Job props (axe in right hand, basket in left hand)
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

            // Legs (Thigh -> Shin -> Winter Boot)
            float hipX = 0.11f * widthScale * heightScale;
            _leftThigh = MakeJoint("LeftThigh", _pelvis, new Vector3(-hipX, -0.02f * heightScale, 0f));
            MakePart(PrimitiveType.Capsule, "LThigh", _leftThigh,
                new Vector3(0f, -0.22f * heightScale, 0f), Vector3.zero,
                new Vector3(0.145f * heightScale, 0.22f * heightScale, 0.145f * heightScale), pantsMat);
            _leftShin = MakeJoint("LeftShin", _leftThigh, new Vector3(0f, -0.44f * heightScale, 0f));
            MakePart(PrimitiveType.Capsule, "LShin", _leftShin,
                new Vector3(0f, -0.20f * heightScale, 0f), Vector3.zero,
                new Vector3(0.12f * heightScale, 0.20f * heightScale, 0.12f * heightScale), pantsMat);
            MakePart(PrimitiveType.Cube, "LBoot", _leftShin,
                new Vector3(0f, -0.41f * heightScale, 0.05f * heightScale), Vector3.zero,
                new Vector3(0.13f * heightScale, 0.11f * heightScale, 0.24f * heightScale), assets.DarkLeather);

            _rightThigh = MakeJoint("RightThigh", _pelvis, new Vector3(hipX, -0.02f * heightScale, 0f));
            MakePart(PrimitiveType.Capsule, "RThigh", _rightThigh,
                new Vector3(0f, -0.22f * heightScale, 0f), Vector3.zero,
                new Vector3(0.145f * heightScale, 0.22f * heightScale, 0.145f * heightScale), pantsMat);
            _rightShin = MakeJoint("RightShin", _rightThigh, new Vector3(0f, -0.44f * heightScale, 0f));
            MakePart(PrimitiveType.Capsule, "RShin", _rightShin,
                new Vector3(0f, -0.20f * heightScale, 0f), Vector3.zero,
                new Vector3(0.12f * heightScale, 0.20f * heightScale, 0.12f * heightScale), pantsMat);
            MakePart(PrimitiveType.Cube, "RBoot", _rightShin,
                new Vector3(0f, -0.41f * heightScale, 0.05f * heightScale), Vector3.zero,
                new Vector3(0.13f * heightScale, 0.11f * heightScale, 0.24f * heightScale), assets.DarkLeather);

            // Configure NavMeshAgent for natural pathing around buildings & firepit
            _agent = gameObject.AddComponent<NavMeshAgent>();
            _agent.radius = 0.36f;
            _agent.height = _headHeight;
            _agent.speed = Camp3DMovement.WalkSpeedMps(_isChild, false, false);
            _agent.angularSpeed = 0f; // manual smooth Slerp turning
            _agent.acceleration = 6.0f;
            _agent.stoppingDistance = 0.22f;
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
            _agent.speed = Camp3DMovement.WalkSpeedMps(_isChild, _injured, _cold);

            if (snapImmediate || !_hasTarget)
            {
                _targetPos = desired;
                _hasTarget = true;
                _pendingMove = false;
                if (snapImmediate)
                {
                    _agent.Warp(desired);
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
                        _agent.SetDestination(_targetPos);
                    }
                }
            }

            // Compute actual horizontal displacement for zero-foot-sliding gait
            Vector3 curPos = transform.position;
            Vector3 delta = curPos - _lastPos;
            delta.y = 0f;
            float distMoved = delta.magnitude;
            float speedMps = distMoved / dt;
            _lastPos = curPos;

            bool navMoving = _pendingMove || (_agent.isOnNavMesh && (_agent.pathPending || _agent.remainingDistance > _agent.stoppingDistance + 0.08f));
            IsWalking = navMoving || speedMps > Camp3DMovement.WalkThresholdMps;

            // Smooth turning: face velocity while walking, face job landmark when arrived
            if (speedMps > 0.12f && delta.sqrMagnitude > 1e-5f)
            {
                Quaternion look = Quaternion.LookRotation(delta.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, look, 1f - Mathf.Exp(-9f * dt));
            }
            else if (!navMoving)
            {
                Vector3 toFace = _faceTarget - curPos;
                toFace.y = 0f;
                if (toFace.sqrMagnitude > 0.04f)
                {
                    Quaternion look = Quaternion.LookRotation(toFace.normalized, Vector3.up);
                    transform.rotation = Quaternion.Slerp(transform.rotation, look, 1f - Mathf.Exp(-6f * dt));
                }
            }

            // Speed-matched stride phase & smooth walk blend
            float targetBlend = Mathf.Clamp01(speedMps / Mathf.Max(0.4f, _agent.speed));
            _walkBlend = Mathf.Lerp(_walkBlend, targetBlend, 1f - Mathf.Exp(-10f * dt));
            _stridePhase = Camp3DMovement.AdvanceStridePhase(_stridePhase, distMoved, Camp3DMovement.StrideLengthMeters(_isChild));

            CurrentAnimState = Camp3DMovement.MapPoseToAnimState(_pose, speedMps, IsSick, _injured);
            _workTimer += dt;

            // Update optional Mixamo Animator if attached
            if (ExternalAnimator != null)
            {
                ExternalAnimator.SetFloat("Speed", speedMps);
                ExternalAnimator.SetInteger("Pose", (int)CurrentAnimState);
            }

            ApplyRigPose(Time.time + _idleSeed);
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
    }
}
