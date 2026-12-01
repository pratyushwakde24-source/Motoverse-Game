using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace MotoVerse.Editor
{
    /// <summary>
    /// Configures URP TextureImporter settings (PC BC7/BC5 + Mobile ASTC + Mipmap Streaming)
    /// for all textures under Assets/MotoVerse/Art/Textures/ and builds all 12 production
    /// URP Lit materials under Assets/MotoVerse/Materials/.
    /// </summary>
    public static class MotoProductionMaterialsBuilder
    {
        private const string TexturesFolder = "Assets/MotoVerse/Art/Textures";
        private const string MaterialsFolder = "Assets/MotoVerse/Materials";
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
            MaskMap
        }

        [MenuItem("MotoVerse/Art/Build Production Materials")]
        public static void BuildAllProductionMaterials()
        {
            EnsureFolderExists(TexturesFolder);
            EnsureFolderExists(MaterialsFolder);

            int configuredTextures = ConfigureAllTextures();
            int builtMaterials = BuildMaterials();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[MotoProductionMaterialsBuilder] Configured {configuredTextures} texture(s) and built/updated {builtMaterials} production URP material(s).");
        }

        private static int ConfigureAllTextures()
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
                ConfigureTextureImporter(importer, role);
                importer.SaveAndReimport();
                count++;
            }

            return count;
        }

        private static TextureRole ClassifyTextureRole(string assetPath)
        {
            string fileName = Path.GetFileNameWithoutExtension(assetPath).ToLowerInvariant();
            if (fileName.Contains("_normal"))
            {
                return TextureRole.Normal;
            }
            if (fileName.Contains("_mask"))
            {
                return TextureRole.MaskMap;
            }
            return TextureRole.Albedo;
        }

        private static void ConfigureTextureImporter(TextureImporter importer, TextureRole role)
        {
            importer.mipmapEnabled = true;
            importer.streamingMipmaps = true;
            importer.anisoLevel = 4;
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

                case TextureRole.Albedo:
                default:
                    importer.textureType = TextureImporterType.Default;
                    importer.sRGBTexture = true;
                    importer.streamingMipmapsPriority = 2;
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

        private static int BuildMaterials()
        {
            Shader urpLit = Shader.Find(UrpLitShaderName);
            if (urpLit == null)
            {
                Debug.LogWarning($"[MotoProductionMaterialsBuilder] Could not find shader '{UrpLitShaderName}', falling back to Standard.");
                urpLit = Shader.Find("Standard");
            }

            Texture2D paintAlbedo = LoadTex("tex_bike_paint_albedo.png");
            Texture2D paintMask = LoadTex("tex_bike_paint_mask.png");

            Texture2D carbonAlbedo = LoadTex("tex_bike_carbon_albedo.png");
            Texture2D carbonNormal = LoadTex("tex_bike_carbon_normal.png");
            Texture2D carbonMask = LoadTex("tex_bike_carbon_mask.png");

            Texture2D brushedNormal = LoadTex("tex_bike_metal_brushed_normal.png");
            Texture2D brushedMask = LoadTex("tex_bike_metal_brushed_mask.png");

            Texture2D brakeAlbedo = LoadTex("tex_bike_brakedisc_albedo.png");
            Texture2D brakeNormal = LoadTex("tex_bike_brakedisc_normal.png");
            Texture2D brakeMask = LoadTex("tex_bike_brakedisc_mask.png");

            Texture2D tyreAlbedo = LoadTex("tex_bike_tyre_albedo.png");
            Texture2D tyreNormal = LoadTex("tex_bike_tyre_normal.png");
            Texture2D tyreMask = LoadTex("tex_bike_tyre_mask.png");

            Texture2D suitAlbedo = LoadTex("tex_rider_suit_albedo.png");
            Texture2D suitNormal = LoadTex("tex_rider_suit_normal.png");
            Texture2D suitMask = LoadTex("tex_rider_suit_mask.png");

            int count = 0;

            // 1. Mat_Bike_Paint_Clearcoat
            Material paintMat = LoadOrCreateMaterial("Mat_Bike_Paint_Clearcoat", urpLit);
            ConfigureOpaquePbr(
                paintMat,
                paintAlbedo != null ? Color.white : HexColor(0xC8, 0x1A, 0x28),
                0.63f,
                paintMask != null ? 1.0f : 0.88f,
                paintAlbedo,
                null,
                paintMask);
            EnableClearcoat(paintMat, 1.0f, 0.92f);
            EditorUtility.SetDirty(paintMat);
            count++;

            // 2. Mat_Bike_Polymer_Matte
            Material polymerMat = LoadOrCreateMaterial("Mat_Bike_Polymer_Matte", urpLit);
            ConfigureOpaquePbr(polymerMat, HexColor(0x1D, 0x20, 0x26), 0.0f, 0.35f);
            EditorUtility.SetDirty(polymerMat);
            count++;

            // 3. Mat_Bike_Metal_Brushed
            Material brushedMat = LoadOrCreateMaterial("Mat_Bike_Metal_Brushed", urpLit);
            ConfigureOpaquePbr(
                brushedMat,
                HexColor(0xB8, 0xC0, 0xCA),
                0.90f,
                brushedMask != null ? 1.0f : 0.72f,
                null,
                brushedNormal,
                brushedMask);
            EditorUtility.SetDirty(brushedMat);
            count++;

            // 4. Mat_Bike_Carbon_Fibre
            Material carbonMat = LoadOrCreateMaterial("Mat_Bike_Carbon_Fibre", urpLit);
            ConfigureOpaquePbr(
                carbonMat,
                carbonAlbedo != null ? Color.white : HexColor(0x1E, 0x22, 0x28),
                0.0f,
                carbonMask != null ? 1.0f : 0.45f,
                carbonAlbedo,
                carbonNormal,
                carbonMask);
            EditorUtility.SetDirty(carbonMat);
            count++;

            // 5. Mat_Bike_Tyre_Rubber
            Material tyreMat = LoadOrCreateMaterial("Mat_Bike_Tyre_Rubber", urpLit);
            ConfigureOpaquePbr(
                tyreMat,
                tyreAlbedo != null ? Color.white : HexColor(0x1A, 0x1C, 0x20),
                0.0f,
                tyreMask != null ? 1.0f : 0.32f,
                tyreAlbedo,
                tyreNormal,
                tyreMask);
            EditorUtility.SetDirty(tyreMat);
            count++;

            // 6. Mat_Bike_Glass_Visor (URP Lit Transparent)
            Material visorMat = LoadOrCreateMaterial("Mat_Bike_Glass_Visor", urpLit);
            ConfigureTransparentPbr(visorMat, new Color(0x0D / 255f, 0x14 / 255f, 0x1C / 255f, 0.45f), 0.05f, 0.96f);
            EditorUtility.SetDirty(visorMat);
            count++;

            // 7. Mat_Bike_BrakeDisc_Metal
            Material brakeMat = LoadOrCreateMaterial("Mat_Bike_BrakeDisc_Metal", urpLit);
            ConfigureOpaquePbr(
                brakeMat,
                brakeAlbedo != null ? Color.white : HexColor(0xAE, 0xB6, 0xC0),
                0.92f,
                brakeMask != null ? 1.0f : 0.74f,
                brakeAlbedo,
                brakeNormal,
                brakeMask);
            EditorUtility.SetDirty(brakeMat);
            count++;

            // 8. Mat_Bike_LED_Headlight
            Material headlightMat = LoadOrCreateMaterial("Mat_Bike_LED_Headlight", urpLit);
            ConfigureOpaquePbr(headlightMat, HexColor(0xDC, 0xE8, 0xF8), 0.0f, 0.92f);
            EnableEmission(headlightMat, new Color(2.8f, 3.1f, 3.6f, 1.0f));
            EditorUtility.SetDirty(headlightMat);
            count++;

            // 9. Mat_Bike_LED_Taillight
            Material taillightMat = LoadOrCreateMaterial("Mat_Bike_LED_Taillight", urpLit);
            ConfigureOpaquePbr(taillightMat, HexColor(0x45, 0x0A, 0x0C), 0.0f, 0.90f);
            EnableEmission(taillightMat, new Color(3.5f, 0.18f, 0.12f, 1.0f));
            EditorUtility.SetDirty(taillightMat);
            count++;

            // 10. Mat_Bike_Fork_AnodizedGold
            Material forkGoldMat = LoadOrCreateMaterial("Mat_Bike_Fork_AnodizedGold", urpLit);
            ConfigureOpaquePbr(
                forkGoldMat,
                HexColor(0xD4, 0xA2, 0x3A),
                0.88f,
                0.78f,
                null,
                brushedNormal,
                null);
            EditorUtility.SetDirty(forkGoldMat);
            count++;

            // 11. Mat_Rider_Suit_Fabric
            Material suitMat = LoadOrCreateMaterial("Mat_Rider_Suit_Fabric", urpLit);
            ConfigureOpaquePbr(
                suitMat,
                suitAlbedo != null ? Color.white : HexColor(0x25, 0x28, 0x2F),
                0.0f,
                suitMask != null ? 1.0f : 0.55f,
                suitAlbedo,
                suitNormal,
                suitMask);
            EditorUtility.SetDirty(suitMat);
            count++;

            // 12. Mat_Rider_Helmet_Clearcoat
            Material helmetMat = LoadOrCreateMaterial("Mat_Rider_Helmet_Clearcoat", urpLit);
            ConfigureOpaquePbr(helmetMat, HexColor(0xC8, 0x1A, 0x28), 0.35f, 0.90f);
            EnableClearcoat(helmetMat, 1.0f, 0.94f);
            EditorUtility.SetDirty(helmetMat);
            count++;

            return count;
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

            if (mat.HasProperty(BaseMapId))
            {
                mat.SetTexture(BaseMapId, baseMap);
            }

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
                if (maskMap != null)
                {
                    mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                }
                else
                {
                    mat.DisableKeyword("_METALLICSPECGLOSSMAP");
                }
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

        private static void EnableEmission(Material mat, Color hdrEmission)
        {
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            if (mat.HasProperty(EmissionColorId))
            {
                mat.SetColor(EmissionColorId, hdrEmission);
            }
        }

        private static void DisableEmission(Material mat)
        {
            mat.DisableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            if (mat.HasProperty(EmissionColorId))
            {
                mat.SetColor(EmissionColorId, Color.black);
            }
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
