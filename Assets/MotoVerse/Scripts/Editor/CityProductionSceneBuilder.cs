using System.Collections.Generic;
using System.IO;
using MotoVerse.Camera;
using MotoVerse.Input;
using MotoVerse.Physics;
using MotoVerse.Rendering;
using MotoVerse.RiderIK;
using MotoVerse.Traffic;
using MotoVerse.UI;
using MotoVerse.Weather;
using MotoVerse.World;
using Unity.Cinemachine;
using Unity.Mathematics;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.Splines;
using UnityEngine.UIElements;

namespace MotoVerse.Editor
{
    /// <summary>
    /// Builds the Milestone 4.1 production playable city scene at
    /// <c>Assets/MotoVerse/Scenes/City_Production.unity</c> without modifying
    /// <c>City_Greybox.unity</c> or <c>TestTrack_Greybox*.unity</c>.
    /// </summary>
    public static class CityProductionSceneBuilder
    {
        public const string ScenePath = "Assets/MotoVerse/Scenes/City_Production.unity";
        private const string CityPrefabsDir = "Assets/MotoVerse/Art/Environments/City/Prefabs";
        private const string CityMatsDir = "Assets/MotoVerse/Materials/City";
        private const string SoBasePath = "Assets/MotoVerse/ScriptableObjects";
        private const string UiPath = "Assets/MotoVerse/UI";

        [MenuItem("MotoVerse/Environments/Build City Production Scene")]
        public static void BuildCityProductionScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // Load City Materials
            Material asphaltMat = LoadMat("Mat_City_Asphalt.mat");
            Material wetAsphaltMat = LoadMat("Mat_City_WetAsphalt.mat");
            Material sidewalkMat = LoadMat("Mat_City_Sidewalk.mat");
            Material kerbMat = LoadMat("Mat_City_Kerb.mat");
            Material laneMarkMat = LoadMat("Mat_City_LaneMarking.mat");
            Material concreteTowerMat = LoadMat("Mat_City_ConcreteTower.mat");
            Material glassTowerMat = LoadMat("Mat_City_GlassTower.mat");
            Material barrierMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/MotoVerse/Materials/Greybox_Boundary.mat") ?? concreteTowerMat;
            Material groundMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/MotoVerse/Materials/Greybox_Ground.mat") ?? sidewalkMat;

            // Load City Prefabs
            GameObject towerAPrefab = LoadCityPrefab("City_Building_TowerA.prefab");
            GameObject towerBPrefab = LoadCityPrefab("City_Building_TowerB.prefab");
            GameObject retailPrefab = LoadCityPrefab("City_Building_RetailBlock.prefab");
            GameObject skybridgePrefab = LoadCityPrefab("City_Skybridge.prefab");
            GameObject lampPrefab = LoadCityPrefab("City_StreetLamp.prefab");
            GameObject signalPrefab = LoadCityPrefab("City_TrafficSignal.prefab");
            GameObject palmPrefab = LoadCityPrefab("City_PalmTree.prefab");
            GameObject sedanPrefab = LoadCityPrefab("City_TrafficSedan.prefab");

            // Root Organization
            GameObject envRoot = new GameObject("City_Environment_Root");
            GameObject roadsRoot = new GameObject("Roads_And_Sidewalks");
            roadsRoot.transform.SetParent(envRoot.transform);
            GameObject markingsRoot = new GameObject("Road_Markings");
            markingsRoot.transform.SetParent(envRoot.transform);
            GameObject skylineRoot = new GameObject("Skyline_And_Buildings");
            skylineRoot.transform.SetParent(envRoot.transform);
            GameObject propsRoot = new GameObject("Street_Furniture_And_Foliage");
            propsRoot.transform.SetParent(envRoot.transform);

            // 1. Ground Apron (Y = -0.02 m top -> zero coplanar Z-fighting with Y = 0.00 m roads)
            CreateBox("City_Ground_Apron", roadsRoot.transform,
                new Vector3(0f, -0.52f, 150f), new Vector3(1400f, 1.0f, 1600f), Quaternion.identity, groundMat, true);

            // 2. Rideable Road Network (top = Y = 0.00 m)
            // Main Boulevard: 13.5 m wide, Z = -500 -> +750 (1250 m long)
            CreateRoadSlab("MainBoulevard_South", roadsRoot.transform, new Vector3(0f, -0.05f, -312.5f), new Vector3(13.5f, 0.1f, 375f), Quaternion.identity, asphaltMat);
            CreateRoadSlab("WetIntersection_South", roadsRoot.transform, new Vector3(0f, -0.05f, -100f), new Vector3(13.5f, 0.1f, 50f), Quaternion.identity, wetAsphaltMat);
            CreateRoadSlab("MainBoulevard_Mid", roadsRoot.transform, new Vector3(0f, -0.05f, 87.5f), new Vector3(13.5f, 0.1f, 325f), Quaternion.identity, asphaltMat);
            CreateRoadSlab("WetIntersection_Skybridge", roadsRoot.transform, new Vector3(0f, -0.05f, 275f), new Vector3(13.5f, 0.1f, 50f), Quaternion.identity, wetAsphaltMat);
            CreateRoadSlab("MainBoulevard_North", roadsRoot.transform, new Vector3(0f, -0.05f, 525f), new Vector3(13.5f, 0.1f, 450f), Quaternion.identity, asphaltMat);

            // Cross-Street at Z = 0: 7.0 m wide, X = -500 -> +500 (split outside boulevard)
            CreateRoadSlab("CrossStreet_West", roadsRoot.transform, new Vector3(-256.75f, -0.05f, 0f), new Vector3(500f, 0.1f, 7.0f), Quaternion.identity, asphaltMat);
            CreateRoadSlab("CrossStreet_East", roadsRoot.transform, new Vector3(256.75f, -0.05f, 0f), new Vector3(500f, 0.1f, 7.0f), Quaternion.identity, asphaltMat);

            // 45-deg Swept Connector: (0,0,250) -> (350,0,600)
            Vector3 cStart = new Vector3(0f, 0f, 250f);
            Vector3 cEnd = new Vector3(350f, 0f, 600f);
            Vector3 cMid = (cStart + cEnd) * 0.5f;
            float cLen = Vector3.Distance(cStart, cEnd);
            Quaternion cRot = Quaternion.LookRotation((cEnd - cStart).normalized, Vector3.up);
            CreateRoadSlab("Swept45_Connector", roadsRoot.transform, new Vector3(cMid.x, -0.052f, cMid.z), new Vector3(13.5f, 0.1f, cLen), cRot, asphaltMat);

            // Waterfront Road at Z = -500: 7.0 m wide, X = -250 -> +250
            CreateRoadSlab("Waterfront_Road", roadsRoot.transform, new Vector3(0f, -0.05f, -500f), new Vector3(500f, 0.1f, 7.0f), Quaternion.identity, asphaltMat);

            // Sidewalks (top = Y = +0.12 m, outside 13.5 m road width -> X = ±10.25 m)
            CreateRoadSlab("Sidewalk_Main_W", roadsRoot.transform, new Vector3(-10.25f, 0.06f, 125f), new Vector3(7.0f, 0.12f, 1250f), Quaternion.identity, sidewalkMat);
            CreateRoadSlab("Sidewalk_Main_E", roadsRoot.transform, new Vector3(10.25f, 0.06f, 125f), new Vector3(7.0f, 0.12f, 1250f), Quaternion.identity, sidewalkMat);

            // Road Markings (visual only, no colliders)
            Material yellowCenterMat = LoadMat("Mat_City_Traffic_Yellow.mat") ?? laneMarkMat;
            CreateVisualBox("Boulevard_CenterLine_L", markingsRoot.transform, new Vector3(-0.14f, 0.004f, 125f), new Vector3(0.10f, 0.004f, 1240f), Quaternion.identity, yellowCenterMat);
            CreateVisualBox("Boulevard_CenterLine_R", markingsRoot.transform, new Vector3(0.14f, 0.004f, 125f), new Vector3(0.10f, 0.004f, 1240f), Quaternion.identity, yellowCenterMat);
            for (float z = -480f; z <= 720f; z += 14f)
            {
                CreateVisualBox($"LaneDash_W_{z:F0}", markingsRoot.transform, new Vector3(-3.375f, 0.003f, z), new Vector3(0.12f, 0.004f, 4.5f), Quaternion.identity, laneMarkMat);
                CreateVisualBox($"LaneDash_E_{z:F0}", markingsRoot.transform, new Vector3(3.375f, 0.003f, z), new Vector3(0.12f, 0.004f, 4.5f), Quaternion.identity, laneMarkMat);
            }

            // Crosswalks at Z = -100, Z = 0, Z = 275
            float[] crosswalkZs = { -122f, -78f, -8f, 8f, 252f, 298f };
            foreach (float cz in crosswalkZs)
            {
                for (float x = -5.5f; x <= 5.5f; x += 1.1f)
                {
                    CreateVisualBox($"Crosswalk_{cz:F0}_{x:F1}", markingsRoot.transform, new Vector3(x, 0.004f, cz), new Vector3(0.45f, 0.004f, 3.0f), Quaternion.identity, laneMarkMat);
                }
            }

            // Perimeter Safety Barriers
            CreateRoadSlab("Boundary_West", roadsRoot.transform, new Vector3(-180f, 1f, 125f), new Vector3(2f, 2f, 1340f), Quaternion.identity, barrierMat);
            CreateRoadSlab("Boundary_East", roadsRoot.transform, new Vector3(420f, 1f, 125f), new Vector3(2f, 2f, 1340f), Quaternion.identity, barrierMat);
            CreateRoadSlab("Boundary_North", roadsRoot.transform, new Vector3(120f, 1f, 795f), new Vector3(600f, 2f, 2f), Quaternion.identity, barrierMat);
            CreateRoadSlab("Boundary_South", roadsRoot.transform, new Vector3(120f, 1f, -545f), new Vector3(600f, 2f, 2f), Quaternion.identity, barrierMat);

            // 3. Skyline & Modular Buildings along Main Boulevard
            int bIdx = 0;
            for (float z = -420f; z <= 680f; z += 42f)
            {
                if (Mathf.Abs(z) < 22f) continue; // Keep Cross-Street clear

                // West side buildings
                GameObject wPrefab = (bIdx % 3 == 0) ? towerAPrefab : (bIdx % 3 == 1 ? towerBPrefab : retailPrefab);
                InstantiateCityProp(wPrefab, $"Bldg_W_{bIdx}", skylineRoot.transform, new Vector3(-24f, 0f, z), Quaternion.Euler(0f, 90f, 0f), new Vector3(1f, 0.9f + (bIdx % 4) * 0.12f, 1f));

                // East side buildings (skip Swept45 corridor between Z=230 and Z=340)
                if (!(z >= 220f && z <= 350f))
                {
                    GameObject ePrefab = ((bIdx + 1) % 3 == 0) ? towerAPrefab : ((bIdx + 1) % 3 == 1 ? towerBPrefab : retailPrefab);
                    InstantiateCityProp(ePrefab, $"Bldg_E_{bIdx}", skylineRoot.transform, new Vector3(24f, 0f, z), Quaternion.Euler(0f, -90f, 0f), new Vector3(1f, 0.88f + ((bIdx + 2) % 4) * 0.14f, 1f));
                }

                // Second-row skyline towers for depth
                if (bIdx % 2 == 0)
                {
                    InstantiateCityProp(towerAPrefab, $"Skyline_W2_{bIdx}", skylineRoot.transform, new Vector3(-62f, 0f, z + 15f), Quaternion.Euler(0f, 90f, 0f), new Vector3(1.2f, 1.15f + (bIdx % 3) * 0.2f, 1.2f));
                    InstantiateCityProp(towerBPrefab, $"Skyline_E2_{bIdx}", skylineRoot.transform, new Vector3(64f, 0f, z - 12f), Quaternion.Euler(0f, -90f, 0f), new Vector3(1.2f, 1.25f + (bIdx % 3) * 0.18f, 1.2f));
                }
                bIdx++;
            }

            // Elevated Pedestrian Skybridge at Z = +260 m
            InstantiateCityProp(skybridgePrefab, "City_Skybridge_Main", skylineRoot.transform, new Vector3(0f, 0f, 260f), Quaternion.identity, Vector3.one);

            // Distant North Horizon Skyline & Alpine Mountain Backdrop
            for (int i = -4; i <= 4; i++)
            {
                if (i == 0) continue; // Keep central boulevard mountain vista open
                float h = 75f + Mathf.Abs(i) * 18f;
                CreateVisualBox($"DistantSkyline_{i}", skylineRoot.transform, new Vector3(i * 42f, h * 0.5f, 920f + (Mathf.Abs(i) % 2) * 35f), new Vector3(26f, h, 26f), Quaternion.identity, glassTowerMat);
            }
            CreateVisualBox("AlpineBackdrop_Left", skylineRoot.transform, new Vector3(-180f, 110f, 1150f), new Vector3(360f, 220f, 120f), Quaternion.Euler(0f, 18f, 0f), concreteTowerMat);
            CreateVisualBox("AlpineBackdrop_Center", skylineRoot.transform, new Vector3(20f, 145f, 1220f), new Vector3(420f, 290f, 140f), Quaternion.Euler(0f, -12f, 0f), concreteTowerMat);
            CreateVisualBox("AlpineBackdrop_Right", skylineRoot.transform, new Vector3(240f, 115f, 1160f), new Vector3(360f, 230f, 120f), Quaternion.Euler(0f, -24f, 0f), concreteTowerMat);

            // Street Lamps every 25 m & Palm Trees every 35 m
            for (float z = -400f; z <= 700f; z += 25f)
            {
                if (Mathf.Abs(z) < 12f) continue;
                InstantiateCityProp(lampPrefab, $"Lamp_W_{z:F0}", propsRoot.transform, new Vector3(-7.6f, 0.12f, z), Quaternion.Euler(0f, 90f, 0f), Vector3.one);
                InstantiateCityProp(lampPrefab, $"Lamp_E_{z:F0}", propsRoot.transform, new Vector3(7.6f, 0.12f, z), Quaternion.Euler(0f, -90f, 0f), Vector3.one);
            }
            for (float z = -385f; z <= 665f; z += 35f)
            {
                if (Mathf.Abs(z) < 15f) continue;
                InstantiateCityProp(palmPrefab, $"Palm_W_{z:F0}", propsRoot.transform, new Vector3(-9.2f, 0.12f, z + 10f), Quaternion.Euler(0f, z * 1.7f, 0f), Vector3.one);
                InstantiateCityProp(palmPrefab, $"Palm_E_{z:F0}", propsRoot.transform, new Vector3(9.2f, 0.12f, z - 8f), Quaternion.Euler(0f, z * 2.3f, 0f), Vector3.one);
            }

            // Traffic Signals at Intersections (Z = -100, Z = 0, Z = 275)
            var nsRed = new List<Renderer>();
            var nsAmber = new List<Renderer>();
            var nsGreen = new List<Renderer>();
            var ewRed = new List<Renderer>();
            var ewAmber = new List<Renderer>();
            var ewGreen = new List<Renderer>();

            float[] sigZs = { -100f, 0f, 275f };
            foreach (float sz in sigZs)
            {
                GameObject nsSig = InstantiateCityProp(signalPrefab, $"TrafficSignal_NS_{sz:F0}", propsRoot.transform, new Vector3(7.5f, 0.12f, sz + 10f), Quaternion.Euler(0f, -90f, 0f), Vector3.one);
                CollectSignalLenses(nsSig, nsRed, nsAmber, nsGreen);

                GameObject ewSig = InstantiateCityProp(signalPrefab, $"TrafficSignal_EW_{sz:F0}", propsRoot.transform, new Vector3(-7.5f, 0.12f, sz - 10f), Quaternion.Euler(0f, 0f, 0f), Vector3.one);
                CollectSignalLenses(ewSig, ewRed, ewAmber, ewGreen);
            }

            // 4. Player Motorcycle + Rider + Camera + HUD + Quality + Weather
            GameObject bikeRoot = SpawnProductionBikeAndRider(new Vector3(3.2f, 0.02f, -320f), Quaternion.identity);
            var physicsController = bikeRoot.GetComponent<MotorcyclePhysicsController>();
            var inputController = bikeRoot.GetComponent<MotorcycleInputController>();

            SetupCameraAndHud(bikeRoot, physicsController, inputController);

            // QualityTierController + WeatherDirector + CityRouteCheckpointSystem
            GameObject worldSystems = new GameObject("City_World_Systems");
            QualityTierConfigSO qualityCfg = AssetDatabase.LoadAssetAtPath<QualityTierConfigSO>($"{SoBasePath}/QualityTierConfigSO.asset");
            QualityTierController qualityCtrl = worldSystems.AddComponent<QualityTierController>();
            SetField(qualityCtrl, "config", qualityCfg);

            WeatherDirector weatherDir = worldSystems.AddComponent<WeatherDirector>();
            weatherDir.SetConditions(0.25f, new float3(0.4f, 0f, -0.8f));

            CityRouteCheckpointSystem routeSys = worldSystems.AddComponent<CityRouteCheckpointSystem>();
            routeSys.Configure(bikeRoot.transform);

            // 5. Traffic Splines & Pooled Vehicles
            SetupCityTraffic(sedanPrefab, bikeRoot.transform, nsRed, nsAmber, nsGreen, ewRed, ewAmber, ewGreen);

            // 6. Golden Hour Lighting
            ApplyCityLightingPreset(false);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EnsureSceneInBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[CityProductionSceneBuilder] Built production city scene at '{ScenePath}'.");
        }

        private static void EnsureSceneInBuildSettings(string scenePath)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (var s in scenes)
            {
                if (s.path == scenePath)
                {
                    if (!s.enabled)
                    {
                        s.enabled = true;
                        EditorBuildSettings.scenes = scenes.ToArray();
                    }
                    return;
                }
            }
            scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        [MenuItem("MotoVerse/Environments/Lighting - City Golden Hour")]
        public static void ApplyGoldenHourMenu() => ApplyCityLightingPreset(false);

        [MenuItem("MotoVerse/Environments/Lighting - City Night Rain")]
        public static void ApplyNightRainMenu() => ApplyCityLightingPreset(true);

        public static void ApplyCityLightingPreset(bool nightRain)
        {
            Light dirLight = Object.FindFirstObjectByType<Light>();
            if (dirLight != null)
            {
                dirLight.shadows = LightShadows.Soft;
                if (nightRain)
                {
                    dirLight.transform.rotation = Quaternion.Euler(42f, -145f, 0f);
                    dirLight.color = new Color(0.55f, 0.68f, 0.95f);
                    dirLight.intensity = 0.45f;
                }
                else
                {
                    dirLight.transform.rotation = Quaternion.Euler(24f, -32f, 0f);
                    dirLight.color = new Color(1.0f, 0.86f, 0.68f);
                    dirLight.intensity = 1.45f;
                }
            }

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            if (nightRain)
            {
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(0.10f, 0.14f, 0.22f);
                RenderSettings.ambientEquatorColor = new Color(0.16f, 0.18f, 0.26f);
                RenderSettings.ambientGroundColor = new Color(0.06f, 0.07f, 0.10f);
                RenderSettings.fogColor = new Color(0.07f, 0.09f, 0.14f);
                RenderSettings.fogDensity = 0.0038f;
            }
            else
            {
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(0.62f, 0.72f, 0.88f);
                RenderSettings.ambientEquatorColor = new Color(0.82f, 0.68f, 0.56f);
                RenderSettings.ambientGroundColor = new Color(0.22f, 0.22f, 0.24f);
                RenderSettings.fogColor = new Color(0.85f, 0.76f, 0.66f);
                RenderSettings.fogDensity = 0.0011f;
            }

            WeatherDirector weather = Object.FindFirstObjectByType<WeatherDirector>();
            if (weather != null)
            {
                weather.SetConditions(nightRain ? 0.85f : 0.20f, new float3(0.4f, 0f, -0.8f));
            }
        }

        private static GameObject SpawnProductionBikeAndRider(Vector3 position, Quaternion rotation)
        {
            InputSettingsSO inputSettings = AssetDatabase.LoadAssetAtPath<InputSettingsSO>($"{SoBasePath}/InputSettingsSO.asset");
            UnityEngine.InputSystem.InputActionAsset inputActions = AssetDatabase.LoadAssetAtPath<UnityEngine.InputSystem.InputActionAsset>("Assets/MotoVerse/Settings/MotoInputActions.inputactions");
            BikeChassisConfigSO chassisConfig = AssetDatabase.LoadAssetAtPath<BikeChassisConfigSO>($"{SoBasePath}/Physics/BikeChassisConfigSO.asset");
            EnginePowertrainConfigSO engineConfig = AssetDatabase.LoadAssetAtPath<EnginePowertrainConfigSO>($"{SoBasePath}/Physics/EnginePowertrainConfigSO.asset");
            SuspensionConfigSO suspensionConfig = AssetDatabase.LoadAssetAtPath<SuspensionConfigSO>($"{SoBasePath}/Physics/SuspensionConfigSO.asset");
            TyreCompoundConfigSO tyreConfig = AssetDatabase.LoadAssetAtPath<TyreCompoundConfigSO>($"{SoBasePath}/Physics/TyreCompoundConfigSO.asset");
            StabilityAssistConfigSO assistConfig = AssetDatabase.LoadAssetAtPath<StabilityAssistConfigSO>($"{SoBasePath}/Physics/StabilityAssistConfigSO.asset");
            RiderPostureConfigSO riderConfig = AssetDatabase.LoadAssetAtPath<RiderPostureConfigSO>($"{SoBasePath}/RiderPostureConfigSO.asset");

            GameObject bikeRoot = new GameObject("HeroBike_Greybox");
            bikeRoot.transform.SetPositionAndRotation(position, rotation);

            Rigidbody rb = bikeRoot.AddComponent<Rigidbody>();
            rb.mass = chassisConfig != null ? chassisConfig.massKg : 198f;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            BoxCollider chassisCollider = bikeRoot.AddComponent<BoxCollider>();
            chassisCollider.center = new Vector3(0f, 0.68f, 0f);
            chassisCollider.size = new Vector3(0.48f, 0.55f, 1.65f);

            float halfWheelbase = chassisConfig != null ? chassisConfig.wheelbaseM * 0.5f : 0.72f;
            GameObject frontAnchor = new GameObject("FrontAxleAnchor");
            frontAnchor.transform.SetParent(bikeRoot.transform, false);
            frontAnchor.transform.localPosition = new Vector3(0f, 0.375f, halfWheelbase);

            GameObject rearAnchor = new GameObject("RearAxleAnchor");
            rearAnchor.transform.SetParent(bikeRoot.transform, false);
            rearAnchor.transform.localPosition = new Vector3(0f, 0.400f, -halfWheelbase);

            var inputController = bikeRoot.AddComponent<MotorcycleInputController>();
            SetField(inputController, "settings", inputSettings);
            SetField(inputController, "inputActions", inputActions);

            var physicsController = bikeRoot.AddComponent<MotorcyclePhysicsController>();
            SetField(physicsController, "chassisConfig", chassisConfig);
            SetField(physicsController, "engineConfig", engineConfig);
            SetField(physicsController, "suspensionConfig", suspensionConfig);
            SetField(physicsController, "tyreConfig", tyreConfig);
            SetField(physicsController, "assistConfig", assistConfig);
            SetField(physicsController, "inputServiceBehaviour", inputController);
            SetField(physicsController, "frontAxleAnchor", frontAnchor.transform);
            SetField(physicsController, "rearAxleAnchor", rearAnchor.transform);

            GameObject bikePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ProductionVehicleIntegrator.HeroBikePrefabPath);
            GameObject sportBike = PrefabUtility.InstantiatePrefab(bikePrefab, bikeRoot.transform) as GameObject;
            sportBike.name = "HeroBike_Sport01";

            Transform steeringPivot = FindChildRecursive(sportBike.transform, "Steering_Pivot");
            Transform frontForkLower = FindChildRecursive(sportBike.transform, "FrontFork_Lower");
            Transform frontWheelSpin = FindChildRecursive(sportBike.transform, "FrontWheel_Spin") ?? FindChildRecursive(sportBike.transform, "FrontWheel_Hub");
            Transform rearWheelSpin = FindChildRecursive(sportBike.transform, "RearWheel_Spin") ?? FindChildRecursive(sportBike.transform, "RearWheel_Hub");

            SetField(physicsController, "steeringTripleClampPivot", steeringPivot);
            SetField(physicsController, "frontForkLowerPivot", frontForkLower);
            SetField(physicsController, "frontWheelVisual", frontWheelSpin);
            SetField(physicsController, "rearWheelVisual", rearWheelSpin);

            // Instantiate Rider under Chassis_Main
            GameObject riderPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ProductionVehicleIntegrator.RiderPrefabPath);
            Transform chassisMain = FindChildRecursive(sportBike.transform, "Chassis_Main") ?? bikeRoot.transform;
            GameObject riderGo = PrefabUtility.InstantiatePrefab(riderPrefab, chassisMain) as GameObject;
            riderGo.name = "Rider_Sport01";

            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ProductionVehicleIntegrator.RiderControllerPath);
            Avatar riderAvatar = AssetDatabase.LoadAssetAtPath<Avatar>(ProductionVehicleIntegrator.RiderAvatarPath);
            Animator animator = riderGo.GetComponent<Animator>() ?? riderGo.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            if (riderAvatar != null) animator.avatar = riderAvatar;
            animator.applyRootMotion = false;

            Transform handGripL = FindChildRecursive(sportBike.transform, "HandGrip_L");
            Transform handGripR = FindChildRecursive(sportBike.transform, "HandGrip_R");
            Transform footPegL = FindChildRecursive(sportBike.transform, "FootPeg_L");
            Transform footPegR = FindChildRecursive(sportBike.transform, "FootPeg_R");
            Transform lookAhead = FindChildRecursive(sportBike.transform, "LookAhead_Apex_Pivot");
            Transform hips = FindChildRecursive(riderGo.transform, "Hips");
            Transform upperChest = FindChildRecursive(riderGo.transform, "UpperChest");
            Transform head = FindChildRecursive(riderGo.transform, "Head");
            Transform visorMount = FindChildRecursive(riderGo.transform, "HeadVisorMount");

            RiderIkController ikCtrl = riderGo.GetComponent<RiderIkController>() ?? riderGo.AddComponent<RiderIkController>();
            SetField(ikCtrl, "config", riderConfig);
            SetField(ikCtrl, "physicsStateBehaviour", physicsController);
            SetField(ikCtrl, "inputServiceBehaviour", inputController);
            SetField(ikCtrl, "riderRoot", riderGo.transform);
            SetField(ikCtrl, "pelvis", hips);
            SetField(ikCtrl, "torso", upperChest);
            SetField(ikCtrl, "head", head);
            SetField(ikCtrl, "headVisorMount", visorMount);
            SetField(ikCtrl, "lookAheadApexPivot", lookAhead);
            SetField(ikCtrl, "handGripTargetL", handGripL);
            SetField(ikCtrl, "handGripTargetR", handGripR);
            SetField(ikCtrl, "footPegTargetL", footPegL);
            SetField(ikCtrl, "footPegTargetR", footPegR);
            SetField(ikCtrl, "animator", animator);

            RiderAnimationStateDriver animDriver = riderGo.GetComponent<RiderAnimationStateDriver>() ?? riderGo.AddComponent<RiderAnimationStateDriver>();
            SetField(animDriver, "animator", animator);
            SetField(animDriver, "physicsStateBehaviour", physicsController);
            SetField(animDriver, "inputServiceBehaviour", inputController);

            return bikeRoot;
        }

        private static void SetupCameraAndHud(GameObject bikeRoot, MotorcyclePhysicsController physicsController, MotorcycleInputController inputController)
        {
            CameraRigConfigSO cameraConfig = AssetDatabase.LoadAssetAtPath<CameraRigConfigSO>($"{SoBasePath}/CameraRigConfigSO.asset");
            HudConfigSO hudConfig = AssetDatabase.LoadAssetAtPath<HudConfigSO>($"{SoBasePath}/HudConfigSO.asset");
            PanelSettings panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>($"{UiPath}/MotoHudPanelSettings.asset");
            VisualTreeAsset hudUxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>($"{UiPath}/MotoHud.uxml");

            UnityEngine.Camera mainCam = UnityEngine.Camera.main;
            if (mainCam != null)
            {
                mainCam.transform.position = bikeRoot.transform.position + new Vector3(0f, 1.46f, -3.5f);
                mainCam.transform.LookAt(bikeRoot.transform.position + new Vector3(0f, 1.05f, 2.4f));
                var brain = mainCam.GetComponent<CinemachineBrain>() ?? mainCam.gameObject.AddComponent<CinemachineBrain>();
                brain.UpdateMethod = CinemachineBrain.UpdateMethods.LateUpdate;
            }

            GameObject camProxy = new GameObject("CameraFollowProxy");
            camProxy.transform.position = bikeRoot.transform.position;

            GameObject cmGo = new GameObject("CM_ChaseCamera");
            var cmCam = cmGo.AddComponent<CinemachineCamera>();
            cmCam.Target.TrackingTarget = camProxy.transform;
            cmCam.Lens.FieldOfView = cameraConfig != null ? cameraConfig.baseFovDeg : 60f;
            cmCam.Lens.NearClipPlane = 0.1f;
            cmCam.Lens.FarClipPlane = 2000f;

            var cmFollow = cmGo.AddComponent<CinemachineFollow>();
            cmFollow.FollowOffset = new Vector3(0f, cameraConfig != null ? cameraConfig.baseHeightM : 1.45f, -(cameraConfig != null ? cameraConfig.baseDistanceM : 3.2f));

            var cmAim = cmGo.AddComponent<CinemachineRotationComposer>();
            cmAim.TargetOffset = new Vector3(0f, cameraConfig != null ? cameraConfig.lookAheadHeightM : 1.05f, cameraConfig != null ? cameraConfig.lookAheadForwardM : 2.4f);

            var chaseRig = cmGo.AddComponent<ChaseCameraRig>();
            SetField(chaseRig, "config", cameraConfig);
            SetField(chaseRig, "physicsStateBehaviour", physicsController);
            SetField(chaseRig, "chaseCamera", cmCam);
            SetField(chaseRig, "followComponent", cmFollow);
            SetField(chaseRig, "aimComponent", cmAim);
            SetField(chaseRig, "followTargetProxy", camProxy.transform);

            GameObject hudGo = new GameObject("MotoHud");
            var uiDoc = hudGo.AddComponent<UIDocument>();
            uiDoc.panelSettings = panelSettings;
            uiDoc.visualTreeAsset = hudUxml;

            var hudPresenter = hudGo.AddComponent<MotoHudPresenter>();
            SetField(hudPresenter, "config", hudConfig);
            SetField(hudPresenter, "physicsStateBehaviour", physicsController);
            SetField(hudPresenter, "inputServiceBehaviour", inputController);
            SetField(hudPresenter, "uiDocument", uiDoc);
        }

        private static void SetupCityTraffic(
            GameObject sedanPrefab,
            Transform playerTransform,
            List<Renderer> nsRed, List<Renderer> nsAmber, List<Renderer> nsGreen,
            List<Renderer> ewRed, List<Renderer> ewAmber, List<Renderer> ewGreen)
        {
            string cfgPath = $"{SoBasePath}/TrafficSpawnConfigSO.asset";
            TrafficSpawnConfigSO trafficCfg = AssetDatabase.LoadAssetAtPath<TrafficSpawnConfigSO>(cfgPath);
            if (trafficCfg == null)
            {
                trafficCfg = ScriptableObject.CreateInstance<TrafficSpawnConfigSO>();
                AssetDatabase.CreateAsset(trafficCfg, cfgPath);
                EditorUtility.SetDirty(trafficCfg);
            }

            GameObject trafficRoot = new GameObject("CityTrafficManager");
            SplineContainer nbRight = CreateLaneSpline("Lane_NB_Right", trafficRoot.transform,
                new Vector3(3.4f, 0f, -460f), new Vector3(3.4f, 0f, -100f), new Vector3(3.4f, 0f, 275f), new Vector3(3.4f, 0f, 700f));
            SplineContainer nbLeft = CreateLaneSpline("Lane_NB_Left", trafficRoot.transform,
                new Vector3(1.6f, 0f, -460f), new Vector3(1.6f, 0f, -100f), new Vector3(1.6f, 0f, 275f), new Vector3(1.6f, 0f, 700f));
            SplineContainer sbRight = CreateLaneSpline("Lane_SB_Right", trafficRoot.transform,
                new Vector3(-3.4f, 0f, 700f), new Vector3(-3.4f, 0f, 275f), new Vector3(-3.4f, 0f, -100f), new Vector3(-3.4f, 0f, -460f));
            SplineContainer ebCross = CreateLaneSpline("Lane_EB_Cross", trafficRoot.transform,
                new Vector3(-420f, 0f, -1.75f), new Vector3(-120f, 0f, -1.75f), new Vector3(120f, 0f, -1.75f), new Vector3(420f, 0f, -1.75f));

            SplineContainer[] lanes = { nbRight, nbLeft, sbRight, ebCross };

            var simCtrl = trafficRoot.AddComponent<TrafficSimulationController>();
            SetField(simCtrl, "config", trafficCfg);
            SetField(simCtrl, "laneSplines", lanes);
            SetField(simCtrl, "playerReference", playerTransform);

            var sigCtrl = trafficRoot.AddComponent<CityTrafficSignalController>();
            sigCtrl.Configure(10f, 2.5f, 0f);
            sigCtrl.BindLensRenderers(nsRed.ToArray(), nsAmber.ToArray(), nsGreen.ToArray(), ewRed.ToArray(), ewAmber.ToArray(), ewGreen.ToArray());

            var visPool = trafficRoot.AddComponent<CityTrafficVisualPool>();
            visPool.Configure(simCtrl, lanes, sedanPrefab, sigCtrl, playerTransform);
        }

        private static SplineContainer CreateLaneSpline(string name, Transform parent, params Vector3[] pts)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            SplineContainer sc = go.AddComponent<SplineContainer>();
            Spline spline = sc.Spline;
            spline.Clear();
            foreach (Vector3 p in pts)
            {
                spline.Add(new BezierKnot(new float3(p.x, p.y, p.z)), TangentMode.AutoSmooth);
            }
            return sc;
        }

        private static void CollectSignalLenses(GameObject sig, List<Renderer> red, List<Renderer> amber, List<Renderer> green)
        {
            if (sig == null) return;
            foreach (Renderer r in sig.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name.Contains("Lens_Red")) red.Add(r);
                else if (r.name.Contains("Lens_Amber")) amber.Add(r);
                else if (r.name.Contains("Lens_Green")) green.Add(r);
            }
        }

        private static Material LoadMat(string name) => AssetDatabase.LoadAssetAtPath<Material>($"{CityMatsDir}/{name}");
        private static GameObject LoadCityPrefab(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{CityPrefabsDir}/{name}");

        private static GameObject InstantiateCityProp(GameObject prefab, string name, Transform parent, Vector3 pos, Quaternion rot, Vector3 scale)
        {
            if (prefab == null) return null;
            GameObject go = PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject;
            if (go != null)
            {
                go.name = name;
                go.transform.SetPositionAndRotation(pos, rot);
                go.transform.localScale = scale;
            }
            return go;
        }

        private static void CreateRoadSlab(string name, Transform parent, Vector3 center, Vector3 size, Quaternion rot, Material mat)
        {
            CreateBox(name, parent, center, size, rot, mat, true);
        }

        private static void CreateVisualBox(string name, Transform parent, Vector3 center, Vector3 size, Quaternion rot, Material mat)
        {
            CreateBox(name, parent, center, size, rot, mat, false);
        }

        private static void CreateBox(string name, Transform parent, Vector3 center, Vector3 size, Quaternion rot, Material mat, bool withCollider)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(center, rot);
            go.transform.localScale = size;
            go.isStatic = true;
            if (!withCollider)
            {
                Object.DestroyImmediate(go.GetComponent<Collider>());
            }
            Renderer r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
        }

        private static Transform FindChildRecursive(Transform root, string targetName)
        {
            if (root == null) return null;
            if (root.name == targetName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform f = FindChildRecursive(root.GetChild(i), targetName);
                if (f != null) return f;
            }
            return null;
        }

        private static void SetField(Object target, string fieldName, object value)
        {
            if (target == null) return;
            SerializedObject so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(fieldName);
            if (prop != null)
            {
                if (value is Object objVal) prop.objectReferenceValue = objVal;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }
}
