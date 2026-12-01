using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace MotoVerse.Editor
{
    /// <summary>
    /// Builds the production-ready visual prefab <c>HeroBike_Sport01.prefab</c> from
    /// procedurally sculpted LOD0/LOD1/LOD2 meshes, enforcing the canonical node hierarchy,
    /// 7-slot URP material architecture, and <c>LODGroup</c> cross-fade setup.
    /// Zero colliders or Rigidbodies are attached so <c>HeroBike_Greybox</c> owns physics.
    /// </summary>
    public static class SportbikePrefabBuilder
    {
        public const string PrefabOutputPath = "Assets/MotoVerse/Art/Motorcycles/MV_Sport01/HeroBike_Sport01.prefab";
        private const string MaterialsDir = "Assets/MotoVerse/Materials";

        private struct BikeMaterials
        {
            public Material PaintClearcoat;
            public Material CarbonMatte;
            public Material MetalBrushed;
            public Material MetalAnodized;
            public Material BrakeRotorSteel;
            public Material TyreRubber;
            public Material WindscreenGlass;
            public Material HeadlightEmissive;
            public Material TaillightEmissive;
            public Material TurnSignalEmissive;
            public Material DashEmissive;
        }

        [MenuItem("MotoVerse/Art/Build Hero Sportbike Prefab")]
        public static GameObject BuildHeroSportbikePrefab()
        {
            SportbikeMeshGenerator.EnsureOutputDirectory();
            string prefabDir = Path.GetDirectoryName(PrefabOutputPath)?.Replace("\\", "/");
            if (!string.IsNullOrEmpty(prefabDir) && !Directory.Exists(prefabDir))
                Directory.CreateDirectory(prefabDir);

            BikeMaterials mats = LoadMaterials();

            // Pre-generate & save LOD0, LOD1, LOD2 meshes
            Mesh[] tankMeshes = new Mesh[3];
            Mesh[] fairingMeshes = new Mesh[3];
            Mesh[] tailMeshes = new Mesh[3];
            Mesh[] screenMeshes = new Mesh[3];
            Mesh[] frameMeshes = new Mesh[3];
            Mesh[] exhaustMeshes = new Mesh[3];
            Mesh[] frontTyreMeshes = new Mesh[3];
            Mesh[] rearTyreMeshes = new Mesh[3];
            Mesh[] frontRimMeshes = new Mesh[3];
            Mesh[] rearRimMeshes = new Mesh[3];
            Mesh[] frontRotorMeshes = new Mesh[3];
            Mesh[] rearRotorMeshes = new Mesh[3];
            Mesh[] caliperMeshes = new Mesh[3];
            Mesh[] swingarmMeshes = new Mesh[3];
            Mesh[] shockMeshes = new Mesh[3];
            Mesh[] tripleClampMeshes = new Mesh[3];
            Mesh[] forkUpperMeshes = new Mesh[3];
            Mesh[] forkLowerMeshes = new Mesh[3];
            Mesh[] handlebarMeshes = new Mesh[3];
            Mesh[] leverLMeshes = new Mesh[3];
            Mesh[] leverRMeshes = new Mesh[3];
            Mesh[] mirrorLMeshes = new Mesh[3];
            Mesh[] mirrorRMeshes = new Mesh[3];
            Mesh[] fenderMeshes = new Mesh[3];
            Mesh[] sprocketMeshes = new Mesh[3];
            Mesh[] pegLMeshes = new Mesh[3];
            Mesh[] pegRMeshes = new Mesh[3];
            Mesh[] dashMeshes = new Mesh[3];
            Mesh[] chainMeshes = new Mesh[3];
            Mesh[] drlMeshes = new Mesh[3];
            Mesh[] headMainMeshes = new Mesh[3];
            Mesh[] tailLightMeshes = new Mesh[3];
            Mesh[] turnSigMeshes = new Mesh[3];

            for (int lod = 0; lod < 3; lod++)
            {
                tankMeshes[lod] = SportbikeMeshGenerator.SaveMeshAsset(SportbikeMeshGenerator.CreateSculptedFuelTank(lod), $"MV_Sport01_FuelTank_LOD{lod}");
                fairingMeshes[lod] = SportbikeMeshGenerator.SaveMeshAsset(SportbikeMeshGenerator.CreateFrontCowlAndFairing(lod), $"MV_Sport01_FrontFairing_LOD{lod}");
                tailMeshes[lod] = SportbikeMeshGenerator.SaveMeshAsset(SportbikeMeshGenerator.CreateTailSectionAndSeat(lod), $"MV_Sport01_TailAndSeat_LOD{lod}");
                screenMeshes[lod] = SportbikeMeshGenerator.SaveMeshAsset(SportbikeMeshGenerator.CreateWindscreen(lod), $"MV_Sport01_Windscreen_LOD{lod}");
                frameMeshes[lod] = SportbikeMeshGenerator.SaveMeshAsset(SportbikeMeshGenerator.CreatePerimeterFrameAndEngine(lod), $"MV_Sport01_FrameEngine_LOD{lod}");
                exhaustMeshes[lod] = SportbikeMeshGenerator.SaveMeshAsset(SportbikeMeshGenerator.CreateExhaustSystem(lod), $"MV_Sport01_Exhaust_LOD{lod}");
                frontTyreMeshes[lod] = SportbikeMeshGenerator.SaveMeshAsset(SportbikeMeshGenerator.CreateContouredTyre(0.300f, 0.120f, 0.216f, lod), $"MV_Sport01_FrontTyre_LOD{lod}");
                rearTyreMeshes[lod] = SportbikeMeshGenerator.SaveMeshAsset(SportbikeMeshGenerator.CreateContouredTyre(0.310f, 0.185f, 0.216f, lod), $"MV_Sport01_RearTyre_LOD{lod}");
                frontRimMeshes[lod] = SportbikeMeshGenerator.SaveMeshAsset(SportbikeMeshGenerator.CreateTenSpokeAlloyRim(0.216f, 0.120f, lod), $"MV_Sport01_FrontRim_LOD{lod}");
                rearRimMeshes[lod] = SportbikeMeshGenerator.SaveMeshAsset(SportbikeMeshGenerator.CreateTenSpokeAlloyRim(0.216f, 0.185f, lod), $"MV_Sport01_RearRim_LOD{lod}");
                frontRotorMeshes[lod] = SportbikeMeshGenerator.SaveMeshAsset(SportbikeMeshGenerator.CreateBrakeRotor(0.160f, 0.108f, 0.005f, lod), $"MV_Sport01_FrontRotor_LOD{lod}");
                rearRotorMeshes[lod] = SportbikeMeshGenerator.SaveMeshAsset(SportbikeMeshGenerator.CreateBrakeRotor(0.120f, 0.072f, 0.005f, lod), $"MV_Sport01_RearRotor_LOD{lod}");
                caliperMeshes[lod] = SportbikeMeshGenerator.SaveMeshAsset(SportbikeMeshGenerator.CreateRadialCaliper(lod), $"MV_Sport01_Caliper_LOD{lod}");
                swingarmMeshes[lod] = SportbikeMeshGenerator.SaveMeshAsset(SportbikeMeshGenerator.CreateSwingarm(lod), $"MV_Sport01_Swingarm_LOD{lod}");
                shockMeshes[lod] = SportbikeMeshGenerator.SaveMeshAsset(SportbikeMeshGenerator.CreateMonoshock(lod), $"MV_Sport01_Monoshock_LOD{lod}");
                tripleClampMeshes[lod] = SportbikeMeshGenerator.SaveMeshAsset(SportbikeMeshGenerator.CreateTripleClamp(lod), $"MV_Sport01_TripleClamp_LOD{lod}");
                forkUpperMeshes[lod] = SportbikeMeshGenerator.SaveMeshAsset(SportbikeMeshGenerator.CreateForkUpper(lod), $"MV_Sport01_ForkUpper_LOD{lod}");
                forkLowerMeshes[lod] = SportbikeMeshGenerator.SaveMeshAsset(SportbikeMeshGenerator.CreateForkLower(lod), $"MV_Sport01_ForkLower_LOD{lod}");
                handlebarMeshes[lod] = SportbikeMeshGenerator.SaveMeshAsset(SportbikeMeshGenerator.CreateHandlebars(lod), $"MV_Sport01_Handlebars_LOD{lod}");
                leverLMeshes[lod] = SportbikeMeshGenerator.SaveMeshAsset(SportbikeMeshGenerator.CreateLever(lod, false), $"MV_Sport01_LeverL_LOD{lod}");
                leverRMeshes[lod] = SportbikeMeshGenerator.SaveMeshAsset(SportbikeMeshGenerator.CreateLever(lod, true), $"MV_Sport01_LeverR_LOD{lod}");
                mirrorLMeshes[lod] = SportbikeMeshGenerator.SaveMeshAsset(SportbikeMeshGenerator.CreateAeroMirror(lod, false), $"MV_Sport01_MirrorL_LOD{lod}");
                mirrorRMeshes[lod] = SportbikeMeshGenerator.SaveMeshAsset(SportbikeMeshGenerator.CreateAeroMirror(lod, true), $"MV_Sport01_MirrorR_LOD{lod}");
                fenderMeshes[lod] = SportbikeMeshGenerator.SaveMeshAsset(SportbikeMeshGenerator.CreateFrontFender(lod), $"MV_Sport01_FrontFender_LOD{lod}");
                sprocketMeshes[lod] = SportbikeMeshGenerator.SaveMeshAsset(SportbikeMeshGenerator.CreateRearSprocket(0.102f, lod), $"MV_Sport01_RearSprocket_LOD{lod}");
                pegLMeshes[lod] = SportbikeMeshGenerator.SaveMeshAsset(SportbikeMeshGenerator.CreateFootPeg(lod, false), $"MV_Sport01_FootPegL_LOD{lod}");
                pegRMeshes[lod] = SportbikeMeshGenerator.SaveMeshAsset(SportbikeMeshGenerator.CreateFootPeg(lod, true), $"MV_Sport01_FootPegR_LOD{lod}");
                dashMeshes[lod] = SportbikeMeshGenerator.SaveMeshAsset(SportbikeMeshGenerator.CreateDashClusterScreen(lod), $"MV_Sport01_DashCluster_LOD{lod}");
                chainMeshes[lod] = SportbikeMeshGenerator.SaveMeshAsset(SportbikeMeshGenerator.CreateChainStrip(lod), $"MV_Sport01_ChainScroll_LOD{lod}");
                drlMeshes[lod] = SportbikeMeshGenerator.SaveMeshAsset(SportbikeMeshGenerator.CreateLedHeadlightDrl(lod), $"MV_Sport01_HeadlightDRL_LOD{lod}");
                headMainMeshes[lod] = SportbikeMeshGenerator.SaveMeshAsset(SportbikeMeshGenerator.CreateLedHeadlightMain(lod), $"MV_Sport01_HeadlightMain_LOD{lod}");
                tailLightMeshes[lod] = SportbikeMeshGenerator.SaveMeshAsset(SportbikeMeshGenerator.CreateLedTaillight(lod), $"MV_Sport01_Taillight_LOD{lod}");
                turnSigMeshes[lod] = SportbikeMeshGenerator.SaveMeshAsset(SportbikeMeshGenerator.CreateTurnSignal(lod), $"MV_Sport01_TurnSignal_LOD{lod}");
            }

            AssetDatabase.SaveAssets();

            var lodRenderers = new List<Renderer>[3]
            {
                new List<Renderer>(48),
                new List<Renderer>(48),
                new List<Renderer>(48)
            };

            // Root: HeroBike_Sport01 (HeroBike_Root, origin (0,0,0), +Z forward, +Y up)
            GameObject root = new GameObject("HeroBike_Sport01");

            // Chassis_Main
            GameObject chassisMain = CreateNode("Chassis_Main", root.transform, Vector3.zero, Vector3.zero);
            AddLodMeshes("FuelTank", chassisMain.transform, Vector3.zero, Vector3.zero, tankMeshes, new[] { mats.PaintClearcoat, mats.CarbonMatte }, lodRenderers);
            AddLodMeshes("FrontFairing", chassisMain.transform, Vector3.zero, Vector3.zero, fairingMeshes, new[] { mats.PaintClearcoat, mats.CarbonMatte }, lodRenderers);
            AddLodMeshes("TailAndSeat", chassisMain.transform, Vector3.zero, Vector3.zero, tailMeshes, new[] { mats.PaintClearcoat, mats.TyreRubber }, lodRenderers);
            AddLodMeshes("Windscreen", chassisMain.transform, Vector3.zero, Vector3.zero, screenMeshes, new[] { mats.WindscreenGlass }, lodRenderers);
            AddLodMeshes("FrameAndEngine", chassisMain.transform, Vector3.zero, Vector3.zero, frameMeshes, new[] { mats.MetalBrushed, mats.CarbonMatte }, lodRenderers);

            GameObject dashCluster = CreateNode("DashCluster_Screen", chassisMain.transform, new Vector3(0f, 0.995f, 0.495f), new Vector3(-38f, 0f, 0f));
            AddLodMeshes("DashScreen", dashCluster.transform, Vector3.zero, Vector3.zero, dashMeshes, new[] { mats.DashEmissive }, lodRenderers);

            GameObject taillight = CreateNode("Taillight_Brake_Emissive", chassisMain.transform, new Vector3(0f, 0.945f, -0.865f), Vector3.zero);
            AddLodMeshes("Taillight", taillight.transform, Vector3.zero, Vector3.zero, tailLightMeshes, new[] { mats.TaillightEmissive }, lodRenderers);

            GameObject turnRearL = CreateNode("TurnSignal_Rear_L", chassisMain.transform, new Vector3(-0.095f, 0.915f, -0.835f), new Vector3(0f, -15f, 0f));
            AddLodMeshes("TurnRearL", turnRearL.transform, Vector3.zero, Vector3.zero, turnSigMeshes, new[] { mats.TurnSignalEmissive }, lodRenderers);

            GameObject turnRearR = CreateNode("TurnSignal_Rear_R", chassisMain.transform, new Vector3(0.095f, 0.915f, -0.835f), new Vector3(0f, 15f, 0f));
            AddLodMeshes("TurnRearR", turnRearR.transform, Vector3.zero, Vector3.zero, turnSigMeshes, new[] { mats.TurnSignalEmissive }, lodRenderers);

            GameObject exhaustAsm = CreateNode("Exhaust_Assembly", chassisMain.transform, Vector3.zero, Vector3.zero);
            AddLodMeshes("Exhaust", exhaustAsm.transform, Vector3.zero, Vector3.zero, exhaustMeshes, new[] { mats.MetalBrushed, mats.CarbonMatte }, lodRenderers);

            CreateNode("Pelvis_Seat", chassisMain.transform, new Vector3(0f, 0.840f, -0.140f), Vector3.zero);

            GameObject footPegL = CreateNode("FootPeg_L", chassisMain.transform, new Vector3(-0.240f, 0.390f, -0.240f), Vector3.zero);
            AddLodMeshes("FootPegL_Mesh", footPegL.transform, Vector3.zero, Vector3.zero, pegLMeshes, new[] { mats.MetalBrushed }, lodRenderers);

            GameObject footPegR = CreateNode("FootPeg_R", chassisMain.transform, new Vector3(0.240f, 0.390f, -0.240f), Vector3.zero);
            AddLodMeshes("FootPegR_Mesh", footPegR.transform, Vector3.zero, Vector3.zero, pegRMeshes, new[] { mats.MetalBrushed }, lodRenderers);

            CreateNode("LookAhead_Apex_Pivot", chassisMain.transform, new Vector3(0f, 1.320f, 12.000f), Vector3.zero);

            // Swingarm_Pivot & Rear Wheel
            GameObject swingarmPivot = CreateNode("Swingarm_Pivot", chassisMain.transform, new Vector3(0f, 0.360f, -0.220f), Vector3.zero);
            AddLodMeshes("Swingarm_Body", swingarmPivot.transform, Vector3.zero, Vector3.zero, swingarmMeshes, new[] { mats.MetalBrushed }, lodRenderers);

            GameObject rearShock = CreateNode("RearShock_Link", swingarmPivot.transform, new Vector3(0f, 0.140f, -0.090f), Vector3.zero);
            AddLodMeshes("RearShock_Body", rearShock.transform, Vector3.zero, Vector3.zero, shockMeshes, new[] { mats.MetalAnodized }, lodRenderers);

            GameObject rearCaliper = CreateNode("RearBrake_Caliper", swingarmPivot.transform, new Vector3(0.098f, -0.020f, -0.440f), Vector3.zero);
            AddLodMeshes("RearCaliper_Body", rearCaliper.transform, Vector3.zero, Vector3.zero, caliperMeshes, new[] { mats.MetalAnodized }, lodRenderers);

            GameObject chainScroll = CreateNode("Chain_Mesh_Scroll", swingarmPivot.transform, Vector3.zero, Vector3.zero);
            AddLodMeshes("ChainStrip", chainScroll.transform, Vector3.zero, Vector3.zero, chainMeshes, new[] { mats.MetalBrushed }, lodRenderers);

            GameObject rearWheelHub = CreateNode("RearWheel_Hub", swingarmPivot.transform, new Vector3(0f, -0.050f, -0.500f), Vector3.zero);
            GameObject rearWheelSpin = CreateNode("RearWheel_Spin", rearWheelHub.transform, Vector3.zero, Vector3.zero);
            AddLodMeshes("RearTyre", rearWheelSpin.transform, Vector3.zero, Vector3.zero, rearTyreMeshes, new[] { mats.TyreRubber }, lodRenderers);
            AddLodMeshes("RearRim", rearWheelSpin.transform, Vector3.zero, Vector3.zero, rearRimMeshes, new[] { mats.MetalBrushed }, lodRenderers);

            GameObject rearRotor = CreateNode("RearBrake_Rotor", rearWheelSpin.transform, new Vector3(0.098f, 0f, 0f), Vector3.zero);
            AddLodMeshes("RearRotor_Disc", rearRotor.transform, Vector3.zero, Vector3.zero, rearRotorMeshes, new[] { mats.BrakeRotorSteel }, lodRenderers);

            GameObject rearSprocket = CreateNode("RearSprocket", rearWheelSpin.transform, new Vector3(-0.112f, 0f, 0f), Vector3.zero);
            AddLodMeshes("RearSprocket_Disc", rearSprocket.transform, Vector3.zero, Vector3.zero, sprocketMeshes, new[] { mats.BrakeRotorSteel }, lodRenderers);

            // SteeringHead_Rake (-24 deg) -> Steering_Pivot -> Upper/Lower Fork & Front Wheel
            GameObject steeringRake = CreateNode("SteeringHead_Rake", root.transform, new Vector3(0f, 0.885f, 0.460f), new Vector3(-24f, 0f, 0f));
            GameObject steeringPivot = CreateNode("Steering_Pivot", steeringRake.transform, Vector3.zero, Vector3.zero);

            GameObject tripleClampUpper = CreateNode("TripleClamp_Upper", steeringPivot.transform, Vector3.zero, Vector3.zero);
            AddLodMeshes("TripleClamp_Body", tripleClampUpper.transform, Vector3.zero, Vector3.zero, tripleClampMeshes, new[] { mats.MetalBrushed }, lodRenderers);

            GameObject handlebars = CreateNode("Handlebars_Assembly", steeringPivot.transform, Vector3.zero, Vector3.zero);
            AddLodMeshes("Handlebars_Bars", handlebars.transform, Vector3.zero, Vector3.zero, handlebarMeshes, new[] { mats.MetalBrushed, mats.TyreRubber }, lodRenderers);
            CreateNode("HandGrip_L", handlebars.transform, new Vector3(-0.310f, 0.030f, -0.040f), Vector3.zero);
            CreateNode("HandGrip_R", handlebars.transform, new Vector3(0.310f, 0.030f, -0.040f), Vector3.zero);

            GameObject leverL = CreateNode("Lever_Clutch_L", handlebars.transform, new Vector3(-0.265f, 0.028f, -0.020f), Vector3.zero);
            AddLodMeshes("LeverL_Body", leverL.transform, Vector3.zero, Vector3.zero, leverLMeshes, new[] { mats.MetalAnodized }, lodRenderers);

            GameObject leverR = CreateNode("Lever_Brake_R", handlebars.transform, new Vector3(0.265f, 0.028f, -0.020f), Vector3.zero);
            AddLodMeshes("LeverR_Body", leverR.transform, Vector3.zero, Vector3.zero, leverRMeshes, new[] { mats.MetalAnodized }, lodRenderers);

            GameObject mirrorL = CreateNode("Mirror_L", handlebars.transform, new Vector3(-0.185f, 0.085f, 0.080f), Vector3.zero);
            AddLodMeshes("MirrorL_Body", mirrorL.transform, Vector3.zero, Vector3.zero, mirrorLMeshes, new[] { mats.CarbonMatte }, lodRenderers);

            GameObject mirrorR = CreateNode("Mirror_R", handlebars.transform, new Vector3(0.185f, 0.085f, 0.080f), Vector3.zero);
            AddLodMeshes("MirrorR_Body", mirrorR.transform, Vector3.zero, Vector3.zero, mirrorRMeshes, new[] { mats.CarbonMatte }, lodRenderers);

            GameObject headlightAsm = CreateNode("Headlight_Assembly", steeringPivot.transform, Vector3.zero, Vector3.zero);
            GameObject drl = CreateNode("Headlight_DRL_Emissive", headlightAsm.transform, new Vector3(0f, -0.045f, 0.275f), Vector3.zero);
            AddLodMeshes("DRL_Blades", drl.transform, Vector3.zero, Vector3.zero, drlMeshes, new[] { mats.HeadlightEmissive }, lodRenderers);

            GameObject headMain = CreateNode("Headlight_Main_Emissive", headlightAsm.transform, new Vector3(0f, -0.070f, 0.265f), Vector3.zero);
            AddLodMeshes("Main_Projectors", headMain.transform, Vector3.zero, Vector3.zero, headMainMeshes, new[] { mats.HeadlightEmissive }, lodRenderers);

            GameObject turnFrontL = CreateNode("TurnSignal_Front_L", headlightAsm.transform, new Vector3(-0.165f, -0.035f, 0.205f), new Vector3(0f, 20f, 0f));
            AddLodMeshes("TurnFrontL", turnFrontL.transform, Vector3.zero, Vector3.zero, turnSigMeshes, new[] { mats.TurnSignalEmissive }, lodRenderers);

            GameObject turnFrontR = CreateNode("TurnSignal_Front_R", headlightAsm.transform, new Vector3(0.165f, -0.035f, 0.205f), new Vector3(0f, -20f, 0f));
            AddLodMeshes("TurnFrontR", turnFrontR.transform, Vector3.zero, Vector3.zero, turnSigMeshes, new[] { mats.TurnSignalEmissive }, lodRenderers);

            GameObject forkUpper = CreateNode("FrontFork_Upper", steeringPivot.transform, Vector3.zero, Vector3.zero);
            AddLodMeshes("ForkUpper_Stanchions", forkUpper.transform, Vector3.zero, Vector3.zero, forkUpperMeshes, new[] { mats.MetalAnodized }, lodRenderers);

            GameObject forkLower = CreateNode("FrontFork_Lower", forkUpper.transform, new Vector3(0f, -0.640f, 0f), Vector3.zero);
            AddLodMeshes("ForkLower_Sliders", forkLower.transform, Vector3.zero, Vector3.zero, forkLowerMeshes, new[] { mats.MetalBrushed }, lodRenderers);

            GameObject frontFender = CreateNode("FrontFender", forkLower.transform, Vector3.zero, new Vector3(24f, 0f, 0f));
            AddLodMeshes("FrontFender_Shell", frontFender.transform, Vector3.zero, Vector3.zero, fenderMeshes, new[] { mats.PaintClearcoat }, lodRenderers);

            GameObject frontCaliperL = CreateNode("FrontBrake_Caliper_L", forkLower.transform, new Vector3(-0.082f, 0.060f, -0.110f), Vector3.zero);
            AddLodMeshes("FrontCaliperL_Body", frontCaliperL.transform, Vector3.zero, Vector3.zero, caliperMeshes, new[] { mats.MetalAnodized }, lodRenderers);

            GameObject frontCaliperR = CreateNode("FrontBrake_Caliper_R", forkLower.transform, new Vector3(0.082f, 0.060f, -0.110f), Vector3.zero);
            AddLodMeshes("FrontCaliperR_Body", frontCaliperR.transform, Vector3.zero, Vector3.zero, caliperMeshes, new[] { mats.MetalAnodized }, lodRenderers);

            GameObject frontWheelHub = CreateNode("FrontWheel_Hub", forkLower.transform, Vector3.zero, new Vector3(24f, 0f, 0f));
            GameObject frontWheelSpin = CreateNode("FrontWheel_Spin", frontWheelHub.transform, Vector3.zero, Vector3.zero);
            AddLodMeshes("FrontTyre", frontWheelSpin.transform, Vector3.zero, Vector3.zero, frontTyreMeshes, new[] { mats.TyreRubber }, lodRenderers);
            AddLodMeshes("FrontRim", frontWheelSpin.transform, Vector3.zero, Vector3.zero, frontRimMeshes, new[] { mats.MetalBrushed }, lodRenderers);

            GameObject frontRotorL = CreateNode("FrontBrake_Rotor_L", frontWheelSpin.transform, new Vector3(-0.068f, 0f, 0f), Vector3.zero);
            AddLodMeshes("FrontRotorL_Disc", frontRotorL.transform, Vector3.zero, Vector3.zero, frontRotorMeshes, new[] { mats.BrakeRotorSteel }, lodRenderers);

            GameObject frontRotorR = CreateNode("FrontBrake_Rotor_R", frontWheelSpin.transform, new Vector3(0.068f, 0f, 0f), Vector3.zero);
            AddLodMeshes("FrontRotorR_Disc", frontRotorR.transform, Vector3.zero, Vector3.zero, frontRotorMeshes, new[] { mats.BrakeRotorSteel }, lodRenderers);

            // Configure LODGroup (LOD0 1.0->0.45, LOD1 0.45->0.20, LOD2 0.20->0.02, CrossFade)
            LODGroup lodGroup = root.AddComponent<LODGroup>();
            lodGroup.fadeMode = LODFadeMode.CrossFade;
            lodGroup.animateCrossFading = true;
            LOD[] lods = new LOD[3];
            lods[0] = new LOD(0.45f, lodRenderers[0].ToArray());
            lods[1] = new LOD(0.20f, lodRenderers[1].ToArray());
            lods[2] = new LOD(0.02f, lodRenderers[2].ToArray());
            lodGroup.SetLODs(lods);
            lodGroup.RecalculateBounds();

            // Log triangle counts per LOD
            int[] triCounts = new int[3];
            for (int lod = 0; lod < 3; lod++)
            {
                foreach (Renderer r in lodRenderers[lod])
                {
                    MeshFilter mf = r.GetComponent<MeshFilter>();
                    if (mf != null && mf.sharedMesh != null)
                        triCounts[lod] += mf.sharedMesh.triangles.Length / 3;
                }
            }

            // Save Prefab (zero colliders/Rigidbodies on visual prefab)
            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabOutputPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[SportbikePrefabBuilder] Saved HeroBike_Sport01.prefab -> {PrefabOutputPath} | Tris: LOD0={triCounts[0]}, LOD1={triCounts[1]}, LOD2={triCounts[2]}");
            return savedPrefab;
        }

        private static GameObject CreateNode(string name, Transform parent, Vector3 localPos, Vector3 localEuler)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.transform.localScale = Vector3.one;
            return go;
        }

        private static void AddLodMeshes(
            string baseName,
            Transform parent,
            Vector3 localPos,
            Vector3 localEuler,
            Mesh[] lodMeshes,
            Material[] submeshMaterials,
            List<Renderer>[] lodRenderers)
        {
            for (int lod = 0; lod < 3; lod++)
            {
                Mesh mesh = lodMeshes[lod];
                if (mesh == null) continue;

                GameObject go = CreateNode($"{baseName}_LOD{lod}", parent, localPos, localEuler);
                MeshFilter mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = mesh;

                MeshRenderer mr = go.AddComponent<MeshRenderer>();
                int subCount = Mathf.Max(1, mesh.subMeshCount);
                Material[] assigned = new Material[subCount];
                for (int s = 0; s < subCount; s++)
                    assigned[s] = submeshMaterials[Mathf.Min(s, submeshMaterials.Length - 1)];

                mr.sharedMaterials = assigned;
                mr.shadowCastingMode = ShadowCastingMode.On;
                mr.receiveShadows = true;
                lodRenderers[lod].Add(mr);
            }
        }

        private static BikeMaterials LoadMaterials()
        {
            return new BikeMaterials
            {
                PaintClearcoat = LoadOrCreateMaterial(
                    new[] { "Mat_Bike_Paint_Clearcoat", "mat_bike_paint_clearcoat", "Greybox_BikePaint_Blue" },
                    "Mat_Bike_Paint_Clearcoat", new Color(0.84f, 0.12f, 0.17f), 0.25f, 0.86f),
                CarbonMatte = LoadOrCreateMaterial(
                    new[] { "Mat_Bike_Carbon_Matte", "mat_bike_carbon_matte", "Greybox_Frame_Charcoal" },
                    "Mat_Bike_Carbon_Matte", new Color(0.11f, 0.12f, 0.14f), 0.0f, 0.44f),
                MetalBrushed = LoadOrCreateMaterial(
                    new[] { "Mat_Bike_Metal_Brushed", "mat_bike_metal_brushed", "Greybox_Metal_Steel" },
                    "Mat_Bike_Metal_Brushed", new Color(0.72f, 0.75f, 0.79f), 0.90f, 0.70f),
                MetalAnodized = LoadOrCreateMaterial(
                    new[] { "Mat_Bike_Metal_Anodized", "mat_bike_metal_anodized", "Greybox_Fork_AnodizedGold" },
                    "Mat_Bike_Metal_Anodized", new Color(0.83f, 0.64f, 0.22f), 0.88f, 0.76f),
                BrakeRotorSteel = LoadOrCreateMaterial(
                    new[] { "Mat_Bike_Brake_Rotor_Steel", "mat_bike_brake_rotor_steel", "Greybox_Metal_Steel" },
                    "Mat_Bike_Brake_Rotor_Steel", new Color(0.68f, 0.71f, 0.75f), 0.92f, 0.74f),
                TyreRubber = LoadOrCreateMaterial(
                    new[] { "Mat_Bike_Tyre_Rubber", "mat_bike_tyre_rubber", "Greybox_Rubber_Matte" },
                    "Mat_Bike_Tyre_Rubber", new Color(0.09f, 0.10f, 0.12f), 0.0f, 0.32f),
                WindscreenGlass = LoadOrCreateMaterial(
                    new[] { "Mat_Bike_Lights_Emissive_Glass", "mat_bike_lights_emissive_glass", "Greybox_Windscreen_Tint" },
                    "Greybox_Windscreen_Tint", new Color(0.06f, 0.09f, 0.13f), 0.10f, 0.92f),
                HeadlightEmissive = LoadOrCreateMaterial(
                    new[] { "Mat_Bike_Lights_Emissive_Glass", "mat_bike_lights_emissive_glass", "Greybox_Headlight_Emissive" },
                    "Greybox_Headlight_Emissive", new Color(0.95f, 0.98f, 1.0f), 0.0f, 0.92f, new Color(2.4f, 2.6f, 2.8f)),
                TaillightEmissive = LoadOrCreateMaterial(
                    new[] { "Mat_Bike_Lights_Emissive_Glass", "mat_bike_lights_emissive_glass", "Greybox_Taillight_Emissive" },
                    "Greybox_Taillight_Emissive", new Color(0.85f, 0.08f, 0.06f), 0.0f, 0.85f, new Color(2.6f, 0.15f, 0.10f)),
                TurnSignalEmissive = LoadOrCreateMaterial(
                    new[] { "Mat_Bike_Lights_Emissive_Glass", "mat_bike_lights_emissive_glass", "Greybox_Marker" },
                    "Mat_Bike_TurnSignal_Fallback", new Color(0.95f, 0.55f, 0.08f), 0.0f, 0.85f, new Color(2.2f, 1.1f, 0.1f)),
                DashEmissive = LoadOrCreateMaterial(
                    new[] { "Mat_Bike_Lights_Emissive_Glass", "mat_bike_lights_emissive_glass", "Greybox_Frame_Charcoal" },
                    "Mat_Bike_Dash_Fallback", new Color(0.08f, 0.12f, 0.18f), 0.0f, 0.90f, new Color(0.35f, 0.75f, 1.1f))
            };
        }

        private static Material LoadOrCreateMaterial(string[] candidateNames, string fallbackCreateName, Color baseColor, float metallic, float smoothness, Color? emission = null)
        {
            foreach (string candidate in candidateNames)
            {
                string path = $"{MaterialsDir}/{candidate}.mat";
                Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (existing != null)
                    return existing;
            }

            if (!Directory.Exists(MaterialsDir))
                Directory.CreateDirectory(MaterialsDir);

            string fallbackPath = $"{MaterialsDir}/{fallbackCreateName}.mat";
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = new Material(urpLit);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
            else mat.color = baseColor;
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (emission.HasValue && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
            }

            AssetDatabase.CreateAsset(mat, fallbackPath);
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
