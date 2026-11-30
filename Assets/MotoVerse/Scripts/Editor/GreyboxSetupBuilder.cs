using System.IO;
using MotoVerse.Camera;
using MotoVerse.Input;
using MotoVerse.Physics;
using MotoVerse.RiderIK;
using MotoVerse.UI;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace MotoVerse.Editor
{
    /// <summary>
    /// Native Unity Editor builder for Milestone 2 ScriptableObject configs, InputActions,
    /// UI Toolkit PanelSettings, and the <c>TestTrack_Greybox.unity</c> vertical-slice prototype scene.
    /// </summary>
    public static class GreyboxSetupBuilder
    {
        private const string SoBasePath = "Assets/MotoVerse/ScriptableObjects";
        private const string ScenePath = "Assets/MotoVerse/Scenes/TestTrack_Greybox.unity";
        private const string InputActionsPath = "Assets/MotoVerse/Settings/MotoInputActions.inputactions";
        private const string MaterialsPath = "Assets/MotoVerse/Materials";
        private const string UiPath = "Assets/MotoVerse/UI";

        [MenuItem("MotoVerse/Setup/Build Phase 3 Assets & Greybox Scene")]
        public static void BuildAll()
        {
            EnsureDirectories();

            var inputActions = CreateOrLoadInputActions();
            var inputSettings = CreateOrLoadAsset<InputSettingsSO>($"{SoBasePath}/InputSettingsSO.asset");
            var chassisConfig = CreateOrLoadAsset<BikeChassisConfigSO>($"{SoBasePath}/Physics/BikeChassisConfigSO.asset");
            var engineConfig = CreateOrLoadAsset<EnginePowertrainConfigSO>($"{SoBasePath}/Physics/EnginePowertrainConfigSO.asset");
            var suspensionConfig = CreateOrLoadAsset<SuspensionConfigSO>($"{SoBasePath}/Physics/SuspensionConfigSO.asset");
            var tyreConfig = CreateOrLoadAsset<TyreCompoundConfigSO>($"{SoBasePath}/Physics/TyreCompoundConfigSO.asset");
            var assistConfig = CreateOrLoadAsset<StabilityAssistConfigSO>($"{SoBasePath}/Physics/StabilityAssistConfigSO.asset");
            var cameraConfig = CreateOrLoadAsset<CameraRigConfigSO>($"{SoBasePath}/CameraRigConfigSO.asset");
            var riderConfig = CreateOrLoadAsset<RiderPostureConfigSO>($"{SoBasePath}/RiderPostureConfigSO.asset");
            var hudConfig = CreateOrLoadAsset<HudConfigSO>($"{SoBasePath}/HudConfigSO.asset");
            var panelSettings = CreateOrLoadPanelSettings($"{UiPath}/MotoHudPanelSettings.asset");

            // Ensure updated CameraRigConfigSO defaults are applied cleanly
            cameraConfig.baseHeightM = 1.45f;
            cameraConfig.lookAheadHeightM = 1.05f;
            cameraConfig.lookAheadForwardM = 2.40f;
            EditorUtility.SetDirty(cameraConfig);

            engineConfig.BakeTorqueLut();
            EditorUtility.SetDirty(engineConfig);
            AssetDatabase.SaveAssets();

            BuildGreyboxScene(
                inputSettings,
                inputActions,
                chassisConfig,
                engineConfig,
                suspensionConfig,
                tyreConfig,
                assistConfig,
                cameraConfig,
                riderConfig,
                hudConfig,
                panelSettings);

            Debug.Log("[GreyboxSetupBuilder] Milestone 2 assets and TestTrack_Greybox.unity built successfully.");
        }

        private static void EnsureDirectories()
        {
            string[] dirs =
            {
                SoBasePath,
                $"{SoBasePath}/Physics",
                "Assets/MotoVerse/Settings",
                "Assets/MotoVerse/Scenes",
                MaterialsPath,
                UiPath
            };

            foreach (string d in dirs)
            {
                if (!Directory.Exists(d)) Directory.CreateDirectory(d);
            }
        }

        private static T CreateOrLoadAsset<T>(string assetPath) where T : ScriptableObject
        {
            T existing = AssetDatabase.LoadAssetAtPath<T>(assetPath);
            if (existing != null) return existing;

            T instance = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(instance, assetPath);
            EditorUtility.SetDirty(instance);
            return instance;
        }

        private static PanelSettings CreateOrLoadPanelSettings(string assetPath)
        {
            PanelSettings ps = AssetDatabase.LoadAssetAtPath<PanelSettings>(assetPath);
            if (ps == null)
            {
                ps = ScriptableObject.CreateInstance<PanelSettings>();
                AssetDatabase.CreateAsset(ps, assetPath);
            }

            ps.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            ps.referenceResolution = new Vector2Int(1920, 1080);
            ps.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            ps.match = 0.5f;
            ps.clearColor = false;
            EditorUtility.SetDirty(ps);
            return ps;
        }

        private static InputActionAsset CreateOrLoadInputActions()
        {
            const string json = @"{
    ""name"": ""MotoInputActions"",
    ""maps"": [
        {
            ""name"": ""Riding"",
            ""id"": ""6e2f91b0-4f7c-4f88-a76f-7f95a1e90101"",
            ""actions"": [
                { ""name"": ""Steer"", ""type"": ""Value"", ""id"": ""6e2f91b0-4f7c-4f88-a76f-00000000a101"", ""expectedControlType"": ""Axis"", ""processors"": """", ""interactions"": """", ""initialStateCheck"": true },
                { ""name"": ""Throttle"", ""type"": ""Value"", ""id"": ""6e2f91b0-4f7c-4f88-a76f-00000000a102"", ""expectedControlType"": ""Axis"", ""processors"": """", ""interactions"": """", ""initialStateCheck"": true },
                { ""name"": ""FrontBrake"", ""type"": ""Value"", ""id"": ""6e2f91b0-4f7c-4f88-a76f-00000000a103"", ""expectedControlType"": ""Axis"", ""processors"": """", ""interactions"": """", ""initialStateCheck"": true },
                { ""name"": ""RearBrake"", ""type"": ""Value"", ""id"": ""6e2f91b0-4f7c-4f88-a76f-00000000a104"", ""expectedControlType"": ""Axis"", ""processors"": """", ""interactions"": """", ""initialStateCheck"": true },
                { ""name"": ""Clutch"", ""type"": ""Value"", ""id"": ""6e2f91b0-4f7c-4f88-a76f-00000000a105"", ""expectedControlType"": ""Axis"", ""processors"": """", ""interactions"": """", ""initialStateCheck"": true },
                { ""name"": ""ShiftUp"", ""type"": ""Button"", ""id"": ""6e2f91b0-4f7c-4f88-a76f-00000000a106"", ""expectedControlType"": ""Button"", ""processors"": """", ""interactions"": """", ""initialStateCheck"": false },
                { ""name"": ""ShiftDown"", ""type"": ""Button"", ""id"": ""6e2f91b0-4f7c-4f88-a76f-00000000a107"", ""expectedControlType"": ""Button"", ""processors"": """", ""interactions"": """", ""initialStateCheck"": false },
                { ""name"": ""RiderTuck"", ""type"": ""Button"", ""id"": ""6e2f91b0-4f7c-4f88-a76f-00000000a108"", ""expectedControlType"": ""Button"", ""processors"": """", ""interactions"": """", ""initialStateCheck"": false },
                { ""name"": ""CameraSwitch"", ""type"": ""Button"", ""id"": ""6e2f91b0-4f7c-4f88-a76f-00000000a109"", ""expectedControlType"": ""Button"", ""processors"": """", ""interactions"": """", ""initialStateCheck"": false },
                { ""name"": ""LookBack"", ""type"": ""Button"", ""id"": ""6e2f91b0-4f7c-4f88-a76f-00000000a110"", ""expectedControlType"": ""Button"", ""processors"": """", ""interactions"": """", ""initialStateCheck"": false },
                { ""name"": ""RespawnReset"", ""type"": ""Button"", ""id"": ""6e2f91b0-4f7c-4f88-a76f-00000000a111"", ""expectedControlType"": ""Button"", ""processors"": """", ""interactions"": """", ""initialStateCheck"": false },
                { ""name"": ""ToggleDebugHud"", ""type"": ""Button"", ""id"": ""6e2f91b0-4f7c-4f88-a76f-00000000a112"", ""expectedControlType"": ""Button"", ""processors"": """", ""interactions"": """", ""initialStateCheck"": false }
            ],
            ""bindings"": [
                { ""name"": ""AD"", ""id"": ""6e2f91b0-4f7c-4f88-a76f-00000000b101"", ""path"": ""1DAxis"", ""interactions"": """", ""processors"": """", ""groups"": """", ""action"": ""Steer"", ""isComposite"": true, ""isPartOfComposite"": false },
                { ""name"": ""negative"", ""id"": ""6e2f91b0-4f7c-4f88-a76f-00000000b102"", ""path"": ""<Keyboard>/a"", ""interactions"": """", ""processors"": """", ""groups"": """", ""action"": ""Steer"", ""isComposite"": false, ""isPartOfComposite"": true },
                { ""name"": ""positive"", ""id"": ""6e2f91b0-4f7c-4f88-a76f-00000000b103"", ""path"": ""<Keyboard>/d"", ""interactions"": """", ""processors"": """", ""groups"": """", ""action"": ""Steer"", ""isComposite"": false, ""isPartOfComposite"": true },
                { ""name"": """", ""id"": ""6e2f91b0-4f7c-4f88-a76f-00000000b104"", ""path"": ""<Gamepad>/leftStick/x"", ""interactions"": """", ""processors"": """", ""groups"": """", ""action"": ""Steer"", ""isComposite"": false, ""isPartOfComposite"": false },
                { ""name"": """", ""id"": ""6e2f91b0-4f7c-4f88-a76f-00000000b105"", ""path"": ""<Keyboard>/w"", ""interactions"": """", ""processors"": """", ""groups"": """", ""action"": ""Throttle"", ""isComposite"": false, ""isPartOfComposite"": false },
                { ""name"": """", ""id"": ""6e2f91b0-4f7c-4f88-a76f-00000000b106"", ""path"": ""<Gamepad>/rightTrigger"", ""interactions"": """", ""processors"": """", ""groups"": """", ""action"": ""Throttle"", ""isComposite"": false, ""isPartOfComposite"": false },
                { ""name"": """", ""id"": ""6e2f91b0-4f7c-4f88-a76f-00000000b107"", ""path"": ""<Keyboard>/s"", ""interactions"": """", ""processors"": """", ""groups"": """", ""action"": ""FrontBrake"", ""isComposite"": false, ""isPartOfComposite"": false },
                { ""name"": """", ""id"": ""6e2f91b0-4f7c-4f88-a76f-00000000b108"", ""path"": ""<Gamepad>/leftTrigger"", ""interactions"": """", ""processors"": """", ""groups"": """", ""action"": ""FrontBrake"", ""isComposite"": false, ""isPartOfComposite"": false },
                { ""name"": """", ""id"": ""6e2f91b0-4f7c-4f88-a76f-00000000b109"", ""path"": ""<Keyboard>/space"", ""interactions"": """", ""processors"": """", ""groups"": """", ""action"": ""RearBrake"", ""isComposite"": false, ""isPartOfComposite"": false },
                { ""name"": """", ""id"": ""6e2f91b0-4f7c-4f88-a76f-00000000b110"", ""path"": ""<Gamepad>/rightShoulder"", ""interactions"": """", ""processors"": """", ""groups"": """", ""action"": ""RearBrake"", ""isComposite"": false, ""isPartOfComposite"": false },
                { ""name"": """", ""id"": ""6e2f91b0-4f7c-4f88-a76f-00000000b111"", ""path"": ""<Keyboard>/leftShift"", ""interactions"": """", ""processors"": """", ""groups"": """", ""action"": ""Clutch"", ""isComposite"": false, ""isPartOfComposite"": false },
                { ""name"": """", ""id"": ""6e2f91b0-4f7c-4f88-a76f-00000000b112"", ""path"": ""<Gamepad>/leftShoulder"", ""interactions"": """", ""processors"": """", ""groups"": """", ""action"": ""Clutch"", ""isComposite"": false, ""isPartOfComposite"": false },
                { ""name"": """", ""id"": ""6e2f91b0-4f7c-4f88-a76f-00000000b113"", ""path"": ""<Keyboard>/e"", ""interactions"": """", ""processors"": """", ""groups"": """", ""action"": ""ShiftUp"", ""isComposite"": false, ""isPartOfComposite"": false },
                { ""name"": """", ""id"": ""6e2f91b0-4f7c-4f88-a76f-00000000b114"", ""path"": ""<Gamepad>/buttonSouth"", ""interactions"": """", ""processors"": """", ""groups"": """", ""action"": ""ShiftUp"", ""isComposite"": false, ""isPartOfComposite"": false },
                { ""name"": """", ""id"": ""6e2f91b0-4f7c-4f88-a76f-00000000b115"", ""path"": ""<Keyboard>/q"", ""interactions"": """", ""processors"": """", ""groups"": """", ""action"": ""ShiftDown"", ""isComposite"": false, ""isPartOfComposite"": false },
                { ""name"": """", ""id"": ""6e2f91b0-4f7c-4f88-a76f-00000000b116"", ""path"": ""<Gamepad>/buttonWest"", ""interactions"": """", ""processors"": """", ""groups"": """", ""action"": ""ShiftDown"", ""isComposite"": false, ""isPartOfComposite"": false },
                { ""name"": """", ""id"": ""6e2f91b0-4f7c-4f88-a76f-00000000b117"", ""path"": ""<Keyboard>/c"", ""interactions"": """", ""processors"": """", ""groups"": """", ""action"": ""RiderTuck"", ""isComposite"": false, ""isPartOfComposite"": false },
                { ""name"": """", ""id"": ""6e2f91b0-4f7c-4f88-a76f-00000000b118"", ""path"": ""<Gamepad>/leftStickPress"", ""interactions"": """", ""processors"": """", ""groups"": """", ""action"": ""RiderTuck"", ""isComposite"": false, ""isPartOfComposite"": false },
                { ""name"": """", ""id"": ""6e2f91b0-4f7c-4f88-a76f-00000000b119"", ""path"": ""<Keyboard>/v"", ""interactions"": """", ""processors"": """", ""groups"": """", ""action"": ""CameraSwitch"", ""isComposite"": false, ""isPartOfComposite"": false },
                { ""name"": """", ""id"": ""6e2f91b0-4f7c-4f88-a76f-00000000b120"", ""path"": ""<Gamepad>/dpad/up"", ""interactions"": """", ""processors"": """", ""groups"": """", ""action"": ""CameraSwitch"", ""isComposite"": false, ""isPartOfComposite"": false },
                { ""name"": """", ""id"": ""6e2f91b0-4f7c-4f88-a76f-00000000b121"", ""path"": ""<Keyboard>/b"", ""interactions"": """", ""processors"": """", ""groups"": """", ""action"": ""LookBack"", ""isComposite"": false, ""isPartOfComposite"": false },
                { ""name"": """", ""id"": ""6e2f91b0-4f7c-4f88-a76f-00000000b122"", ""path"": ""<Keyboard>/r"", ""interactions"": """", ""processors"": """", ""groups"": """", ""action"": ""RespawnReset"", ""isComposite"": false, ""isPartOfComposite"": false },
                { ""name"": """", ""id"": ""6e2f91b0-4f7c-4f88-a76f-00000000b123"", ""path"": ""<Keyboard>/f3"", ""interactions"": """", ""processors"": """", ""groups"": """", ""action"": ""ToggleDebugHud"", ""isComposite"": false, ""isPartOfComposite"": false }
            ]
        }
    ],
    ""controlSchemes"": []
}";
            File.WriteAllText(InputActionsPath, json);
            AssetDatabase.ImportAsset(InputActionsPath, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
        }

        private static Material CreateUrpMaterial(string name, Color baseColor, float metallic, float smoothness, Color? emission = null)
        {
            string path = $"{MaterialsPath}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, path);
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
            else mat.color = baseColor;

            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);

            if (emission.HasValue && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void BuildGreyboxScene(
            InputSettingsSO inputSettings,
            InputActionAsset inputActions,
            BikeChassisConfigSO chassisConfig,
            EnginePowertrainConfigSO engineConfig,
            SuspensionConfigSO suspensionConfig,
            TyreCompoundConfigSO tyreConfig,
            StabilityAssistConfigSO assistConfig,
            CameraRigConfigSO cameraConfig,
            RiderPostureConfigSO riderConfig,
            HudConfigSO hudConfig,
            PanelSettings panelSettings)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // Reload assets after NewScene so NewSceneMode.Single never unloads references
            inputSettings = AssetDatabase.LoadAssetAtPath<InputSettingsSO>($"{SoBasePath}/InputSettingsSO.asset");
            inputActions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            chassisConfig = AssetDatabase.LoadAssetAtPath<BikeChassisConfigSO>($"{SoBasePath}/Physics/BikeChassisConfigSO.asset");
            engineConfig = AssetDatabase.LoadAssetAtPath<EnginePowertrainConfigSO>($"{SoBasePath}/Physics/EnginePowertrainConfigSO.asset");
            suspensionConfig = AssetDatabase.LoadAssetAtPath<SuspensionConfigSO>($"{SoBasePath}/Physics/SuspensionConfigSO.asset");
            tyreConfig = AssetDatabase.LoadAssetAtPath<TyreCompoundConfigSO>($"{SoBasePath}/Physics/TyreCompoundConfigSO.asset");
            assistConfig = AssetDatabase.LoadAssetAtPath<StabilityAssistConfigSO>($"{SoBasePath}/Physics/StabilityAssistConfigSO.asset");
            cameraConfig = AssetDatabase.LoadAssetAtPath<CameraRigConfigSO>($"{SoBasePath}/CameraRigConfigSO.asset");
            riderConfig = AssetDatabase.LoadAssetAtPath<RiderPostureConfigSO>($"{SoBasePath}/RiderPostureConfigSO.asset");
            hudConfig = AssetDatabase.LoadAssetAtPath<HudConfigSO>($"{SoBasePath}/HudConfigSO.asset");
            panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>($"{UiPath}/MotoHudPanelSettings.asset");
            VisualTreeAsset hudUxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>($"{UiPath}/MotoHud.uxml");

            // Track & Vehicle Materials
            Material groundMat = CreateUrpMaterial("Greybox_Ground", new Color(0.24f, 0.26f, 0.28f), 0.0f, 0.20f);
            Material asphaltMat = CreateUrpMaterial("Greybox_Asphalt", new Color(0.11f, 0.11f, 0.13f), 0.0f, 0.35f);
            Material kerbMat = CreateUrpMaterial("Greybox_KerbStripe", new Color(0.85f, 0.85f, 0.88f), 0.0f, 0.30f);
            Material wallMat = CreateUrpMaterial("Greybox_Boundary", new Color(0.75f, 0.25f, 0.20f), 0.1f, 0.30f);
            Material markerMat = CreateUrpMaterial("Greybox_Marker", new Color(0.95f, 0.80f, 0.15f), 0.1f, 0.40f);

            Material paintBlueMat = CreateUrpMaterial("Greybox_BikePaint_Blue", new Color(0.12f, 0.48f, 0.88f), 0.25f, 0.78f);
            Material frameCharcoalMat = CreateUrpMaterial("Greybox_Frame_Charcoal", new Color(0.14f, 0.15f, 0.17f), 0.55f, 0.45f);
            Material goldForkMat = CreateUrpMaterial("Greybox_Fork_AnodizedGold", new Color(0.83f, 0.64f, 0.22f), 0.88f, 0.76f);
            Material metalSteelMat = CreateUrpMaterial("Greybox_Metal_Steel", new Color(0.62f, 0.65f, 0.68f), 0.90f, 0.72f);
            Material rubberMatteMat = CreateUrpMaterial("Greybox_Rubber_Matte", new Color(0.06f, 0.06f, 0.07f), 0.0f, 0.28f);
            Material screenTintMat = CreateUrpMaterial("Greybox_Windscreen_Tint", new Color(0.05f, 0.08f, 0.12f), 0.1f, 0.92f);
            Material headlightMat = CreateUrpMaterial("Greybox_Headlight_Emissive", new Color(0.95f, 0.98f, 1.0f), 0f, 0.9f, new Color(2.8f, 3.0f, 3.2f));
            Material taillightMat = CreateUrpMaterial("Greybox_Taillight_Emissive", new Color(0.85f, 0.08f, 0.06f), 0f, 0.8f, new Color(2.6f, 0.15f, 0.10f));
            Material riderSuitMat = CreateUrpMaterial("Greybox_Rider_Suit", new Color(0.18f, 0.20f, 0.24f), 0.05f, 0.35f);
            Material riderHelmetMat = CreateUrpMaterial("Greybox_Rider_Helmet", new Color(0.92f, 0.94f, 0.96f), 0.15f, 0.82f);

            // Warm golden-hour directional light
            Light dirLight = Object.FindFirstObjectByType<Light>();
            if (dirLight != null)
            {
                dirLight.transform.rotation = Quaternion.Euler(36f, -35f, 0f);
                dirLight.intensity = 1.25f;
                dirLight.shadows = LightShadows.Soft;
            }

            // 1. Track Environment (Ground top = -0.02m, Road top = 0.00m -> ZERO coplanar Z-fighting)
            GameObject envRoot = new GameObject("Track_Greybox_Environment");

            CreateBoxSegment("Ground_Apron", envRoot.transform,
                new Vector3(125f, -0.52f, 500f), new Vector3(620f, 1.0f, 1520f), Quaternion.identity, groundMat);

            CreateBoxSegment("MainStraight_1000m", envRoot.transform,
                new Vector3(0f, -0.05f, 500f), new Vector3(16f, 0.1f, 1000f), Quaternion.identity, asphaltMat);
            CreateBoxSegment("MainStraight_Centerline", envRoot.transform,
                new Vector3(0f, -0.048f, 500f), new Vector3(0.18f, 0.1f, 1000f), Quaternion.identity, kerbMat);

            CreateBoxSegment("BackStraight_1000m", envRoot.transform,
                new Vector3(250f, -0.05f, 500f), new Vector3(16f, 0.1f, 1000f), Quaternion.identity, asphaltMat);

            BuildCurveArc("Turn1_North_R125m", envRoot.transform, new Vector3(125f, -0.05f, 1000f), 125f, 16f, 0f, 180f, 24, asphaltMat);
            BuildCurveArc("Turn2_South_R125m", envRoot.transform, new Vector3(125f, -0.05f, 0f), 125f, 16f, 180f, 360f, 24, asphaltMat);

            CreateBoxSegment("Boundary_West", envRoot.transform, new Vector3(-165f, 1f, 500f), new Vector3(1f, 2f, 1480f), Quaternion.identity, wallMat);
            CreateBoxSegment("Boundary_East", envRoot.transform, new Vector3(415f, 1f, 500f), new Vector3(1f, 2f, 1480f), Quaternion.identity, wallMat);
            CreateBoxSegment("Boundary_North", envRoot.transform, new Vector3(125f, 1f, 1240f), new Vector3(580f, 2f, 1f), Quaternion.identity, wallMat);
            CreateBoxSegment("Boundary_South", envRoot.transform, new Vector3(125f, 1f, -240f), new Vector3(580f, 2f, 1f), Quaternion.identity, wallMat);

            GameObject markersRoot = new GameObject("Distance_Markers");
            markersRoot.transform.SetParent(envRoot.transform);
            for (int z = 0; z <= 1000; z += 100)
            {
                CreateBoxSegment($"Marker_{z}m_L", markersRoot.transform, new Vector3(-9.5f, 1.0f, z), new Vector3(0.4f, 2.0f, 0.4f), Quaternion.identity, markerMat);
                CreateBoxSegment($"Marker_{z}m_R", markersRoot.transform, new Vector3(9.5f, 1.0f, z), new Vector3(0.4f, 2.0f, 0.4f), Quaternion.identity, markerMat);
            }

            // 2. Improved Greybox Motorcycle Rig (static sag matched so BikePosY ~= 0.00m on road)
            GameObject bikeRoot = new GameObject("HeroBike_Greybox");
            bikeRoot.transform.position = new Vector3(0f, 0.01f, 10f);

            Rigidbody rb = bikeRoot.AddComponent<Rigidbody>();
            rb.mass = chassisConfig.massKg;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            BoxCollider chassisCollider = bikeRoot.AddComponent<BoxCollider>();
            chassisCollider.center = new Vector3(0f, 0.68f, 0f);
            chassisCollider.size = new Vector3(0.48f, 0.55f, 1.65f);

            // Wheel probe anchors calibrated to static ride sag (~0.050m front, ~0.029m rear)
            GameObject frontAnchor = new GameObject("FrontAxleAnchor");
            frontAnchor.transform.SetParent(bikeRoot.transform, false);
            frontAnchor.transform.localPosition = new Vector3(0f, 0.375f, chassisConfig.wheelbaseM * 0.5f);

            GameObject rearAnchor = new GameObject("RearAxleAnchor");
            rearAnchor.transform.SetParent(bikeRoot.transform, false);
            rearAnchor.transform.localPosition = new Vector3(0f, 0.400f, -chassisConfig.wheelbaseM * 0.5f);

            // Greybox Chassis Visuals (no colliders)
            GameObject chassisVis = new GameObject("Greybox_Chassis_Visuals");
            chassisVis.transform.SetParent(bikeRoot.transform, false);

            CreateVisualPrimitive("Frame_Main", PrimitiveType.Cube, chassisVis.transform, new Vector3(0f, 0.68f, 0.04f), new Vector3(12f, 0f, 0f), new Vector3(0.28f, 0.16f, 0.78f), frameCharcoalMat);
            CreateVisualPrimitive("EngineBlock_V4", PrimitiveType.Cube, chassisVis.transform, new Vector3(0f, 0.44f, 0.04f), Vector3.zero, new Vector3(0.34f, 0.30f, 0.44f), frameCharcoalMat);
            CreateVisualPrimitive("Radiator_Core", PrimitiveType.Cube, chassisVis.transform, new Vector3(0f, 0.50f, 0.34f), new Vector3(-18f, 0f, 0f), new Vector3(0.30f, 0.24f, 0.06f), metalSteelMat);
            CreateVisualPrimitive("BellyPan_Lower", PrimitiveType.Cube, chassisVis.transform, new Vector3(0f, 0.26f, 0.06f), new Vector3(-4f, 0f, 0f), new Vector3(0.30f, 0.12f, 0.68f), frameCharcoalMat);
            CreateVisualPrimitive("Exhaust_Canister_R", PrimitiveType.Cylinder, chassisVis.transform, new Vector3(0.20f, 0.34f, -0.44f), new Vector3(74f, 8f, 0f), new Vector3(0.10f, 0.24f, 0.10f), metalSteelMat);
            CreateVisualPrimitive("FuelTank_Main", PrimitiveType.Cube, chassisVis.transform, new Vector3(0f, 0.87f, 0.14f), new Vector3(-10f, 0f, 0f), new Vector3(0.34f, 0.22f, 0.48f), paintBlueMat);
            CreateVisualPrimitive("FuelTank_Shoulder_Upper", PrimitiveType.Capsule, chassisVis.transform, new Vector3(0f, 0.94f, 0.18f), new Vector3(80f, 0f, 0f), new Vector3(0.30f, 0.22f, 0.18f), paintBlueMat);
            CreateVisualPrimitive("RiderSeat_Pad", PrimitiveType.Cube, chassisVis.transform, new Vector3(0f, 0.80f, -0.24f), new Vector3(4f, 0f, 0f), new Vector3(0.26f, 0.07f, 0.36f), rubberMatteMat);
            CreateVisualPrimitive("Subframe_Rear", PrimitiveType.Cube, chassisVis.transform, new Vector3(0f, 0.82f, -0.50f), new Vector3(-14f, 0f, 0f), new Vector3(0.20f, 0.09f, 0.52f), frameCharcoalMat);
            CreateVisualPrimitive("TailSection_Cowl", PrimitiveType.Cube, chassisVis.transform, new Vector3(0f, 0.91f, -0.58f), new Vector3(-16f, 0f, 0f), new Vector3(0.24f, 0.12f, 0.46f), paintBlueMat);
            CreateVisualPrimitive("Taillight_Brake_Emissive", PrimitiveType.Cube, chassisVis.transform, new Vector3(0f, 0.94f, -0.81f), new Vector3(-16f, 0f, 0f), new Vector3(0.16f, 0.045f, 0.03f), taillightMat);
            CreateVisualPrimitive("FrontFairing_Nose", PrimitiveType.Cube, chassisVis.transform, new Vector3(0f, 0.84f, 0.54f), new Vector3(22f, 0f, 0f), new Vector3(0.32f, 0.22f, 0.32f), paintBlueMat);
            CreateVisualPrimitive("SideFairing_L", PrimitiveType.Cube, chassisVis.transform, new Vector3(-0.18f, 0.62f, 0.26f), new Vector3(14f, -6f, 0f), new Vector3(0.06f, 0.36f, 0.56f), paintBlueMat);
            CreateVisualPrimitive("SideFairing_R", PrimitiveType.Cube, chassisVis.transform, new Vector3(0.18f, 0.62f, 0.26f), new Vector3(14f, 6f, 0f), new Vector3(0.06f, 0.36f, 0.56f), paintBlueMat);
            CreateVisualPrimitive("Windscreen_Tinted", PrimitiveType.Cube, chassisVis.transform, new Vector3(0f, 1.03f, 0.48f), new Vector3(42f, 0f, 0f), new Vector3(0.26f, 0.24f, 0.025f), screenTintMat);
            CreateVisualPrimitive("Headlight_Emissive_L", PrimitiveType.Cube, chassisVis.transform, new Vector3(-0.09f, 0.83f, 0.69f), new Vector3(12f, -10f, 0f), new Vector3(0.09f, 0.045f, 0.03f), headlightMat);
            CreateVisualPrimitive("Headlight_Emissive_R", PrimitiveType.Cube, chassisVis.transform, new Vector3(0.09f, 0.83f, 0.69f), new Vector3(12f, 10f, 0f), new Vector3(0.09f, 0.045f, 0.03f), headlightMat);
            CreateVisualPrimitive("RearsetBracket_L", PrimitiveType.Cube, chassisVis.transform, new Vector3(-0.17f, 0.40f, -0.22f), Vector3.zero, new Vector3(0.03f, 0.08f, 0.14f), frameCharcoalMat);
            CreateVisualPrimitive("Footpeg_L", PrimitiveType.Cylinder, chassisVis.transform, new Vector3(-0.24f, 0.38f, -0.24f), new Vector3(0f, 0f, 90f), new Vector3(0.035f, 0.07f, 0.035f), metalSteelMat);
            CreateVisualPrimitive("RearsetBracket_R", PrimitiveType.Cube, chassisVis.transform, new Vector3(0.17f, 0.40f, -0.22f), Vector3.zero, new Vector3(0.03f, 0.08f, 0.14f), frameCharcoalMat);
            CreateVisualPrimitive("Footpeg_R", PrimitiveType.Cylinder, chassisVis.transform, new Vector3(0.24f, 0.38f, -0.24f), new Vector3(0f, 0f, 90f), new Vector3(0.035f, 0.07f, 0.035f), metalSteelMat);

            // Swingarm & Rear Wheel Hub
            GameObject swingarmPivot = new GameObject("Swingarm_Pivot");
            swingarmPivot.transform.SetParent(bikeRoot.transform, false);
            swingarmPivot.transform.localPosition = new Vector3(0f, 0.36f, -0.22f);
            CreateVisualPrimitive("Swingarm_Beam_L", PrimitiveType.Cube, swingarmPivot.transform, new Vector3(-0.125f, -0.025f, -0.25f), new Vector3(-6f, 0f, 0f), new Vector3(0.045f, 0.08f, 0.54f), frameCharcoalMat);
            CreateVisualPrimitive("Swingarm_Beam_R", PrimitiveType.Cube, swingarmPivot.transform, new Vector3(0.125f, -0.025f, -0.25f), new Vector3(-6f, 0f, 0f), new Vector3(0.045f, 0.08f, 0.54f), frameCharcoalMat);
            CreateVisualPrimitive("RearShock_Mono", PrimitiveType.Cylinder, swingarmPivot.transform, new Vector3(0f, 0.14f, -0.08f), new Vector3(32f, 0f, 0f), new Vector3(0.065f, 0.13f, 0.065f), goldForkMat);
            CreateVisualPrimitive("RearBrake_Caliper", PrimitiveType.Cube, swingarmPivot.transform, new Vector3(0.105f, -0.01f, -0.44f), Vector3.zero, new Vector3(0.04f, 0.07f, 0.08f), goldForkMat);

            GameObject rearHub = new GameObject("RearWheel_Hub");
            rearHub.transform.SetParent(swingarmPivot.transform, false);
            rearHub.transform.localPosition = new Vector3(0f, -0.05f, -0.50f);
            CreateVisualPrimitive("RearTyre_Cylinder", PrimitiveType.Cylinder, rearHub.transform, Vector3.zero, new Vector3(0f, 0f, 90f), new Vector3(chassisConfig.rearTyreRadiusM * 2f, 0.095f, chassisConfig.rearTyreRadiusM * 2f), rubberMatteMat);
            CreateVisualPrimitive("RearRim_Cylinder", PrimitiveType.Cylinder, rearHub.transform, Vector3.zero, new Vector3(0f, 0f, 90f), new Vector3(0.43f, 0.098f, 0.43f), metalSteelMat);
            CreateVisualPrimitive("RearBrake_Disc", PrimitiveType.Cylinder, rearHub.transform, new Vector3(0.10f, 0f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.24f, 0.006f, 0.24f), metalSteelMat);

            // Steering Head Rake (-24 deg) -> TripleClamp -> Fork Lower -> Front Wheel Hub
            GameObject steeringHeadRake = new GameObject("SteeringHead_Rake");
            steeringHeadRake.transform.SetParent(bikeRoot.transform, false);
            steeringHeadRake.transform.localPosition = new Vector3(0f, 0.885f, 0.460f);
            steeringHeadRake.transform.localRotation = Quaternion.Euler(-chassisConfig.frontRakeDeg, 0f, 0f);

            GameObject tripleClamp = new GameObject("TripleClamp_Pivot");
            tripleClamp.transform.SetParent(steeringHeadRake.transform, false);
            CreateVisualPrimitive("TripleClamp_Upper", PrimitiveType.Cube, tripleClamp.transform, Vector3.zero, Vector3.zero, new Vector3(0.26f, 0.03f, 0.09f), metalSteelMat);
            CreateVisualPrimitive("TripleClamp_Lower", PrimitiveType.Cube, tripleClamp.transform, new Vector3(0f, -0.16f, 0f), Vector3.zero, new Vector3(0.26f, 0.035f, 0.09f), frameCharcoalMat);
            CreateVisualPrimitive("DashTFT_Block", PrimitiveType.Cube, tripleClamp.transform, new Vector3(0f, 0.06f, 0.09f), new Vector3(-35f, 0f, 0f), new Vector3(0.14f, 0.08f, 0.025f), frameCharcoalMat);
            CreateVisualPrimitive("Handlebar_ClipOn_L", PrimitiveType.Cylinder, tripleClamp.transform, new Vector3(-0.21f, 0.02f, -0.02f), new Vector3(0f, 14f, 82f), new Vector3(0.03f, 0.14f, 0.03f), metalSteelMat);
            CreateVisualPrimitive("Grip_L", PrimitiveType.Cylinder, tripleClamp.transform, new Vector3(-0.31f, 0.00f, -0.04f), new Vector3(0f, 14f, 82f), new Vector3(0.036f, 0.065f, 0.036f), rubberMatteMat);
            CreateVisualPrimitive("Handlebar_ClipOn_R", PrimitiveType.Cylinder, tripleClamp.transform, new Vector3(0.21f, 0.02f, -0.02f), new Vector3(0f, -14f, 98f), new Vector3(0.03f, 0.14f, 0.03f), metalSteelMat);
            CreateVisualPrimitive("Grip_R", PrimitiveType.Cylinder, tripleClamp.transform, new Vector3(0.31f, 0.00f, -0.04f), new Vector3(0f, -14f, 98f), new Vector3(0.036f, 0.065f, 0.036f), rubberMatteMat);
            CreateVisualPrimitive("ForkUpper_Stanchion_L", PrimitiveType.Cylinder, tripleClamp.transform, new Vector3(-0.105f, -0.18f, 0f), Vector3.zero, new Vector3(0.052f, 0.19f, 0.052f), goldForkMat);
            CreateVisualPrimitive("ForkUpper_Stanchion_R", PrimitiveType.Cylinder, tripleClamp.transform, new Vector3(0.105f, -0.18f, 0f), Vector3.zero, new Vector3(0.052f, 0.19f, 0.052f), goldForkMat);

            GameObject ikHandL = CreateEmptyChild("IK_Hand_L", tripleClamp.transform, new Vector3(-0.31f, 0.03f, -0.04f));
            GameObject ikHandR = CreateEmptyChild("IK_Hand_R", tripleClamp.transform, new Vector3(0.31f, 0.03f, -0.04f));
            GameObject ikFootL = CreateEmptyChild("IK_Foot_L", bikeRoot.transform, new Vector3(-0.24f, 0.40f, -0.24f));
            GameObject ikFootR = CreateEmptyChild("IK_Foot_R", bikeRoot.transform, new Vector3(0.24f, 0.40f, -0.24f));
            GameObject lookAheadPivot = CreateEmptyChild("LookAhead_Apex_Pivot", bikeRoot.transform, new Vector3(0f, 1.32f, 12f));

            GameObject forkLower = new GameObject("FrontFork_Lower");
            forkLower.transform.SetParent(tripleClamp.transform, false);
            forkLower.transform.localPosition = new Vector3(0f, -0.64f, 0f);
            CreateVisualPrimitive("ForkLower_Slider_L", PrimitiveType.Cylinder, forkLower.transform, new Vector3(-0.105f, 0.16f, 0f), Vector3.zero, new Vector3(0.042f, 0.17f, 0.042f), metalSteelMat);
            CreateVisualPrimitive("ForkLower_Slider_R", PrimitiveType.Cylinder, forkLower.transform, new Vector3(0.105f, 0.16f, 0f), Vector3.zero, new Vector3(0.042f, 0.17f, 0.042f), metalSteelMat);
            CreateVisualPrimitive("FrontFender_Body", PrimitiveType.Cube, forkLower.transform, new Vector3(0f, 0.31f, 0.04f), new Vector3(10f, 0f, 0f), new Vector3(0.15f, 0.04f, 0.36f), paintBlueMat);
            CreateVisualPrimitive("FrontBrake_Caliper_L", PrimitiveType.Cube, forkLower.transform, new Vector3(-0.085f, 0.08f, -0.11f), Vector3.zero, new Vector3(0.045f, 0.09f, 0.07f), goldForkMat);
            CreateVisualPrimitive("FrontBrake_Caliper_R", PrimitiveType.Cube, forkLower.transform, new Vector3(0.085f, 0.08f, -0.11f), Vector3.zero, new Vector3(0.045f, 0.09f, 0.07f), goldForkMat);

            GameObject frontHub = new GameObject("FrontWheel_Hub");
            frontHub.transform.SetParent(forkLower.transform, false);
            CreateVisualPrimitive("FrontTyre_Cylinder", PrimitiveType.Cylinder, frontHub.transform, Vector3.zero, new Vector3(0f, 0f, 90f), new Vector3(chassisConfig.frontTyreRadiusM * 2f, 0.060f, chassisConfig.frontTyreRadiusM * 2f), rubberMatteMat);
            CreateVisualPrimitive("FrontRim_Cylinder", PrimitiveType.Cylinder, frontHub.transform, Vector3.zero, new Vector3(0f, 0f, 90f), new Vector3(0.42f, 0.063f, 0.42f), metalSteelMat);
            CreateVisualPrimitive("FrontBrake_Disc_L", PrimitiveType.Cylinder, frontHub.transform, new Vector3(-0.070f, 0f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.32f, 0.005f, 0.32f), metalSteelMat);
            CreateVisualPrimitive("FrontBrake_Disc_R", PrimitiveType.Cylinder, frontHub.transform, new Vector3(0.070f, 0f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.32f, 0.005f, 0.32f), metalSteelMat);

            // Controllers on HeroBike_Greybox
            var inputController = bikeRoot.AddComponent<MotorcycleInputController>();
            WireField(inputController, "settings", inputSettings);
            WireField(inputController, "inputActions", inputActions);

            var physicsController = bikeRoot.AddComponent<MotorcyclePhysicsController>();
            WireField(physicsController, "chassisConfig", chassisConfig);
            WireField(physicsController, "engineConfig", engineConfig);
            WireField(physicsController, "suspensionConfig", suspensionConfig);
            WireField(physicsController, "tyreConfig", tyreConfig);
            WireField(physicsController, "assistConfig", assistConfig);
            WireField(physicsController, "inputServiceBehaviour", inputController);
            WireField(physicsController, "frontAxleAnchor", frontAnchor.transform);
            WireField(physicsController, "rearAxleAnchor", rearAnchor.transform);
            WireField(physicsController, "steeringTripleClampPivot", tripleClamp.transform);
            WireField(physicsController, "frontForkLowerPivot", forkLower.transform);
            WireField(physicsController, "frontWheelVisual", frontHub.transform);
            WireField(physicsController, "rearWheelVisual", rearHub.transform);

            // 3. Articulated Greybox Rider Proxy (MotoVerse.RiderIK, zero colliders)
            BuildGreyboxRider(
                bikeRoot.transform, riderConfig, physicsController, inputController,
                ikHandL.transform, ikHandR.transform, ikFootL.transform, ikFootR.transform,
                lookAheadPivot.transform, riderSuitMat, riderHelmetMat, screenTintMat);

            // 4. Cinemachine 3.1.7 Chase Camera Setup
            UnityEngine.Camera mainCam = UnityEngine.Camera.main;
            if (mainCam != null)
            {
                mainCam.transform.position = new Vector3(0f, 1.46f, 10f - cameraConfig.baseDistanceM);
                mainCam.transform.LookAt(new Vector3(0f, 1.05f, 12.4f));
                var brain = mainCam.GetComponent<CinemachineBrain>() ?? mainCam.gameObject.AddComponent<CinemachineBrain>();
                brain.UpdateMethod = CinemachineBrain.UpdateMethods.LateUpdate;
            }

            GameObject camProxy = new GameObject("CameraFollowProxy");
            camProxy.transform.position = bikeRoot.transform.position;

            GameObject cmGo = new GameObject("CM_ChaseCamera");
            cmGo.transform.position = new Vector3(0f, 1.46f, 10f - cameraConfig.baseDistanceM);
            var cmCam = cmGo.AddComponent<CinemachineCamera>();
            cmCam.Priority = 10;
            cmCam.Lens.FieldOfView = cameraConfig.baseFovDeg;
            cmCam.Target = new CameraTarget
            {
                TrackingTarget = camProxy.transform,
                LookAtTarget = camProxy.transform,
                CustomLookAtTarget = true
            };

            var cmFollow = cmGo.AddComponent<CinemachineFollow>();
            cmFollow.FollowOffset = new Vector3(0f, cameraConfig.baseHeightM, -cameraConfig.baseDistanceM);
            var tracker = cmFollow.TrackerSettings;
            tracker.BindingMode = Unity.Cinemachine.TargetTracking.BindingMode.LockToTargetWithWorldUp;
            tracker.PositionDamping = new Vector3(0.06f, 0.10f, 0.05f);
            tracker.RotationDamping = new Vector3(0f, 0.12f, 0f);
            cmFollow.TrackerSettings = tracker;

            var cmComposer = cmGo.AddComponent<CinemachineRotationComposer>();
            cmComposer.TargetOffset = new Vector3(0f, cameraConfig.lookAheadHeightM, cameraConfig.lookAheadForwardM);
            cmComposer.Damping = new Vector2(0.08f, 0.10f);
            cmComposer.CenterOnActivate = true;
            var lookahead = cmComposer.Lookahead;
            lookahead.Enabled = false;
            cmComposer.Lookahead = lookahead;

            var chaseRig = cmGo.AddComponent<ChaseCameraRig>();
            WireField(chaseRig, "config", cameraConfig);
            WireField(chaseRig, "physicsStateBehaviour", physicsController);
            WireField(chaseRig, "chaseCamera", cmCam);
            WireField(chaseRig, "followComponent", cmFollow);
            WireField(chaseRig, "aimComponent", cmComposer);
            WireField(chaseRig, "followTargetProxy", camProxy.transform);

            // 5. UI Toolkit HUD
            GameObject hudGo = new GameObject("MotoHud");
            var uiDoc = hudGo.AddComponent<UIDocument>();
            uiDoc.panelSettings = panelSettings;
            uiDoc.visualTreeAsset = hudUxml;

            var hudPresenter = hudGo.AddComponent<MotoHudPresenter>();
            WireField(hudPresenter, "config", hudConfig);
            WireField(hudPresenter, "physicsStateBehaviour", physicsController);
            WireField(hudPresenter, "inputServiceBehaviour", inputController);
            WireField(hudPresenter, "uiDocument", uiDoc);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
        }

        private static void BuildGreyboxRider(
            Transform bikeRoot,
            RiderPostureConfigSO riderConfig,
            MotorcyclePhysicsController physicsController,
            MotorcycleInputController inputController,
            Transform ikHandL, Transform ikHandR,
            Transform ikFootL, Transform ikFootR,
            Transform lookAheadPivot,
            Material suitMat, Material helmetMat, Material visorMat)
        {
            GameObject riderRoot = CreateEmptyChild("Rider_Root", bikeRoot, Vector3.zero);
            GameObject pelvis = CreateEmptyChild("Rider_Pelvis", riderRoot.transform, riderConfig.pelvisSeatLocalPos);
            CreateVisualPrimitive("Pelvis_Vis", PrimitiveType.Capsule, pelvis.transform, Vector3.zero, new Vector3(0f, 0f, 90f), new Vector3(0.20f, 0.12f, 0.22f), suitMat);

            GameObject torso = CreateEmptyChild("Rider_Torso", pelvis.transform, new Vector3(0f, 0.10f, 0f));
            CreateVisualPrimitive("Torso_Vis", PrimitiveType.Capsule, torso.transform, new Vector3(0f, 0.20f, 0f), Vector3.zero, new Vector3(0.24f, 0.22f, 0.18f), suitMat);

            GameObject head = CreateEmptyChild("Rider_Head", torso.transform, new Vector3(0f, 0.44f, 0.04f));
            CreateVisualPrimitive("Helmet_Vis", PrimitiveType.Sphere, head.transform, new Vector3(0f, 0.06f, 0f), Vector3.zero, new Vector3(0.23f, 0.24f, 0.27f), helmetMat);
            CreateVisualPrimitive("Helmet_Visor_Vis", PrimitiveType.Cube, head.transform, new Vector3(0f, 0.06f, 0.11f), Vector3.zero, new Vector3(0.16f, 0.08f, 0.06f), visorMat);
            GameObject visorMount = CreateEmptyChild("Rider_Head_VisorMount", head.transform, new Vector3(0f, 0.06f, 0.14f));

            // Arms
            GameObject uArmL = CreateEmptyChild("Rider_UpperArm_L", torso.transform, new Vector3(-0.19f, 0.34f, 0f));
            CreateVisualPrimitive("UpperArm_Vis_L", PrimitiveType.Capsule, uArmL.transform, new Vector3(0f, -0.14f, 0f), Vector3.zero, new Vector3(0.085f, 0.14f, 0.085f), suitMat);
            GameObject fArmL = CreateEmptyChild("Rider_Forearm_L", uArmL.transform, new Vector3(0f, -0.28f, 0f));
            CreateVisualPrimitive("Forearm_Vis_L", PrimitiveType.Capsule, fArmL.transform, new Vector3(0f, -0.13f, 0f), Vector3.zero, new Vector3(0.075f, 0.13f, 0.075f), suitMat);
            GameObject elbowHintL = CreateEmptyChild("Rider_ElbowHint_L", torso.transform, new Vector3(-0.34f, 0.08f, -0.15f));

            GameObject uArmR = CreateEmptyChild("Rider_UpperArm_R", torso.transform, new Vector3(0.19f, 0.34f, 0f));
            CreateVisualPrimitive("UpperArm_Vis_R", PrimitiveType.Capsule, uArmR.transform, new Vector3(0f, -0.14f, 0f), Vector3.zero, new Vector3(0.085f, 0.14f, 0.085f), suitMat);
            GameObject fArmR = CreateEmptyChild("Rider_Forearm_R", uArmR.transform, new Vector3(0f, -0.28f, 0f));
            CreateVisualPrimitive("Forearm_Vis_R", PrimitiveType.Capsule, fArmR.transform, new Vector3(0f, -0.13f, 0f), Vector3.zero, new Vector3(0.075f, 0.13f, 0.075f), suitMat);
            GameObject elbowHintR = CreateEmptyChild("Rider_ElbowHint_R", torso.transform, new Vector3(0.34f, 0.08f, -0.15f));

            // Legs
            GameObject thighL = CreateEmptyChild("Rider_Thigh_L", pelvis.transform, new Vector3(-0.11f, -0.02f, 0f));
            CreateVisualPrimitive("Thigh_Vis_L", PrimitiveType.Capsule, thighL.transform, new Vector3(0f, -0.21f, 0f), Vector3.zero, new Vector3(0.12f, 0.21f, 0.12f), suitMat);
            GameObject shinL = CreateEmptyChild("Rider_Shin_L", thighL.transform, new Vector3(0f, -0.42f, 0f));
            CreateVisualPrimitive("Shin_Vis_L", PrimitiveType.Capsule, shinL.transform, new Vector3(0f, -0.20f, 0f), Vector3.zero, new Vector3(0.095f, 0.20f, 0.095f), suitMat);
            GameObject kneeHintL = CreateEmptyChild("Rider_KneeHint_L", pelvis.transform, new Vector3(-0.24f, -0.18f, 0.42f));

            GameObject thighR = CreateEmptyChild("Rider_Thigh_R", pelvis.transform, new Vector3(0.11f, -0.02f, 0f));
            CreateVisualPrimitive("Thigh_Vis_R", PrimitiveType.Capsule, thighR.transform, new Vector3(0f, -0.21f, 0f), Vector3.zero, new Vector3(0.12f, 0.21f, 0.12f), suitMat);
            GameObject shinR = CreateEmptyChild("Rider_Shin_R", thighR.transform, new Vector3(0f, -0.42f, 0f));
            CreateVisualPrimitive("Shin_Vis_R", PrimitiveType.Capsule, shinR.transform, new Vector3(0f, -0.20f, 0f), Vector3.zero, new Vector3(0.095f, 0.20f, 0.095f), suitMat);
            GameObject kneeHintR = CreateEmptyChild("Rider_KneeHint_R", pelvis.transform, new Vector3(0.24f, -0.18f, 0.42f));

            var ikCtrl = riderRoot.AddComponent<RiderIkController>();
            WireField(ikCtrl, "config", riderConfig);
            WireField(ikCtrl, "physicsStateBehaviour", physicsController);
            WireField(ikCtrl, "inputServiceBehaviour", inputController);
            WireField(ikCtrl, "riderRoot", riderRoot.transform);
            WireField(ikCtrl, "pelvis", pelvis.transform);
            WireField(ikCtrl, "torso", torso.transform);
            WireField(ikCtrl, "head", head.transform);
            WireField(ikCtrl, "headVisorMount", visorMount.transform);
            WireField(ikCtrl, "lookAheadApexPivot", lookAheadPivot);
            WireField(ikCtrl, "handGripTargetL", ikHandL);
            WireField(ikCtrl, "handGripTargetR", ikHandR);
            WireField(ikCtrl, "footPegTargetL", ikFootL);
            WireField(ikCtrl, "footPegTargetR", ikFootR);
            WireField(ikCtrl, "upperArmL", uArmL.transform);
            WireField(ikCtrl, "forearmL", fArmL.transform);
            WireField(ikCtrl, "elbowHintL", elbowHintL.transform);
            WireField(ikCtrl, "upperArmR", uArmR.transform);
            WireField(ikCtrl, "forearmR", fArmR.transform);
            WireField(ikCtrl, "elbowHintR", elbowHintR.transform);
            WireField(ikCtrl, "thighL", thighL.transform);
            WireField(ikCtrl, "shinL", shinL.transform);
            WireField(ikCtrl, "kneeHintL", kneeHintL.transform);
            WireField(ikCtrl, "thighR", thighR.transform);
            WireField(ikCtrl, "shinR", shinR.transform);
            WireField(ikCtrl, "kneeHintR", kneeHintR.transform);
        }

        private static GameObject CreateEmptyChild(string name, Transform parent, Vector3 localPos)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go;
        }

        private static GameObject CreateVisualPrimitive(
            string name, PrimitiveType type, Transform parent,
            Vector3 localPos, Vector3 localEuler, Vector3 localScale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            Collider col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.transform.localScale = localScale;
            Renderer r = go.GetComponent<Renderer>();
            if (r != null)
            {
                r.sharedMaterial = mat;
                r.shadowCastingMode = ShadowCastingMode.On;
            }
            return go;
        }

        private static void CreateBoxSegment(string name, Transform parent, Vector3 pos, Vector3 scale, Quaternion rot, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, rot);
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void BuildCurveArc(string name, Transform parent, Vector3 center, float radius, float width, float startDeg, float endDeg, int segments, Material mat)
        {
            GameObject arcRoot = new GameObject(name);
            arcRoot.transform.SetParent(parent, false);

            float stepDeg = (endDeg - startDeg) / segments;
            float chordLen = 2f * radius * Mathf.Sin(stepDeg * 0.5f * Mathf.Deg2Rad) + 0.8f;

            for (int i = 0; i < segments; i++)
            {
                float midDeg = startDeg + (i + 0.5f) * stepDeg;
                float rad = midDeg * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(
                    center.x - Mathf.Cos(rad) * radius,
                    center.y,
                    center.z + Mathf.Sin(rad) * radius);
                Vector3 tangent = new Vector3(Mathf.Sin(rad), 0f, Mathf.Cos(rad)).normalized;
                Quaternion rot = Quaternion.LookRotation(tangent, Vector3.up);
                CreateBoxSegment($"{name}_Seg{i:D2}", arcRoot.transform, pos, new Vector3(width, 0.1f, chordLen), rot, mat);
            }
        }

        private static void WireField(Object target, string fieldName, Object value)
        {
            if (target == null || value == null)
            {
                Debug.LogError($"[GreyboxSetupBuilder] WireField failed for {fieldName}: target={target}, value={value}");
                return;
            }
            var so = new SerializedObject(target);
            var prop = so.FindProperty(fieldName);
            if (prop != null)
            {
                prop.objectReferenceValue = value;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(target);
            }
            else
            {
                Debug.LogError($"[GreyboxSetupBuilder] Property '{fieldName}' not found on {target.GetType().Name}");
            }
        }
    }
}
