using System.IO;
using MotoVerse.Contracts;
using MotoVerse.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MotoVerse.Editor
{
    /// <summary>
    /// Native Unity Editor &amp; batchmode builders for the three biome greybox scenes:
    /// City_Greybox.unity, Mountain_Greybox.unity, and RacingCircuit_Greybox.unity.
    /// </summary>
    public static class EnvironmentGreyboxBuilders
    {
        private const string ScenesPath = "Assets/MotoVerse/Scenes";
        private const string MaterialsPath = "Assets/MotoVerse/Materials";

        private const string CityScenePath = ScenesPath + "/City_Greybox.unity";
        private const string MountainScenePath = ScenesPath + "/Mountain_Greybox.unity";
        private const string CircuitScenePath = ScenesPath + "/RacingCircuit_Greybox.unity";

        [MenuItem("MotoVerse/Environments/Build City Greybox Scene")]
        public static void BuildCityGreyboxScene()
        {
            EnsureDirectories();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            ConfigureDirectionalLight(42f, -30f, 1.15f);

            LoadOrCreateGreyboxMaterials(out Material groundMat, out Material asphaltMat, out Material kerbMat);

            GameObject root = new GameObject("City_Greybox_Environment");

            // Ground apron (top at -0.02m, road top at 0.00m -> zero coplanar Z-fighting)
            CreateBox("City_Ground_Apron", root.transform,
                new Vector3(0f, -0.52f, 125f), new Vector3(1400f, 1.0f, 1600f), Quaternion.identity, groundMat);

            // Road segments from BiomeGreyboxSpec.CityMainBoulevard
            GameObject roadsRoot = new GameObject("City_Roads");
            roadsRoot.transform.SetParent(root.transform, false);

            foreach (BiomeGreyboxSpec.RoadSegment seg in BiomeGreyboxSpec.CityMainBoulevard)
            {
                BuildRoadSegmentCubes(seg, roadsRoot.transform, asphaltMat, kerbMat, addSideKerbs: true);

                if (seg.Surface == SurfaceTypeId.WetPuddle)
                {
                    Vector3 mid = (seg.Start + seg.End) * 0.5f;
                    Vector3 dir = (seg.End - seg.Start).normalized;
                    float len = Vector3.Distance(seg.Start, seg.End);
                    GameObject puddleTrigger = new GameObject($"{seg.Name}_WetPuddleTrigger");
                    puddleTrigger.transform.SetParent(roadsRoot.transform, false);
                    puddleTrigger.transform.SetPositionAndRotation(
                        new Vector3(mid.x, 0.20f, mid.z),
                        Quaternion.LookRotation(dir, Vector3.up));
                    BoxCollider box = puddleTrigger.AddComponent<BoxCollider>();
                    box.isTrigger = true;
                    box.size = new Vector3(seg.Width, 0.40f, len);
                }
            }

            // Street lamps every 25 m along main north-south boulevard (-500m to +750m)
            GameObject lampsRoot = new GameObject("City_StreetLamps_25m");
            lampsRoot.transform.SetParent(root.transform, false);
            for (int z = -500; z <= 750; z += 25)
            {
                CreateBox($"Lamp_W_{z}", lampsRoot.transform,
                    new Vector3(-7.4f, 3.0f, z), new Vector3(0.25f, 6.0f, 0.25f), Quaternion.identity, kerbMat);
                CreateBox($"Lamp_E_{z}", lampsRoot.transform,
                    new Vector3(7.4f, 3.0f, z), new Vector3(0.25f, 6.0f, 0.25f), Quaternion.identity, kerbMat);
            }

            EditorSceneManager.SaveScene(scene, CityScenePath);
            Debug.Log($"[EnvironmentGreyboxBuilders] Built {CityScenePath}");
        }

        [MenuItem("MotoVerse/Environments/Build Mountain Greybox Scene")]
        public static void BuildMountainGreyboxScene()
        {
            EnsureDirectories();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            ConfigureDirectionalLight(48f, 25f, 1.30f);

            LoadOrCreateGreyboxMaterials(out Material groundMat, out Material asphaltMat, out Material kerbMat);

            GameObject root = new GameObject("Mountain_Greybox_Environment");

            // Base valley apron below sea level
            CreateBox("Mountain_SeaLevel_Apron", root.transform,
                new Vector3(1700f, -0.52f, 9750f), new Vector3(6000f, 1.0f, 22000f), Quaternion.identity, groundMat);

            GameObject passRoot = new GameObject("Mountain_Switchback_Pass");
            passRoot.transform.SetParent(root.transform, false);

            BiomeGreyboxSpec.ElevationWaypoint[] wps = BiomeGreyboxSpec.MountainPass;
            for (int i = 0; i < wps.Length - 1; i++)
            {
                BiomeGreyboxSpec.ElevationWaypoint a = wps[i];
                BiomeGreyboxSpec.ElevationWaypoint b = wps[i + 1];

                Vector3 delta = b.Position - a.Position;
                float length = delta.magnitude;
                if (length <= 0.01f) continue;

                Vector3 mid = (a.Position + b.Position) * 0.5f;
                Quaternion rot = Quaternion.LookRotation(delta.normalized, Vector3.up);

                CreateBox($"Mtn_Seg{i:D2}_{a.Label}", passRoot.transform,
                    mid + new Vector3(0f, -0.05f, 0f),
                    new Vector3(a.RoadWidth, 0.1f, length + 0.5f),
                    rot, asphaltMat);

                // 0.12 m edge kerbs / shoulder guides
                Vector3 right = rot * Vector3.right;
                float edgeOffset = a.RoadWidth * 0.5f + 0.25f;
                CreateBox($"Mtn_EdgeL_{i:D2}", passRoot.transform,
                    mid - right * edgeOffset + new Vector3(0f, 0.01f, 0f),
                    new Vector3(0.5f, 0.12f, length + 0.5f),
                    rot, kerbMat);
                CreateBox($"Mtn_EdgeR_{i:D2}", passRoot.transform,
                    mid + right * edgeOffset + new Vector3(0f, 0.01f, 0f),
                    new Vector3(0.5f, 0.12f, length + 0.5f),
                    rot, kerbMat);

                // Tunnel portal greybox envelope (>= 60 m length) for ConcreteTunnel waypoints
                if (b.Surface == SurfaceTypeId.ConcreteTunnel)
                {
                    CreateBox($"Mtn_TunnelEnvelope_{i:D2}", passRoot.transform,
                        b.Position + new Vector3(0f, 3.0f, 0f),
                        new Vector3(a.RoadWidth + 2.0f, 6.0f, 80.0f),
                        rot, groundMat);
                }
            }

            EditorSceneManager.SaveScene(scene, MountainScenePath);
            Debug.Log($"[EnvironmentGreyboxBuilders] Built {MountainScenePath}");
        }

        [MenuItem("MotoVerse/Environments/Build Racing Circuit Greybox Scene")]
        public static void BuildRacingCircuitScene()
        {
            EnsureDirectories();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            ConfigureDirectionalLight(36f, -35f, 1.25f);

            LoadOrCreateGreyboxMaterials(out Material groundMat, out Material asphaltMat, out Material kerbMat);

            GameObject root = new GameObject("RacingCircuit_Greybox_Environment");

            // Ground apron
            CreateBox("Circuit_Ground_Apron", root.transform,
                new Vector3(550f, -0.52f, 220f), new Vector3(1800f, 1.0f, 2000f), Quaternion.identity, groundMat);

            GameObject trackRoot = new GameObject("Circuit_Track_Loop");
            trackRoot.transform.SetParent(root.transform, false);

            foreach (BiomeGreyboxSpec.RoadSegment seg in BiomeGreyboxSpec.CircuitSegments)
            {
                BuildRoadSegmentCubes(seg, trackRoot.transform, asphaltMat, kerbMat, addSideKerbs: seg.Surface == SurfaceTypeId.CircuitKerb);
            }

            // Start/Finish Gantry & Timing Gate at (0, 0, 0)
            GameObject gantry = new GameObject("StartFinish_Gantry");
            gantry.transform.SetParent(root.transform, false);
            CreateBox("Gantry_Post_L", gantry.transform, new Vector3(-9.0f, 3.0f, 0f), new Vector3(0.6f, 6.0f, 0.6f), Quaternion.identity, kerbMat);
            CreateBox("Gantry_Post_R", gantry.transform, new Vector3(9.0f, 3.0f, 0f), new Vector3(0.6f, 6.0f, 0.6f), Quaternion.identity, kerbMat);
            CreateBox("Gantry_Crossbar", gantry.transform, new Vector3(0f, 6.0f, 0f), new Vector3(18.6f, 1.0f, 0.8f), Quaternion.identity, kerbMat);

            GameObject timingGate = new GameObject("StartFinish_TimingGate");
            timingGate.transform.SetParent(gantry.transform, false);
            timingGate.transform.position = new Vector3(0f, 1.5f, 0f);
            BoxCollider gateCol = timingGate.AddComponent<BoxCollider>();
            gateCol.isTrigger = true;
            gateCol.size = new Vector3(16.0f, 3.0f, 1.0f);

            // Parallel Pit Lane (-14 m West of Pit Straight)
            CreateBox("Circuit_PitLane", root.transform,
                new Vector3(-14.0f, -0.05f, 150f), new Vector3(8.0f, 0.1f, 540f), Quaternion.identity, asphaltMat);

            // 200 m / 100 m / 50 m Braking Markers approaching T1 (z = 900 m)
            GameObject markersRoot = new GameObject("T1_Braking_Markers");
            markersRoot.transform.SetParent(root.transform, false);
            int[] markerDistances = { 200, 100, 50 };
            foreach (int dist in markerDistances)
            {
                float zPos = 900f - dist;
                CreateBox($"BrakingMarker_{dist}m", markersRoot.transform,
                    new Vector3(-9.5f, 0.9f, zPos), new Vector3(0.3f, 1.2f, 1.2f), Quaternion.identity, kerbMat);
            }

            // Apex kerb visual markers for all 12 named turns
            GameObject turnsRoot = new GameObject("Circuit_Turn_Apexes");
            turnsRoot.transform.SetParent(root.transform, false);
            foreach (BiomeGreyboxSpec.CircuitTurn turn in BiomeGreyboxSpec.CircuitTurns)
            {
                CreateBox($"Apex_{turn.Name}_R{turn.RadiusM:F0}", turnsRoot.transform,
                    turn.ApexPosition + new Vector3(0f, 0.01f, 0f),
                    new Vector3(2.4f, 0.12f, 8.0f),
                    Quaternion.identity, kerbMat);
            }

            EditorSceneManager.SaveScene(scene, CircuitScenePath);
            Debug.Log($"[EnvironmentGreyboxBuilders] Built {CircuitScenePath}");
        }

        [MenuItem("MotoVerse/Environments/Build All Environment Greybox Scenes")]
        public static void BuildAllEnvironmentGreyboxScenes()
        {
            BuildCityGreyboxScene();
            BuildMountainGreyboxScene();
            BuildRacingCircuitScene();
            AssetDatabase.SaveAssets();
            Debug.Log("[EnvironmentGreyboxBuilders] Built all 3 environment greybox scenes successfully.");
        }

        private static void EnsureDirectories()
        {
            if (!Directory.Exists(ScenesPath)) Directory.CreateDirectory(ScenesPath);
            if (!Directory.Exists(MaterialsPath)) Directory.CreateDirectory(MaterialsPath);
        }

        private static void LoadOrCreateGreyboxMaterials(out Material groundMat, out Material asphaltMat, out Material kerbMat)
        {
            groundMat = LoadOrCreateUrpMaterial("Greybox_Ground", new Color(0.24f, 0.26f, 0.28f), 0.0f, 0.20f);
            asphaltMat = LoadOrCreateUrpMaterial("Greybox_Asphalt", new Color(0.11f, 0.11f, 0.13f), 0.0f, 0.35f);
            kerbMat = LoadOrCreateUrpMaterial("Greybox_KerbStripe", new Color(0.85f, 0.85f, 0.88f), 0.0f, 0.30f);
        }

        private static Material LoadOrCreateUrpMaterial(string name, Color baseColor, float metallic, float smoothness)
        {
            string path = $"{MaterialsPath}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
                else mat.color = baseColor;
                if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
                AssetDatabase.CreateAsset(mat, path);
                EditorUtility.SetDirty(mat);
            }
            return mat;
        }

        private static void ConfigureDirectionalLight(float pitchDeg, float yawDeg, float intensity)
        {
            Light dirLight = Object.FindFirstObjectByType<Light>();
            if (dirLight != null)
            {
                dirLight.transform.rotation = Quaternion.Euler(pitchDeg, yawDeg, 0f);
                dirLight.intensity = intensity;
                dirLight.shadows = LightShadows.Soft;
            }
        }

        private static void BuildRoadSegmentCubes(
            BiomeGreyboxSpec.RoadSegment seg,
            Transform parent,
            Material asphaltMat,
            Material kerbMat,
            bool addSideKerbs)
        {
            Vector3 delta = seg.End - seg.Start;
            float length = delta.magnitude;
            if (length <= 0.01f) return;

            Vector3 mid = (seg.Start + seg.End) * 0.5f;
            Quaternion rot = Quaternion.LookRotation(delta.normalized, Vector3.up);

            CreateBox(seg.Name, parent,
                mid + new Vector3(0f, -0.05f, 0f),
                new Vector3(seg.Width, 0.1f, length + 0.5f),
                rot, asphaltMat);

            if (addSideKerbs)
            {
                Vector3 right = rot * Vector3.right;
                float kerbOffset = seg.Width * 0.5f + 0.25f;
                CreateBox($"{seg.Name}_KerbL", parent,
                    mid - right * kerbOffset + new Vector3(0f, 0.01f, 0f),
                    new Vector3(0.5f, 0.12f, length + 0.5f),
                    rot, kerbMat);
                CreateBox($"{seg.Name}_KerbR", parent,
                    mid + right * kerbOffset + new Vector3(0f, 0.01f, 0f),
                    new Vector3(0.5f, 0.12f, length + 0.5f),
                    rot, kerbMat);
            }
        }

        private static void CreateBox(string name, Transform parent, Vector3 pos, Vector3 scale, Quaternion rot, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, rot);
            go.transform.localScale = scale;
            Renderer r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = mat;
        }
    }
}
