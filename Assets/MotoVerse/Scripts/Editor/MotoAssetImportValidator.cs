using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MotoVerse.Editor
{
    public enum AssetValidationCategory
    {
        HeroBike = 0,
        Rider = 1,
        RivalBike = 2,
        TrafficVehicle = 3,
        RoadModule = 4,
        Building = 5,
        Prop = 6
    }

    public enum TextureValidationRole
    {
        Albedo = 0,
        NormalMap = 1,
        MaskMap = 2,
        SingleChannelMask = 3,
        UiSprite = 4,
        VfxFlipbook = 5
    }

    public enum ValidationSeverity
    {
        Warning = 0,
        Error = 1
    }

    public readonly struct ValidationIssue
    {
        public readonly ValidationSeverity Severity;
        public readonly string Code;
        public readonly string AssetPath;
        public readonly string Message;

        public ValidationIssue(ValidationSeverity severity, string code, string assetPath, string message)
        {
            Severity = severity;
            Code = code;
            AssetPath = assetPath ?? string.Empty;
            Message = message ?? string.Empty;
        }

        public override string ToString()
        {
            return $"[{Severity}] ({Code}) {AssetPath}: {Message}";
        }
    }

    public readonly struct AssetBudgetSpec
    {
        public readonly int RequiredLodCount;
        public readonly int MaxMaterialSlots;
        public readonly int[] MaxTrisPerLod;
        public readonly float[] MinScreenHeightPerLod;
        public readonly bool RequireStaticLightmapUvs;
        public readonly bool RequireHumanoidRig;

        public AssetBudgetSpec(
            int requiredLodCount,
            int maxMaterialSlots,
            int[] maxTrisPerLod,
            float[] minScreenHeightPerLod,
            bool requireStaticLightmapUvs,
            bool requireHumanoidRig)
        {
            RequiredLodCount = requiredLodCount;
            MaxMaterialSlots = maxMaterialSlots;
            MaxTrisPerLod = maxTrisPerLod;
            MinScreenHeightPerLod = minScreenHeightPerLod;
            RequireStaticLightmapUvs = requireStaticLightmapUvs;
            RequireHumanoidRig = requireHumanoidRig;
        }
    }

    public readonly struct ModelImportSettingsSnapshot
    {
        public readonly float GlobalScale;
        public readonly bool UseFileUnits;
        public readonly bool ImportBlendShapes;
        public readonly bool ImportCameras;
        public readonly bool ImportLights;
        public readonly bool IsReadable;
        public readonly bool GenerateSecondaryUV;
        public readonly MeshOptimizationFlags MeshOptimization;
        public readonly ModelImporterMaterialImportMode MaterialImportMode;
        public readonly ModelImporterAnimationType AnimationType;
        public readonly ModelImporterSkinWeights SkinWeights;

        public ModelImportSettingsSnapshot(
            float globalScale,
            bool useFileUnits,
            bool importBlendShapes,
            bool importCameras,
            bool importLights,
            bool isReadable,
            bool generateSecondaryUV,
            MeshOptimizationFlags meshOptimization,
            ModelImporterMaterialImportMode materialImportMode,
            ModelImporterAnimationType animationType,
            ModelImporterSkinWeights skinWeights)
        {
            GlobalScale = globalScale;
            UseFileUnits = useFileUnits;
            ImportBlendShapes = importBlendShapes;
            ImportCameras = importCameras;
            ImportLights = importLights;
            IsReadable = isReadable;
            GenerateSecondaryUV = generateSecondaryUV;
            MeshOptimization = meshOptimization;
            MaterialImportMode = materialImportMode;
            AnimationType = animationType;
            SkinWeights = skinWeights;
        }
    }

    public readonly struct TextureImportSettingsSnapshot
    {
        public readonly TextureImporterType TextureType;
        public readonly bool SRgbTexture;
        public readonly bool MipmapEnabled;
        public readonly bool StreamingMipmaps;
        public readonly int DefaultMaxTextureSize;
        public readonly TextureImporterCompression DefaultCompression;
        public readonly bool HasPcOverride;
        public readonly int PcMaxTextureSize;
        public readonly TextureImporterFormat PcFormat;
        public readonly bool HasAndroidOverride;
        public readonly int AndroidMaxTextureSize;
        public readonly TextureImporterFormat AndroidFormat;
        public readonly bool HasIosOverride;
        public readonly int IosMaxTextureSize;
        public readonly TextureImporterFormat IosFormat;

        public TextureImportSettingsSnapshot(
            TextureImporterType textureType,
            bool sRgbTexture,
            bool mipmapEnabled,
            bool streamingMipmaps,
            int defaultMaxTextureSize,
            TextureImporterCompression defaultCompression,
            bool hasPcOverride,
            int pcMaxTextureSize,
            TextureImporterFormat pcFormat,
            bool hasAndroidOverride,
            int androidMaxTextureSize,
            TextureImporterFormat androidFormat,
            bool hasIosOverride,
            int iosMaxTextureSize,
            TextureImporterFormat iosFormat)
        {
            TextureType = textureType;
            SRgbTexture = sRgbTexture;
            MipmapEnabled = mipmapEnabled;
            StreamingMipmaps = streamingMipmaps;
            DefaultMaxTextureSize = defaultMaxTextureSize;
            DefaultCompression = defaultCompression;
            HasPcOverride = hasPcOverride;
            PcMaxTextureSize = pcMaxTextureSize;
            PcFormat = pcFormat;
            HasAndroidOverride = hasAndroidOverride;
            AndroidMaxTextureSize = androidMaxTextureSize;
            AndroidFormat = androidFormat;
            HasIosOverride = hasIosOverride;
            IosMaxTextureSize = iosMaxTextureSize;
            IosFormat = iosFormat;
        }
    }

    public readonly struct LodLevelSnapshot
    {
        public readonly int TriangleCount;
        public readonly int MaterialSlotCount;
        public readonly float ScreenRelativeHeight;

        public LodLevelSnapshot(int triangleCount, int materialSlotCount, float screenRelativeHeight)
        {
            TriangleCount = triangleCount;
            MaterialSlotCount = materialSlotCount;
            ScreenRelativeHeight = screenRelativeHeight;
        }
    }

    /// <summary>
    /// Read-only Unity 6.3 LTS URP asset specification validator enforcing
    /// <c>docs/specs/ASSET_SPORTBIKE_SPEC.md</c>, <c>ASSET_RIDER_SPEC.md</c>,
    /// <c>MATERIAL_AND_TEXTURE_STRATEGY.md</c>, and <c>ASSET_IMPORT_AND_LOD_SPEC.md</c>.
    /// Never mutates scenes, ProjectSettings, or imported assets.
    /// </summary>
    public static class MotoAssetImportValidator
    {
        private const string ProductionArtRoot = "Assets/Art";
        private const string MenuPath = "MotoVerse/Validation/Validate Asset Specs";

        private static readonly Dictionary<AssetValidationCategory, AssetBudgetSpec> Budgets =
            new Dictionary<AssetValidationCategory, AssetBudgetSpec>
            {
                {
                    AssetValidationCategory.HeroBike,
                    new AssetBudgetSpec(
                        requiredLodCount: 4,
                        maxMaterialSlots: 7,
                        maxTrisPerLod: new[] { 95000, 45000, 20000, 8000 },
                        minScreenHeightPerLod: new[] { 0.45f, 0.20f, 0.08f, 0.015f },
                        requireStaticLightmapUvs: false,
                        requireHumanoidRig: false)
                },
                {
                    AssetValidationCategory.Rider,
                    new AssetBudgetSpec(
                        requiredLodCount: 4,
                        maxMaterialSlots: 4,
                        maxTrisPerLod: new[] { 35000, 18000, 9000, 4000 },
                        minScreenHeightPerLod: new[] { 0.45f, 0.20f, 0.08f, 0.015f },
                        requireStaticLightmapUvs: false,
                        requireHumanoidRig: true)
                },
                {
                    AssetValidationCategory.RivalBike,
                    new AssetBudgetSpec(
                        requiredLodCount: 4,
                        maxMaterialSlots: 4,
                        maxTrisPerLod: new[] { 45000, 20000, 9000, 4000 },
                        minScreenHeightPerLod: new[] { 0.38f, 0.16f, 0.06f, 0.012f },
                        requireStaticLightmapUvs: false,
                        requireHumanoidRig: false)
                },
                {
                    AssetValidationCategory.TrafficVehicle,
                    new AssetBudgetSpec(
                        requiredLodCount: 4,
                        maxMaterialSlots: 3,
                        maxTrisPerLod: new[] { 20000, 8000, 3500, 1000 },
                        minScreenHeightPerLod: new[] { 0.35f, 0.15f, 0.05f, 0.012f },
                        requireStaticLightmapUvs: false,
                        requireHumanoidRig: false)
                },
                {
                    AssetValidationCategory.RoadModule,
                    new AssetBudgetSpec(
                        requiredLodCount: 3,
                        maxMaterialSlots: 2,
                        maxTrisPerLod: new[] { 4500, 1000, 400 },
                        minScreenHeightPerLod: new[] { 0.25f, 0.08f, 0.015f },
                        requireStaticLightmapUvs: true,
                        requireHumanoidRig: false)
                },
                {
                    AssetValidationCategory.Building,
                    new AssetBudgetSpec(
                        requiredLodCount: 4,
                        maxMaterialSlots: 4,
                        maxTrisPerLod: new[] { 15000, 7500, 3000, 750 },
                        minScreenHeightPerLod: new[] { 0.35f, 0.14f, 0.04f, 0.008f },
                        requireStaticLightmapUvs: true,
                        requireHumanoidRig: false)
                },
                {
                    AssetValidationCategory.Prop,
                    new AssetBudgetSpec(
                        requiredLodCount: 3,
                        maxMaterialSlots: 2,
                        maxTrisPerLod: new[] { 5000, 2000, 600 },
                        minScreenHeightPerLod: new[] { 0.30f, 0.10f, 0.02f },
                        requireStaticLightmapUvs: true,
                        requireHumanoidRig: false)
                }
            };

        private static readonly string[] RequiredBikeNodes =
        {
            "HeroBike_Root",
            "Steering_Pivot",
            "FrontFork_Upper",
            "FrontFork_Lower",
            "FrontWheel_Hub",
            "FrontWheel_Spin",
            "Swingarm_Pivot",
            "RearWheel_Hub",
            "RearWheel_Spin",
            "Chain_Mesh_Scroll",
            "HandGrip_L",
            "HandGrip_R",
            "FootPeg_L",
            "FootPeg_R",
            "Pelvis_Seat"
        };

        private static readonly string[] RequiredRiderBones =
        {
            "Hips",
            "Spine",
            "Chest",
            "UpperChest",
            "Neck",
            "Head",
            "HeadVisorMount",
            "LeftUpperArm",
            "LeftLowerArm",
            "LeftHand",
            "RightUpperArm",
            "RightLowerArm",
            "RightHand",
            "LeftUpperLeg",
            "LeftLowerLeg",
            "LeftFoot",
            "RightUpperLeg",
            "RightLowerLeg",
            "RightFoot"
        };

        public static AssetBudgetSpec GetBudget(AssetValidationCategory category)
        {
            return Budgets[category];
        }

        [MenuItem(MenuPath)]
        public static void ValidateAllInMenu()
        {
            List<ValidationIssue> issues = ValidateProjectArtAssets(out int inspectedModels, out int inspectedTextures, out int inspectedPrefabs);

            int errorCount = 0;
            int warningCount = 0;
            foreach (ValidationIssue issue in issues)
            {
                if (issue.Severity == ValidationSeverity.Error)
                {
                    errorCount++;
                    Debug.LogError(issue.ToString());
                }
                else
                {
                    warningCount++;
                    Debug.LogWarning(issue.ToString());
                }
            }

            Debug.Log(
                $"[MotoAssetImportValidator] Scan complete. Inspected Models={inspectedModels}, Textures={inspectedTextures}, Prefabs={inspectedPrefabs}. Errors={errorCount}, Warnings={warningCount}.");
        }

        public static List<ValidationIssue> ValidateProjectArtAssets(
            out int inspectedModels,
            out int inspectedTextures,
            out int inspectedPrefabs)
        {
            var issues = new List<ValidationIssue>();
            inspectedModels = 0;
            inspectedTextures = 0;
            inspectedPrefabs = 0;

            if (!AssetDatabase.IsValidFolder(ProductionArtRoot))
            {
                issues.Add(new ValidationIssue(
                    ValidationSeverity.Warning,
                    "ART_ROOT_MISSING",
                    ProductionArtRoot,
                    "Assets/Art folder does not exist yet (greybox phase). Zero production art assets to validate."));
                return issues;
            }

            string[] modelGuids = AssetDatabase.FindAssets("t:Model", new[] { ProductionArtRoot });
            foreach (string guid in modelGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null) continue;

                inspectedModels++;
                AssetValidationCategory category = InferCategoryFromPath(path);
                ValidateModelImporter(importer, category, path, issues);

                GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (modelAsset != null)
                {
                    LODGroup lodGroup = modelAsset.GetComponent<LODGroup>();
                    if (lodGroup != null)
                    {
                        ValidateLodGroup(lodGroup, category, path, issues);
                    }
                    else if (CountAllMeshTriangles(modelAsset) > 500)
                    {
                        issues.Add(new ValidationIssue(
                            ValidationSeverity.Error,
                            "LOD_MISSING",
                            path,
                            "Model exceeds 500 triangles and has no LODGroup component."));
                    }

                    if (category == AssetValidationCategory.HeroBike)
                    {
                        ValidateHeroBikeHierarchy(modelAsset.transform, path, issues);
                    }
                    else if (category == AssetValidationCategory.Rider)
                    {
                        ValidateRiderHierarchy(modelAsset.transform, path, issues);
                    }
                }
            }

            string[] texGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { ProductionArtRoot });
            foreach (string guid in texGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                inspectedTextures++;
                TextureValidationRole role = InferTextureRoleFromPath(path);
                bool garage4KAllowed = path.IndexOf("paint", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                       path.IndexOf("livery", StringComparison.OrdinalIgnoreCase) >= 0;
                ValidateTextureImporter(importer, role, garage4KAllowed, path, issues);
            }

            string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { ProductionArtRoot });
            foreach (string guid in prefabGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) continue;

                inspectedPrefabs++;
                AssetValidationCategory category = InferCategoryFromPath(path);
                LODGroup lodGroup = prefab.GetComponent<LODGroup>();
                if (lodGroup != null)
                {
                    ValidateLodGroup(lodGroup, category, path, issues);
                }

                if (category == AssetValidationCategory.HeroBike)
                {
                    ValidateHeroBikeHierarchy(prefab.transform, path, issues);
                }
                else if (category == AssetValidationCategory.Rider)
                {
                    ValidateRiderHierarchy(prefab.transform, path, issues);
                }
            }

            return issues;
        }

        public static void ValidateModelImporter(
            ModelImporter importer,
            AssetValidationCategory category,
            string assetPath,
            List<ValidationIssue> issues)
        {
            if (importer == null || issues == null) return;

            var snapshot = new ModelImportSettingsSnapshot(
                importer.globalScale,
                importer.useFileUnits,
                importer.importBlendShapes,
                importer.importCameras,
                importer.importLights,
                importer.isReadable,
                importer.generateSecondaryUV,
                importer.meshOptimizationFlags,
                importer.materialImportMode,
                importer.animationType,
                importer.skinWeights);

            ValidateModelImportSettings(in snapshot, category, assetPath, issues);
        }

        public static void ValidateModelImportSettings(
            in ModelImportSettingsSnapshot settings,
            AssetValidationCategory category,
            string assetPath,
            List<ValidationIssue> issues)
        {
            if (issues == null) return;
            AssetBudgetSpec budget = Budgets[category];

            if (Mathf.Abs(settings.GlobalScale - 1.0f) > 0.0001f)
            {
                issues.Add(new ValidationIssue(
                    ValidationSeverity.Error,
                    "FBX_SCALE_FACTOR",
                    assetPath,
                    $"ModelImporter.globalScale must be 1.0 (found {settings.GlobalScale:F4})."));
            }

            if (!settings.UseFileUnits)
            {
                issues.Add(new ValidationIssue(
                    ValidationSeverity.Error,
                    "FBX_CONVERT_UNITS",
                    assetPath,
                    "ModelImporter.useFileUnits (Convert Units) must be enabled for 1m = 1 Unity unit."));
            }

            if (settings.ImportBlendShapes)
            {
                issues.Add(new ValidationIssue(
                    ValidationSeverity.Warning,
                    "FBX_BLENDSHAPES_ON",
                    assetPath,
                    "ModelImporter.importBlendShapes should be OFF unless blendshapes are explicitly required."));
            }

            if (settings.ImportCameras || settings.ImportLights)
            {
                issues.Add(new ValidationIssue(
                    ValidationSeverity.Error,
                    "FBX_CAMERAS_LIGHTS_ON",
                    assetPath,
                    "ModelImporter.importCameras and importLights must be OFF."));
            }

            if (settings.IsReadable)
            {
                issues.Add(new ValidationIssue(
                    ValidationSeverity.Error,
                    "FBX_READ_WRITE_ENABLED",
                    assetPath,
                    "ModelImporter.isReadable must be OFF on visual meshes to avoid 2x RAM/VRAM duplication."));
            }

            if (settings.MeshOptimization != MeshOptimizationFlags.Everything)
            {
                issues.Add(new ValidationIssue(
                    ValidationSeverity.Error,
                    "FBX_OPTIMIZE_MESH_OFF",
                    assetPath,
                    $"ModelImporter.meshOptimizationFlags must be Everything (found {settings.MeshOptimization})."));
            }

            if (budget.RequireStaticLightmapUvs && !settings.GenerateSecondaryUV)
            {
                issues.Add(new ValidationIssue(
                    ValidationSeverity.Error,
                    "FBX_LIGHTMAP_UV_MISSING",
                    assetPath,
                    $"Static category {category} requires ModelImporter.generateSecondaryUV = true."));
            }
            else if (!budget.RequireStaticLightmapUvs && settings.GenerateSecondaryUV)
            {
                issues.Add(new ValidationIssue(
                    ValidationSeverity.Warning,
                    "FBX_DYNAMIC_LIGHTMAP_UV",
                    assetPath,
                    $"Dynamic category {category} should have generateSecondaryUV = false."));
            }

            if (settings.MaterialImportMode != ModelImporterMaterialImportMode.None)
            {
                issues.Add(new ValidationIssue(
                    ValidationSeverity.Warning,
                    "FBX_EMBEDDED_MATERIALS",
                    assetPath,
                    "ModelImporter.materialImportMode should be None; assign shared canonical URP materials on the prefab."));
            }

            if (budget.RequireHumanoidRig)
            {
                if (settings.AnimationType != ModelImporterAnimationType.Human)
                {
                    issues.Add(new ValidationIssue(
                        ValidationSeverity.Error,
                        "RIDER_NOT_HUMANOID",
                        assetPath,
                        $"Rider rig must use ModelImporterAnimationType.Human (found {settings.AnimationType})."));
                }

                if (settings.SkinWeights != ModelImporterSkinWeights.Standard)
                {
                    issues.Add(new ValidationIssue(
                        ValidationSeverity.Error,
                        "RIDER_SKIN_WEIGHTS",
                        assetPath,
                        "Rider skinWeights must be Standard (4 bones max per vertex)."));
                }
            }
        }

        public static void ValidateTextureImporter(
            TextureImporter importer,
            TextureValidationRole role,
            bool isGarageHero4kAllowed,
            string assetPath,
            List<ValidationIssue> issues)
        {
            if (importer == null || issues == null) return;

            TextureImporterPlatformSettings pc = importer.GetPlatformTextureSettings("Standalone");
            TextureImporterPlatformSettings android = importer.GetPlatformTextureSettings("Android");
            TextureImporterPlatformSettings ios = importer.GetPlatformTextureSettings("iPhone");

            var snapshot = new TextureImportSettingsSnapshot(
                importer.textureType,
                importer.sRGBTexture,
                importer.mipmapEnabled,
                importer.streamingMipmaps,
                importer.maxTextureSize,
                importer.textureCompression,
                pc.overridden,
                pc.maxTextureSize,
                pc.format,
                android.overridden,
                android.maxTextureSize,
                android.format,
                ios.overridden,
                ios.maxTextureSize,
                ios.format);

            ValidateTextureImportSettings(in snapshot, role, isGarageHero4kAllowed, assetPath, issues);
        }

        public static void ValidateTextureImportSettings(
            in TextureImportSettingsSnapshot settings,
            TextureValidationRole role,
            bool isGarageHero4kAllowed,
            string assetPath,
            List<ValidationIssue> issues)
        {
            if (issues == null) return;

            if (role == TextureValidationRole.NormalMap)
            {
                if (settings.TextureType != TextureImporterType.NormalMap)
                {
                    issues.Add(new ValidationIssue(
                        ValidationSeverity.Error,
                        "TEX_NORMAL_TYPE",
                        assetPath,
                        "Normal map must use TextureImporterType.NormalMap."));
                }
                if (settings.SRgbTexture)
                {
                    issues.Add(new ValidationIssue(
                        ValidationSeverity.Error,
                        "TEX_NORMAL_SRGB",
                        assetPath,
                        "Normal map must have sRGBTexture = false (Linear)."));
                }
            }
            else if (role == TextureValidationRole.MaskMap || role == TextureValidationRole.SingleChannelMask)
            {
                if (settings.SRgbTexture)
                {
                    issues.Add(new ValidationIssue(
                        ValidationSeverity.Error,
                        "TEX_MASK_SRGB",
                        assetPath,
                        "MaskMap / linear data texture must have sRGBTexture = false."));
                }
            }
            else if (role == TextureValidationRole.Albedo)
            {
                if (!settings.SRgbTexture)
                {
                    issues.Add(new ValidationIssue(
                        ValidationSeverity.Error,
                        "TEX_ALBEDO_LINEAR",
                        assetPath,
                        "Albedo texture must have sRGBTexture = true."));
                }
            }

            if (role != TextureValidationRole.UiSprite && !settings.MipmapEnabled)
            {
                issues.Add(new ValidationIssue(
                    ValidationSeverity.Error,
                    "TEX_MIPMAPS_OFF",
                    assetPath,
                    "World/vehicle/rider textures must have mipmapEnabled = true."));
            }

            if (role != TextureValidationRole.UiSprite && role != TextureValidationRole.VfxFlipbook && !settings.StreamingMipmaps)
            {
                issues.Add(new ValidationIssue(
                    ValidationSeverity.Error,
                    "TEX_STREAMING_OFF",
                    assetPath,
                    "Mipmap Streaming (streamingMipmaps) is mandatory to fit inside 3,072 MB texture pool."));
            }

            if (settings.DefaultCompression == TextureImporterCompression.Uncompressed && role != TextureValidationRole.UiSprite)
            {
                issues.Add(new ValidationIssue(
                    ValidationSeverity.Error,
                    "TEX_UNCOMPRESSED",
                    assetPath,
                    "Uncompressed textures are prohibited outside UI sprites."));
            }

            int pcSizeCap = isGarageHero4kAllowed ? 4096 : 2048;
            int effectivePcSize = settings.HasPcOverride ? settings.PcMaxTextureSize : settings.DefaultMaxTextureSize;
            if (effectivePcSize > pcSizeCap)
            {
                issues.Add(new ValidationIssue(
                    ValidationSeverity.Error,
                    "TEX_PC_SIZE_CAP",
                    assetPath,
                    $"PC texture size {effectivePcSize} exceeds cap {pcSizeCap}."));
            }

            if (settings.HasPcOverride && role == TextureValidationRole.NormalMap && settings.PcFormat != TextureImporterFormat.BC5)
            {
                issues.Add(new ValidationIssue(
                    ValidationSeverity.Warning,
                    "TEX_PC_NORMAL_BC5",
                    assetPath,
                    $"PC NormalMap override should use BC5 (found {settings.PcFormat})."));
            }

            if (settings.HasPcOverride &&
                (role == TextureValidationRole.Albedo || role == TextureValidationRole.MaskMap) &&
                settings.PcFormat != TextureImporterFormat.BC7)
            {
                issues.Add(new ValidationIssue(
                    ValidationSeverity.Warning,
                    "TEX_PC_BC7",
                    assetPath,
                    $"PC Albedo/MaskMap override should use BC7 (found {settings.PcFormat})."));
            }

            ValidateMobilePlatformOverride("Android", settings.HasAndroidOverride, settings.AndroidMaxTextureSize, settings.AndroidFormat, role, assetPath, issues);
            ValidateMobilePlatformOverride("iOS", settings.HasIosOverride, settings.IosMaxTextureSize, settings.IosFormat, role, assetPath, issues);
        }

        private static void ValidateMobilePlatformOverride(
            string platformName,
            bool hasOverride,
            int maxTextureSize,
            TextureImporterFormat format,
            TextureValidationRole role,
            string assetPath,
            List<ValidationIssue> issues)
        {
            if (!hasOverride) return;

            int mobileCap = role == TextureValidationRole.VfxFlipbook ? 256 : 1024;
            if (maxTextureSize > mobileCap)
            {
                issues.Add(new ValidationIssue(
                    ValidationSeverity.Error,
                    "TEX_MOBILE_SIZE_CAP",
                    assetPath,
                    $"{platformName} texture size {maxTextureSize} exceeds mobile cap {mobileCap}."));
            }

            bool isValidAstc =
                format == TextureImporterFormat.ASTC_4x4 ||
                format == TextureImporterFormat.ASTC_5x5 ||
                format == TextureImporterFormat.ASTC_6x6 ||
                format == TextureImporterFormat.ASTC_8x8;
            if (!isValidAstc)
            {
                issues.Add(new ValidationIssue(
                    ValidationSeverity.Warning,
                    "TEX_MOBILE_ASTC",
                    assetPath,
                    $"{platformName} override should use ASTC 5x5/6x6/8x8 compression (found {format})."));
            }
        }

        public static void ValidateLodGroup(
            LODGroup lodGroup,
            AssetValidationCategory category,
            string assetPath,
            List<ValidationIssue> issues)
        {
            if (lodGroup == null || issues == null) return;

            LOD[] unityLods = lodGroup.GetLODs();
            var snapshots = new List<LodLevelSnapshot>(unityLods.Length);
            var uniqueMaterials = new HashSet<Material>();

            for (int i = 0; i < unityLods.Length; i++)
            {
                int triCount = 0;
                uniqueMaterials.Clear();
                Renderer[] renderers = unityLods[i].renderers;
                if (renderers != null)
                {
                    foreach (Renderer r in renderers)
                    {
                        if (r == null) continue;
                        Mesh mesh = ExtractMesh(r);
                        if (mesh != null)
                        {
                            triCount += CountMeshTriangles(mesh);
                        }

                        Material[] mats = r.sharedMaterials;
                        if (mats != null)
                        {
                            foreach (Material m in mats)
                            {
                                if (m != null) uniqueMaterials.Add(m);
                            }
                        }
                    }
                }

                snapshots.Add(new LodLevelSnapshot(
                    triCount,
                    uniqueMaterials.Count,
                    unityLods[i].screenRelativeTransitionHeight));
            }

            ValidateLodLevels(snapshots, lodGroup.fadeMode, category, assetPath, issues);
        }

        public static void ValidateLodLevels(
            IReadOnlyList<LodLevelSnapshot> lods,
            LODFadeMode fadeMode,
            AssetValidationCategory category,
            string assetPath,
            List<ValidationIssue> issues)
        {
            if (lods == null || issues == null) return;
            AssetBudgetSpec budget = Budgets[category];

            if (fadeMode != LODFadeMode.CrossFade)
            {
                issues.Add(new ValidationIssue(
                    ValidationSeverity.Warning,
                    "LOD_FADE_MODE",
                    assetPath,
                    $"LODGroup.fadeMode should be CrossFade for smooth transitions (found {fadeMode})."));
            }

            if (lods.Count < budget.RequiredLodCount)
            {
                issues.Add(new ValidationIssue(
                    ValidationSeverity.Error,
                    "LOD_COUNT_LOW",
                    assetPath,
                    $"Category {category} requires at least {budget.RequiredLodCount} LOD tiers (found {lods.Count})."));
            }

            int prevTris = int.MaxValue;
            int checkCount = Mathf.Min(lods.Count, budget.MaxTrisPerLod.Length);
            for (int i = 0; i < checkCount; i++)
            {
                LodLevelSnapshot lod = lods[i];
                int maxTris = budget.MaxTrisPerLod[i];

                if (lod.TriangleCount > maxTris)
                {
                    issues.Add(new ValidationIssue(
                        ValidationSeverity.Error,
                        "LOD_TRIS_EXCEEDED",
                        assetPath,
                        $"LOD{i} triangle count {lod.TriangleCount} exceeds {category} budget {maxTris}."));
                }

                if (i > 0 && lod.TriangleCount >= prevTris && prevTris > 0)
                {
                    issues.Add(new ValidationIssue(
                        ValidationSeverity.Warning,
                        "LOD_NON_MONOTONIC",
                        assetPath,
                        $"LOD{i} triangles ({lod.TriangleCount}) are not strictly less than LOD{i - 1} ({prevTris})."));
                }
                prevTris = lod.TriangleCount;

                if (lod.MaterialSlotCount > budget.MaxMaterialSlots)
                {
                    issues.Add(new ValidationIssue(
                        ValidationSeverity.Error,
                        "MATERIAL_SLOTS_EXCEEDED",
                        assetPath,
                        $"LOD{i} uses {lod.MaterialSlotCount} material slots, exceeding {category} cap {budget.MaxMaterialSlots}."));
                }

                if (i < budget.MinScreenHeightPerLod.Length &&
                    lod.ScreenRelativeHeight < budget.MinScreenHeightPerLod[i] * 0.5f)
                {
                    issues.Add(new ValidationIssue(
                        ValidationSeverity.Warning,
                        "LOD_SCREEN_HEIGHT_LOW",
                        assetPath,
                        $"LOD{i} screen height {lod.ScreenRelativeHeight:F3} is unusually low vs target {budget.MinScreenHeightPerLod[i]:F3}."));
                }
            }
        }

        public static void ValidateHeroBikeHierarchy(Transform root, string assetPath, List<ValidationIssue> issues)
        {
            if (root == null || issues == null) return;

            var byName = IndexHierarchy(root);

            if (!string.Equals(root.name, "HeroBike_Root", StringComparison.Ordinal) &&
                !byName.ContainsKey("HeroBike_Root"))
            {
                issues.Add(new ValidationIssue(
                    ValidationSeverity.Error,
                    "BIKE_ROOT_NAME",
                    assetPath,
                    $"Root transform must be named 'HeroBike_Root' (found '{root.name}')."));
            }

            foreach (string requiredName in RequiredBikeNodes)
            {
                if (!byName.ContainsKey(requiredName))
                {
                    issues.Add(new ValidationIssue(
                        ValidationSeverity.Error,
                        "BIKE_PIVOT_MISSING",
                        assetPath,
                        $"Missing mandatory Hero Bike node '{requiredName}'."));
                }
            }

            // Verify parent-child steering/fork/wheel kinematic chain
            AssertDescendant(byName, "Steering_Pivot", "HeroBike_Root", assetPath, issues);
            AssertDescendant(byName, "FrontFork_Upper", "Steering_Pivot", assetPath, issues);
            AssertDescendant(byName, "FrontFork_Lower", "FrontFork_Upper", assetPath, issues);
            AssertDescendant(byName, "FrontWheel_Hub", "FrontFork_Lower", assetPath, issues);
            AssertDescendant(byName, "FrontWheel_Spin", "FrontWheel_Hub", assetPath, issues);
            AssertDescendant(byName, "HandGrip_L", "Steering_Pivot", assetPath, issues);
            AssertDescendant(byName, "HandGrip_R", "Steering_Pivot", assetPath, issues);

            // Verify rear kinematic chain
            AssertDescendant(byName, "Swingarm_Pivot", "HeroBike_Root", assetPath, issues);
            AssertDescendant(byName, "RearWheel_Hub", "Swingarm_Pivot", assetPath, issues);
            AssertDescendant(byName, "RearWheel_Spin", "RearWheel_Hub", assetPath, issues);
            AssertDescendant(byName, "Chain_Mesh_Scroll", "Swingarm_Pivot", assetPath, issues);

            // Front brake rotors (single or L/R) must spin with FrontWheel_Spin
            bool hasRotor = ValidateBrakeComponentParent(
                byName,
                new[] { "FrontBrake_Rotor", "FrontBrake_Rotor_L", "FrontBrake_Rotor_R" },
                requiredAncestor: "FrontWheel_Spin",
                forbiddenAncestor: null,
                assetPath: assetPath,
                issues: issues);

            if (!hasRotor)
            {
                issues.Add(new ValidationIssue(
                    ValidationSeverity.Error,
                    "BIKE_ROTOR_MISSING",
                    assetPath,
                    "Missing 'FrontBrake_Rotor' (or '_L'/'_R') child under 'FrontWheel_Spin'."));
            }

            // Front brake calipers (single or L/R) must remain stationary on FrontFork_Lower, NEVER inside wheel hub/spin
            bool hasCaliper = ValidateBrakeComponentParent(
                byName,
                new[] { "FrontBrake_Caliper", "FrontBrake_Caliper_L", "FrontBrake_Caliper_R" },
                requiredAncestor: "FrontFork_Lower",
                forbiddenAncestor: "FrontWheel_Hub",
                assetPath: assetPath,
                issues: issues);

            if (!hasCaliper)
            {
                issues.Add(new ValidationIssue(
                    ValidationSeverity.Error,
                    "BIKE_CALIPER_MISSING",
                    assetPath,
                    "Missing stationary 'FrontBrake_Caliper' (or '_L'/'_R') child under 'FrontFork_Lower'."));
            }

            // Optional rear brake rotor & caliper checks if present
            ValidateBrakeComponentParent(
                byName,
                new[] { "RearBrake_Rotor" },
                requiredAncestor: "RearWheel_Spin",
                forbiddenAncestor: null,
                assetPath: assetPath,
                issues: issues);

            ValidateBrakeComponentParent(
                byName,
                new[] { "RearBrake_Caliper" },
                requiredAncestor: "Swingarm_Pivot",
                forbiddenAncestor: "RearWheel_Hub",
                assetPath: assetPath,
                issues: issues);
        }

        public static void ValidateRiderHierarchy(Transform root, string assetPath, List<ValidationIssue> issues)
        {
            if (root == null || issues == null) return;

            var byName = IndexHierarchy(root);
            foreach (string boneName in RequiredRiderBones)
            {
                if (!byName.ContainsKey(boneName))
                {
                    issues.Add(new ValidationIssue(
                        ValidationSeverity.Error,
                        "RIDER_BONE_MISSING",
                        assetPath,
                        $"Missing mandatory Rider Humanoid/mount node '{boneName}'."));
                }
            }

            AssertDescendant(byName, "HeadVisorMount", "Head", assetPath, issues);
        }

        private static bool ValidateBrakeComponentParent(
            Dictionary<string, Transform> byName,
            string[] candidateNames,
            string requiredAncestor,
            string forbiddenAncestor,
            string assetPath,
            List<ValidationIssue> issues)
        {
            bool foundAny = false;
            byName.TryGetValue(requiredAncestor, out Transform reqTf);
            Transform forbidTf = null;
            if (!string.IsNullOrEmpty(forbiddenAncestor))
            {
                byName.TryGetValue(forbiddenAncestor, out forbidTf);
            }

            foreach (string name in candidateNames)
            {
                if (!byName.TryGetValue(name, out Transform tf)) continue;
                foundAny = true;

                if (reqTf != null && !tf.IsChildOf(reqTf))
                {
                    issues.Add(new ValidationIssue(
                        ValidationSeverity.Error,
                        "BIKE_BRAKE_PARENT",
                        assetPath,
                        $"'{name}' must be a descendant of '{requiredAncestor}'."));
                }

                if (forbidTf != null && tf.IsChildOf(forbidTf))
                {
                    issues.Add(new ValidationIssue(
                        ValidationSeverity.Error,
                        "BIKE_CALIPER_SPINS",
                        assetPath,
                        $"Stationary caliper '{name}' must NOT be inside '{forbiddenAncestor}' (would spin with wheel)."));
                }
            }

            return foundAny;
        }

        private static void AssertDescendant(
            Dictionary<string, Transform> byName,
            string childName,
            string ancestorName,
            string assetPath,
            List<ValidationIssue> issues)
        {
            if (!byName.TryGetValue(childName, out Transform child)) return;
            if (!byName.TryGetValue(ancestorName, out Transform ancestor)) return;

            if (!child.IsChildOf(ancestor) || child == ancestor)
            {
                issues.Add(new ValidationIssue(
                    ValidationSeverity.Error,
                    "HIERARCHY_PARENT_MISMATCH",
                    assetPath,
                    $"Node '{childName}' must be a child/descendant of '{ancestorName}'."));
            }
        }

        private static Dictionary<string, Transform> IndexHierarchy(Transform root)
        {
            var map = new Dictionary<string, Transform>(StringComparer.Ordinal);
            var stack = new Stack<Transform>();
            stack.Push(root);
            while (stack.Count > 0)
            {
                Transform current = stack.Pop();
                if (!map.ContainsKey(current.name))
                {
                    map.Add(current.name, current);
                }

                for (int i = 0; i < current.childCount; i++)
                {
                    stack.Push(current.GetChild(i));
                }
            }
            return map;
        }

        private static Mesh ExtractMesh(Renderer renderer)
        {
            if (renderer is MeshRenderer)
            {
                MeshFilter mf = renderer.GetComponent<MeshFilter>();
                return mf != null ? mf.sharedMesh : null;
            }
            if (renderer is SkinnedMeshRenderer smr)
            {
                return smr.sharedMesh;
            }
            return null;
        }

        private static int CountAllMeshTriangles(GameObject root)
        {
            int total = 0;
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            {
                Mesh mesh = ExtractMesh(r);
                if (mesh != null) total += CountMeshTriangles(mesh);
            }
            return total;
        }

        private static int CountMeshTriangles(Mesh mesh)
        {
            int tris = 0;
            int subMeshes = mesh.subMeshCount;
            for (int s = 0; s < subMeshes; s++)
            {
                if (mesh.GetTopology(s) == MeshTopology.Triangles)
                {
                    tris += (int)(mesh.GetIndexCount(s) / 3);
                }
            }
            return tris;
        }

        public static AssetValidationCategory InferCategoryFromPath(string assetPath)
        {
            string lower = (assetPath ?? string.Empty).ToLowerInvariant();
            if (lower.Contains("/characters/") || lower.Contains("rider")) return AssetValidationCategory.Rider;
            if (lower.Contains("rival")) return AssetValidationCategory.RivalBike;
            if (lower.Contains("/bikes/") || lower.Contains("bike_")) return AssetValidationCategory.HeroBike;
            if (lower.Contains("/traffic/") || lower.Contains("veh_")) return AssetValidationCategory.TrafficVehicle;
            if (lower.Contains("/roads/") || lower.Contains("road_")) return AssetValidationCategory.RoadModule;
            if (lower.Contains("building") || lower.Contains("pitlane") || lower.Contains("skybridge")) return AssetValidationCategory.Building;
            return AssetValidationCategory.Prop;
        }

        public static TextureValidationRole InferTextureRoleFromPath(string assetPath)
        {
            string file = Path.GetFileNameWithoutExtension(assetPath ?? string.Empty).ToLowerInvariant();
            if (file.Contains("normal") || file.EndsWith("_n") || file.EndsWith("_nrm")) return TextureValidationRole.NormalMap;
            if (file.Contains("mask")) return TextureValidationRole.MaskMap;
            if (file.Contains("puddle") || file.Contains("rough") || file.Contains("heat")) return TextureValidationRole.SingleChannelMask;
            if (file.StartsWith("ui_") || file.Contains("/ui/")) return TextureValidationRole.UiSprite;
            if (file.StartsWith("vfx_") || file.Contains("/vfx/")) return TextureValidationRole.VfxFlipbook;
            return TextureValidationRole.Albedo;
        }
    }
}
