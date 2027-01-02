using HardWinterCamp.Simulation;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace HardWinterCamp.Presentation
{
    public sealed class Camp3DEnvironment
    {
        public GameObject Root;
        public Light SunLight;
        public Light FireLight;
        public ParticleSystem SnowParticles;
        public ParticleSystem FireFlames;
        public ParticleSystem FireEmbers;
        public NavMeshSurface NavSurface;
        public Renderer[] WindowRenderers;
        public GameObject Smokehouse;
        public GameObject CabinInsulation;
        public GameObject[] WoodpileRows;
        /// <summary>Built structures keyed by BuildingId. Garden holds the winter variant.</summary>
        public readonly System.Collections.Generic.Dictionary<BuildingId, GameObject> Structures = new System.Collections.Generic.Dictionary<BuildingId, GameObject>();
        public GameObject GardenSummer;
    }

    /// <summary>
    /// Builds the semi-realistic 3D winter camp at Ironwood Pass using Poly Haven CC0 PBR materials,
    /// sculpted terrain, pitched timber cabins, procedural spruce cones, soft particles, and NavMesh.
    /// </summary>
    public static class Camp3DEnvironmentBuilder
    {
        static Mesh _spruceConeMesh;
        static Texture2D _softCircleTex;

        public static Camp3DEnvironment Build(Camp3DAssets assets)
        {
            var env = new Camp3DEnvironment();
            var root = new GameObject("Camp3D_Root");
            env.Root = root;

            EnsureProceduralAssets();
            Material softParticleMat = CreateSoftParticleMaterial(assets.ParticleSoft);

            // 1. Sculpted snow terrain mesh (flat clearing in center, gentle drifts and hills outside)
            GameObject ground = BuildTerrainMesh(root.transform, assets.SnowGround);
            var navSurface = ground.AddComponent<NavMeshSurface>();
            navSurface.collectObjects = CollectObjects.Children;
            navSurface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            env.NavSurface = navSurface;

            // 2. Distant mountain ridges framing Ironwood Pass
            BuildDistantMountains(root.transform, assets);

            // 3. Central Firepit at (0, 0, 0)
            BuildFirepit(root.transform, assets, softParticleMat, env);

            // 4. Camp buildings matching CampSceneLayout positions
            var winList = new System.Collections.Generic.List<Renderer>();
            GameObject mainCabin = BuildCabin(root.transform, "MainCabin", new Vector3(-7.4f, 0f, 5.4f), 14f, 5.2f, 4.0f, 2.65f, assets, softParticleMat, winList, true);
            env.CabinInsulation = BuildCabinInsulation(mainCabin.transform, assets);
            BuildCabin(root.transform, "SecondCabin", new Vector3(7.6f, 0f, 5.4f), -12f, 4.6f, 3.6f, 2.45f, assets, softParticleMat, winList, false);
            CampBuildingSite smokeSite = CampBuildingSites.Get(BuildingId.Smokehouse);
            env.Smokehouse = BuildSmokehouse(root.transform, new Vector3(smokeSite.X, 0f, smokeSite.Z), smokeSite.YawDeg, assets, softParticleMat);
            env.Structures[BuildingId.Smokehouse] = env.Smokehouse;
            BuildCampStructures(root.transform, assets, env);
            BuildMedicalTent(root.transform, new Vector3(-10.2f, 0f, -1.8f), 20f, assets, winList);
            BuildLookoutTower(root.transform, new Vector3(0f, 0f, 12.2f), assets);
            env.WoodpileRows = BuildWoodpileAndStump(root.transform, new Vector3(-15.4f, 0f, 1.6f), assets);
            BuildPalisadeAndGate(root.transform, assets, winList);

            env.WindowRenderers = winList.ToArray();

            // 5. Pine forest ring and Poly Haven CC0 boulders
            BuildPineForestAndBoulders(root.transform, assets);

            // 6. Directional sun/moon light
            var sunGo = new GameObject("SunLight");
            sunGo.transform.SetParent(root.transform, false);
            sunGo.transform.rotation = Quaternion.Euler(32f, -38f, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(0.94f, 0.96f, 1.0f);
            sun.intensity = 1.85f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.78f;
            sun.shadowBias = 0.04f;
            sun.shadowNormalBias = 0.35f;
            env.SunLight = sun;

            // 7. Falling snow particle system
            env.SnowParticles = BuildSnowfall(root.transform, softParticleMat);

            // 8. Bake runtime NavMesh over the ground & obstacles
            navSurface.BuildNavMesh();

            return env;
        }

        static void EnsureProceduralAssets()
        {
            if (_spruceConeMesh == null)
            {
                _spruceConeMesh = BuildSpruceConeMesh(14);
            }
            if (_softCircleTex == null)
            {
                _softCircleTex = BuildSoftCircleTexture(64);
            }
        }

        static Material CreateSoftParticleMaterial(Material baseMat)
        {
            var mat = new Material(baseMat);
            mat.SetTexture("_BaseMap", _softCircleTex);
            mat.mainTexture = _softCircleTex;
            return mat;
        }

        static Texture2D BuildSoftCircleTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            float half = (size - 1) * 0.5f;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - r);
                    a = a * a * (3f - 2f * a); // smoothstep radial falloff
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        static Mesh BuildSpruceConeMesh(int segments)
        {
            var mesh = new Mesh { name = "SpruceCone" };
            int vertCount = segments + 2; // apex + ring + bottom center
            var verts = new Vector3[vertCount];
            var uvs = new Vector2[vertCount];
            var tris = new int[segments * 6];

            verts[0] = new Vector3(0f, 1f, 0f); // apex
            uvs[0] = new Vector2(0.5f, 1f);
            verts[segments + 1] = new Vector3(0f, 0f, 0f); // bottom center
            uvs[segments + 1] = new Vector2(0.5f, 0f);

            for (int i = 0; i < segments; i++)
            {
                float a = (i / (float)segments) * Mathf.PI * 2f;
                // Slight organic bough scalloping so trees read as natural evergreens
                float r = 1f + ((i % 2 == 0) ? 0.08f : -0.07f);
                verts[i + 1] = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                uvs[i + 1] = new Vector2(i / (float)segments, 0f);
            }

            int ti = 0;
            for (int i = 0; i < segments; i++)
            {
                int cur = i + 1;
                int next = (i + 1) % segments + 1;
                // Outer cone face (clockwise from outside)
                tris[ti++] = 0; tris[ti++] = next; tris[ti++] = cur;
                // Bottom cap
                tris[ti++] = segments + 1; tris[ti++] = cur; tris[ti++] = next;
            }

            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static GameObject BuildTerrainMesh(Transform parent, Material snowMat)
        {
            const int res = 72;
            const float size = 136f;
            var go = new GameObject("SnowTerrain");
            go.transform.SetParent(parent, false);
            go.isStatic = true;

            var mesh = new Mesh { name = "CampSnowTerrain" };
            var verts = new Vector3[(res + 1) * (res + 1)];
            var uvs = new Vector2[verts.Length];
            var tris = new int[res * res * 6];

            float half = size * 0.5f;
            for (int z = 0; z <= res; z++)
            {
                for (int x = 0; x <= res; x++)
                {
                    int idx = z * (res + 1) + x;
                    float wx = ((float)x / res) * size - half;
                    float wz = ((float)z / res) * size - half;
                    float dist = Mathf.Sqrt(wx * wx + wz * wz);

                    float h = 0f;
                    if (dist > 20f)
                    {
                        float t = Mathf.Clamp01((dist - 20f) / 36f);
                        float ridge = Mathf.PerlinNoise(wx * 0.045f + 13.7f, wz * 0.045f + 9.2f) * 6.5f;
                        float detail = Mathf.PerlinNoise(wx * 0.14f + 4.1f, wz * 0.14f + 2.3f) * 1.1f;
                        float northBias = Mathf.Clamp01((wz - 12f) / 45f) * 7.5f;
                        h = (ridge + detail + northBias) * (t * t);
                    }
                    else if (dist > 14f)
                    {
                        float t = Mathf.Clamp01((dist - 14f) / 6f);
                        h = Mathf.PerlinNoise(wx * 0.18f + 5f, wz * 0.18f + 3f) * 0.16f * t;
                    }

                    verts[idx] = new Vector3(wx, h, wz);
                    uvs[idx] = new Vector2((float)x / res, (float)z / res);
                }
            }

            int ti = 0;
            for (int z = 0; z < res; z++)
            {
                for (int x = 0; x < res; x++)
                {
                    int i0 = z * (res + 1) + x;
                    int i1 = i0 + 1;
                    int i2 = i0 + (res + 1);
                    int i3 = i2 + 1;
                    tris[ti++] = i0; tris[ti++] = i2; tris[ti++] = i1;
                    tris[ti++] = i1; tris[ti++] = i2; tris[ti++] = i3;
                }
            }

            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = snowMat;
            mr.receiveShadows = true;
            var mc = go.AddComponent<MeshCollider>();
            mc.sharedMesh = mesh;

            return go;
        }

        static void BuildDistantMountains(Transform parent, Camp3DAssets assets)
        {
            var group = new GameObject("DistantMountains");
            group.transform.SetParent(parent, false);
            var rng = new System.Random(4211);

            for (int i = 0; i < 24; i++)
            {
                float angle = (i / 24f) * Mathf.PI * 2f + (float)(rng.NextDouble() * 0.16 - 0.08);
                float radius = 64f + (float)rng.NextDouble() * 18f;
                float x = Mathf.Sin(angle) * radius;
                float z = Mathf.Cos(angle) * radius;
                float northBoost = z > 0f ? 1.40f : 0.85f;
                float w = 16f + (float)rng.NextDouble() * 14f;
                float h = (16f + (float)rng.NextDouble() * 16f) * northBoost;

                var peak = CreateCone("Peak_" + i, group.transform,
                    new Vector3(x, -1.5f, z), Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f),
                    new Vector3(w, h, w * 0.9f), assets.Stone);
                peak.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

                var cap = CreateCone("PeakCap_" + i, group.transform,
                    new Vector3(x, h * 0.45f - 1.5f, z), Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f),
                    new Vector3(w * 0.56f, h * 0.56f, w * 0.52f), assets.SnowRoof);
                cap.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        static void BuildFirepit(Transform parent, Camp3DAssets assets, Material softParticleMat, Camp3DEnvironment env)
        {
            var fp = new GameObject("Firepit");
            fp.transform.SetParent(parent, false);
            fp.transform.position = Vector3.zero;

            Material rockMat = assets.GraniteRock != null ? assets.GraniteRock : assets.Stone;
            for (int i = 0; i < 12; i++)
            {
                float a = (i / 12f) * Mathf.PI * 2f;
                float r = 0.92f + (i % 3) * 0.04f;
                Vector3 spos = new Vector3(Mathf.Cos(a) * r, 0.06f, Mathf.Sin(a) * r);
                Quaternion srot = Quaternion.Euler((i * 13f) % 24f - 12f, i * 47f, (i * 19f) % 20f - 10f);
                if (assets.WinterRockPrefab != null)
                {
                    var rock = Object.Instantiate(assets.WinterRockPrefab, fp.transform);
                    rock.name = "FireStone_" + i;
                    rock.transform.localPosition = spos;
                    rock.transform.localRotation = srot;
                    float sx = 0.16f + (i % 3) * 0.03f;
                    float sy = 0.11f + (i % 2) * 0.025f;
                    float sz = 0.15f + ((i + 1) % 3) * 0.03f;
                    rock.transform.localScale = new Vector3(sx, sy, sz);
                    if (rockMat != null)
                    {
                        foreach (var mr in rock.GetComponentsInChildren<Renderer>()) mr.sharedMaterial = rockMat;
                    }
                    foreach (var col in rock.GetComponentsInChildren<Collider>()) Object.Destroy(col);
                }
                else
                {
                    CreatePrimitive(PrimitiveType.Cube, "FireStone_" + i, fp.transform,
                        spos + Vector3.up * 0.06f, srot,
                        new Vector3(0.32f, 0.20f, 0.26f), rockMat, false);
                }
            }

            // Dark charred ash base (replaces flat bright yellow disc)
            CreatePrimitive(PrimitiveType.Cylinder, "AshBed", fp.transform,
                new Vector3(0f, 0.03f, 0f), Quaternion.identity,
                new Vector3(1.48f, 0.05f, 1.48f), assets.DarkLeather, false);

            // Clustered glowing coals & embers in the center
            for (int e = 0; e < 9; e++)
            {
                float ea = e * 1.37f;
                float er = e == 0 ? 0f : (0.16f + (e % 3) * 0.14f);
                float es = 0.14f + (e % 3) * 0.045f;
                CreatePrimitive(PrimitiveType.Cube, "Coal_" + e, fp.transform,
                    new Vector3(Mathf.Cos(ea) * er, 0.07f, Mathf.Sin(ea) * er),
                    Quaternion.Euler(e * 23f, e * 41f, e * 17f),
                    new Vector3(es, 0.07f, es * 0.85f), assets.CharcoalEmbers, false);
            }

            // Crisscrossed charred firewood logs
            for (int i = 0; i < 5; i++)
            {
                float a = i * 36f + 12f;
                CreatePrimitive(PrimitiveType.Cylinder, "Log_" + i, fp.transform,
                    new Vector3(Mathf.Cos(a * Mathf.Deg2Rad) * 0.08f, 0.18f, Mathf.Sin(a * Mathf.Deg2Rad) * 0.08f),
                    Quaternion.Euler(72f + (i % 2) * 5f, a, 0f),
                    new Vector3(0.11f, 0.56f, 0.11f), assets.PineBark, false);
            }

            var obs = fp.AddComponent<NavMeshObstacle>();
            obs.shape = NavMeshObstacleShape.Capsule;
            obs.radius = 1.08f;
            obs.height = 1.6f;
            obs.carving = true;

            var lightGo = new GameObject("FireLight");
            lightGo.transform.SetParent(fp.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 1.35f, 0f);
            var fl = lightGo.AddComponent<Light>();
            fl.type = LightType.Point;
            fl.color = new Color(1.0f, 0.56f, 0.20f);
            fl.intensity = 2.6f;
            fl.range = 20f;
            fl.shadows = LightShadows.Soft;
            fl.shadowStrength = 0.72f;
            env.FireLight = fl;

            env.FireFlames = BuildFireParticles(fp.transform, softParticleMat, false);
            env.FireEmbers = BuildFireParticles(fp.transform, softParticleMat, true);
        }

        static ParticleSystem BuildFireParticles(Transform parent, Material mat, bool embers)
        {
            var go = new GameObject(embers ? "FireEmbers" : "FireFlames");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0.22f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = embers ? new ParticleSystem.MinMaxCurve(1.4f, 2.6f) : new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
            main.startSpeed = embers ? new ParticleSystem.MinMaxCurve(1.1f, 2.0f) : new ParticleSystem.MinMaxCurve(0.85f, 1.45f);
            main.startSize = embers ? new ParticleSystem.MinMaxCurve(0.08f, 0.16f) : new ParticleSystem.MinMaxCurve(0.42f, 0.78f);
            main.startColor = embers ? new Color(1.0f, 0.76f, 0.28f, 0.95f) : new Color(1.0f, 0.52f, 0.14f, 0.88f);
            main.maxParticles = embers ? 40 : 60;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = embers ? 14f : 34f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = embers ? 22f : 10f;
            shape.radius = embers ? 0.35f : 0.28f;

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.9f), new Keyframe(1f, 0.15f)));

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            if (embers)
            {
                grad.SetKeys(
                    new[] { new GradientColorKey(new Color(1f, 0.86f, 0.36f), 0f), new GradientColorKey(new Color(0.95f, 0.28f, 0.06f), 1f) },
                    new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0f, 1f) });
            }
            else
            {
                grad.SetKeys(
                    new[] { new GradientColorKey(new Color(1f, 0.90f, 0.44f), 0f), new GradientColorKey(new Color(0.96f, 0.38f, 0.08f), 0.55f), new GradientColorKey(new Color(0.28f, 0.24f, 0.22f), 1f) },
                    new[] { new GradientAlphaKey(0.92f, 0f), new GradientAlphaKey(0.55f, 0.6f), new GradientAlphaKey(0f, 1f) });
            }
            col.color = grad;

            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
            return ps;
        }

        static GameObject BuildCabin(Transform parent, string name, Vector3 pos, float yawDeg, float w, float d, float wallH, Camp3DAssets assets, Material softParticleMat, System.Collections.Generic.List<Renderer> windows, bool hasChimney)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

            // Stone foundation
            CreatePrimitive(PrimitiveType.Cube, "Foundation", go.transform,
                new Vector3(0f, 0.18f, 0f), Quaternion.identity,
                new Vector3(w + 0.22f, 0.36f, d + 0.22f), assets.Stone, false);

            // Main timber walls
            CreatePrimitive(PrimitiveType.Cube, "Walls", go.transform,
                new Vector3(0f, 0.36f + wallH * 0.5f, 0f), Quaternion.identity,
                new Vector3(w, wallH, d), assets.CabinPlanks, false);

            // Corner log posts
            float cx = w * 0.5f;
            float cz = d * 0.5f;
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    CreatePrimitive(PrimitiveType.Cylinder, "CornerPost", go.transform,
                        new Vector3(sx * cx, 0.36f + wallH * 0.5f, sz * cz), Quaternion.identity,
                        new Vector3(0.24f, wallH * 0.54f, 0.24f), assets.PineBark, false);
                }
            }

            // Properly pitched ^ gable roof (front slopes down toward -Z, back slopes down toward +Z)
            float eaveY = 0.36f + wallH;
            float pitchDeg = 28f;
            float pitchRad = pitchDeg * Mathf.Deg2Rad;
            float halfSpan = d * 0.5f + 0.45f;
            float slopeLen = halfSpan / Mathf.Cos(pitchRad);
            float ridgeHeight = halfSpan * Mathf.Tan(pitchRad);
            float midY = eaveY + ridgeHeight * 0.5f;
            float midZ = halfSpan * 0.5f;

            // Gable end fill under the ridge so there's no hollow triangle gap
            CreatePrimitive(PrimitiveType.Cube, "GableFill", go.transform,
                new Vector3(0f, eaveY + ridgeHeight * 0.36f, 0f), Quaternion.identity,
                new Vector3(w - 0.08f, ridgeHeight * 0.72f, d * 0.52f), assets.CabinPlanks, false);

            // Front slope (-Z): +pitchDeg rotates +Z down, so -pitchDeg tilts front (-Z) downward!
            CreatePrimitive(PrimitiveType.Cube, "RoofFront", go.transform,
                new Vector3(0f, midY, -midZ), Quaternion.Euler(-pitchDeg, 0f, 0f),
                new Vector3(w + 0.90f, 0.18f, slopeLen), assets.DarkTimber, false);
            CreatePrimitive(PrimitiveType.Cube, "RoofBack", go.transform,
                new Vector3(0f, midY, midZ), Quaternion.Euler(pitchDeg, 0f, 0f),
                new Vector3(w + 0.90f, 0.18f, slopeLen), assets.DarkTimber, false);

            // Snow layer resting cleanly on top of each pitched slope
            float snowOffY = 0.14f * Mathf.Cos(pitchRad);
            float snowOffZ = 0.14f * Mathf.Sin(pitchRad);
            CreatePrimitive(PrimitiveType.Cube, "RoofSnowFront", go.transform,
                new Vector3(0f, midY + snowOffY, -midZ - snowOffZ), Quaternion.Euler(-pitchDeg, 0f, 0f),
                new Vector3(w + 0.94f, 0.14f, slopeLen + 0.04f), assets.SnowRoof, false);
            CreatePrimitive(PrimitiveType.Cube, "RoofSnowBack", go.transform,
                new Vector3(0f, midY + snowOffY, midZ + snowOffZ), Quaternion.Euler(pitchDeg, 0f, 0f),
                new Vector3(w + 0.94f, 0.14f, slopeLen + 0.04f), assets.SnowRoof, false);

            // Ridge beam along the peak
            CreatePrimitive(PrimitiveType.Cube, "RidgeBeam", go.transform,
                new Vector3(0f, eaveY + ridgeHeight + 0.04f, 0f), Quaternion.identity,
                new Vector3(w + 0.98f, 0.22f, 0.24f), assets.DarkTimber, false);

            // Front door & porch step
            CreatePrimitive(PrimitiveType.Cube, "Door", go.transform,
                new Vector3(0f, 1.30f, -d * 0.5f - 0.03f), Quaternion.identity,
                new Vector3(1.02f, 1.88f, 0.08f), assets.DarkTimber, false);
            CreatePrimitive(PrimitiveType.Cube, "PorchStep", go.transform,
                new Vector3(0f, 0.14f, -d * 0.5f - 0.48f), Quaternion.identity,
                new Vector3(1.65f, 0.26f, 0.85f), assets.DarkTimber, false);

            // Framed mullioned windows (subdued reflective glass by day, warm glow at night)
            BuildFramedWindow(go.transform, "WindowL", new Vector3(-w * 0.30f, 1.65f, -d * 0.5f - 0.02f), 0.78f, 0.76f, assets, windows);
            BuildFramedWindow(go.transform, "WindowR", new Vector3(w * 0.30f, 1.65f, -d * 0.5f - 0.02f), 0.78f, 0.76f, assets, windows);

            if (hasChimney)
            {
                float chimY = eaveY + ridgeHeight + 0.35f;
                CreatePrimitive(PrimitiveType.Cube, "Chimney", go.transform,
                    new Vector3(w * 0.32f, chimY, d * 0.16f), Quaternion.identity,
                    new Vector3(0.72f, 2.2f, 0.72f), assets.Stone, false);
                BuildChimneySmoke(go.transform, new Vector3(w * 0.32f, chimY + 1.15f, d * 0.16f), softParticleMat);
            }

            var obs = go.AddComponent<NavMeshObstacle>();
            obs.shape = NavMeshObstacleShape.Box;
            obs.center = new Vector3(0f, 1.4f, -0.15f);
            obs.size = new Vector3(w + 0.9f, 2.8f, d + 1.1f);
            obs.carving = true;
            return go;
        }

        static void BuildFramedWindow(Transform parent, string name, Vector3 pos, float w, float h, Camp3DAssets assets, System.Collections.Generic.List<Renderer> windows)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;

            // Recessed glass pane
            var pane = CreatePrimitive(PrimitiveType.Cube, "Glass", root.transform,
                new Vector3(0f, 0f, 0.00f), Quaternion.identity,
                new Vector3(w - 0.10f, h - 0.10f, 0.04f), assets.WarmWindow, false);
            windows.Add(pane.GetComponent<Renderer>());

            // Outer timber frame (top, bottom sill, left, right)
            float ft = 0.065f;
            float fd = 0.09f;
            CreatePrimitive(PrimitiveType.Cube, "FrameTop", root.transform, new Vector3(0f, h * 0.5f - ft * 0.5f, -0.015f), Quaternion.identity, new Vector3(w + 0.04f, ft, fd), assets.DarkTimber, false);
            CreatePrimitive(PrimitiveType.Cube, "FrameSill", root.transform, new Vector3(0f, -h * 0.5f + ft * 0.5f, -0.03f), Quaternion.identity, new Vector3(w + 0.10f, ft * 1.15f, fd + 0.04f), assets.DarkTimber, false);
            CreatePrimitive(PrimitiveType.Cube, "FrameL", root.transform, new Vector3(-w * 0.5f + ft * 0.5f, 0f, -0.015f), Quaternion.identity, new Vector3(ft, h, fd), assets.DarkTimber, false);
            CreatePrimitive(PrimitiveType.Cube, "FrameR", root.transform, new Vector3(w * 0.5f - ft * 0.5f, 0f, -0.015f), Quaternion.identity, new Vector3(ft, h, fd), assets.DarkTimber, false);

            // Cross mullions (4-pane cabin window)
            CreatePrimitive(PrimitiveType.Cube, "MullionV", root.transform, new Vector3(0f, 0f, -0.02f), Quaternion.identity, new Vector3(0.036f, h - ft, 0.055f), assets.DarkTimber, false);
            CreatePrimitive(PrimitiveType.Cube, "MullionH", root.transform, new Vector3(0f, 0.02f, -0.02f), Quaternion.identity, new Vector3(w - ft, 0.036f, 0.055f), assets.DarkTimber, false);
        }

        static void BuildChimneySmoke(Transform parent, Vector3 localPos, Material mat)
        {
            var go = new GameObject("ChimneySmoke");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3.2f, 4.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.55f, 0.95f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.55f, 1.05f);
            main.startColor = new Color(0.84f, 0.87f, 0.92f, 0.24f);
            main.maxParticles = 28;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var em = ps.emission;
            em.rateOverTime = 5f;

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(0.35f, 0.55f);

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(1f, 2.3f)));

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(new Color(0.84f, 0.87f, 0.92f), 0f), new GradientColorKey(new Color(0.90f, 0.92f, 0.95f), 1f) },
                new[] { new GradientAlphaKey(0.24f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
        }

        static GameObject BuildSmokehouse(Transform parent, Vector3 pos, float yawDeg, Camp3DAssets assets, Material softParticleMat)
        {
            var go = new GameObject("Smokehouse");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

            if (assets.SmokehouseModel != null)
            {
                InstantiateBuildingModel(assets.SmokehouseModel, go.transform, assets);
                // The log smokehouse chimney rises from the ridge near the middle of the roof.
                BuildChimneySmoke(go.transform, new Vector3(0.55f, 4.05f, 0.2f), softParticleMat);
                AddFootprintObstacle(go, CampBuildingSites.Get(BuildingId.Smokehouse), 2.8f);
                go.SetActive(false);
                return go;
            }

            CreatePrimitive(PrimitiveType.Cube, "Base", go.transform, new Vector3(0f, 0.16f, 0f), Quaternion.identity, new Vector3(2.8f, 0.32f, 2.6f), assets.Stone, false);
            CreatePrimitive(PrimitiveType.Cube, "Body", go.transform, new Vector3(0f, 1.56f, 0f), Quaternion.identity, new Vector3(2.5f, 2.5f, 2.3f), assets.DarkTimber, false);
            CreatePrimitive(PrimitiveType.Cube, "Roof", go.transform, new Vector3(0f, 3.05f, 0f), Quaternion.Euler(-14f, 0f, 0f), new Vector3(3.0f, 0.16f, 2.85f), assets.DarkTimber, false);
            CreatePrimitive(PrimitiveType.Cube, "RoofSnow", go.transform, new Vector3(0f, 3.16f, 0f), Quaternion.Euler(-14f, 0f, 0f), new Vector3(3.04f, 0.12f, 2.88f), assets.SnowRoof, false);
            CreatePrimitive(PrimitiveType.Cube, "Door", go.transform, new Vector3(-1.26f, 1.15f, 0f), Quaternion.identity, new Vector3(0.08f, 1.75f, 0.92f), assets.CabinPlanks, false);

            BuildChimneySmoke(go.transform, new Vector3(0f, 3.4f, 0f), softParticleMat);

            var obs = go.AddComponent<NavMeshObstacle>();
            obs.shape = NavMeshObstacleShape.Box;
            obs.center = new Vector3(0f, 1.4f, 0f);
            obs.size = new Vector3(3.3f, 2.8f, 3.1f);
            obs.carving = true;
            go.SetActive(false);
            return go;
        }

        static void BuildMedicalTent(Transform parent, Vector3 pos, float yawDeg, Camp3DAssets assets, System.Collections.Generic.List<Renderer> windows)
        {
            var go = new GameObject("MedicalTent");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

            if (assets.MedicalTentPrefab != null)
            {
                var tent = Object.Instantiate(assets.MedicalTentPrefab, go.transform);
                tent.name = "MedicalTentMesh";
                tent.transform.localPosition = Vector3.zero;
                tent.transform.localRotation = Quaternion.identity;
                tent.transform.localScale = Vector3.one;
                foreach (var r in tent.GetComponentsInChildren<Renderer>(true))
                {
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                    r.receiveShadows = true;
                    string n = r.gameObject.name;
                    if (n.Contains("Canvas")) r.sharedMaterial = assets.CanvasTent;
                    else if (n.Contains("Poles")) r.sharedMaterial = assets.DarkTimber;
                    else if (n.Contains("Ropes")) r.sharedMaterial = assets.DarkLeather;
                }
            }
            else
            {
                var warmCanvas = new Material(assets.CanvasTent);
                warmCanvas.SetColor("_BaseColor", new Color(0.78f, 0.72f, 0.62f));
                CreatePrimitive(PrimitiveType.Cube, "LeftSlope", go.transform, new Vector3(-0.78f, 1.18f, 0f), Quaternion.Euler(0f, 0f, -34f), new Vector3(0.10f, 2.65f, 3.6f), warmCanvas, false);
                CreatePrimitive(PrimitiveType.Cube, "RightSlope", go.transform, new Vector3(0.78f, 1.18f, 0f), Quaternion.Euler(0f, 0f, 34f), new Vector3(0.10f, 2.65f, 3.6f), warmCanvas, false);
                CreatePrimitive(PrimitiveType.Cube, "BackWall", go.transform, new Vector3(0f, 1.05f, 1.76f), Quaternion.identity, new Vector3(2.4f, 2.0f, 0.08f), warmCanvas, false);
                CreatePrimitive(PrimitiveType.Cylinder, "RidgePole", go.transform, new Vector3(0f, 2.30f, 0f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.11f, 1.98f, 0.11f), assets.PineBark, false);
                CreatePrimitive(PrimitiveType.Cylinder, "FrontPole", go.transform, new Vector3(0f, 1.18f, -1.85f), Quaternion.identity, new Vector3(0.10f, 1.18f, 0.10f), assets.PineBark, false);
            }

            var lantern = CreatePrimitive(PrimitiveType.Sphere, "TentLantern", go.transform, new Vector3(0f, 1.55f, -0.6f), Quaternion.identity, new Vector3(0.26f, 0.34f, 0.26f), assets.WarmWindow, false);
            windows.Add(lantern.GetComponent<Renderer>());

            var obs = go.AddComponent<NavMeshObstacle>();
            obs.shape = NavMeshObstacleShape.Box;
            obs.center = new Vector3(0f, 1.2f, 0f);
            obs.size = new Vector3(3.1f, 2.4f, 4.1f);
            obs.carving = true;
        }

        static void BuildLookoutTower(Transform parent, Vector3 pos, Camp3DAssets assets)
        {
            var go = new GameObject("LookoutTower");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            float deckY = 4.0f;
            float half = 1.25f;
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    CreatePrimitive(PrimitiveType.Cylinder, "Leg", go.transform,
                        new Vector3(sx * half, deckY * 0.5f, sz * half), Quaternion.identity,
                        new Vector3(0.20f, deckY * 0.5f, 0.20f), assets.PineBark, false);
                    CreatePrimitive(PrimitiveType.Cylinder, "UpperPost", go.transform,
                        new Vector3(sx * half, deckY + 1.15f, sz * half), Quaternion.identity,
                        new Vector3(0.14f, 1.15f, 0.14f), assets.PineBark, false);
                }
            }

            CreatePrimitive(PrimitiveType.Cube, "BraceF", go.transform, new Vector3(0f, 2.0f, -half), Quaternion.Euler(0f, 0f, 38f), new Vector3(3.6f, 0.12f, 0.12f), assets.DarkTimber, false);
            CreatePrimitive(PrimitiveType.Cube, "BraceF2", go.transform, new Vector3(0f, 2.0f, -half), Quaternion.Euler(0f, 0f, -38f), new Vector3(3.6f, 0.12f, 0.12f), assets.DarkTimber, false);

            CreatePrimitive(PrimitiveType.Cube, "Deck", go.transform, new Vector3(0f, deckY, 0f), Quaternion.identity, new Vector3(3.1f, 0.18f, 3.1f), assets.DarkTimber, false);
            CreatePrimitive(PrimitiveType.Cube, "RailN", go.transform, new Vector3(0f, deckY + 0.95f, half), Quaternion.identity, new Vector3(2.8f, 0.12f, 0.12f), assets.CabinPlanks, false);
            CreatePrimitive(PrimitiveType.Cube, "RailS", go.transform, new Vector3(0f, deckY + 0.95f, -half), Quaternion.identity, new Vector3(2.8f, 0.12f, 0.12f), assets.CabinPlanks, false);
            CreatePrimitive(PrimitiveType.Cube, "RailW", go.transform, new Vector3(-half, deckY + 0.95f, 0f), Quaternion.identity, new Vector3(0.12f, 0.12f, 2.8f), assets.CabinPlanks, false);
            CreatePrimitive(PrimitiveType.Cube, "RailE", go.transform, new Vector3(half, deckY + 0.95f, 0f), Quaternion.identity, new Vector3(0.12f, 0.12f, 2.8f), assets.CabinPlanks, false);

            CreatePrimitive(PrimitiveType.Cube, "Roof", go.transform, new Vector3(0f, deckY + 2.38f, 0f), Quaternion.Euler(-10f, 0f, 0f), new Vector3(3.5f, 0.16f, 3.5f), assets.DarkTimber, false);
            CreatePrimitive(PrimitiveType.Cube, "RoofSnow", go.transform, new Vector3(0f, deckY + 2.50f, 0f), Quaternion.Euler(-10f, 0f, 0f), new Vector3(3.55f, 0.14f, 3.55f), assets.SnowRoof, false);

            var obs = go.AddComponent<NavMeshObstacle>();
            obs.shape = NavMeshObstacleShape.Box;
            obs.center = new Vector3(0f, 2.0f, 0f);
            obs.size = new Vector3(3.4f, 4.0f, 3.4f);
            obs.carving = true;
        }

        static GameObject[] BuildWoodpileAndStump(Transform parent, Vector3 pos, Camp3DAssets assets)
        {
            var go = new GameObject("Woodpile");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var rows = new GameObject[4];
            for (int row = 0; row < 4; row++)
            {
                var rowGo = new GameObject("WoodpileRow" + row);
                rowGo.transform.SetParent(go.transform, false);
                rows[row] = rowGo;
                int count = 5 - row;
                for (int i = 0; i < count; i++)
                {
                    float zOff = (i - (count - 1) * 0.5f) * 0.34f;
                    CreatePrimitive(PrimitiveType.Cylinder, "StackLog", rowGo.transform,
                        new Vector3(-0.6f, 0.18f + row * 0.28f, zOff), Quaternion.Euler(0f, 0f, 90f),
                        new Vector3(0.28f, 0.85f, 0.28f), assets.PineBark, false);
                }
            }

            CreatePrimitive(PrimitiveType.Cylinder, "ChoppingStump", go.transform,
                new Vector3(1.1f, 0.38f, 0.2f), Quaternion.identity,
                new Vector3(0.74f, 0.38f, 0.74f), assets.PineBark, false);
            CreatePrimitive(PrimitiveType.Cube, "AxeHandle", go.transform,
                new Vector3(1.18f, 0.96f, 0.2f), Quaternion.Euler(0f, 0f, -24f),
                new Vector3(0.06f, 0.72f, 0.06f), assets.CabinPlanks, false);
            CreatePrimitive(PrimitiveType.Cube, "AxeHead", go.transform,
                new Vector3(1.06f, 0.74f, 0.2f), Quaternion.Euler(0f, 0f, -24f),
                new Vector3(0.22f, 0.14f, 0.05f), assets.MetalTool, false);

            var obs = go.AddComponent<NavMeshObstacle>();
            obs.shape = NavMeshObstacleShape.Box;
            obs.center = new Vector3(-0.2f, 0.8f, 0f);
            obs.size = new Vector3(3.2f, 1.6f, 2.6f);
            obs.carving = true;
            return rows;
        }

        static GameObject BuildCabinInsulation(Transform cabin, Camp3DAssets assets)
        {
            var go = new GameObject("CabinInsulation");
            go.transform.SetParent(cabin, false);
            if (assets.CabinInsulationModel != null)
            {
                // Authored in cabin-local coordinates: origin at the cabin ground center, front toward -Z.
                InstantiateBuildingModel(assets.CabinInsulationModel, go.transform, assets);
                go.SetActive(false);
                return go;
            }
            // Horizontal boards over the long walls, plus a thicker snow cap, read as an insulated cabin.
            CreatePrimitive(PrimitiveType.Cube, "BoardBack", go.transform, new Vector3(0f, 1.20f, 2.06f), Quaternion.identity, new Vector3(5.35f, 1.7f, 0.10f), assets.CabinPlanks, false);
            CreatePrimitive(PrimitiveType.Cube, "BoardLeft", go.transform, new Vector3(-2.68f, 1.15f, 0f), Quaternion.identity, new Vector3(0.10f, 1.7f, 4.1f), assets.DarkTimber, false);
            CreatePrimitive(PrimitiveType.Cube, "BoardRight", go.transform, new Vector3(2.68f, 1.15f, 0f), Quaternion.identity, new Vector3(0.10f, 1.7f, 4.1f), assets.DarkTimber, false);
            CreatePrimitive(PrimitiveType.Cube, "BattenBack", go.transform, new Vector3(0f, 1.85f, 2.14f), Quaternion.identity, new Vector3(5.2f, 0.10f, 0.08f), assets.PineBark, false);
            go.SetActive(false);
            return go;
        }

        static void BuildPalisadeAndGate(Transform parent, Camp3DAssets assets, System.Collections.Generic.List<Renderer> windows)
        {
            var go = new GameObject("PalisadeAndGate");
            go.transform.SetParent(parent, false);
            float z = -8.6f;

            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 6; i++)
                {
                    float x = side * (2.6f + i * 2.1f);
                    CreatePrimitive(PrimitiveType.Cylinder, "FencePost", go.transform,
                        new Vector3(x, 0.85f, z), Quaternion.identity,
                        new Vector3(0.22f, 0.85f, 0.22f), assets.PineBark, false);
                }
                float railCenter = side * 7.85f;
                CreatePrimitive(PrimitiveType.Cube, "RailTop", go.transform,
                    new Vector3(railCenter, 1.25f, z), Quaternion.identity,
                    new Vector3(10.8f, 0.14f, 0.14f), assets.DarkTimber, false);
                CreatePrimitive(PrimitiveType.Cube, "RailBot", go.transform,
                    new Vector3(railCenter, 0.65f, z), Quaternion.identity,
                    new Vector3(10.8f, 0.14f, 0.14f), assets.DarkTimber, false);

                float gx = side * 2.35f;
                CreatePrimitive(PrimitiveType.Cylinder, "GatePillar", go.transform,
                    new Vector3(gx, 1.45f, z), Quaternion.identity,
                    new Vector3(0.32f, 1.45f, 0.32f), assets.PineBark, false);
                var lantern = CreatePrimitive(PrimitiveType.Sphere, "GateLantern", go.transform,
                    new Vector3(gx - side * 0.25f, 2.35f, z), Quaternion.identity,
                    new Vector3(0.22f, 0.30f, 0.22f), assets.WarmWindow, false);
                windows.Add(lantern.GetComponent<Renderer>());
            }

            CreatePrimitive(PrimitiveType.Cube, "GateBeam", go.transform,
                new Vector3(0f, 2.90f, z), Quaternion.identity,
                new Vector3(5.6f, 0.26f, 0.32f), assets.DarkTimber, false);
        }

        static void BuildPineForestAndBoulders(Transform parent, Camp3DAssets assets)
        {
            var forest = new GameObject("PineForest");
            forest.transform.SetParent(parent, false);
            var rng = new System.Random(1887);

            for (int i = 0; i < 72; i++)
            {
                float angle = (i / 72f) * Mathf.PI * 2f + (float)(rng.NextDouble() * 0.12 - 0.06);
                float deg = angle * Mathf.Rad2Deg;
                float minR = (Mathf.Abs(Mathf.DeltaAngle(deg, 180f)) < 16f) ? 25f : 19.5f;
                float radius = minR + (float)rng.NextDouble() * 23f;
                float x = Mathf.Sin(angle) * radius;
                float z = Mathf.Cos(angle) * radius;
                float scale = 0.85f + (float)rng.NextDouble() * 0.90f;
                float treeYaw = (float)rng.NextDouble() * 360f;
                // Consume the random value either way so the rest of the forest keeps its positions.
                if (CampTreeClearance.ShouldClear(x, z, scale)) continue;
                BuildSpruceTree(forest.transform, "Spruce_" + i, new Vector3(x, 0f, z), scale, treeYaw, assets);
            }

            GameObject rockPrefab = assets.BoulderPrefab != null ? assets.BoulderPrefab : assets.WinterRockPrefab;
            if (rockPrefab != null)
            {
                Material rockMat = assets.GraniteRock != null ? assets.GraniteRock : assets.Stone;
                var rocks = new GameObject("Boulders");
                rocks.transform.SetParent(parent, false);
                for (int i = 0; i < 12; i++)
                {
                    float angle = (i / 12f) * Mathf.PI * 2f + 0.32f;
                    float radius = 17.5f + (float)rng.NextDouble() * 8.5f;
                    float x = Mathf.Sin(angle) * radius;
                    float z = Mathf.Cos(angle) * radius;
                    // Keep woodpile, forage edge, and lookout well clear of boulders
                    if ((x - Camp3DCoords.WoodpileX) * (x - Camp3DCoords.WoodpileX) + (z - Camp3DCoords.WoodpileZ) * (z - Camp3DCoords.WoodpileZ) < 42.25f) continue;
                    if ((x - Camp3DCoords.ForageEdgeX) * (x - Camp3DCoords.ForageEdgeX) + (z - Camp3DCoords.ForageEdgeZ) * (z - Camp3DCoords.ForageEdgeZ) < 42.25f) continue;
                    if ((x - Camp3DCoords.LookoutX) * (x - Camp3DCoords.LookoutX) + (z - Camp3DCoords.LookoutZ) * (z - Camp3DCoords.LookoutZ) < 42.25f) continue;
                    if (NearBuiltStructureSite(x, z)) continue;
                    var b = Object.Instantiate(rockPrefab, new Vector3(x, -0.06f, z),
                        Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f), rocks.transform);
                    float s = 0.42f + (float)rng.NextDouble() * 0.36f;
                    b.transform.localScale = new Vector3(s, s * 0.78f, s);
                    foreach (var r in b.GetComponentsInChildren<Renderer>(true))
                    {
                        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                        r.receiveShadows = true;
                        r.sharedMaterial = rockMat;
                    }
                }
            }
        }

        static void BuildSpruceTree(Transform parent, string name, Vector3 pos, float scale, float baseYaw, Camp3DAssets assets)
        {
            GameObject prefab = (Mathf.RoundToInt(baseYaw) % 2 == 0) ? assets.SpruceTreeAPrefab : assets.SpruceTreeBPrefab;
            if (prefab == null) prefab = assets.SpruceTreeAPrefab != null ? assets.SpruceTreeAPrefab : assets.SpruceTreeBPrefab;
            if (prefab != null && assets.SpruceBoughs != null)
            {
                var inst = Object.Instantiate(prefab, pos, Quaternion.Euler(0f, baseYaw, 0f), parent);
                inst.name = name;
                inst.transform.localScale = Vector3.one * (scale * 0.85f);
                foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
                {
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                    r.receiveShadows = true;
                    if (r.gameObject.name.Contains("Trunk")) r.sharedMaterial = assets.PineBark;
                    else if (r.gameObject.name.Contains("Boughs")) r.sharedMaterial = assets.SpruceBoughs;
                }
                return;
            }

            var tree = new GameObject(name);
            tree.transform.SetParent(parent, false);
            tree.transform.position = pos;
            tree.transform.localScale = Vector3.one * scale;

            CreatePrimitive(PrimitiveType.Cylinder, "Trunk", tree.transform,
                new Vector3(0f, 1.5f, 0f), Quaternion.identity,
                new Vector3(0.32f, 1.5f, 0.32f), assets.PineBark, false);

            // 4 overlapping pointed evergreen bough cones with snow-laden tips
            float[] baseYs = { 1.35f, 2.55f, 3.65f, 4.65f };
            float[] radii = { 1.95f, 1.55f, 1.15f, 0.75f };
            float[] heights = { 2.0f, 1.85f, 1.65f, 1.55f };
            for (int t = 0; t < baseYs.Length; t++)
            {
                float rotY = baseYaw + t * 41f;
                CreateCone("Bough_" + t, tree.transform,
                    new Vector3(0f, baseYs[t], 0f), Quaternion.Euler(0f, rotY, 0f),
                    new Vector3(radii[t], heights[t], radii[t]), assets.PineNeedles);
                CreateCone("BoughSnow_" + t, tree.transform,
                    new Vector3(0f, baseYs[t] + heights[t] * 0.42f, 0f), Quaternion.Euler(0f, rotY + 15f, 0f),
                    new Vector3(radii[t] * 0.62f, heights[t] * 0.62f, radii[t] * 0.62f), assets.SnowRoof);
            }
        }

        static GameObject CreateCone(string name, Transform parent, Vector3 localPos, Quaternion localRot, Vector3 localScale, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = _spruceConeMesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.receiveShadows = true;
            return go;
        }

        static ParticleSystem BuildSnowfall(Transform parent, Material mat)
        {
            var go = new GameObject("Snowfall");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 18f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6.5f, 9.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.8f, 3.0f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
            main.startColor = new Color(0.95f, 0.97f, 1.0f, 0.80f);
            main.maxParticles = 650;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var em = ps.emission;
            em.rateOverTime = 70f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(44f, 1f, 38f);
            shape.rotation = new Vector3(90f, 0f, 0f);

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(-0.8f, -0.2f);
            vel.y = new ParticleSystem.MinMaxCurve(-2.4f, -1.6f);

            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
            return ps;
        }

        static GameObject CreatePrimitive(PrimitiveType type, string name, Transform parent, Vector3 localPos, Quaternion localRot, Vector3 localScale, Material mat, bool keepCollider)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;
            if (!keepCollider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null) Object.Destroy(col);
            }
            var r = go.GetComponent<Renderer>();
            if (r != null && mat != null)
            {
                r.sharedMaterial = mat;
                r.receiveShadows = true;
            }
            return go;
        }
    
        static void BuildCampStructures(Transform parent, Camp3DAssets assets, Camp3DEnvironment env)
        {
            var group = new GameObject("BuiltStructures");
            group.transform.SetParent(parent, false);
            foreach (CampBuildingSite site in CampBuildingSites.All)
            {
                if (site.Id == BuildingId.Smokehouse) continue;
                var go = new GameObject(site.Name);
                go.transform.SetParent(group.transform, false);
                go.transform.position = new Vector3(site.X, 0f, site.Z);
                go.transform.rotation = Quaternion.Euler(0f, site.YawDeg, 0f);

                if (site.Id == BuildingId.GardenPlot)
                {
                    if (assets.GardenWinterModel != null)
                    {
                        var winter = InstantiateBuildingModel(assets.GardenWinterModel, go.transform, assets);
                        winter.name = "GardenWinter";
                    }
                    if (assets.GardenSummerModel != null)
                    {
                        var summer = InstantiateBuildingModel(assets.GardenSummerModel, go.transform, assets);
                        summer.name = "GardenSummer";
                        env.GardenSummer = summer;
                    }
                    AddFootprintObstacle(go, site, 1.0f);
                }
                else
                {
                    GameObject prefab = assets.ResolveBuildingModel(site.Id);
                    if (prefab != null) InstantiateBuildingModel(prefab, go.transform, assets);
                    float height = site.Id == BuildingId.TrapLine ? 1.3f : site.Id == BuildingId.FishingWeir ? 1.1f : 2.6f;
                    AddFootprintObstacle(go, site, height);
                }

                env.Structures[site.Id] = go;
                go.SetActive(false);
            }
        }

        static GameObject InstantiateBuildingModel(GameObject prefab, Transform parent, Camp3DAssets assets)
        {
            var inst = Object.Instantiate(prefab, parent);
            inst.name = prefab.name;
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                r.receiveShadows = true;
                string key = BuildingMaterialKey(r.gameObject.name);
                Material mat = assets.FindBuildingMaterial(key);
                if (mat != null) r.sharedMaterial = mat;
                else Debug.LogWarning("No building material for renderer " + r.gameObject.name);
            }
            foreach (var c in inst.GetComponentsInChildren<Collider>(true))
            {
                Object.Destroy(c);
            }
            return inst;
        }

        /// <summary>Renderer objects are named "&lt;Model&gt;_&lt;Material&gt;"; returns the material part.</summary>
        public static string BuildingMaterialKey(string rendererName)
        {
            if (string.IsNullOrEmpty(rendererName)) return "";
            int idx = rendererName.LastIndexOf('_');
            return idx >= 0 && idx < rendererName.Length - 1 ? rendererName.Substring(idx + 1) : rendererName;
        }

        static void AddFootprintObstacle(GameObject go, CampBuildingSite site, float height)
        {
            var obs = go.AddComponent<NavMeshObstacle>();
            obs.shape = NavMeshObstacleShape.Box;
            obs.center = new Vector3(0f, height * 0.5f, 0f);
            obs.size = new Vector3(site.HalfX * 2f + 0.3f, height, site.HalfZ * 2f + 0.3f);
            obs.carving = true;
        }

        static bool NearBuiltStructureSite(float x, float z)
        {
            foreach (CampBuildingSite site in CampBuildingSites.All)
            {
                float reach = Mathf.Max(site.HalfX, site.HalfZ) + 1.6f;
                if ((x - site.X) * (x - site.X) + (z - site.Z) * (z - site.Z) < reach * reach) return true;
            }
            return false;
        }
}
}
