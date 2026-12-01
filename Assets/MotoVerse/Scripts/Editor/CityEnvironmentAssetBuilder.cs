using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace MotoVerse.Editor
{
    /// <summary>
    /// Configures URP TextureImporter settings for City PBR textures, builds 16 instanced
    /// URP Lit materials under Assets/MotoVerse/Materials/City/, and generates sculpted
    /// procedural meshes &amp; modular LOD prefabs under Assets/MotoVerse/Art/Environments/City/.
    /// </summary>
    public static class CityEnvironmentAssetBuilder
    {
        private const string TexturesFolder = "Assets/MotoVerse/Art/Environments/City/Textures";
        private const string MaterialsFolder = "Assets/MotoVerse/Materials/City";
        private const string MeshesFolder = "Assets/MotoVerse/Art/Environments/City/Meshes";
        private const string PrefabsFolder = "Assets/MotoVerse/Art/Environments/City/Prefabs";
        private const string UrpLitShaderName = "Universal Render Pipeline/Lit";

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int MetallicId = Shader.PropertyToID("_Metallic");
        private static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");
        private static readonly int MetallicGlossMapId = Shader.PropertyToID("_MetallicGlossMap");
        private static readonly int BumpMapId = Shader.PropertyToID("_BumpMap");
        private static readonly int BumpScaleId = Shader.PropertyToID("_BumpScale");
        private static readonly int OcclusionMapId = Shader.PropertyToID("_OcclusionMap");
        private static readonly int OcclusionStrengthId = Shader.PropertyToID("_OcclusionStrength");
        private static readonly int EmissionMapId = Shader.PropertyToID("_EmissionMap");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int ClearCoatId = Shader.PropertyToID("_ClearCoat");
        private static readonly int ClearCoatMaskId = Shader.PropertyToID("_ClearCoatMask");
        private static readonly int ClearCoatSmoothnessId = Shader.PropertyToID("_ClearCoatSmoothness");
        private static readonly int CoatMaskId = Shader.PropertyToID("_CoatMask");
        private static readonly int CoatSmoothnessId = Shader.PropertyToID("_CoatSmoothness");
        private static readonly int SurfaceId = Shader.PropertyToID("_Surface");
        private static readonly int BlendId = Shader.PropertyToID("_Blend");
        private static readonly int SrcBlendId = Shader.PropertyToID("_SrcBlend");
        private static readonly int DstBlendId = Shader.PropertyToID("_DstBlend");
        private static readonly int ZWriteId = Shader.PropertyToID("_ZWrite");

        private enum TextureRole
        {
            Albedo,
            Normal,
            MaskMap,
            Emission
        }

        private struct CityMaterials
        {
            public Material Asphalt;
            public Material WetAsphalt;
            public Material Sidewalk;
            public Material Kerb;
            public Material LaneMarking;
            public Material GlassTower;
            public Material ConcreteTower;
            public Material StorefrontLit;
            public Material SkybridgeGlass;
            public Material StreetlampMetal;
            public Material StreetlampEmissive;
            public Material Foliage;
            public Material TreeTrunk;
            public Material TrafficRed;
            public Material TrafficSilver;
            public Material TrafficYellow;
        }

        [MenuItem("MotoVerse/Environments/Build City Assets & Prefabs")]
        public static void BuildAllCityAssets()
        {
            EnsureFolderExists(TexturesFolder);
            EnsureFolderExists(MaterialsFolder);
            EnsureFolderExists(MeshesFolder);
            EnsureFolderExists(PrefabsFolder);

            AssetDatabase.Refresh();

            int texCount = ConfigureAllCityTextures();
            CityMaterials mats = BuildCityMaterials();
            int prefabCount = BuildAllCityPrefabs(mats);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[CityEnvironmentAssetBuilder] Configured {texCount} texture(s), built 16 URP materials, and generated {prefabCount} city prefab(s).");
        }

        // -------------------------------------------------------------------
        // 1. TextureImporter Configuration
        // -------------------------------------------------------------------

        private static int ConfigureAllCityTextures()
        {
            if (!AssetDatabase.IsValidFolder(TexturesFolder))
            {
                return 0;
            }

            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { TexturesFolder });
            int count = 0;

            foreach (string guid in guids)
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrEmpty(assetPath))
                {
                    continue;
                }

                TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer == null)
                {
                    continue;
                }

                TextureRole role = ClassifyTextureRole(assetPath);
                bool isRoadOrGround = assetPath.IndexOf("asphalt", StringComparison.OrdinalIgnoreCase) >= 0
                                   || assetPath.IndexOf("sidewalk", StringComparison.OrdinalIgnoreCase) >= 0;

                ConfigureTextureImporter(importer, role, isRoadOrGround);
                importer.SaveAndReimport();
                count++;
            }

            return count;
        }

        private static TextureRole ClassifyTextureRole(string assetPath)
        {
            string fileName = Path.GetFileNameWithoutExtension(assetPath).ToLowerInvariant();
            if (fileName.Contains("_normal")) return TextureRole.Normal;
            if (fileName.Contains("_mask")) return TextureRole.MaskMap;
            if (fileName.Contains("_emission")) return TextureRole.Emission;
            return TextureRole.Albedo;
        }

        private static void ConfigureTextureImporter(TextureImporter importer, TextureRole role, bool isRoadOrGround)
        {
            importer.mipmapEnabled = true;
            importer.streamingMipmaps = true;
            importer.anisoLevel = isRoadOrGround ? 8 : 4;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.alphaIsTransparency = false;

            switch (role)
            {
                case TextureRole.Normal:
                    importer.textureType = TextureImporterType.NormalMap;
                    importer.sRGBTexture = false;
                    importer.streamingMipmapsPriority = 1;
                    break;

                case TextureRole.MaskMap:
                    importer.textureType = TextureImporterType.Default;
                    importer.sRGBTexture = false;
                    importer.streamingMipmapsPriority = 1;
                    break;

                case TextureRole.Emission:
                case TextureRole.Albedo:
                default:
                    importer.textureType = TextureImporterType.Default;
                    importer.sRGBTexture = true;
                    importer.streamingMipmapsPriority = 0;
                    break;
            }

            ApplyPlatformOverride(
                importer,
                "Standalone",
                2048,
                role == TextureRole.Normal ? TextureImporterFormat.BC5 : TextureImporterFormat.BC7);

            TextureImporterFormat mobileFormat = role == TextureRole.Normal
                ? TextureImporterFormat.ASTC_5x5
                : TextureImporterFormat.ASTC_6x6;

            ApplyPlatformOverride(importer, "Android", 1024, mobileFormat);
            ApplyPlatformOverride(importer, "iPhone", 1024, mobileFormat);
        }

        private static void ApplyPlatformOverride(
            TextureImporter importer,
            string platformName,
            int maxTextureSize,
            TextureImporterFormat format)
        {
            TextureImporterPlatformSettings settings = importer.GetPlatformTextureSettings(platformName);
            settings.name = platformName;
            settings.overridden = true;
            settings.maxTextureSize = maxTextureSize;
            settings.format = format;
            settings.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SetPlatformTextureSettings(settings);
        }

        // -------------------------------------------------------------------
        // 2. URP Material Creation (16 Materials)
        // -------------------------------------------------------------------

        private static CityMaterials BuildCityMaterials()
        {
            Shader urpLit = Shader.Find(UrpLitShaderName);
            if (urpLit == null)
            {
                Debug.LogWarning($"[CityEnvironmentAssetBuilder] Could not find shader '{UrpLitShaderName}', falling back to Standard.");
                urpLit = Shader.Find("Standard");
            }

            Texture2D asphaltAlbedo = LoadTex("tex_city_asphalt_albedo.png");
            Texture2D asphaltNormal = LoadTex("tex_city_asphalt_normal.png");
            Texture2D asphaltMask = LoadTex("tex_city_asphalt_mask.png");

            Texture2D sidewalkAlbedo = LoadTex("tex_city_sidewalk_albedo.png");
            Texture2D sidewalkNormal = LoadTex("tex_city_sidewalk_normal.png");

            Texture2D glassAlbedo = LoadTex("tex_city_glass_facade_albedo.png");
            Texture2D glassMask = LoadTex("tex_city_glass_facade_mask.png");
            Texture2D glassEmission = LoadTex("tex_city_glass_facade_emission.png");

            Texture2D storefrontAlbedo = LoadTex("tex_city_storefront_albedo.png");
            Texture2D storefrontEmission = LoadTex("tex_city_storefront_emission.png");

            CityMaterials mats = new CityMaterials();

            // 1. Mat_City_Asphalt
            mats.Asphalt = LoadOrCreateMaterial("Mat_City_Asphalt", urpLit);
            ConfigureOpaquePbr(
                mats.Asphalt,
                asphaltAlbedo != null ? Color.white : HexColor(0x24, 0x27, 0x2D),
                0.0f,
                asphaltMask != null ? 1.0f : 0.43f,
                asphaltAlbedo,
                asphaltNormal,
                asphaltMask);
            EditorUtility.SetDirty(mats.Asphalt);

            // 2. Mat_City_WetAsphalt (high smoothness 0.86 for wet-night reflections)
            mats.WetAsphalt = LoadOrCreateMaterial("Mat_City_WetAsphalt", urpLit);
            ConfigureOpaquePbr(
                mats.WetAsphalt,
                asphaltAlbedo != null ? new Color(0.68f, 0.70f, 0.74f, 1.0f) : HexColor(0x1B, 0x1E, 0x24),
                0.0f,
                0.86f,
                asphaltAlbedo,
                asphaltNormal,
                null);
            EditorUtility.SetDirty(mats.WetAsphalt);

            // 3. Mat_City_Sidewalk
            mats.Sidewalk = LoadOrCreateMaterial("Mat_City_Sidewalk", urpLit);
            ConfigureOpaquePbr(
                mats.Sidewalk,
                sidewalkAlbedo != null ? Color.white : HexColor(0x6E, 0x72, 0x78),
                0.0f,
                0.28f,
                sidewalkAlbedo,
                sidewalkNormal,
                null);
            EditorUtility.SetDirty(mats.Sidewalk);

            // 4. Mat_City_Kerb
            mats.Kerb = LoadOrCreateMaterial("Mat_City_Kerb", urpLit);
            ConfigureOpaquePbr(
                mats.Kerb,
                HexColor(0x7A, 0x7E, 0x85),
                0.0f,
                0.32f,
                null,
                sidewalkNormal,
                null);
            EditorUtility.SetDirty(mats.Kerb);

            // 5. Mat_City_LaneMarking
            mats.LaneMarking = LoadOrCreateMaterial("Mat_City_LaneMarking", urpLit);
            ConfigureOpaquePbr(mats.LaneMarking, HexColor(0xD8, 0xDC, 0xE2), 0.0f, 0.42f);
            EditorUtility.SetDirty(mats.LaneMarking);

            // 6. Mat_City_GlassTower (metallic 0.65, smoothness 0.90, emissive windows)
            mats.GlassTower = LoadOrCreateMaterial("Mat_City_GlassTower", urpLit);
            ConfigureOpaquePbr(
                mats.GlassTower,
                glassAlbedo != null ? Color.white : HexColor(0x1D, 0x2B, 0x3A),
                0.65f,
                0.90f,
                glassAlbedo,
                null,
                glassMask);
            EnableEmission(mats.GlassTower, new Color(1.6f, 1.6f, 1.6f, 1.0f), glassEmission);
            EditorUtility.SetDirty(mats.GlassTower);

            // 7. Mat_City_ConcreteTower
            mats.ConcreteTower = LoadOrCreateMaterial("Mat_City_ConcreteTower", urpLit);
            ConfigureOpaquePbr(
                mats.ConcreteTower,
                HexColor(0x5A, 0x60, 0x68),
                0.0f,
                0.30f,
                null,
                sidewalkNormal,
                null);
            EditorUtility.SetDirty(mats.ConcreteTower);

            // 8. Mat_City_Storefront_Lit
            mats.StorefrontLit = LoadOrCreateMaterial("Mat_City_Storefront_Lit", urpLit);
            ConfigureOpaquePbr(
                mats.StorefrontLit,
                storefrontAlbedo != null ? Color.white : HexColor(0x8A, 0x7E, 0x70),
                0.10f,
                0.65f,
                storefrontAlbedo,
                null,
                null);
            EnableEmission(mats.StorefrontLit, new Color(2.2f, 2.2f, 2.2f, 1.0f), storefrontEmission);
            EditorUtility.SetDirty(mats.StorefrontLit);

            // 9. Mat_City_Skybridge_Glass (transparent tinted glass)
            mats.SkybridgeGlass = LoadOrCreateMaterial("Mat_City_Skybridge_Glass", urpLit);
            ConfigureTransparentPbr(mats.SkybridgeGlass, new Color(0.22f, 0.42f, 0.56f, 0.42f), 0.15f, 0.94f);
            EditorUtility.SetDirty(mats.SkybridgeGlass);

            // 10. Mat_City_Streetlamp_Metal
            mats.StreetlampMetal = LoadOrCreateMaterial("Mat_City_Streetlamp_Metal", urpLit);
            ConfigureOpaquePbr(mats.StreetlampMetal, HexColor(0x26, 0x2A, 0x30), 0.82f, 0.58f);
            EditorUtility.SetDirty(mats.StreetlampMetal);

            // 11. Mat_City_Streetlamp_Emissive
            mats.StreetlampEmissive = LoadOrCreateMaterial("Mat_City_Streetlamp_Emissive", urpLit);
            ConfigureOpaquePbr(mats.StreetlampEmissive, HexColor(0xF0, 0xF4, 0xFA), 0.0f, 0.90f);
            EnableEmission(mats.StreetlampEmissive, new Color(3.2f, 3.0f, 2.5f, 1.0f));
            EditorUtility.SetDirty(mats.StreetlampEmissive);

            // 12. Mat_City_Foliage
            mats.Foliage = LoadOrCreateMaterial("Mat_City_Foliage", urpLit);
            ConfigureOpaquePbr(mats.Foliage, HexColor(0x34, 0x5E, 0x2E), 0.0f, 0.28f);
            EditorUtility.SetDirty(mats.Foliage);

            // 13. Mat_City_TreeTrunk
            mats.TreeTrunk = LoadOrCreateMaterial("Mat_City_TreeTrunk", urpLit);
            ConfigureOpaquePbr(mats.TreeTrunk, HexColor(0x5C, 0x49, 0x38), 0.0f, 0.18f);
            EditorUtility.SetDirty(mats.TreeTrunk);

            // 14. Mat_City_Traffic_Red
            mats.TrafficRed = LoadOrCreateMaterial("Mat_City_Traffic_Red", urpLit);
            ConfigureOpaquePbr(mats.TrafficRed, HexColor(0xB8, 0x1D, 0x26), 0.45f, 0.84f);
            EnableClearcoat(mats.TrafficRed, 1.0f, 0.90f);
            EditorUtility.SetDirty(mats.TrafficRed);

            // 15. Mat_City_Traffic_Silver
            mats.TrafficSilver = LoadOrCreateMaterial("Mat_City_Traffic_Silver", urpLit);
            ConfigureOpaquePbr(mats.TrafficSilver, HexColor(0xB6, 0xBD, 0xC6), 0.78f, 0.86f);
            EnableClearcoat(mats.TrafficSilver, 1.0f, 0.92f);
            EditorUtility.SetDirty(mats.TrafficSilver);

            // 16. Mat_City_Traffic_Yellow
            mats.TrafficYellow = LoadOrCreateMaterial("Mat_City_Traffic_Yellow", urpLit);
            ConfigureOpaquePbr(mats.TrafficYellow, HexColor(0xD4, 0x9E, 0x1A), 0.35f, 0.82f);
            EnableClearcoat(mats.TrafficYellow, 1.0f, 0.88f);
            EditorUtility.SetDirty(mats.TrafficYellow);

            return mats;
        }

        // -------------------------------------------------------------------
        // 3. Sculpted Procedural Meshes & Modular Prefabs (8 Prefabs)
        // -------------------------------------------------------------------

        private static int BuildAllCityPrefabs(CityMaterials mats)
        {
            int count = 0;

            BuildTowerAPrefab(mats); count++;
            BuildTowerBPrefab(mats); count++;
            BuildRetailBlockPrefab(mats); count++;
            BuildSkybridgePrefab(mats); count++;
            BuildStreetLampPrefab(mats); count++;
            BuildTrafficSignalPrefab(mats); count++;
            BuildPalmTreePrefab(mats); count++;
            BuildTrafficSedanPrefab(mats); count++;

            return count;
        }

        private static void BuildTowerAPrefab(CityMaterials mats)
        {
            // Stepped glass skyscraper ~55m tall with ground-floor storefront podium + rooftop penthouse
            Mesh podiumMesh = SaveMesh("Mesh_City_TowerA_Podium", BuildBoxMesh(new Vector3(0f, 3f, 0f), new Vector3(22f, 6f, 22f), 8f));
            Mesh shaftGlass = SaveMesh("Mesh_City_TowerA_ShaftGlass", BuildBoxMesh(new Vector3(0f, 22f, 0f), new Vector3(19f, 32f, 19f), 8f));
            Mesh upperGlass = SaveMesh("Mesh_City_TowerA_UpperGlass", BuildBoxMesh(new Vector3(0f, 44f, 0f), new Vector3(14.5f, 12f, 14.5f), 8f));

            MeshBuilder concreteB = new MeshBuilder();
            // 4 corner structural piers (6m..38m)
            float pierOff = 9.4f;
            concreteB.AddBox(new Vector3(-pierOff, 22f, -pierOff), new Vector3(1.4f, 32f, 1.4f), 6f);
            concreteB.AddBox(new Vector3(pierOff, 22f, -pierOff), new Vector3(1.4f, 32f, 1.4f), 6f);
            concreteB.AddBox(new Vector3(-pierOff, 22f, pierOff), new Vector3(1.4f, 32f, 1.4f), 6f);
            concreteB.AddBox(new Vector3(pierOff, 22f, pierOff), new Vector3(1.4f, 32f, 1.4f), 6f);
            // Podium cornice + setback ledge + rooftop penthouse (50m..55m)
            concreteB.AddBox(new Vector3(0f, 6.25f, 0f), new Vector3(22.6f, 0.5f, 22.6f), 6f);
            concreteB.AddBox(new Vector3(0f, 38.25f, 0f), new Vector3(19.6f, 0.5f, 19.6f), 6f);
            concreteB.AddBox(new Vector3(0f, 52.5f, 0f), new Vector3(9.0f, 5.0f, 9.0f), 6f);
            Mesh concreteMesh = SaveMesh("Mesh_City_TowerA_Concrete", concreteB.ToMesh());

            Mesh lod1Mesh = SaveMesh("Mesh_City_TowerA_LOD1", BuildBoxMesh(new Vector3(0f, 27.5f, 0f), new Vector3(20f, 55f, 20f), 10f));

            GameObject root = new GameObject("City_Building_TowerA");
            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 27.5f, 0f);
            col.size = new Vector3(22f, 55f, 22f);

            List<Renderer> lod0 = new List<Renderer>
            {
                AddMeshPart("Podium", root.transform, podiumMesh, mats.StorefrontLit),
                AddMeshPart("Shaft_Glass", root.transform, shaftGlass, mats.GlassTower),
                AddMeshPart("Upper_Glass", root.transform, upperGlass, mats.GlassTower),
                AddMeshPart("Structure_Concrete", root.transform, concreteMesh, mats.ConcreteTower)
            };
            List<Renderer> lod1 = new List<Renderer>
            {
                AddMeshPart("TowerA_LOD1", root.transform, lod1Mesh, mats.GlassTower)
            };

            AttachLodGroup(root, lod0.ToArray(), lod1.ToArray(), 0.14f, 0.015f);
            SavePrefab(root, "City_Building_TowerA.prefab");
        }

        private static void BuildTowerBPrefab(CityMaterials mats)
        {
            // Chamfered modern mid-rise ~34m tall with concrete fins + glass curtain wall
            Mesh podiumMesh = SaveMesh("Mesh_City_TowerB_Podium", BuildBoxMesh(new Vector3(0f, 2.5f, 0f), new Vector3(18f, 5f, 18f), 8f));
            Mesh glassBody = SaveMesh("Mesh_City_TowerB_Glass", BuildChamferedPrismMesh(new Vector3(0f, 5f, 0f), 16.5f, 16.5f, 26f, 2.2f, 8f));

            MeshBuilder finB = new MeshBuilder();
            for (int i = -2; i <= 2; i++)
            {
                float p = i * 2.8f;
                finB.AddBox(new Vector3(p, 18f, 8.45f), new Vector3(0.45f, 26f, 0.65f), 6f);
                finB.AddBox(new Vector3(p, 18f, -8.45f), new Vector3(0.45f, 26f, 0.65f), 6f);
                finB.AddBox(new Vector3(8.45f, 18f, p), new Vector3(0.65f, 26f, 0.45f), 6f);
                finB.AddBox(new Vector3(-8.45f, 18f, p), new Vector3(0.65f, 26f, 0.45f), 6f);
            }
            finB.AddBox(new Vector3(0f, 32.5f, 0f), new Vector3(17.2f, 3.0f, 17.2f), 6f);
            Mesh finsMesh = SaveMesh("Mesh_City_TowerB_Concrete", finB.ToMesh());

            Mesh lod1Mesh = SaveMesh("Mesh_City_TowerB_LOD1", BuildChamferedPrismMesh(Vector3.zero, 17.5f, 17.5f, 34f, 2.2f, 10f));

            GameObject root = new GameObject("City_Building_TowerB");
            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 17f, 0f);
            col.size = new Vector3(18f, 34f, 18f);

            List<Renderer> lod0 = new List<Renderer>
            {
                AddMeshPart("Podium", root.transform, podiumMesh, mats.StorefrontLit),
                AddMeshPart("CurtainWall_Glass", root.transform, glassBody, mats.GlassTower),
                AddMeshPart("Fins_Concrete", root.transform, finsMesh, mats.ConcreteTower)
            };
            List<Renderer> lod1 = new List<Renderer>
            {
                AddMeshPart("TowerB_LOD1", root.transform, lod1Mesh, mats.GlassTower)
            };

            AttachLodGroup(root, lod0.ToArray(), lod1.ToArray(), 0.14f, 0.015f);
            SavePrefab(root, "City_Building_TowerB.prefab");
        }

        private static void BuildRetailBlockPrefab(CityMaterials mats)
        {
            // 4-story ~16m commercial block with glowing storefront canopy
            Mesh storefrontMesh = SaveMesh("Mesh_City_Retail_Storefront", BuildBoxMesh(new Vector3(0f, 2.25f, 0f), new Vector3(20f, 4.5f, 14f), 7f));
            Mesh upperGlass = SaveMesh("Mesh_City_Retail_UpperGlass", BuildBoxMesh(new Vector3(0f, 10.25f, 0f), new Vector3(19.6f, 11.5f, 13.6f), 7f));

            MeshBuilder frameB = new MeshBuilder();
            frameB.AddBox(new Vector3(0f, 4.6f, 7.6f), new Vector3(20.4f, 0.35f, 1.6f), 4f);
            frameB.AddBox(new Vector3(0f, 4.6f, -7.6f), new Vector3(20.4f, 0.35f, 1.6f), 4f);
            frameB.AddBox(new Vector3(0f, 15.85f, 0f), new Vector3(20.4f, 0.6f, 14.4f), 6f);
            Mesh frameMesh = SaveMesh("Mesh_City_Retail_Frame", frameB.ToMesh());

            Mesh lod1Mesh = SaveMesh("Mesh_City_Retail_LOD1", BuildBoxMesh(new Vector3(0f, 8f, 0f), new Vector3(20f, 16f, 14f), 8f));

            GameObject root = new GameObject("City_Building_RetailBlock");
            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 8f, 0f);
            col.size = new Vector3(20f, 16f, 14f);

            List<Renderer> lod0 = new List<Renderer>
            {
                AddMeshPart("Storefront", root.transform, storefrontMesh, mats.StorefrontLit),
                AddMeshPart("Upper_Glass", root.transform, upperGlass, mats.GlassTower),
                AddMeshPart("Canopy_Frame", root.transform, frameMesh, mats.ConcreteTower)
            };
            List<Renderer> lod1 = new List<Renderer>
            {
                AddMeshPart("Retail_LOD1", root.transform, lod1Mesh, mats.ConcreteTower)
            };

            AttachLodGroup(root, lod0.ToArray(), lod1.ToArray(), 0.14f, 0.015f);
            SavePrefab(root, "City_Building_RetailBlock.prefab");
        }

        private static void BuildSkybridgePrefab(CityMaterials mats)
        {
            // Elevated pedestrian glass-and-steel truss bridge spanning 16m across boulevard at Y=6.5m
            // Support piers at X = +-9.2m (outside 13.5m arterial road)
            MeshBuilder piersB = new MeshBuilder();
            piersB.AddBox(new Vector3(-9.2f, 3.25f, -1.6f), new Vector3(1.1f, 6.5f, 0.9f), 4f);
            piersB.AddBox(new Vector3(-9.2f, 3.25f, 1.6f), new Vector3(1.1f, 6.5f, 0.9f), 4f);
            piersB.AddBox(new Vector3(9.2f, 3.25f, -1.6f), new Vector3(1.1f, 6.5f, 0.9f), 4f);
            piersB.AddBox(new Vector3(9.2f, 3.25f, 1.6f), new Vector3(1.1f, 6.5f, 0.9f), 4f);
            Mesh piersMesh = SaveMesh("Mesh_City_Skybridge_Piers", piersB.ToMesh());

            Mesh deckMesh = SaveMesh("Mesh_City_Skybridge_Deck", BuildBoxMesh(new Vector3(0f, 6.65f, 0f), new Vector3(19.4f, 0.30f, 4.0f), 4f));

            MeshBuilder trussB = new MeshBuilder();
            // Bottom & top chords
            trussB.AddBox(new Vector3(0f, 6.5f, -2.0f), new Vector3(19.6f, 0.28f, 0.28f), 4f);
            trussB.AddBox(new Vector3(0f, 6.5f, 2.0f), new Vector3(19.6f, 0.28f, 0.28f), 4f);
            trussB.AddBox(new Vector3(0f, 9.75f, -2.0f), new Vector3(19.6f, 0.28f, 0.28f), 4f);
            trussB.AddBox(new Vector3(0f, 9.75f, 2.0f), new Vector3(19.6f, 0.28f, 0.28f), 4f);
            // Roof canopy
            trussB.AddBox(new Vector3(0f, 9.9f, 0f), new Vector3(19.6f, 0.18f, 4.3f), 4f);
            // Vertical truss ribs every 2.0m
            for (float x = -8f; x <= 8.01f; x += 2f)
            {
                trussB.AddBox(new Vector3(x, 8.12f, -2.0f), new Vector3(0.18f, 3.25f, 0.18f), 2f);
                trussB.AddBox(new Vector3(x, 8.12f, 2.0f), new Vector3(0.18f, 3.25f, 0.18f), 2f);
                trussB.AddBox(new Vector3(x, 9.75f, 0f), new Vector3(0.18f, 0.18f, 4.0f), 2f);
            }
            Mesh trussMesh = SaveMesh("Mesh_City_Skybridge_Truss", trussB.ToMesh());

            MeshBuilder glassB = new MeshBuilder();
            glassB.AddBox(new Vector3(0f, 8.15f, -1.96f), new Vector3(18.0f, 2.95f, 0.06f), 4f);
            glassB.AddBox(new Vector3(0f, 8.15f, 1.96f), new Vector3(18.0f, 2.95f, 0.06f), 4f);
            Mesh glassMesh = SaveMesh("Mesh_City_Skybridge_Glass", glassB.ToMesh());

            Mesh lod1Mesh = SaveMesh("Mesh_City_Skybridge_LOD1", BuildBoxMesh(new Vector3(0f, 8.2f, 0f), new Vector3(19.6f, 3.4f, 4.2f), 6f));

            GameObject root = new GameObject("City_Skybridge");

            // Colliders on support piers outside the 13.5m road + overhead span
            BoxCollider pierL = root.AddComponent<BoxCollider>();
            pierL.center = new Vector3(-9.2f, 3.25f, 0f);
            pierL.size = new Vector3(1.2f, 6.5f, 4.0f);

            BoxCollider pierR = root.AddComponent<BoxCollider>();
            pierR.center = new Vector3(9.2f, 3.25f, 0f);
            pierR.size = new Vector3(1.2f, 6.5f, 4.0f);

            BoxCollider spanCol = root.AddComponent<BoxCollider>();
            spanCol.center = new Vector3(0f, 8.2f, 0f);
            spanCol.size = new Vector3(19.6f, 3.4f, 4.2f);

            List<Renderer> lod0 = new List<Renderer>
            {
                AddMeshPart("Piers", root.transform, piersMesh, mats.ConcreteTower),
                AddMeshPart("Deck", root.transform, deckMesh, mats.Sidewalk),
                AddMeshPart("Truss_Steel", root.transform, trussMesh, mats.StreetlampMetal),
                AddMeshPart("Side_Glass", root.transform, glassMesh, mats.SkybridgeGlass)
            };
            List<Renderer> lod1 = new List<Renderer>
            {
                AddMeshPart("Skybridge_LOD1", root.transform, lod1Mesh, mats.StreetlampMetal)
            };

            AttachLodGroup(root, lod0.ToArray(), lod1.ToArray(), 0.16f, 0.015f);
            SavePrefab(root, "City_Skybridge.prefab");
        }

        private static void BuildStreetLampPrefab(CityMaterials mats)
        {
            // Tapered cantilevered arm pole + emissive LED head
            MeshBuilder poleB = new MeshBuilder();
            poleB.AddCylinder(new Vector3(0f, 0f, 0f), new Vector3(0f, 0.35f, 0f), 0.19f, 0.17f, 10);
            poleB.AddCylinder(new Vector3(0f, 0.35f, 0f), new Vector3(0f, 7.0f, 0f), 0.13f, 0.075f, 10);
            poleB.AddTaperedTube(
                new[]
                {
                    new Vector3(0f, 6.85f, 0f),
                    new Vector3(0.55f, 7.25f, 0f),
                    new Vector3(1.45f, 7.42f, 0f),
                    new Vector3(2.20f, 7.40f, 0f)
                },
                new[] { 0.07f, 0.06f, 0.052f, 0.045f },
                8);
            // Luminaire housing
            poleB.AddBox(new Vector3(2.35f, 7.42f, 0f), new Vector3(0.62f, 0.12f, 0.28f), 1f);
            Mesh poleMesh = SaveMesh("Mesh_City_StreetLamp_Pole", poleB.ToMesh());

            Mesh ledMesh = SaveMesh("Mesh_City_StreetLamp_LED", BuildBoxMesh(new Vector3(2.35f, 7.34f, 0f), new Vector3(0.48f, 0.05f, 0.22f), 1f));

            MeshBuilder lod1B = new MeshBuilder();
            lod1B.AddBox(new Vector3(0f, 3.6f, 0f), new Vector3(0.18f, 7.2f, 0.18f), 1f);
            lod1B.AddBox(new Vector3(1.2f, 7.35f, 0f), new Vector3(2.5f, 0.14f, 0.22f), 1f);
            Mesh lod1Mesh = SaveMesh("Mesh_City_StreetLamp_LOD1", lod1B.ToMesh());

            GameObject root = new GameObject("City_StreetLamp");
            List<Renderer> lod0 = new List<Renderer>
            {
                AddMeshPart("Pole_Arm", root.transform, poleMesh, mats.StreetlampMetal),
                AddMeshPart("LED_Head", root.transform, ledMesh, mats.StreetlampEmissive)
            };
            List<Renderer> lod1 = new List<Renderer>
            {
                AddMeshPart("StreetLamp_LOD1", root.transform, lod1Mesh, mats.StreetlampMetal)
            };

            AttachLodGroup(root, lod0.ToArray(), lod1.ToArray(), 0.25f, 0.015f);
            SavePrefab(root, "City_StreetLamp.prefab");
        }

        private static void BuildTrafficSignalPrefab(CityMaterials mats)
        {
            // Cantilevered mast-arm + 3-lens Red/Amber/Green housing named Lens_Red, Lens_Amber, Lens_Green
            MeshBuilder mastB = new MeshBuilder();
            mastB.AddCylinder(new Vector3(0f, 0f, 0f), new Vector3(0f, 6.2f, 0f), 0.16f, 0.11f, 10);
            mastB.AddCylinder(new Vector3(0f, 5.85f, 0f), new Vector3(4.6f, 5.95f, 0f), 0.10f, 0.065f, 8);
            // Signal housing box at X = 3.8m
            mastB.AddBox(new Vector3(3.8f, 5.45f, 0f), new Vector3(0.42f, 1.15f, 0.38f), 1f);
            Mesh mastMesh = SaveMesh("Mesh_City_TrafficSignal_Mast", mastB.ToMesh());

            Mesh lensMesh = SaveMesh("Mesh_City_TrafficSignal_Lens", BuildBoxMesh(Vector3.zero, new Vector3(0.24f, 0.24f, 0.08f), 1f));
            Mesh lod1Mesh = SaveMesh("Mesh_City_TrafficSignal_LOD1", BuildBoxMesh(new Vector3(1.8f, 3.1f, 0f), new Vector3(4.6f, 6.2f, 0.3f), 1f));

            GameObject root = new GameObject("City_TrafficSignal");

            Renderer mastR = AddMeshPart("Mast_Housing", root.transform, mastMesh, mats.StreetlampMetal);

            GameObject redGo = AddChildMeshPart("Lens_Red", root.transform, new Vector3(3.8f, 5.78f, -0.20f), lensMesh, mats.TrafficRed);
            GameObject amberGo = AddChildMeshPart("Lens_Amber", root.transform, new Vector3(3.8f, 5.45f, -0.20f), lensMesh, mats.TrafficYellow);
            GameObject greenGo = AddChildMeshPart("Lens_Green", root.transform, new Vector3(3.8f, 5.12f, -0.20f), lensMesh, mats.Foliage);

            Renderer[] lod0 = new Renderer[]
            {
                mastR,
                redGo.GetComponent<Renderer>(),
                amberGo.GetComponent<Renderer>(),
                greenGo.GetComponent<Renderer>()
            };
            Renderer[] lod1 = new Renderer[]
            {
                AddMeshPart("TrafficSignal_LOD1", root.transform, lod1Mesh, mats.StreetlampMetal)
            };

            AttachLodGroup(root, lod0, lod1, 0.20f, 0.015f);
            SavePrefab(root, "City_TrafficSignal.prefab");
        }

        private static void BuildPalmTreePrefab(CityMaterials mats)
        {
            // Segmented curved trunk + arched palm fronds
            Vector3[] trunkPts =
            {
                new Vector3(0.00f, 0.0f, 0.0f),
                new Vector3(0.08f, 1.4f, 0.0f),
                new Vector3(0.22f, 2.9f, 0.05f),
                new Vector3(0.36f, 4.5f, 0.08f),
                new Vector3(0.42f, 6.2f, 0.05f),
                new Vector3(0.35f, 7.8f, 0.0f),
                new Vector3(0.28f, 8.6f, 0.0f)
            };
            float[] trunkRadii = { 0.34f, 0.28f, 0.24f, 0.21f, 0.18f, 0.16f, 0.14f };

            MeshBuilder trunkB = new MeshBuilder();
            trunkB.AddTaperedTube(trunkPts, trunkRadii, 8);
            Mesh trunkMesh = SaveMesh("Mesh_City_PalmTree_Trunk", trunkB.ToMesh());

            MeshBuilder frondB = new MeshBuilder();
            Vector3 crown = trunkPts[trunkPts.Length - 1];
            for (int i = 0; i < 8; i++)
            {
                float yaw = i * 45f;
                frondB.AddArchedFrond(crown, yaw, 2.85f, 0.72f, 0.95f);
            }
            Mesh frondMesh = SaveMesh("Mesh_City_PalmTree_Fronds", frondB.ToMesh());

            MeshBuilder lod1Trunk = new MeshBuilder();
            lod1Trunk.AddCylinder(Vector3.zero, crown, 0.26f, 0.14f, 5);
            Mesh lod1TrunkMesh = SaveMesh("Mesh_City_PalmTree_LOD1", lod1Trunk.ToMesh());

            GameObject root = new GameObject("City_PalmTree");
            Renderer[] lod0 =
            {
                AddMeshPart("Trunk", root.transform, trunkMesh, mats.TreeTrunk),
                AddMeshPart("Fronds", root.transform, frondMesh, mats.Foliage)
            };
            Renderer[] lod1 =
            {
                AddMeshPart("PalmTree_LOD1", root.transform, lod1TrunkMesh, mats.TreeTrunk)
            };

            AttachLodGroup(root, lod0, lod1, 0.18f, 0.015f);
            SavePrefab(root, "City_PalmTree.prefab");
        }

        private static void BuildTrafficSedanPrefab(CityMaterials mats)
        {
            // Sculpted 3D sedan body 4.4m (Z) x 1.85m (X) x 1.45m (Y)
            // Sloped hood, windshield, roof, trunk, cabin glass, 4 wheels, emissive headlights & taillights
            Mesh bodyMesh = SaveMesh("Mesh_City_TrafficSedan_Body", BuildSedanBodyMesh());
            Mesh glassMesh = SaveMesh("Mesh_City_TrafficSedan_Glass", BuildSedanGlassMesh());

            MeshBuilder wheelsB = new MeshBuilder();
            float wheelRadius = 0.33f;
            float wheelWidth = 0.22f;
            float trackHalf = 0.82f;
            AddWheelCylinder(wheelsB, new Vector3(-trackHalf, wheelRadius, 1.38f), wheelRadius, wheelWidth);
            AddWheelCylinder(wheelsB, new Vector3(trackHalf, wheelRadius, 1.38f), wheelRadius, wheelWidth);
            AddWheelCylinder(wheelsB, new Vector3(-trackHalf, wheelRadius, -1.38f), wheelRadius, wheelWidth);
            AddWheelCylinder(wheelsB, new Vector3(trackHalf, wheelRadius, -1.38f), wheelRadius, wheelWidth);
            Mesh wheelsMesh = SaveMesh("Mesh_City_TrafficSedan_Wheels", wheelsB.ToMesh());

            MeshBuilder headB = new MeshBuilder();
            headB.AddBox(new Vector3(-0.62f, 0.62f, 2.18f), new Vector3(0.32f, 0.14f, 0.06f), 1f);
            headB.AddBox(new Vector3(0.62f, 0.62f, 2.18f), new Vector3(0.32f, 0.14f, 0.06f), 1f);
            Mesh headMesh = SaveMesh("Mesh_City_TrafficSedan_Headlights", headB.ToMesh());

            MeshBuilder tailB = new MeshBuilder();
            tailB.AddBox(new Vector3(-0.64f, 0.72f, -2.18f), new Vector3(0.34f, 0.12f, 0.06f), 1f);
            tailB.AddBox(new Vector3(0.64f, 0.72f, -2.18f), new Vector3(0.34f, 0.12f, 0.06f), 1f);
            Mesh tailMesh = SaveMesh("Mesh_City_TrafficSedan_Taillights", tailB.ToMesh());

            Mesh lod1Mesh = SaveMesh("Mesh_City_TrafficSedan_LOD1", BuildBoxMesh(new Vector3(0f, 0.725f, 0f), new Vector3(1.85f, 1.25f, 4.4f), 2f));

            GameObject root = new GameObject("City_TrafficSedan");
            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.725f, 0f);
            col.size = new Vector3(1.85f, 1.45f, 4.4f);

            Renderer[] lod0 =
            {
                AddMeshPart("Body", root.transform, bodyMesh, mats.TrafficSilver),
                AddMeshPart("Cabin_Glass", root.transform, glassMesh, mats.SkybridgeGlass),
                AddMeshPart("Wheels", root.transform, wheelsMesh, mats.StreetlampMetal),
                AddMeshPart("Headlights", root.transform, headMesh, mats.StreetlampEmissive),
                AddMeshPart("Taillights", root.transform, tailMesh, mats.TrafficRed)
            };
            Renderer[] lod1 =
            {
                AddMeshPart("Sedan_LOD1", root.transform, lod1Mesh, mats.TrafficSilver)
            };

            AttachLodGroup(root, lod0, lod1, 0.12f, 0.015f);
            SavePrefab(root, "City_TrafficSedan.prefab");
        }

        // -------------------------------------------------------------------
        // 4. Procedural Mesh Helpers
        // -------------------------------------------------------------------

        private static Mesh BuildBoxMesh(Vector3 center, Vector3 size, float uvTileSize)
        {
            MeshBuilder mb = new MeshBuilder();
            mb.AddBox(center, size, uvTileSize);
            return mb.ToMesh();
        }

        private static Mesh BuildChamferedPrismMesh(
            Vector3 baseCenter,
            float width,
            float depth,
            float height,
            float chamfer,
            float uvTileSize)
        {
            float hw = width * 0.5f;
            float hd = depth * 0.5f;
            float c = Mathf.Min(chamfer, Mathf.Min(hw, hd) * 0.45f);

            Vector2[] ring =
            {
                new Vector2(-hw + c, -hd),
                new Vector2( hw - c, -hd),
                new Vector2( hw,     -hd + c),
                new Vector2( hw,      hd - c),
                new Vector2( hw - c,  hd),
                new Vector2(-hw + c,  hd),
                new Vector2(-hw,      hd - c),
                new Vector2(-hw,     -hd + c)
            };

            MeshBuilder mb = new MeshBuilder();
            float y0 = baseCenter.y;
            float y1 = baseCenter.y + height;

            for (int i = 0; i < ring.Length; i++)
            {
                Vector2 a = ring[i];
                Vector2 b = ring[(i + 1) % ring.Length];
                Vector3 p0 = new Vector3(baseCenter.x + a.x, y0, baseCenter.z + a.y);
                Vector3 p1 = new Vector3(baseCenter.x + b.x, y0, baseCenter.z + b.y);
                Vector3 p2 = new Vector3(baseCenter.x + b.x, y1, baseCenter.z + b.y);
                Vector3 p3 = new Vector3(baseCenter.x + a.x, y1, baseCenter.z + a.y);

                float edgeLen = Vector2.Distance(a, b);
                mb.AddQuad(p0, p1, p2, p3, edgeLen / uvTileSize, height / uvTileSize);
            }

            // Top & bottom caps
            Vector3 topCenter = new Vector3(baseCenter.x, y1, baseCenter.z);
            Vector3 botCenter = new Vector3(baseCenter.x, y0, baseCenter.z);
            for (int i = 0; i < ring.Length; i++)
            {
                Vector2 a = ring[i];
                Vector2 b = ring[(i + 1) % ring.Length];
                mb.AddTriangle(
                    topCenter,
                    new Vector3(baseCenter.x + b.x, y1, baseCenter.z + b.y),
                    new Vector3(baseCenter.x + a.x, y1, baseCenter.z + a.y));
                mb.AddTriangle(
                    botCenter,
                    new Vector3(baseCenter.x + a.x, y0, baseCenter.z + a.y),
                    new Vector3(baseCenter.x + b.x, y0, baseCenter.z + b.y));
            }

            return mb.ToMesh();
        }

        private static Mesh BuildSedanBodyMesh()
        {
            // Profile in Z-Y plane extruded across X (-0.925..+0.925)
            // Length 4.4m (-2.2..+2.2), Width 1.85m, Max Height 1.45m
            MeshBuilder mb = new MeshBuilder();

            // Lower chassis + hood + trunk (sculpted loft along Z)
            (float z, float yBot, float yTop, float halfW)[] lowerSlices =
            {
                (-2.20f, 0.24f, 0.68f, 0.84f), // Rear bumper
                (-2.05f, 0.22f, 0.88f, 0.89f), // Trunk lip
                (-1.35f, 0.20f, 0.92f, 0.925f), // Rear deck
                ( 0.85f, 0.20f, 0.90f, 0.925f), // Beltline / cowl
                ( 1.95f, 0.22f, 0.72f, 0.88f), // Sloped hood nose
                ( 2.20f, 0.24f, 0.56f, 0.82f)  // Front bumper
            };
            AddLoftedProfile(mb, lowerSlices);

            // Upper greenhouse (sloped windshield, roof, rear window)
            (float z, float yBot, float yTop, float halfW)[] cabinSlices =
            {
                (-1.35f, 0.90f, 0.94f, 0.78f),
                (-0.78f, 0.90f, 1.41f, 0.72f),
                ( 0.35f, 0.90f, 1.45f, 0.72f),
                ( 0.92f, 0.90f, 0.94f, 0.78f)
            };
            AddLoftedProfile(mb, cabinSlices);

            return mb.ToMesh();
        }

        private static Mesh BuildSedanGlassMesh()
        {
            MeshBuilder mb = new MeshBuilder();
            (float z, float yBot, float yTop, float halfW)[] glassSlices =
            {
                (-1.26f, 0.93f, 0.98f, 0.79f),
                (-0.74f, 0.93f, 1.38f, 0.735f),
                ( 0.32f, 0.93f, 1.41f, 0.735f),
                ( 0.84f, 0.93f, 0.98f, 0.79f)
            };
            AddLoftedProfile(mb, glassSlices);
            return mb.ToMesh();
        }

        private static void AddLoftedProfile(MeshBuilder mb, (float z, float yBot, float yTop, float halfW)[] slices)
        {
            for (int i = 0; i < slices.Length - 1; i++)
            {
                var a = slices[i];
                var b = slices[i + 1];

                Vector3 aBL = new Vector3(-a.halfW, a.yBot, a.z);
                Vector3 aBR = new Vector3( a.halfW, a.yBot, a.z);
                Vector3 aTL = new Vector3(-a.halfW, a.yTop, a.z);
                Vector3 aTR = new Vector3( a.halfW, a.yTop, a.z);

                Vector3 bBL = new Vector3(-b.halfW, b.yBot, b.z);
                Vector3 bBR = new Vector3( b.halfW, b.yBot, b.z);
                Vector3 bTL = new Vector3(-b.halfW, b.yTop, b.z);
                Vector3 bTR = new Vector3( b.halfW, b.yTop, b.z);

                mb.AddQuad(aTL, aTR, bTR, bTL, 1f, 1f); // Top
                mb.AddQuad(bBL, bBR, aBR, aBL, 1f, 1f); // Bottom
                mb.AddQuad(bBL, aBL, aTL, bTL, 1f, 1f); // Left
                mb.AddQuad(aBR, bBR, bTR, aTR, 1f, 1f); // Right
            }

            // Back & Front caps
            var first = slices[0];
            mb.AddQuad(
                new Vector3( first.halfW, first.yBot, first.z),
                new Vector3(-first.halfW, first.yBot, first.z),
                new Vector3(-first.halfW, first.yTop, first.z),
                new Vector3( first.halfW, first.yTop, first.z),
                1f, 1f);

            var last = slices[slices.Length - 1];
            mb.AddQuad(
                new Vector3(-last.halfW, last.yBot, last.z),
                new Vector3( last.halfW, last.yBot, last.z),
                new Vector3( last.halfW, last.yTop, last.z),
                new Vector3(-last.halfW, last.yTop, last.z),
                1f, 1f);
        }

        private static void AddWheelCylinder(MeshBuilder mb, Vector3 center, float radius, float width)
        {
            Vector3 p0 = center + new Vector3(-width * 0.5f, 0f, 0f);
            Vector3 p1 = center + new Vector3( width * 0.5f, 0f, 0f);
            mb.AddCylinder(p0, p1, radius, radius, 12);
        }

        private sealed class MeshBuilder
        {
            private readonly List<Vector3> _verts = new List<Vector3>();
            private readonly List<Vector3> _norms = new List<Vector3>();
            private readonly List<Vector2> _uvs = new List<Vector2>();
            private readonly List<int> _tris = new List<int>();

            public void AddQuad(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float uScale, float vScale)
            {
                Vector3 n = Vector3.Cross(p1 - p0, p2 - p0).normalized;
                int baseIdx = _verts.Count;

                _verts.Add(p0); _verts.Add(p1); _verts.Add(p2); _verts.Add(p3);
                _norms.Add(n);  _norms.Add(n);  _norms.Add(n);  _norms.Add(n);

                _uvs.Add(new Vector2(0f, 0f));
                _uvs.Add(new Vector2(uScale, 0f));
                _uvs.Add(new Vector2(uScale, vScale));
                _uvs.Add(new Vector2(0f, vScale));

                _tris.Add(baseIdx);
                _tris.Add(baseIdx + 1);
                _tris.Add(baseIdx + 2);
                _tris.Add(baseIdx);
                _tris.Add(baseIdx + 2);
                _tris.Add(baseIdx + 3);
            }

            public void AddTriangle(Vector3 p0, Vector3 p1, Vector3 p2)
            {
                Vector3 n = Vector3.Cross(p1 - p0, p2 - p0).normalized;
                int baseIdx = _verts.Count;
                _verts.Add(p0); _verts.Add(p1); _verts.Add(p2);
                _norms.Add(n);  _norms.Add(n);  _norms.Add(n);
                _uvs.Add(Vector2.zero);
                _uvs.Add(Vector2.right);
                _uvs.Add(Vector2.up);
                _tris.Add(baseIdx);
                _tris.Add(baseIdx + 1);
                _tris.Add(baseIdx + 2);
            }

            public void AddBox(Vector3 center, Vector3 size, float uvTileSize)
            {
                Vector3 h = size * 0.5f;
                Vector3 c = center;

                Vector3 p000 = c + new Vector3(-h.x, -h.y, -h.z);
                Vector3 p100 = c + new Vector3( h.x, -h.y, -h.z);
                Vector3 p110 = c + new Vector3( h.x,  h.y, -h.z);
                Vector3 p010 = c + new Vector3(-h.x,  h.y, -h.z);

                Vector3 p001 = c + new Vector3(-h.x, -h.y,  h.z);
                Vector3 p101 = c + new Vector3( h.x, -h.y,  h.z);
                Vector3 p111 = c + new Vector3( h.x,  h.y,  h.z);
                Vector3 p011 = c + new Vector3(-h.x,  h.y,  h.z);

                float ux = size.x / uvTileSize;
                float uy = size.y / uvTileSize;
                float uz = size.z / uvTileSize;

                AddQuad(p000, p100, p110, p010, ux, uy); // -Z
                AddQuad(p101, p001, p011, p111, ux, uy); // +Z
                AddQuad(p001, p000, p010, p011, uz, uy); // -X
                AddQuad(p100, p101, p111, p110, uz, uy); // +X
                AddQuad(p010, p110, p111, p011, ux, uz); // +Y
                AddQuad(p001, p101, p100, p000, ux, uz); // -Y
            }

            public void AddCylinder(Vector3 p0, Vector3 p1, float r0, float r1, int segments)
            {
                AddTaperedTube(new[] { p0, p1 }, new[] { r0, r1 }, segments);
            }

            public void AddTaperedTube(Vector3[] points, float[] radii, int radialSegments)
            {
                if (points.Length < 2) return;

                List<Vector3[]> rings = new List<Vector3[]>(points.Length);
                for (int i = 0; i < points.Length; i++)
                {
                    Vector3 tangent = i == 0
                        ? (points[1] - points[0]).normalized
                        : (i == points.Length - 1
                            ? (points[i] - points[i - 1]).normalized
                            : (points[i + 1] - points[i - 1]).normalized);

                    if (tangent.sqrMagnitude < 1e-6f) tangent = Vector3.up;

                    Vector3 upRef = Mathf.Abs(Vector3.Dot(tangent, Vector3.up)) > 0.92f ? Vector3.forward : Vector3.up;
                    Vector3 right = Vector3.Cross(upRef, tangent).normalized;
                    Vector3 forward = Vector3.Cross(tangent, right).normalized;

                    Vector3[] ring = new Vector3[radialSegments];
                    float r = radii[i];
                    for (int s = 0; s < radialSegments; s++)
                    {
                        float angle = (s / (float)radialSegments) * Mathf.PI * 2f;
                        ring[s] = points[i] + (right * Mathf.Cos(angle) + forward * Mathf.Sin(angle)) * r;
                    }
                    rings.Add(ring);
                }

                for (int i = 0; i < rings.Count - 1; i++)
                {
                    Vector3[] rA = rings[i];
                    Vector3[] rB = rings[i + 1];
                    for (int s = 0; s < radialSegments; s++)
                    {
                        int next = (s + 1) % radialSegments;
                        AddQuad(rA[s], rA[next], rB[next], rB[s], 1f / radialSegments, 1f);
                    }
                }

                // End caps
                Vector3[] firstRing = rings[0];
                for (int s = 0; s < radialSegments; s++)
                {
                    int next = (s + 1) % radialSegments;
                    AddTriangle(points[0], firstRing[next], firstRing[s]);
                }

                Vector3[] lastRing = rings[rings.Count - 1];
                Vector3 lastPt = points[points.Length - 1];
                for (int s = 0; s < radialSegments; s++)
                {
                    int next = (s + 1) % radialSegments;
                    AddTriangle(lastPt, lastRing[s], lastRing[next]);
                }
            }

            public void AddArchedFrond(Vector3 origin, float yawDeg, float length, float width, float droop)
            {
                Quaternion rot = Quaternion.Euler(0f, yawDeg, 0f);
                const int steps = 5;
                Vector3[] leftPts = new Vector3[steps + 1];
                Vector3[] rightPts = new Vector3[steps + 1];

                for (int i = 0; i <= steps; i++)
                {
                    float t = i / (float)steps;
                    float z = t * length;
                    float y = Mathf.Sin(t * Mathf.PI * 0.65f) * 0.65f - t * t * droop;
                    float halfW = Mathf.Sin(Mathf.Clamp01(t * 0.92f + 0.08f) * Mathf.PI) * (width * 0.5f);

                    leftPts[i] = origin + rot * new Vector3(-halfW, y, z);
                    rightPts[i] = origin + rot * new Vector3( halfW, y, z);
                }

                for (int i = 0; i < steps; i++)
                {
                    // Top & bottom faces so fronds are visible from above and below
                    AddQuad(leftPts[i], rightPts[i], rightPts[i + 1], leftPts[i + 1], 1f, 1f / steps);
                    AddQuad(rightPts[i], leftPts[i], leftPts[i + 1], rightPts[i + 1], 1f, 1f / steps);
                }
            }

            public Mesh ToMesh()
            {
                Mesh mesh = new Mesh();
                mesh.SetVertices(_verts);
                mesh.SetNormals(_norms);
                mesh.SetUVs(0, _uvs);
                mesh.SetTriangles(_tris, 0);
                mesh.RecalculateBounds();
                mesh.Optimize();
                return mesh;
            }
        }

        // -------------------------------------------------------------------
        // 5. Asset Saving & Material/LOD Helpers
        // -------------------------------------------------------------------

        private static Mesh SaveMesh(string meshName, Mesh mesh)
        {
            mesh.name = meshName;
            string path = $"{MeshesFolder}/{meshName}.asset";
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(mesh, existing);
                EditorUtility.SetDirty(existing);
                UnityEngine.Object.DestroyImmediate(mesh);
                return existing;
            }

            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static void SavePrefab(GameObject root, string prefabFileName)
        {
            string prefabPath = $"{PrefabsFolder}/{prefabFileName}";
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
        }

        private static Renderer AddMeshPart(string name, Transform parent, Mesh mesh, Material mat)
        {
            GameObject go = AddChildMeshPart(name, parent, Vector3.zero, mesh, mat);
            return go.GetComponent<Renderer>();
        }

        private static GameObject AddChildMeshPart(string name, Transform parent, Vector3 localPos, Mesh mesh, Material mat)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.On;
            mr.receiveShadows = true;
            return go;
        }

        private static void AttachLodGroup(
            GameObject root,
            Renderer[] lod0Renderers,
            Renderer[] lod1Renderers,
            float lod0Transition,
            float cullTransition)
        {
            LODGroup lodGroup = root.AddComponent<LODGroup>();
            LOD[] lods =
            {
                new LOD(lod0Transition, lod0Renderers),
                new LOD(cullTransition, lod1Renderers)
            };
            lodGroup.SetLODs(lods);
            lodGroup.RecalculateBounds();
        }

        private static Material LoadOrCreateMaterial(string materialName, Shader shader)
        {
            string path = $"{MaterialsFolder}/{materialName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader && shader != null)
            {
                mat.shader = shader;
            }

            mat.enableInstancing = true;
            return mat;
        }

        private static void ConfigureOpaquePbr(
            Material mat,
            Color baseColor,
            float metallic,
            float smoothness,
            Texture2D baseMap = null,
            Texture2D normalMap = null,
            Texture2D maskMap = null)
        {
            SetSurfaceOpaque(mat);
            DisableEmission(mat);
            DisableClearcoat(mat);

            if (mat.HasProperty(BaseColorId)) mat.SetColor(BaseColorId, baseColor);
            if (mat.HasProperty(MetallicId)) mat.SetFloat(MetallicId, metallic);
            if (mat.HasProperty(SmoothnessId)) mat.SetFloat(SmoothnessId, smoothness);
            if (mat.HasProperty(BaseMapId)) mat.SetTexture(BaseMapId, baseMap);

            if (mat.HasProperty(BumpMapId))
            {
                mat.SetTexture(BumpMapId, normalMap);
                if (normalMap != null)
                {
                    mat.EnableKeyword("_NORMALMAP");
                    if (mat.HasProperty(BumpScaleId)) mat.SetFloat(BumpScaleId, 1.0f);
                }
                else
                {
                    mat.DisableKeyword("_NORMALMAP");
                }
            }

            if (mat.HasProperty(MetallicGlossMapId))
            {
                mat.SetTexture(MetallicGlossMapId, maskMap);
                if (maskMap != null) mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                else mat.DisableKeyword("_METALLICSPECGLOSSMAP");
            }

            if (mat.HasProperty(OcclusionMapId))
            {
                mat.SetTexture(OcclusionMapId, maskMap);
                if (mat.HasProperty(OcclusionStrengthId))
                {
                    mat.SetFloat(OcclusionStrengthId, maskMap != null ? 1.0f : 0.0f);
                }
            }
        }

        private static void ConfigureTransparentPbr(Material mat, Color baseColor, float metallic, float smoothness)
        {
            ConfigureOpaquePbr(mat, baseColor, metallic, smoothness);

            if (mat.HasProperty(SurfaceId)) mat.SetFloat(SurfaceId, 1.0f);
            if (mat.HasProperty(BlendId)) mat.SetFloat(BlendId, 0.0f);
            if (mat.HasProperty(SrcBlendId)) mat.SetFloat(SrcBlendId, (float)BlendMode.SrcAlpha);
            if (mat.HasProperty(DstBlendId)) mat.SetFloat(DstBlendId, (float)BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty(ZWriteId)) mat.SetFloat(ZWriteId, 0.0f);

            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = (int)RenderQueue.Transparent;
        }

        private static void SetSurfaceOpaque(Material mat)
        {
            if (mat.HasProperty(SurfaceId)) mat.SetFloat(SurfaceId, 0.0f);
            if (mat.HasProperty(SrcBlendId)) mat.SetFloat(SrcBlendId, (float)BlendMode.One);
            if (mat.HasProperty(DstBlendId)) mat.SetFloat(DstBlendId, (float)BlendMode.Zero);
            if (mat.HasProperty(ZWriteId)) mat.SetFloat(ZWriteId, 1.0f);

            mat.SetOverrideTag("RenderType", "Opaque");
            mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Geometry;
        }

        private static void EnableClearcoat(Material mat, float coatMask, float coatSmoothness)
        {
            mat.EnableKeyword("_CLEARCOAT");
            if (mat.HasProperty(ClearCoatId)) mat.SetFloat(ClearCoatId, 1.0f);
            if (mat.HasProperty(ClearCoatMaskId)) mat.SetFloat(ClearCoatMaskId, coatMask);
            if (mat.HasProperty(ClearCoatSmoothnessId)) mat.SetFloat(ClearCoatSmoothnessId, coatSmoothness);
            if (mat.HasProperty(CoatMaskId)) mat.SetFloat(CoatMaskId, coatMask);
            if (mat.HasProperty(CoatSmoothnessId)) mat.SetFloat(CoatSmoothnessId, coatSmoothness);
        }

        private static void DisableClearcoat(Material mat)
        {
            mat.DisableKeyword("_CLEARCOAT");
            if (mat.HasProperty(ClearCoatId)) mat.SetFloat(ClearCoatId, 0.0f);
            if (mat.HasProperty(ClearCoatMaskId)) mat.SetFloat(ClearCoatMaskId, 0.0f);
            if (mat.HasProperty(CoatMaskId)) mat.SetFloat(CoatMaskId, 0.0f);
        }

        private static void EnableEmission(Material mat, Color hdrEmission, Texture2D emissionMap = null)
        {
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            if (mat.HasProperty(EmissionMapId)) mat.SetTexture(EmissionMapId, emissionMap);
            if (mat.HasProperty(EmissionColorId)) mat.SetColor(EmissionColorId, hdrEmission);
        }

        private static void DisableEmission(Material mat)
        {
            mat.DisableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            if (mat.HasProperty(EmissionMapId)) mat.SetTexture(EmissionMapId, null);
            if (mat.HasProperty(EmissionColorId)) mat.SetColor(EmissionColorId, Color.black);
        }

        private static Texture2D LoadTex(string filename)
        {
            return AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesFolder}/{filename}");
        }

        private static Color HexColor(byte r, byte g, byte b)
        {
            return new Color(r / 255f, g / 255f, b / 255f, 1.0f);
        }

        private static void EnsureFolderExists(string assetFolder)
        {
            if (AssetDatabase.IsValidFolder(assetFolder))
            {
                return;
            }

            string[] parts = assetFolder.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }
    }
}
