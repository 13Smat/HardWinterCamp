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
    }

    /// <summary>
    /// Builds the semi-realistic 3D winter camp at Ironwood Pass using Poly Haven CC0 PBR materials,
    /// sculpted terrain, detailed timber structures, pine forest ring, distant mountains, and NavMesh.
    /// </summary>
    public static class Camp3DEnvironmentBuilder
    {
        public static Camp3DEnvironment Build(Camp3DAssets assets)
        {
            var env = new Camp3DEnvironment();
            var root = new GameObject("Camp3D_Root");
            env.Root = root;

            // 1. Sculpted snow terrain mesh (flat clearing in center, gentle drifts and hills outside)
            GameObject ground = BuildTerrainMesh(root.transform, assets.SnowGround);
            var navSurface = ground.AddComponent<NavMeshSurface>();
            navSurface.collectObjects = CollectObjects.Children;
            navSurface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            env.NavSurface = navSurface;

            // 2. Distant mountain ridges framing Ironwood Pass
            BuildDistantMountains(root.transform, assets);

            // 3. Central Firepit at (0, 0, 0)
            BuildFirepit(root.transform, assets, env);

            // 4. Camp buildings matching CampSceneLayout positions
            var winList = new System.Collections.Generic.List<Renderer>();
            BuildCabin(root.transform, "MainCabin", new Vector3(-7.4f, 0f, 5.4f), 14f, 5.2f, 4.0f, 2.7f, assets, winList, true);
            BuildCabin(root.transform, "SecondCabin", new Vector3(7.6f, 0f, 5.4f), -12f, 4.6f, 3.6f, 2.5f, assets, winList, false);
            BuildSmokehouse(root.transform, new Vector3(10.2f, 0f, -1.6f), -22f, assets);
            BuildMedicalTent(root.transform, new Vector3(-10.2f, 0f, -1.8f), 20f, assets, winList);
            BuildLookoutTower(root.transform, new Vector3(0f, 0f, 12.2f), assets);
            BuildWoodpileAndStump(root.transform, new Vector3(-15.4f, 0f, 1.6f), assets);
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
            env.SnowParticles = BuildSnowfall(root.transform, assets);

            // 8. Bake runtime NavMesh over the ground & obstacles
            navSurface.BuildNavMesh();

            return env;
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

                    // Keep the central camp clearing flat for crisp foot placement and NavMesh
                    float h = 0f;
                    if (dist > 20f)
                    {
                        float t = Mathf.Clamp01((dist - 20f) / 36f);
                        float ridge = Mathf.PerlinNoise(wx * 0.045f + 13.7f, wz * 0.045f + 9.2f) * 6.5f;
                        float detail = Mathf.PerlinNoise(wx * 0.14f + 4.1f, wz * 0.14f + 2.3f) * 1.1f;
                        // Higher pass walls to the north (+Z)
                        float northBias = Mathf.Clamp01((wz - 12f) / 45f) * 7.5f;
                        h = (ridge + detail + northBias) * (t * t);
                    }
                    else if (dist > 14f)
                    {
                        float t = Mathf.Clamp01((dist - 14f) / 6f);
                        h = Mathf.PerlinNoise(wx * 0.18f + 5f, wz * 0.18f + 3f) * 0.18f * t;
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

            for (int i = 0; i < 22; i++)
            {
                float angle = (i / 22f) * Mathf.PI * 2f + (float)(rng.NextDouble() * 0.18 - 0.09);
                float radius = 64f + (float)rng.NextDouble() * 18f;
                float x = Mathf.Sin(angle) * radius;
                float z = Mathf.Cos(angle) * radius;
                float northBoost = z > 0f ? 1.35f : 0.82f;
                float w = (18f + (float)rng.NextDouble() * 16f);
                float h = (14f + (float)rng.NextDouble() * 15f) * northBoost;

                var peak = CreatePrimitive(PrimitiveType.Cube, "Peak_" + i, group.transform,
                    new Vector3(x, h * 0.35f - 1f, z),
                    Quaternion.Euler(8f, angle * Mathf.Rad2Deg + 45f, 12f),
                    new Vector3(w, h, w * 0.85f),
                    assets.Stone, false);
                peak.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

                // Snow cap ridge
                var cap = CreatePrimitive(PrimitiveType.Cube, "PeakCap_" + i, group.transform,
                    new Vector3(x, h * 0.72f, z),
                    Quaternion.Euler(10f, angle * Mathf.Rad2Deg + 38f, 10f),
                    new Vector3(w * 0.68f, h * 0.32f, w * 0.58f),
                    assets.SnowRoof, false);
                cap.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        static void BuildFirepit(Transform parent, Camp3DAssets assets, Camp3DEnvironment env)
        {
            var fp = new GameObject("Firepit");
            fp.transform.SetParent(parent, false);
            fp.transform.position = Vector3.zero;

            // Stone ring
            for (int i = 0; i < 11; i++)
            {
                float a = (i / 11f) * Mathf.PI * 2f;
                float r = 1.05f + (i % 2) * 0.08f;
                CreatePrimitive(PrimitiveType.Sphere, "Stone_" + i, fp.transform,
                    new Vector3(Mathf.Cos(a) * r, 0.14f, Mathf.Sin(a) * r),
                    Quaternion.Euler(i * 17f, i * 33f, i * 11f),
                    new Vector3(0.42f, 0.28f, 0.36f), assets.Stone, false);
            }

            // Ember bed
            CreatePrimitive(PrimitiveType.Cylinder, "EmberBed", fp.transform,
                new Vector3(0f, 0.06f, 0f), Quaternion.identity,
                new Vector3(1.55f, 0.08f, 1.55f), assets.CharcoalEmbers, false);

            // Crossed logs
            for (int i = 0; i < 4; i++)
            {
                float a = i * 45f + 15f;
                CreatePrimitive(PrimitiveType.Cylinder, "Log_" + i, fp.transform,
                    new Vector3(0f, 0.20f, 0f), Quaternion.Euler(74f, a, 0f),
                    new Vector3(0.14f, 0.62f, 0.14f), assets.PineBark, false);
            }

            // NavMesh obstacle so survivors walk around the firepit rather than through flames
            var obs = fp.AddComponent<NavMeshObstacle>();
            obs.shape = NavMeshObstacleShape.Capsule;
            obs.radius = 1.45f;
            obs.height = 1.6f;
            obs.carving = true;

            // Warm fire point light
            var lightGo = new GameObject("FireLight");
            lightGo.transform.SetParent(fp.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 1.35f, 0f);
            var fl = lightGo.AddComponent<Light>();
            fl.type = LightType.Point;
            fl.color = new Color(1.0f, 0.56f, 0.20f);
            fl.intensity = 2.6f;
            fl.range = 19f;
            fl.shadows = LightShadows.Soft;
            fl.shadowStrength = 0.72f;
            env.FireLight = fl;

            // Flame particles
            env.FireFlames = BuildFireParticles(fp.transform, assets.ParticleSoft, false);
            env.FireEmbers = BuildFireParticles(fp.transform, assets.ParticleSoft, true);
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
            main.startSpeed = embers ? new ParticleSystem.MinMaxCurve(1.1f, 2.0f) : new ParticleSystem.MinMaxCurve(0.9f, 1.6f);
            main.startSize = embers ? new ParticleSystem.MinMaxCurve(0.05f, 0.11f) : new ParticleSystem.MinMaxCurve(0.32f, 0.62f);
            main.startColor = embers ? new Color(1.0f, 0.72f, 0.26f, 0.95f) : new Color(1.0f, 0.48f, 0.12f, 0.85f);
            main.maxParticles = embers ? 40 : 60;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = embers ? 12f : 32f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = embers ? 22f : 12f;
            shape.radius = embers ? 0.35f : 0.28f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            if (embers)
            {
                grad.SetKeys(
                    new[] { new GradientColorKey(new Color(1f, 0.82f, 0.32f), 0f), new GradientColorKey(new Color(0.95f, 0.28f, 0.06f), 1f) },
                    new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0f, 1f) });
            }
            else
            {
                grad.SetKeys(
                    new[] { new GradientColorKey(new Color(1f, 0.86f, 0.38f), 0f), new GradientColorKey(new Color(0.96f, 0.36f, 0.08f), 0.55f), new GradientColorKey(new Color(0.28f, 0.24f, 0.22f), 1f) },
                    new[] { new GradientAlphaKey(0.88f, 0f), new GradientAlphaKey(0.55f, 0.6f), new GradientAlphaKey(0f, 1f) });
            }
            col.color = grad;

            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = mat;
            return ps;
        }

        static void BuildCabin(Transform parent, string name, Vector3 pos, float yawDeg, float w, float d, float wallH, Camp3DAssets assets, System.Collections.Generic.List<Renderer> windows, bool hasChimney)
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

            // Pitched gable roof (two angled slopes + snow cap)
            float roofY = 0.36f + wallH + 0.65f;
            float slopeLen = d * 0.64f;
            CreatePrimitive(PrimitiveType.Cube, "RoofFront", go.transform,
                new Vector3(0f, roofY, -d * 0.26f), Quaternion.Euler(26f, 0f, 0f),
                new Vector3(w + 0.85f, 0.18f, slopeLen), assets.DarkTimber, false);
            CreatePrimitive(PrimitiveType.Cube, "RoofBack", go.transform,
                new Vector3(0f, roofY, d * 0.26f), Quaternion.Euler(-26f, 0f, 0f),
                new Vector3(w + 0.85f, 0.18f, slopeLen), assets.DarkTimber, false);
            CreatePrimitive(PrimitiveType.Cube, "RoofSnowFront", go.transform,
                new Vector3(0f, roofY + 0.12f, -d * 0.26f), Quaternion.Euler(26f, 0f, 0f),
                new Vector3(w + 0.90f, 0.14f, slopeLen + 0.05f), assets.SnowRoof, false);
            CreatePrimitive(PrimitiveType.Cube, "RoofSnowBack", go.transform,
                new Vector3(0f, roofY + 0.12f, d * 0.26f), Quaternion.Euler(-26f, 0f, 0f),
                new Vector3(w + 0.90f, 0.14f, slopeLen + 0.05f), assets.SnowRoof, false);

            // Ridge beam
            CreatePrimitive(PrimitiveType.Cube, "RidgeBeam", go.transform,
                new Vector3(0f, roofY + 0.58f, 0f), Quaternion.identity,
                new Vector3(w + 0.95f, 0.22f, 0.22f), assets.DarkTimber, false);

            // Front door & porch step (facing -Z toward firepit)
            CreatePrimitive(PrimitiveType.Cube, "Door", go.transform,
                new Vector3(0f, 1.30f, -d * 0.5f - 0.03f), Quaternion.identity,
                new Vector3(1.02f, 1.88f, 0.08f), assets.DarkTimber, false);
            CreatePrimitive(PrimitiveType.Cube, "PorchStep", go.transform,
                new Vector3(0f, 0.14f, -d * 0.5f - 0.48f), Quaternion.identity,
                new Vector3(1.65f, 0.26f, 0.85f), assets.DarkTimber, false);

            // Glowing windows on front & side
            var win1 = CreatePrimitive(PrimitiveType.Cube, "WindowL", go.transform,
                new Vector3(-w * 0.30f, 1.65f, -d * 0.5f - 0.03f), Quaternion.identity,
                new Vector3(0.76f, 0.72f, 0.06f), assets.WarmWindow, false);
            var win2 = CreatePrimitive(PrimitiveType.Cube, "WindowR", go.transform,
                new Vector3(w * 0.30f, 1.65f, -d * 0.5f - 0.03f), Quaternion.identity,
                new Vector3(0.76f, 0.72f, 0.06f), assets.WarmWindow, false);
            windows.Add(win1.GetComponent<Renderer>());
            windows.Add(win2.GetComponent<Renderer>());

            if (hasChimney)
            {
                CreatePrimitive(PrimitiveType.Cube, "Chimney", go.transform,
                    new Vector3(w * 0.32f, roofY + 0.75f, d * 0.18f), Quaternion.identity,
                    new Vector3(0.72f, 2.4f, 0.72f), assets.Stone, false);
                BuildChimneySmoke(go.transform, new Vector3(w * 0.32f, roofY + 2.0f, d * 0.18f), assets.ParticleSoft);
            }

            var obs = go.AddComponent<NavMeshObstacle>();
            obs.shape = NavMeshObstacleShape.Box;
            obs.center = new Vector3(0f, 1.4f, -0.15f);
            obs.size = new Vector3(w + 0.9f, 2.8f, d + 1.1f);
            obs.carving = true;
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
            main.startSize = new ParticleSystem.MinMaxCurve(0.45f, 0.95f);
            main.startColor = new Color(0.82f, 0.85f, 0.90f, 0.28f);
            main.maxParticles = 30;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var em = ps.emission;
            em.rateOverTime = 5.5f;

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(0.35f, 0.55f);

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(1f, 2.2f)));

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(new Color(0.82f, 0.85f, 0.90f), 0f), new GradientColorKey(new Color(0.88f, 0.90f, 0.94f), 1f) },
                new[] { new GradientAlphaKey(0.28f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
        }

        static void BuildSmokehouse(Transform parent, Vector3 pos, float yawDeg, Camp3DAssets assets)
        {
            var go = new GameObject("Smokehouse");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

            CreatePrimitive(PrimitiveType.Cube, "Base", go.transform, new Vector3(0f, 0.16f, 0f), Quaternion.identity, new Vector3(2.8f, 0.32f, 2.6f), assets.Stone, false);
            CreatePrimitive(PrimitiveType.Cube, "Body", go.transform, new Vector3(0f, 1.56f, 0f), Quaternion.identity, new Vector3(2.5f, 2.5f, 2.3f), assets.DarkTimber, false);
            CreatePrimitive(PrimitiveType.Cube, "Roof", go.transform, new Vector3(0f, 3.05f, 0f), Quaternion.Euler(14f, 0f, 0f), new Vector3(3.0f, 0.16f, 2.85f), assets.DarkTimber, false);
            CreatePrimitive(PrimitiveType.Cube, "RoofSnow", go.transform, new Vector3(0f, 3.16f, 0f), Quaternion.Euler(14f, 0f, 0f), new Vector3(3.04f, 0.12f, 2.88f), assets.SnowRoof, false);
            CreatePrimitive(PrimitiveType.Cube, "Door", go.transform, new Vector3(-1.26f, 1.15f, 0f), Quaternion.identity, new Vector3(0.08f, 1.75f, 0.92f), assets.CabinPlanks, false);

            BuildChimneySmoke(go.transform, new Vector3(0f, 3.4f, 0f), assets.ParticleSoft);

            var obs = go.AddComponent<NavMeshObstacle>();
            obs.shape = NavMeshObstacleShape.Box;
            obs.center = new Vector3(0f, 1.4f, 0f);
            obs.size = new Vector3(3.3f, 2.8f, 3.1f);
            obs.carving = true;
        }

        static void BuildMedicalTent(Transform parent, Vector3 pos, float yawDeg, Camp3DAssets assets, System.Collections.Generic.List<Renderer> windows)
        {
            var go = new GameObject("MedicalTent");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

            // A-frame canvas tent
            CreatePrimitive(PrimitiveType.Cube, "LeftSlope", go.transform, new Vector3(-0.78f, 1.18f, 0f), Quaternion.Euler(0f, 0f, -34f), new Vector3(0.10f, 2.65f, 3.6f), assets.CanvasTent, false);
            CreatePrimitive(PrimitiveType.Cube, "RightSlope", go.transform, new Vector3(0.78f, 1.18f, 0f), Quaternion.Euler(0f, 0f, 34f), new Vector3(0.10f, 2.65f, 3.6f), assets.CanvasTent, false);
            CreatePrimitive(PrimitiveType.Cube, "BackWall", go.transform, new Vector3(0f, 1.05f, 1.76f), Quaternion.identity, new Vector3(2.4f, 2.0f, 0.08f), assets.CanvasTent, false);
            CreatePrimitive(PrimitiveType.Cylinder, "RidgePole", go.transform, new Vector3(0f, 2.30f, 0f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.10f, 1.95f, 0.10f), assets.PineBark, false);
            CreatePrimitive(PrimitiveType.Cylinder, "FrontPole", go.transform, new Vector3(0f, 1.18f, -1.85f), Quaternion.identity, new Vector3(0.09f, 1.18f, 0.09f), assets.PineBark, false);

            // Warm interior lantern glow visible at entrance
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

            // Cross braces
            CreatePrimitive(PrimitiveType.Cube, "BraceF", go.transform, new Vector3(0f, 2.0f, -half), Quaternion.Euler(0f, 0f, 38f), new Vector3(3.6f, 0.12f, 0.12f), assets.DarkTimber, false);
            CreatePrimitive(PrimitiveType.Cube, "BraceF2", go.transform, new Vector3(0f, 2.0f, -half), Quaternion.Euler(0f, 0f, -38f), new Vector3(3.6f, 0.12f, 0.12f), assets.DarkTimber, false);

            // Deck & railings
            CreatePrimitive(PrimitiveType.Cube, "Deck", go.transform, new Vector3(0f, deckY, 0f), Quaternion.identity, new Vector3(3.1f, 0.18f, 3.1f), assets.DarkTimber, false);
            CreatePrimitive(PrimitiveType.Cube, "RailN", go.transform, new Vector3(0f, deckY + 0.95f, half), Quaternion.identity, new Vector3(2.8f, 0.12f, 0.12f), assets.CabinPlanks, false);
            CreatePrimitive(PrimitiveType.Cube, "RailS", go.transform, new Vector3(0f, deckY + 0.95f, -half), Quaternion.identity, new Vector3(2.8f, 0.12f, 0.12f), assets.CabinPlanks, false);
            CreatePrimitive(PrimitiveType.Cube, "RailW", go.transform, new Vector3(-half, deckY + 0.95f, 0f), Quaternion.identity, new Vector3(0.12f, 0.12f, 2.8f), assets.CabinPlanks, false);
            CreatePrimitive(PrimitiveType.Cube, "RailE", go.transform, new Vector3(half, deckY + 0.95f, 0f), Quaternion.identity, new Vector3(0.12f, 0.12f, 2.8f), assets.CabinPlanks, false);

            // Roof + snow cap
            CreatePrimitive(PrimitiveType.Cube, "Roof", go.transform, new Vector3(0f, deckY + 2.38f, 0f), Quaternion.Euler(10f, 0f, 0f), new Vector3(3.5f, 0.16f, 3.5f), assets.DarkTimber, false);
            CreatePrimitive(PrimitiveType.Cube, "RoofSnow", go.transform, new Vector3(0f, deckY + 2.50f, 0f), Quaternion.Euler(10f, 0f, 0f), new Vector3(3.55f, 0.14f, 3.55f), assets.SnowRoof, false);

            var obs = go.AddComponent<NavMeshObstacle>();
            obs.shape = NavMeshObstacleShape.Box;
            obs.center = new Vector3(0f, 2.0f, 0f);
            obs.size = new Vector3(3.4f, 4.0f, 3.4f);
            obs.carving = true;
        }

        static void BuildWoodpileAndStump(Transform parent, Vector3 pos, Camp3DAssets assets)
        {
            var go = new GameObject("Woodpile");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            // Stacked firewood logs
            for (int row = 0; row < 4; row++)
            {
                int count = 5 - row;
                for (int i = 0; i < count; i++)
                {
                    float zOff = (i - (count - 1) * 0.5f) * 0.34f;
                    CreatePrimitive(PrimitiveType.Cylinder, "StackLog", go.transform,
                        new Vector3(-0.6f, 0.18f + row * 0.28f, zOff), Quaternion.Euler(0f, 0f, 90f),
                        new Vector3(0.28f, 0.85f, 0.28f), assets.PineBark, false);
                }
            }

            // Chopping stump + wedged axe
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
        }

        static void BuildPalisadeAndGate(Transform parent, Camp3DAssets assets, System.Collections.Generic.List<Renderer> windows)
        {
            var go = new GameObject("PalisadeAndGate");
            go.transform.SetParent(parent, false);
            float z = -8.6f;

            // Left & right fence segments leaving a 4.4m wide central gate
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

                // Gate pillar + hanging lantern
                float gx = side * 2.35f;
                CreatePrimitive(PrimitiveType.Cylinder, "GatePillar", go.transform,
                    new Vector3(gx, 1.45f, z), Quaternion.identity,
                    new Vector3(0.32f, 1.45f, 0.32f), assets.PineBark, false);
                var lantern = CreatePrimitive(PrimitiveType.Sphere, "GateLantern", go.transform,
                    new Vector3(gx - side * 0.25f, 2.35f, z), Quaternion.identity,
                    new Vector3(0.22f, 0.30f, 0.22f), assets.WarmWindow, false);
                windows.Add(lantern.GetComponent<Renderer>());
            }

            // Overhead timber gate lintel
            CreatePrimitive(PrimitiveType.Cube, "GateBeam", go.transform,
                new Vector3(0f, 2.90f, z), Quaternion.identity,
                new Vector3(5.6f, 0.26f, 0.32f), assets.DarkTimber, false);
        }

        static void BuildPineForestAndBoulders(Transform parent, Camp3DAssets assets)
        {
            var forest = new GameObject("PineForest");
            forest.transform.SetParent(parent, false);
            var rng = new System.Random(1887);

            // 68 multi-tier snow-dusted spruce/pine trees ringing the clearing
            for (int i = 0; i < 68; i++)
            {
                float angle = (i / 68f) * Mathf.PI * 2f + (float)(rng.NextDouble() * 0.12 - 0.06);
                // Keep south gate entrance slightly open
                float deg = angle * Mathf.Rad2Deg;
                float minR = (Mathf.Abs(Mathf.DeltaAngle(deg, 180f)) < 16f) ? 25f : 19.5f;
                float radius = minR + (float)rng.NextDouble() * 22f;
                float x = Mathf.Sin(angle) * radius;
                float z = Mathf.Cos(angle) * radius;
                float scale = 0.85f + (float)rng.NextDouble() * 0.85f;
                BuildPineTree(forest.transform, "Pine_" + i, new Vector3(x, 0f, z), scale, assets);
            }

            // Poly Haven CC0 Boulder 01 FBX scattered around camp edges
            if (assets.BoulderPrefab != null)
            {
                var rocks = new GameObject("Boulders");
                rocks.transform.SetParent(parent, false);
                for (int i = 0; i < 16; i++)
                {
                    float angle = (i / 16f) * Mathf.PI * 2f + 0.25f;
                    float radius = 15.5f + (float)rng.NextDouble() * 9.5f;
                    float x = Mathf.Sin(angle) * radius;
                    float z = Mathf.Cos(angle) * radius;
                    var b = Object.Instantiate(assets.BoulderPrefab, new Vector3(x, -0.05f, z),
                        Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f), rocks.transform);
                    float s = 0.7f + (float)rng.NextDouble() * 0.9f;
                    b.transform.localScale = new Vector3(s, s * 0.8f, s);
                    foreach (var r in b.GetComponentsInChildren<Renderer>())
                    {
                        r.sharedMaterial = assets.Stone;
                    }
                }
            }
        }

        static void BuildPineTree(Transform parent, string name, Vector3 pos, float scale, Camp3DAssets assets)
        {
            var tree = new GameObject(name);
            tree.transform.SetParent(parent, false);
            tree.transform.position = pos;
            tree.transform.localScale = Vector3.one * scale;

            // Trunk
            CreatePrimitive(PrimitiveType.Cylinder, "Trunk", tree.transform,
                new Vector3(0f, 1.4f, 0f), Quaternion.identity,
                new Vector3(0.36f, 1.4f, 0.36f), assets.PineBark, false);

            // 4 stacked foliage tiers (wide at bottom, narrow at top) with snow-dusted tops
            float[] heights = { 2.0f, 3.2f, 4.3f, 5.2f };
            float[] widths = { 2.45f, 1.95f, 1.40f, 0.85f };
            for (int t = 0; t < heights.Length; t++)
            {
                float rotY = t * 37f;
                CreatePrimitive(PrimitiveType.Cylinder, "Tier_" + t, tree.transform,
                    new Vector3(0f, heights[t], 0f), Quaternion.Euler(0f, rotY, 0f),
                    new Vector3(widths[t], 0.52f, widths[t]), assets.PineNeedles, false);
                CreatePrimitive(PrimitiveType.Cylinder, "TierSnow_" + t, tree.transform,
                    new Vector3(0f, heights[t] + 0.34f, 0f), Quaternion.Euler(0f, rotY + 18f, 0f),
                    new Vector3(widths[t] * 0.82f, 0.14f, widths[t] * 0.82f), assets.SnowRoof, false);
            }
        }

        static ParticleSystem BuildSnowfall(Transform parent, Camp3DAssets assets)
        {
            var go = new GameObject("Snowfall");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 18f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6.5f, 9.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.8f, 3.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
            main.startColor = new Color(0.95f, 0.97f, 1.0f, 0.78f);
            main.maxParticles = 650;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var em = ps.emission;
            em.rateOverTime = 65f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(44f, 1f, 38f);
            shape.rotation = new Vector3(90f, 0f, 0f);

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(-0.8f, -0.2f);
            vel.y = new ParticleSystem.MinMaxCurve(-2.4f, -1.6f);

            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = assets.ParticleSoft;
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
    }
}
