using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using MotoVerse.Rendering;
using UnityEditor;
using UnityEngine;

namespace MotoVerse.Editor
{
    /// <summary>
    /// Milestone 3 optimization and asset readiness auditor for MOTO-VERSE.
    /// Inspects hero bike &amp; rider prefabs, humanoid avatar, production textures,
    /// ensures <c>QualityTierConfigSO.asset</c> exists with all 4 scalable tiers,
    /// and writes an audit summary to <c>E:\Unity\Temp\m3_optimization_audit.txt</c>.
    /// </summary>
    public static class MotoAssetOptimizationAuditor
    {
        public const string MenuPath = "MotoVerse/Validation/Run Milestone 3 Optimization Audit";
        public const string AuditOutputPath = @"E:\Unity\Temp\m3_optimization_audit.txt";
        public const string QualityTierAssetPath = "Assets/MotoVerse/ScriptableObjects/QualityTierConfigSO.asset";
        public const string TexturesRootFolder = "Assets/MotoVerse/Art/Textures";

        private static readonly string[] HeroBikeSearchRoots =
        {
            "Assets/MotoVerse/Art/Motorcycles/MV_Sport01/HeroBike_Sport01.prefab",
            "Assets/MotoVerse/Prefabs/HeroBike_Sport01.prefab"
        };

        private static readonly string[] RiderPrefabSearchRoots =
        {
            "Assets/MotoVerse/Art/Characters/Rider_Sport01/Rider_Sport01.prefab",
            "Assets/MotoVerse/Prefabs/Rider_Sport01.prefab"
        };

        private static readonly string[] RiderAvatarSearchRoots =
        {
            "Assets/MotoVerse/Art/Characters/Rider_Sport01/Rider_Sport01_Avatar.asset",
            "Assets/MotoVerse/Art/Animations/Rider_Sport01_Avatar.asset"
        };

        private sealed class PrefabAuditResult
        {
            public string TargetName;
            public string AssetPath;
            public bool Found;
            public bool HasLodGroup;
            public LODFadeMode FadeMode;
            public int LodCount;
            public readonly List<LodStats> Lods = new List<LodStats>();
            public int MissingScriptCount;
            public int MissingMeshCount;
            public int MissingMaterialCount;
            public int TotalColliderCount;
            public int BoxColliderCount;
            public readonly List<string> Findings = new List<string>();

            public bool IsHealthy =>
                Found &&
                HasLodGroup &&
                MissingScriptCount == 0 &&
                MissingMeshCount == 0 &&
                MissingMaterialCount == 0;
        }

        private readonly struct LodStats
        {
            public readonly int Index;
            public readonly int TriangleCount;
            public readonly int MaterialSlotCount;
            public readonly float ScreenRelativeHeight;

            public LodStats(int index, int triangleCount, int materialSlotCount, float screenRelativeHeight)
            {
                Index = index;
                TriangleCount = triangleCount;
                MaterialSlotCount = materialSlotCount;
                ScreenRelativeHeight = screenRelativeHeight;
            }
        }

        private sealed class AvatarAuditResult
        {
            public string AssetPath;
            public bool Found;
            public bool IsValid;
            public bool IsHuman;
        }

        private sealed class TextureAuditEntry
        {
            public string AssetPath;
            public TextureImporterType TextureType;
            public bool SRgb;
            public bool MipmapEnabled;
            public bool StreamingMipmaps;
            public int DefaultMaxSize;
            public bool StandaloneOverridden;
            public int StandaloneMaxSize;
            public TextureImporterFormat StandaloneFormat;
            public bool AndroidOverridden;
            public int AndroidMaxSize;
            public TextureImporterFormat AndroidFormat;
            public bool IosOverridden;
            public int IosMaxSize;
            public TextureImporterFormat IosFormat;
            public readonly List<string> Warnings = new List<string>();
        }

        [MenuItem(MenuPath)]
        public static void RunFullAudit()
        {
            bool qualityAssetCreatedOrUpdated = EnsureQualityTierConfigAsset(out string qualityAssetStatus);

            PrefabAuditResult heroBike = AuditPrefab(
                targetName: "HeroBike_Sport01",
                explicitPaths: HeroBikeSearchRoots,
                assetFilter: "HeroBike_Sport01 t:Prefab",
                maxTrisLod0: 95000,
                maxTrisLod1: 45000,
                maxTrisLod2: 20000,
                maxMaterialSlots: 7);

            PrefabAuditResult riderPrefab = AuditPrefab(
                targetName: "Rider_Sport01",
                explicitPaths: RiderPrefabSearchRoots,
                assetFilter: "Rider_Sport01 t:Prefab",
                maxTrisLod0: 35000,
                maxTrisLod1: 18000,
                maxTrisLod2: 9000,
                maxMaterialSlots: 4);

            AvatarAuditResult riderAvatar = AuditAvatar(
                explicitPaths: RiderAvatarSearchRoots,
                assetFilter: "Rider_Sport01_Avatar t:Avatar");

            List<TextureAuditEntry> textures = AuditTextures(TexturesRootFolder);

            string report = BuildAuditReport(
                qualityAssetStatus,
                qualityAssetCreatedOrUpdated,
                heroBike,
                riderPrefab,
                riderAvatar,
                textures);

            WriteAuditReport(report);
            LogSummaryToConsole(heroBike, riderPrefab, riderAvatar, textures, qualityAssetStatus);
        }

        private static bool EnsureQualityTierConfigAsset(out string status)
        {
            EnsureFolderHierarchy("Assets/MotoVerse/ScriptableObjects");

            QualityTierConfigSO asset = AssetDatabase.LoadAssetAtPath<QualityTierConfigSO>(QualityTierAssetPath);
            bool created = false;

            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<QualityTierConfigSO>();
                AssetDatabase.CreateAsset(asset, QualityTierAssetPath);
                created = true;
            }

            asset.SetPreset(QualityTier.MobileLow, QualityTierPreset.CreateDefault(QualityTier.MobileLow));
            asset.SetPreset(QualityTier.MobileHigh, QualityTierPreset.CreateDefault(QualityTier.MobileHigh));
            asset.SetPreset(QualityTier.DesktopMedium, QualityTierPreset.CreateDefault(QualityTier.DesktopMedium));
            asset.SetPreset(QualityTier.DesktopUltra, QualityTierPreset.CreateDefault(QualityTier.DesktopUltra));

            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();

            status = created
                ? $"CREATED at {QualityTierAssetPath} with 4 scalable tiers (MobileLow, MobileHigh, DesktopMedium, DesktopUltra)."
                : $"VERIFIED & SYNCED at {QualityTierAssetPath} with 4 scalable tiers (MobileLow, MobileHigh, DesktopMedium, DesktopUltra).";

            return true;
        }

        private static PrefabAuditResult AuditPrefab(
            string targetName,
            string[] explicitPaths,
            string assetFilter,
            int maxTrisLod0,
            int maxTrisLod1,
            int maxTrisLod2,
            int maxMaterialSlots)
        {
            var result = new PrefabAuditResult
            {
                TargetName = targetName,
                AssetPath = FindFirstAssetPath(explicitPaths, assetFilter)
            };

            if (string.IsNullOrEmpty(result.AssetPath))
            {
                result.Findings.Add($"MISSING: {targetName}.prefab not found in project.");
                return result;
            }

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(result.AssetPath);
            if (prefab == null)
            {
                result.Findings.Add($"ERROR: Failed to load GameObject at {result.AssetPath}.");
                return result;
            }

            result.Found = true;

            Transform[] allTransforms = prefab.GetComponentsInChildren<Transform>(true);
            foreach (Transform tr in allTransforms)
            {
                result.MissingScriptCount += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(tr.gameObject);
            }

            Collider[] colliders = prefab.GetComponentsInChildren<Collider>(true);
            result.TotalColliderCount = colliders.Length;
            foreach (Collider col in colliders)
            {
                if (col is BoxCollider)
                {
                    result.BoxColliderCount++;
                }
            }

            if (result.TotalColliderCount > 0)
            {
                result.Findings.Add(
                    $"INFO: Found {result.TotalColliderCount} Collider(s) ({result.BoxColliderCount} BoxCollider). Visual prefabs should ideally keep zero physics colliders or only root BoxCollider.");
            }

            LODGroup lodGroup = prefab.GetComponentInChildren<LODGroup>(true);
            if (lodGroup == null)
            {
                result.HasLodGroup = false;
                result.Findings.Add("ERROR: Missing LODGroup component.");

                Renderer[] fallbackRenderers = prefab.GetComponentsInChildren<Renderer>(true);
                InspectRenderers(fallbackRenderers, result, out _, out _);
                return result;
            }

            result.HasLodGroup = true;
            result.FadeMode = lodGroup.fadeMode;
            LOD[] lods = lodGroup.GetLODs();
            result.LodCount = lods.Length;

            int[] caps = { maxTrisLod0, maxTrisLod1, maxTrisLod2 };
            int previousTris = int.MaxValue;

            for (int i = 0; i < lods.Length; i++)
            {
                InspectRenderers(lods[i].renderers, result, out int tris, out int matSlots);
                result.Lods.Add(new LodStats(i, tris, matSlots, lods[i].screenRelativeTransitionHeight));

                if (i < caps.Length && tris > caps[i])
                {
                    result.Findings.Add($"WARNING: LOD{i} triangles ({tris:N0}) exceed budget ({caps[i]:N0}).");
                }

                if (matSlots > maxMaterialSlots)
                {
                    result.Findings.Add($"WARNING: LOD{i} material slots ({matSlots}) exceed cap ({maxMaterialSlots}).");
                }

                if (tris > previousTris)
                {
                    result.Findings.Add($"ERROR: LOD{i} triangles ({tris:N0}) are not monotonically decreasing from LOD{i - 1} ({previousTris:N0}).");
                }

                previousTris = tris;
            }

            if (result.LodCount < 3)
            {
                result.Findings.Add($"WARNING: Expected at least LOD0-LOD2 (3 levels), found {result.LodCount}.");
            }

            if (result.MissingScriptCount > 0)
            {
                result.Findings.Add($"ERROR: {result.MissingScriptCount} missing script reference(s).");
            }

            if (result.MissingMeshCount > 0)
            {
                result.Findings.Add($"ERROR: {result.MissingMeshCount} missing mesh reference(s).");
            }

            if (result.MissingMaterialCount > 0)
            {
                result.Findings.Add($"ERROR: {result.MissingMaterialCount} missing material reference(s).");
            }

            return result;
        }

        private static void InspectRenderers(
            Renderer[] renderers,
            PrefabAuditResult result,
            out int triangleCount,
            out int uniqueMaterialSlots)
        {
            triangleCount = 0;
            var uniqueMaterials = new HashSet<Material>();

            if (renderers != null)
            {
                foreach (Renderer r in renderers)
                {
                    if (r == null) continue;

                    Mesh mesh = null;
                    if (r is MeshRenderer)
                    {
                        MeshFilter mf = r.GetComponent<MeshFilter>();
                        mesh = mf != null ? mf.sharedMesh : null;
                        if (mf != null && mesh == null)
                        {
                            result.MissingMeshCount++;
                        }
                    }
                    else if (r is SkinnedMeshRenderer smr)
                    {
                        mesh = smr.sharedMesh;
                        if (mesh == null)
                        {
                            result.MissingMeshCount++;
                        }
                    }

                    if (mesh != null)
                    {
                        triangleCount += CountMeshTriangles(mesh);
                    }

                    Material[] mats = r.sharedMaterials;
                    if (mats == null || mats.Length == 0)
                    {
                        result.MissingMaterialCount++;
                    }
                    else
                    {
                        foreach (Material m in mats)
                        {
                            if (m == null)
                            {
                                result.MissingMaterialCount++;
                            }
                            else
                            {
                                uniqueMaterials.Add(m);
                            }
                        }
                    }
                }
            }

            uniqueMaterialSlots = uniqueMaterials.Count;
        }

        private static AvatarAuditResult AuditAvatar(string[] explicitPaths, string assetFilter)
        {
            var result = new AvatarAuditResult
            {
                AssetPath = FindFirstAssetPath(explicitPaths, assetFilter)
            };

            if (string.IsNullOrEmpty(result.AssetPath))
            {
                return result;
            }

            Avatar avatar = AssetDatabase.LoadAssetAtPath<Avatar>(result.AssetPath);
            if (avatar == null)
            {
                return result;
            }

            result.Found = true;
            result.IsValid = avatar.isValid;
            result.IsHuman = avatar.isHuman;
            return result;
        }

        private static List<TextureAuditEntry> AuditTextures(string rootFolder)
        {
            var entries = new List<TextureAuditEntry>();
            if (!AssetDatabase.IsValidFolder(rootFolder))
            {
                return entries;
            }

            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { rootFolder });
            Array.Sort(guids, StringComparer.Ordinal);

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null)
                {
                    continue;
                }

                TextureImporterPlatformSettings pc = importer.GetPlatformTextureSettings("Standalone");
                TextureImporterPlatformSettings android = importer.GetPlatformTextureSettings("Android");
                TextureImporterPlatformSettings ios = importer.GetPlatformTextureSettings("iPhone");

                var entry = new TextureAuditEntry
                {
                    AssetPath = path,
                    TextureType = importer.textureType,
                    SRgb = importer.sRGBTexture,
                    MipmapEnabled = importer.mipmapEnabled,
                    StreamingMipmaps = importer.streamingMipmaps,
                    DefaultMaxSize = importer.maxTextureSize,
                    StandaloneOverridden = pc.overridden,
                    StandaloneMaxSize = pc.maxTextureSize,
                    StandaloneFormat = pc.format,
                    AndroidOverridden = android.overridden,
                    AndroidMaxSize = android.maxTextureSize,
                    AndroidFormat = android.format,
                    IosOverridden = ios.overridden,
                    IosMaxSize = ios.maxTextureSize,
                    IosFormat = ios.format
                };

                ValidateTextureEntry(entry);
                entries.Add(entry);
            }

            entries.Sort((a, b) => string.Compare(a.AssetPath, b.AssetPath, StringComparison.Ordinal));
            return entries;
        }

        private static void ValidateTextureEntry(TextureAuditEntry entry)
        {
            string lower = entry.AssetPath.ToLowerInvariant();
            bool isNormal = lower.Contains("_normal") || entry.TextureType == TextureImporterType.NormalMap;
            bool isMask = lower.Contains("_mask") || lower.Contains("_rough") || lower.Contains("_metal");
            bool isAlbedo = lower.Contains("_albedo") || lower.Contains("_basecolor");

            if (isNormal)
            {
                if (entry.TextureType != TextureImporterType.NormalMap)
                {
                    entry.Warnings.Add("Expected TextureImporterType.NormalMap");
                }
                if (entry.SRgb)
                {
                    entry.Warnings.Add("NormalMap should have sRGB=false");
                }
            }
            else if (isMask && entry.SRgb)
            {
                entry.Warnings.Add("MaskMap should have sRGB=false");
            }
            else if (isAlbedo && !entry.SRgb)
            {
                entry.Warnings.Add("Albedo should have sRGB=true");
            }

            if (!entry.MipmapEnabled)
            {
                entry.Warnings.Add("mipmapEnabled=false");
            }

            if (!entry.StreamingMipmaps)
            {
                entry.Warnings.Add("streamingMipmaps=false");
            }

            if (entry.AndroidOverridden && entry.AndroidMaxSize > 1024)
            {
                entry.Warnings.Add($"Android maxSize {entry.AndroidMaxSize} > 1024");
            }

            if (entry.IosOverridden && entry.IosMaxSize > 1024)
            {
                entry.Warnings.Add($"iPhone maxSize {entry.IosMaxSize} > 1024");
            }
        }

        private static string BuildAuditReport(
            string qualityAssetStatus,
            bool qualityAssetOk,
            PrefabAuditResult heroBike,
            PrefabAuditResult riderPrefab,
            AvatarAuditResult riderAvatar,
            List<TextureAuditEntry> textures)
        {
            var sb = new StringBuilder();
            sb.AppendLine("# MOTO-VERSE Milestone 3 Optimization Audit");
            sb.AppendLine($"Generated (UTC): {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss}Z");
            sb.AppendLine($"Unity Version: {Application.unityVersion}");
            sb.AppendLine();

            sb.AppendLine("## 1. QualityTierConfigSO.asset");
            sb.AppendLine($"- Status: {(qualityAssetOk ? "PASS" : "FAIL")} — {qualityAssetStatus}");
            sb.AppendLine();

            AppendPrefabSection(sb, "2. HeroBike_Sport01.prefab", heroBike);
            AppendPrefabSection(sb, "3. Rider_Sport01.prefab", riderPrefab);

            sb.AppendLine("## 4. Rider_Sport01_Avatar.asset");
            if (!riderAvatar.Found)
            {
                sb.AppendLine("- Status: MISSING — Rider_Sport01_Avatar.asset not found.");
            }
            else
            {
                bool pass = riderAvatar.IsValid && riderAvatar.IsHuman;
                sb.AppendLine($"- Path: `{riderAvatar.AssetPath}`");
                sb.AppendLine($"- Status: {(pass ? "PASS" : "FAIL")} | isValid={riderAvatar.IsValid} | isHuman={riderAvatar.IsHuman}");
            }
            sb.AppendLine();

            sb.AppendLine($"## 5. Textures ({TexturesRootFolder}/*.png) — Count: {textures.Count}");
            int textureWarnings = 0;
            foreach (TextureAuditEntry tex in textures)
            {
                string standaloneInfo = tex.StandaloneOverridden
                    ? $"{tex.StandaloneMaxSize} ({tex.StandaloneFormat})"
                    : $"Default:{tex.DefaultMaxSize}";
                string androidInfo = tex.AndroidOverridden
                    ? $"{tex.AndroidMaxSize} ({tex.AndroidFormat})"
                    : "NoOverride";
                string iosInfo = tex.IosOverridden
                    ? $"{tex.IosMaxSize} ({tex.IosFormat})"
                    : "NoOverride";

                string warnStr = tex.Warnings.Count > 0 ? $" | WARN: {string.Join("; ", tex.Warnings)}" : " | OK";
                if (tex.Warnings.Count > 0) textureWarnings++;

                sb.AppendLine(
                    $"- `{Path.GetFileName(tex.AssetPath)}` | sRGB={tex.SRgb} | Mip={tex.MipmapEnabled} | Stream={tex.StreamingMipmaps} | PC={standaloneInfo} | Android={androidInfo} | iOS={iosInfo}{warnStr}");
            }
            sb.AppendLine($"- Texture Warnings: {textureWarnings}");

            return sb.ToString();
        }

        private static void AppendPrefabSection(StringBuilder sb, string heading, PrefabAuditResult prefab)
        {
            sb.AppendLine($"## {heading}");
            if (!prefab.Found)
            {
                sb.AppendLine($"- Status: MISSING — `{prefab.TargetName}` not found.");
                foreach (string f in prefab.Findings)
                {
                    sb.AppendLine($"  - {f}");
                }
                sb.AppendLine();
                return;
            }

            sb.AppendLine($"- Path: `{prefab.AssetPath}`");
            sb.AppendLine($"- Status: {(prefab.IsHealthy ? "PASS" : "FAIL")}");
            sb.AppendLine($"- LODGroup: {(prefab.HasLodGroup ? $"Present (FadeMode={prefab.FadeMode}, Levels={prefab.LodCount})" : "MISSING")}");
            sb.AppendLine($"- Missing Refs: Scripts={prefab.MissingScriptCount}, Meshes={prefab.MissingMeshCount}, Materials={prefab.MissingMaterialCount}");
            sb.AppendLine($"- Colliders: Total={prefab.TotalColliderCount}, BoxCollider={prefab.BoxColliderCount}");

            foreach (LodStats lod in prefab.Lods)
            {
                sb.AppendLine(
                    $"  - LOD{lod.Index}: {lod.TriangleCount:N0} tris | {lod.MaterialSlotCount} material slot(s) | screenHeight={lod.ScreenRelativeHeight:F3}");
            }

            foreach (string f in prefab.Findings)
            {
                sb.AppendLine($"  - {f}");
            }
            sb.AppendLine();
        }

        private static void WriteAuditReport(string content)
        {
            try
            {
                string dir = Path.GetDirectoryName(AuditOutputPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                File.WriteAllText(AuditOutputPath, content, Encoding.UTF8);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[MotoAssetOptimizationAuditor] Failed to write audit report to {AuditOutputPath}: {ex.Message}");
            }
        }

        private static void LogSummaryToConsole(
            PrefabAuditResult heroBike,
            PrefabAuditResult riderPrefab,
            AvatarAuditResult riderAvatar,
            List<TextureAuditEntry> textures,
            string qualityAssetStatus)
        {
            int texWarnCount = 0;
            foreach (TextureAuditEntry t in textures)
            {
                if (t.Warnings.Count > 0) texWarnCount++;
            }

            Debug.Log(
                $"[MotoAssetOptimizationAuditor] Audit complete. Report: {AuditOutputPath}\n" +
                $"- QualityTierConfigSO: {qualityAssetStatus}\n" +
                $"- HeroBike_Sport01: {(heroBike.Found ? (heroBike.IsHealthy ? "PASS" : "FAIL") : "MISSING")} (LODs={heroBike.LodCount}, Colliders={heroBike.TotalColliderCount})\n" +
                $"- Rider_Sport01: {(riderPrefab.Found ? (riderPrefab.IsHealthy ? "PASS" : "FAIL") : "MISSING")} (LODs={riderPrefab.LodCount}, Colliders={riderPrefab.TotalColliderCount})\n" +
                $"- Rider_Sport01_Avatar: {(riderAvatar.Found ? $"isValid={riderAvatar.IsValid}, isHuman={riderAvatar.IsHuman}" : "MISSING")}\n" +
                $"- Textures (*.png): {textures.Count} inspected, {texWarnCount} with warnings.");
        }

        private static string FindFirstAssetPath(string[] explicitPaths, string assetFilter)
        {
            if (explicitPaths != null)
            {
                foreach (string candidate in explicitPaths)
                {
                    if (File.Exists(candidate))
                    {
                        return candidate;
                    }
                }
            }

            string[] guids = AssetDatabase.FindAssets(assetFilter);
            return guids != null && guids.Length > 0 ? AssetDatabase.GUIDToAssetPath(guids[0]) : null;
        }

        private static void EnsureFolderHierarchy(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath)) return;

            string[] parts = folderPath.Split('/');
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

        private static int CountMeshTriangles(Mesh mesh)
        {
            if (mesh == null) return 0;
            int totalIndices = 0;
            for (int i = 0; i < mesh.subMeshCount; i++)
            {
                totalIndices += (int)mesh.GetIndexCount(i);
            }
            return totalIndices / 3;
        }
    }
}
