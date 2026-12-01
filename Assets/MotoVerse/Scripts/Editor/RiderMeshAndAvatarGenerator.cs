using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MotoVerse.Editor
{
    /// <summary>
    /// Procedurally generates an anatomically proportioned, sculpted, UV-mapped Humanoid
    /// sportbike rider (<c>Rider_Sport01</c>) with LOD0/LOD1/LOD2 skinned &amp; helmet meshes,
    /// a valid Unity Humanoid <c>Avatar</c>, and a production prefab under
    /// <c>Assets/MotoVerse/Art/Characters/Rider/</c>.
    /// </summary>
    public static class RiderMeshAndAvatarGenerator
    {
        private const string RiderRootFolder = "Assets/MotoVerse/Art/Characters/Rider";
        private const string MeshesFolder = "Assets/MotoVerse/Art/Characters/Rider/Meshes";
        private const string MaterialsFolder = "Assets/MotoVerse/Materials";
        private const string AvatarAssetPath = "Assets/MotoVerse/Art/Characters/Rider/Rider_Sport01_Avatar.asset";
        private const string PrefabAssetPath = "Assets/MotoVerse/Art/Characters/Rider/Rider_Sport01.prefab";

        private const float UpperArmLen = 0.28f;
        private const float LowerArmLen = 0.26f;
        private const float ThighLen = 0.42f;
        private const float ShinLen = 0.40f;

        private enum BoneId
        {
            Hips = 0,
            Spine = 1,
            Chest = 2,
            UpperChest = 3,
            Neck = 4,
            Head = 5,
            LeftShoulder = 6,
            LeftUpperArm = 7,
            LeftLowerArm = 8,
            LeftHand = 9,
            RightShoulder = 10,
            RightUpperArm = 11,
            RightLowerArm = 12,
            RightHand = 13,
            LeftUpperLeg = 14,
            LeftLowerLeg = 15,
            LeftFoot = 16,
            LeftToes = 17,
            RightUpperLeg = 18,
            RightLowerLeg = 19,
            RightFoot = 20,
            RightToes = 21,
            Count = 22
        }

        private readonly struct LodResolution
        {
            public readonly int RadialTorso;
            public readonly int RadialLimb;
            public readonly int RadialHelmet;
            public readonly int TorsoRings;
            public readonly int LimbRings;
            public readonly bool IncludeFingers;

            public LodResolution(int radialTorso, int radialLimb, int radialHelmet, int torsoRings, int limbRings, bool includeFingers)
            {
                RadialTorso = radialTorso;
                RadialLimb = radialLimb;
                RadialHelmet = radialHelmet;
                TorsoRings = torsoRings;
                LimbRings = limbRings;
                IncludeFingers = includeFingers;
            }
        }

        private readonly struct CrossSection
        {
            public readonly Vector3 Center;
            public readonly Vector3 Right;
            public readonly Vector3 Forward;
            public readonly float RadiusX;
            public readonly float RadiusZ;
            public readonly int BoneA;
            public readonly int BoneB;
            public readonly float WeightA;
            public readonly float BackBulge;

            public CrossSection(
                Vector3 center,
                Vector3 right,
                Vector3 forward,
                float radiusX,
                float radiusZ,
                int boneA,
                int boneB,
                float weightA,
                float backBulge = 0f)
            {
                Center = center;
                Right = right.normalized;
                Forward = forward.normalized;
                RadiusX = radiusX;
                RadiusZ = radiusZ;
                BoneA = boneA;
                BoneB = boneB;
                WeightA = Mathf.Clamp01(weightA);
                BackBulge = backBulge;
            }
        }

        private sealed class MeshBuilder
        {
            private readonly List<Vector3> _verts = new List<Vector3>(4096);
            private readonly List<Vector2> _uvs = new List<Vector2>(4096);
            private readonly List<BoneWeight> _weights = new List<BoneWeight>(4096);
            private readonly List<int>[] _submeshTris;

            public MeshBuilder(int submeshCount)
            {
                _submeshTris = new List<int>[submeshCount];
                for (int i = 0; i < submeshCount; i++)
                {
                    _submeshTris[i] = new List<int>(4096);
                }
            }

            public void AddLoft(IReadOnlyList<CrossSection> sections, int radialSegments, int submesh, bool closeEnds = true, float vScale = 1f)
            {
                if (sections == null || sections.Count < 2 || radialSegments < 4)
                {
                    return;
                }

                int ringStride = radialSegments + 1;
                int baseVertex = _verts.Count;

                for (int s = 0; s < sections.Count; s++)
                {
                    CrossSection cs = sections[s];
                    float v = (sections.Count > 1 ? (float)s / (sections.Count - 1) : 0f) * vScale;
                    BoneWeight bw = MakeWeight(cs.BoneA, cs.WeightA, cs.BoneB, 1f - cs.WeightA);

                    for (int r = 0; r <= radialSegments; r++)
                    {
                        float u = (float)r / radialSegments;
                        float angle = u * Mathf.PI * 2f;
                        float cos = Mathf.Cos(angle);
                        float sin = Mathf.Sin(angle);

                        float zMod = sin * cs.RadiusZ;
                        if (cs.BackBulge > 0f && sin < 0f)
                        {
                            zMod -= Mathf.Pow(-sin, 1.5f) * cs.BackBulge;
                        }

                        Vector3 pos = cs.Center + cs.Right * (cos * cs.RadiusX) + cs.Forward * zMod;
                        _verts.Add(pos);
                        _uvs.Add(new Vector2(u, v));
                        _weights.Add(bw);
                    }
                }

                List<int> tris = _submeshTris[submesh];
                for (int s = 0; s < sections.Count - 1; s++)
                {
                    int row0 = baseVertex + s * ringStride;
                    int row1 = baseVertex + (s + 1) * ringStride;

                    for (int r = 0; r < radialSegments; r++)
                    {
                        int a = row0 + r;
                        int b = row0 + r + 1;
                        int c = row1 + r;
                        int d = row1 + r + 1;

                        tris.Add(a);
                        tris.Add(c);
                        tris.Add(b);

                        tris.Add(b);
                        tris.Add(c);
                        tris.Add(d);
                    }
                }

                if (closeEnds)
                {
                    AddCap(sections[0], radialSegments, submesh, invert: true);
                    AddCap(sections[sections.Count - 1], radialSegments, submesh, invert: false);
                }
            }

            private void AddCap(CrossSection cs, int radialSegments, int submesh, bool invert)
            {
                int centerIdx = _verts.Count;
                BoneWeight bw = MakeWeight(cs.BoneA, cs.WeightA, cs.BoneB, 1f - cs.WeightA);
                _verts.Add(cs.Center);
                _uvs.Add(new Vector2(0.5f, 0.5f));
                _weights.Add(bw);

                int ringStart = _verts.Count;
                for (int r = 0; r <= radialSegments; r++)
                {
                    float u = (float)r / radialSegments;
                    float angle = u * Mathf.PI * 2f;
                    float cos = Mathf.Cos(angle);
                    float sin = Mathf.Sin(angle);
                    float zMod = sin * cs.RadiusZ;
                    if (cs.BackBulge > 0f && sin < 0f)
                    {
                        zMod -= Mathf.Pow(-sin, 1.5f) * cs.BackBulge;
                    }

                    _verts.Add(cs.Center + cs.Right * (cos * cs.RadiusX) + cs.Forward * zMod);
                    _uvs.Add(new Vector2(0.5f + cos * 0.5f, 0.5f + sin * 0.5f));
                    _weights.Add(bw);
                }

                List<int> tris = _submeshTris[submesh];
                for (int r = 0; r < radialSegments; r++)
                {
                    int v1 = ringStart + r;
                    int v2 = ringStart + r + 1;
                    if (invert)
                    {
                        tris.Add(centerIdx);
                        tris.Add(v2);
                        tris.Add(v1);
                    }
                    else
                    {
                        tris.Add(centerIdx);
                        tris.Add(v1);
                        tris.Add(v2);
                    }
                }
            }

            public void AddSculptedBox(
                Vector3 center,
                Quaternion rot,
                Vector3 halfExtents,
                int boneA,
                int boneB,
                float weightA,
                int submesh,
                float bevel = 0.18f)
            {
                // Build a 3-ring rounded box via lofting along local Y
                Vector3 right = rot * Vector3.right;
                Vector3 up = rot * Vector3.up;
                Vector3 fwd = rot * Vector3.forward;

                float rx = halfExtents.x;
                float ry = halfExtents.y;
                float rz = halfExtents.z;

                var sections = new List<CrossSection>
                {
                    new CrossSection(center - up * ry, right, fwd, rx * (1f - bevel), rz * (1f - bevel), boneA, boneB, weightA),
                    new CrossSection(center - up * (ry * 0.65f), right, fwd, rx, rz, boneA, boneB, weightA),
                    new CrossSection(center + up * (ry * 0.65f), right, fwd, rx, rz, boneA, boneB, weightA),
                    new CrossSection(center + up * ry, right, fwd, rx * (1f - bevel), rz * (1f - bevel), boneA, boneB, weightA)
                };

                AddLoft(sections, 8, submesh, closeEnds: true, vScale: 0.5f);
            }

            public Mesh ToMesh(string meshName, bool includeSkinWeights, Matrix4x4[] bindposes = null)
            {
                var mesh = new Mesh
                {
                    name = meshName,
                    indexFormat = _verts.Count > 65535
                        ? UnityEngine.Rendering.IndexFormat.UInt32
                        : UnityEngine.Rendering.IndexFormat.UInt16
                };

                mesh.SetVertices(_verts);
                mesh.SetUVs(0, _uvs);
                mesh.subMeshCount = _submeshTris.Length;
                for (int i = 0; i < _submeshTris.Length; i++)
                {
                    mesh.SetTriangles(_submeshTris[i], i);
                }

                if (includeSkinWeights)
                {
                    mesh.boneWeights = _weights.ToArray();
                    if (bindposes != null)
                    {
                        mesh.bindposes = bindposes;
                    }
                }

                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                return mesh;
            }

            private static BoneWeight MakeWeight(int b0, float w0, int b1, float w1)
            {
                w0 = Mathf.Clamp01(w0);
                w1 = Mathf.Clamp01(w1);
                float sum = w0 + w1;
                if (sum <= 1e-5f)
                {
                    w0 = 1f;
                    w1 = 0f;
                }
                else
                {
                    w0 /= sum;
                    w1 /= sum;
                }

                var bw = new BoneWeight
                {
                    boneIndex0 = b0,
                    weight0 = w0,
                    boneIndex1 = b1,
                    weight1 = w1
                };
                return bw;
            }
        }

        [MenuItem("MotoVerse/Art/Build Hero Rider Prefab")]
        public static GameObject BuildHeroRiderPrefab()
        {
            EnsureFolderExists(RiderRootFolder);
            EnsureFolderExists(MeshesFolder);

            Material suitMat = LoadMaterialWithFallback("Mat_Rider_Suit_Fabric", "Greybox_Rider_Suit");
            Material carbonMat = LoadMaterialWithFallback("Mat_Bike_Carbon_Fibre", "Greybox_Frame_Charcoal");
            Material helmetMat = LoadMaterialWithFallback("Mat_Rider_Helmet_Clearcoat", "Greybox_Rider_Helmet");
            Material visorMat = LoadMaterialWithFallback("Mat_Bike_Glass_Visor", "Greybox_Windscreen_Tint");

            var root = new GameObject("Rider_Sport01");
            try
            {
                root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

                Transform[] bones = BuildHumanoidBoneHierarchy(root.transform, out Transform headBone, out Transform headVisorMount);

                // Compute bindposes in root space
                var bindposes = new Matrix4x4[bones.Length];
                for (int i = 0; i < bones.Length; i++)
                {
                    bindposes[i] = bones[i].worldToLocalMatrix * root.transform.localToWorldMatrix;
                }

                // Build Humanoid Avatar
                Avatar avatar = BuildAndSaveHumanoidAvatar(root, bones, headVisorMount);
                Animator animator = root.AddComponent<Animator>();
                animator.avatar = avatar;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

                // LOD Resolutions: LOD0 <= 35k, LOD1 <= 18k, LOD2 <= 9k
                var lodResolutions = new[]
                {
                    new LodResolution(radialTorso: 24, radialLimb: 16, radialHelmet: 28, torsoRings: 12, limbRings: 8, includeFingers: true),
                    new LodResolution(radialTorso: 16, radialLimb: 12, radialHelmet: 18, torsoRings: 8, limbRings: 6, includeFingers: false),
                    new LodResolution(radialTorso: 10, radialLimb: 8, radialHelmet: 12, torsoRings: 5, limbRings: 4, includeFingers: false)
                };

                var bodyMaterials = new[] { suitMat, carbonMat };
                var helmetMaterials = new[] { helmetMat, carbonMat };
                var visorMaterials = new[] { visorMat };

                var lods = new LOD[3];
                float[] transitionHeights = { 0.45f, 0.20f, 0.02f };

                for (int lodIdx = 0; lodIdx < 3; lodIdx++)
                {
                    LodResolution res = lodResolutions[lodIdx];

                    // 1. Skinned Body
                    Mesh bodyMesh = BuildBodyMesh($"Mesh_Rider_Body_LOD{lodIdx}", bones, bindposes, res);
                    SaveMeshAsset(bodyMesh, $"{MeshesFolder}/Mesh_Rider_Body_LOD{lodIdx}.asset");

                    var bodyGo = new GameObject($"Mesh_Rider_Body_LOD{lodIdx}");
                    bodyGo.transform.SetParent(root.transform, false);
                    var smr = bodyGo.AddComponent<SkinnedMeshRenderer>();
                    smr.sharedMesh = bodyMesh;
                    smr.bones = bones;
                    smr.rootBone = bones[(int)BoneId.Hips];
                    smr.sharedMaterials = bodyMaterials;
                    smr.quality = SkinQuality.Bone4;
                    smr.updateWhenOffscreen = false;

                    // 2. Helmet Shell (child of Head for clean 1st-person culling)
                    Mesh helmetMesh = BuildHelmetShellMesh($"Mesh_Helmet_Shell_LOD{lodIdx}", res);
                    SaveMeshAsset(helmetMesh, $"{MeshesFolder}/Mesh_Helmet_Shell_LOD{lodIdx}.asset");

                    var helmetGo = new GameObject($"Mesh_Helmet_Shell_LOD{lodIdx}");
                    helmetGo.transform.SetParent(headBone, false);
                    var helmetMf = helmetGo.AddComponent<MeshFilter>();
                    helmetMf.sharedMesh = helmetMesh;
                    var helmetMr = helmetGo.AddComponent<MeshRenderer>();
                    helmetMr.sharedMaterials = helmetMaterials;

                    // 3. Helmet Visor (child of Head)
                    Mesh visorMesh = BuildHelmetVisorMesh($"Mesh_Helmet_Visor_LOD{lodIdx}", res);
                    SaveMeshAsset(visorMesh, $"{MeshesFolder}/Mesh_Helmet_Visor_LOD{lodIdx}.asset");

                    var visorGo = new GameObject($"Mesh_Helmet_Visor_LOD{lodIdx}");
                    visorGo.transform.SetParent(headBone, false);
                    var visorMf = visorGo.AddComponent<MeshFilter>();
                    visorMf.sharedMesh = visorMesh;
                    var visorMr = visorGo.AddComponent<MeshRenderer>();
                    visorMr.sharedMaterials = visorMaterials;

                    lods[lodIdx] = new LOD(transitionHeights[lodIdx], new Renderer[] { smr, helmetMr, visorMr });
                }

                LODGroup lodGroup = root.AddComponent<LODGroup>();
                lodGroup.fadeMode = LODFadeMode.CrossFade;
                lodGroup.animateCrossFading = true;
                lodGroup.SetLODs(lods);
                lodGroup.RecalculateBounds();

                GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabAssetPath);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                Debug.Log($"[RiderMeshAndAvatarGenerator] Built Hero Rider prefab at '{PrefabAssetPath}' with Avatar '{AvatarAssetPath}' (isValid={avatar.isValid}, isHuman={avatar.isHuman}).");
                return savedPrefab;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static Transform[] BuildHumanoidBoneHierarchy(Transform root, out Transform headBone, out Transform headVisorMount)
        {
            var bones = new Transform[(int)BoneId.Count];

            // Spine chain (+Y up, +Z forward)
            Transform hips = CreateBone("Hips", root, new Vector3(0f, 0.94f, 0f));
            Transform spine = CreateBone("Spine", hips, new Vector3(0f, 0.10f, 0f));
            Transform chest = CreateBone("Chest", spine, new Vector3(0f, 0.14f, 0f));
            Transform upperChest = CreateBone("UpperChest", chest, new Vector3(0f, 0.16f, 0f));
            Transform neck = CreateBone("Neck", upperChest, new Vector3(0f, 0.14f, 0.01f));
            Transform head = CreateBone("Head", neck, new Vector3(0f, 0.10f, 0.01f));

            headVisorMount = CreateBone("HeadVisorMount", head, new Vector3(0f, 0.06f, 0.14f));
            headBone = head;

            // Left Arm (A-pose 38 deg down, 7 deg elbow pre-bend forward +Z)
            Transform leftShoulder = CreateBone("LeftShoulder", upperChest, new Vector3(-0.06f, 0.07f, 0f));
            Transform leftUpperArm = CreateBone("LeftUpperArm", leftShoulder, new Vector3(-0.12f, 0f, 0f));
            Vector3 leftUpperDir = new Vector3(-Mathf.Cos(38f * Mathf.Deg2Rad), -Mathf.Sin(38f * Mathf.Deg2Rad), -0.04f).normalized;
            Vector3 leftLowerDir = Vector3.RotateTowards(leftUpperDir, Vector3.forward, 7f * Mathf.Deg2Rad, 0f).normalized;
            Transform leftLowerArm = CreateBone("LeftLowerArm", leftUpperArm, leftUpperDir * UpperArmLen);
            Transform leftHand = CreateBone("LeftHand", leftLowerArm, leftLowerDir * LowerArmLen);

            // Right Arm (mirrored +X)
            Transform rightShoulder = CreateBone("RightShoulder", upperChest, new Vector3(0.06f, 0.07f, 0f));
            Transform rightUpperArm = CreateBone("RightUpperArm", rightShoulder, new Vector3(0.12f, 0f, 0f));
            Vector3 rightUpperDir = new Vector3(Mathf.Cos(38f * Mathf.Deg2Rad), -Mathf.Sin(38f * Mathf.Deg2Rad), -0.04f).normalized;
            Vector3 rightLowerDir = Vector3.RotateTowards(rightUpperDir, Vector3.forward, 7f * Mathf.Deg2Rad, 0f).normalized;
            Transform rightLowerArm = CreateBone("RightLowerArm", rightUpperArm, rightUpperDir * UpperArmLen);
            Transform rightHand = CreateBone("RightHand", rightLowerArm, rightLowerDir * LowerArmLen);

            // Legs (hip-width +-0.105m, 5 deg knee pre-bend forward +Z)
            Vector3 thighDir = new Vector3(0f, -Mathf.Cos(2.5f * Mathf.Deg2Rad), Mathf.Sin(2.5f * Mathf.Deg2Rad)).normalized;
            Vector3 shinDir = new Vector3(0f, -Mathf.Cos(2.5f * Mathf.Deg2Rad), -Mathf.Sin(2.5f * Mathf.Deg2Rad)).normalized;

            Transform leftUpperLeg = CreateBone("LeftUpperLeg", hips, new Vector3(-0.105f, -0.04f, 0f));
            Transform leftLowerLeg = CreateBone("LeftLowerLeg", leftUpperLeg, thighDir * ThighLen);
            Transform leftFoot = CreateBone("LeftFoot", leftLowerLeg, shinDir * ShinLen);
            Transform leftToes = CreateBone("LeftToes", leftFoot, new Vector3(0f, -0.05f, 0.14f));

            Transform rightUpperLeg = CreateBone("RightUpperLeg", hips, new Vector3(0.105f, -0.04f, 0f));
            Transform rightLowerLeg = CreateBone("RightLowerLeg", rightUpperLeg, thighDir * ThighLen);
            Transform rightFoot = CreateBone("RightFoot", rightLowerLeg, shinDir * ShinLen);
            Transform rightToes = CreateBone("RightToes", rightFoot, new Vector3(0f, -0.05f, 0.14f));

            bones[(int)BoneId.Hips] = hips;
            bones[(int)BoneId.Spine] = spine;
            bones[(int)BoneId.Chest] = chest;
            bones[(int)BoneId.UpperChest] = upperChest;
            bones[(int)BoneId.Neck] = neck;
            bones[(int)BoneId.Head] = head;
            bones[(int)BoneId.LeftShoulder] = leftShoulder;
            bones[(int)BoneId.LeftUpperArm] = leftUpperArm;
            bones[(int)BoneId.LeftLowerArm] = leftLowerArm;
            bones[(int)BoneId.LeftHand] = leftHand;
            bones[(int)BoneId.RightShoulder] = rightShoulder;
            bones[(int)BoneId.RightUpperArm] = rightUpperArm;
            bones[(int)BoneId.RightLowerArm] = rightLowerArm;
            bones[(int)BoneId.RightHand] = rightHand;
            bones[(int)BoneId.LeftUpperLeg] = leftUpperLeg;
            bones[(int)BoneId.LeftLowerLeg] = leftLowerLeg;
            bones[(int)BoneId.LeftFoot] = leftFoot;
            bones[(int)BoneId.LeftToes] = leftToes;
            bones[(int)BoneId.RightUpperLeg] = rightUpperLeg;
            bones[(int)BoneId.RightLowerLeg] = rightLowerLeg;
            bones[(int)BoneId.RightFoot] = rightFoot;
            bones[(int)BoneId.RightToes] = rightToes;

            return bones;
        }

        private static Transform CreateBone(string name, Transform parent, Vector3 localPosition)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            return go.transform;
        }

        private static Avatar BuildAndSaveHumanoidAvatar(GameObject root, Transform[] bones, Transform headVisorMount)
        {
            var humanBones = new HumanBone[bones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                string boneName = bones[i].name;
                humanBones[i] = new HumanBone
                {
                    humanName = boneName,
                    boneName = boneName,
                    limit = new HumanLimit { useDefaultValues = true }
                };
            }

            var skeletonList = new List<SkeletonBone>(bones.Length + 2)
            {
                new SkeletonBone
                {
                    name = root.name,
                    position = root.transform.localPosition,
                    rotation = root.transform.localRotation,
                    scale = root.transform.localScale
                }
            };

            foreach (Transform bone in bones)
            {
                skeletonList.Add(new SkeletonBone
                {
                    name = bone.name,
                    position = bone.localPosition,
                    rotation = bone.localRotation,
                    scale = bone.localScale
                });
            }

            skeletonList.Add(new SkeletonBone
            {
                name = headVisorMount.name,
                position = headVisorMount.localPosition,
                rotation = headVisorMount.localRotation,
                scale = headVisorMount.localScale
            });

            var desc = new HumanDescription
            {
                human = humanBones,
                skeleton = skeletonList.ToArray(),
                upperArmTwist = 0.5f,
                lowerArmTwist = 0.5f,
                upperLegTwist = 0.5f,
                lowerLegTwist = 0.5f,
                armStretch = 0.05f,
                legStretch = 0.05f,
                feetSpacing = 0f,
                hasTranslationDoF = false
            };

            Avatar avatar = AvatarBuilder.BuildHumanAvatar(root, desc);
            avatar.name = "Rider_Sport01_Avatar";

            if (AssetDatabase.LoadAssetAtPath<Avatar>(AvatarAssetPath) != null)
            {
                AssetDatabase.DeleteAsset(AvatarAssetPath);
            }
            AssetDatabase.CreateAsset(avatar, AvatarAssetPath);

            if (!avatar.isValid || !avatar.isHuman)
            {
                Debug.LogError($"[RiderMeshAndAvatarGenerator] Humanoid Avatar validation failed! isValid={avatar.isValid}, isHuman={avatar.isHuman}");
            }

            return AssetDatabase.LoadAssetAtPath<Avatar>(AvatarAssetPath);
        }

        private static Mesh BuildBodyMesh(string name, Transform[] bones, Matrix4x4[] bindposes, LodResolution res)
        {
            var mb = new MeshBuilder(2); // Submesh 0: Suit Fabric, Submesh 1: Carbon Armor / Gloves / Boots

            Vector3 hips = bones[(int)BoneId.Hips].position;
            Vector3 spine = bones[(int)BoneId.Spine].position;
            Vector3 chest = bones[(int)BoneId.Chest].position;
            Vector3 upperChest = bones[(int)BoneId.UpperChest].position;
            Vector3 neck = bones[(int)BoneId.Neck].position;
            Vector3 head = bones[(int)BoneId.Head].position;

            // 1. Torso & Neck Gaiter (Submesh 0)
            var torsoSections = new List<CrossSection>();
            AddTorsoRing(torsoSections, hips + new Vector3(0f, -0.08f, 0f), 0.145f, 0.105f, BoneId.Hips, BoneId.Hips, 1f);
            AddTorsoRing(torsoSections, hips, 0.165f, 0.115f, BoneId.Hips, BoneId.Spine, 0.8f);
            AddTorsoRing(torsoSections, Vector3.Lerp(hips, spine, 0.5f), 0.155f, 0.110f, BoneId.Hips, BoneId.Spine, 0.4f);
            AddTorsoRing(torsoSections, spine, 0.148f, 0.108f, BoneId.Spine, BoneId.Chest, 0.7f);
            AddTorsoRing(torsoSections, Vector3.Lerp(spine, chest, 0.5f), 0.165f, 0.118f, BoneId.Spine, BoneId.Chest, 0.35f);
            AddTorsoRing(torsoSections, chest, 0.185f, 0.128f, BoneId.Chest, BoneId.UpperChest, 0.65f, backBulge: 0.025f);
            AddTorsoRing(torsoSections, Vector3.Lerp(chest, upperChest, 0.5f), 0.195f, 0.132f, BoneId.Chest, BoneId.UpperChest, 0.3f, backBulge: 0.055f);
            AddTorsoRing(torsoSections, upperChest, 0.188f, 0.125f, BoneId.UpperChest, BoneId.UpperChest, 1f, backBulge: 0.065f);
            AddTorsoRing(torsoSections, Vector3.Lerp(upperChest, neck, 0.55f), 0.140f, 0.105f, BoneId.UpperChest, BoneId.Neck, 0.65f, backBulge: 0.03f);
            AddTorsoRing(torsoSections, neck, 0.068f, 0.068f, BoneId.UpperChest, BoneId.Neck, 0.45f);
            AddTorsoRing(torsoSections, Vector3.Lerp(neck, head, 0.6f), 0.062f, 0.062f, BoneId.Neck, BoneId.Head, 0.6f);
            mb.AddLoft(torsoSections, res.RadialTorso, 0, closeEnds: true, vScale: 2f);

            // Aerodynamic Back Speed Hump (rigid >= 85% to UpperChest, Submesh 0)
            var humpSections = new List<CrossSection>
            {
                new CrossSection(chest + new Vector3(0f, 0.03f, -0.12f), Vector3.right, Vector3.forward, 0.045f, 0.025f, (int)BoneId.UpperChest, (int)BoneId.Chest, 0.88f),
                new CrossSection(Vector3.Lerp(chest, upperChest, 0.6f) + new Vector3(0f, 0f, -0.145f), Vector3.right, Vector3.forward, 0.072f, 0.048f, (int)BoneId.UpperChest, (int)BoneId.Chest, 0.92f),
                new CrossSection(upperChest + new Vector3(0f, 0.02f, -0.140f), Vector3.right, Vector3.forward, 0.068f, 0.045f, (int)BoneId.UpperChest, (int)BoneId.Neck, 0.90f),
                new CrossSection(Vector3.Lerp(upperChest, neck, 0.6f) + new Vector3(0f, 0f, -0.10f), Vector3.right, Vector3.forward, 0.040f, 0.024f, (int)BoneId.UpperChest, (int)BoneId.Neck, 0.86f)
            };
            mb.AddLoft(humpSections, Mathf.Max(8, res.RadialTorso / 2), 0, closeEnds: true);

            // 2. Arms + Armor Sliders + Gloved Hands
            BuildArm(mb, bones, isLeft: true, res);
            BuildArm(mb, bones, isLeft: false, res);

            // 3. Legs + Knee Sliders + Racing Boots
            BuildLeg(mb, bones, isLeft: true, res);
            BuildLeg(mb, bones, isLeft: false, res);

            return mb.ToMesh(name, includeSkinWeights: true, bindposes);
        }

        private static void AddTorsoRing(
            List<CrossSection> list,
            Vector3 center,
            float rx,
            float rz,
            BoneId boneA,
            BoneId boneB,
            float weightA,
            float backBulge = 0f)
        {
            list.Add(new CrossSection(center, Vector3.right, Vector3.forward, rx, rz, (int)boneA, (int)boneB, weightA, backBulge));
        }

        private static void BuildArm(MeshBuilder mb, Transform[] bones, bool isLeft, LodResolution res)
        {
            BoneId bShoulder = isLeft ? BoneId.LeftShoulder : BoneId.RightShoulder;
            BoneId bUpper = isLeft ? BoneId.LeftUpperArm : BoneId.RightUpperArm;
            BoneId bLower = isLeft ? BoneId.LeftLowerArm : BoneId.RightLowerArm;
            BoneId bHand = isLeft ? BoneId.LeftHand : BoneId.RightHand;

            Vector3 pShoulder = bones[(int)bShoulder].position;
            Vector3 pUpper = bones[(int)bUpper].position;
            Vector3 pLower = bones[(int)bLower].position;
            Vector3 pHand = bones[(int)bHand].position;

            Vector3 dirUpper = (pLower - pUpper).normalized;
            Vector3 dirLower = (pHand - pLower).normalized;

            // Clavicle / Deltoid bridge -> UpperArm -> Elbow -> Forearm -> Wrist cuff
            var armSections = new List<CrossSection>();
            AddLimbRing(armSections, pShoulder, dirUpper, 0.072f, 0.068f, (int)BoneId.UpperChest, (int)bShoulder, 0.65f);
            AddLimbRing(armSections, pUpper, dirUpper, 0.068f, 0.066f, (int)bShoulder, (int)bUpper, 0.30f);

            int segs = res.LimbRings;
            for (int i = 1; i < segs; i++)
            {
                float t = (float)i / segs;
                Vector3 pos = Vector3.Lerp(pUpper, pLower, t);
                float r = Mathf.Lerp(0.064f, 0.048f, t);
                int boneB = t > 0.7f ? (int)bLower : (int)bUpper;
                float wA = t > 0.7f ? Mathf.Lerp(0.9f, 0.55f, (t - 0.7f) / 0.3f) : 1f;
                AddLimbRing(armSections, pos, dirUpper, r, r * 0.95f, (int)bUpper, boneB, wA);
            }

            AddLimbRing(armSections, pLower, (dirUpper + dirLower).normalized, 0.048f, 0.046f, (int)bUpper, (int)bLower, 0.5f);

            for (int i = 1; i < segs; i++)
            {
                float t = (float)i / segs;
                Vector3 pos = Vector3.Lerp(pLower, pHand, t);
                float r = Mathf.Lerp(0.049f, 0.036f, t);
                int boneA = t < 0.2f ? (int)bUpper : (int)bLower;
                int boneB = t > 0.8f ? (int)bHand : (int)bLower;
                float wA = t < 0.2f ? Mathf.Lerp(0.45f, 0f, t / 0.2f) : (t > 0.8f ? Mathf.Lerp(1f, 0.5f, (t - 0.8f) / 0.2f) : 1f);
                AddLimbRing(armSections, pos, dirLower, r, r * 0.92f, boneA, boneB, wA);
            }

            AddLimbRing(armSections, pHand + dirLower * 0.015f, dirLower, 0.038f, 0.034f, (int)bLower, (int)bHand, 0.35f);
            mb.AddLoft(armSections, res.RadialLimb, 0, closeEnds: true, vScale: 2f);

            // Rigid Shoulder Armor Cup (>= 90% UpperArm, Submesh 1)
            Vector3 sideOut = isLeft ? Vector3.left : Vector3.right;
            Quaternion armRot = Quaternion.LookRotation(Vector3.forward, -dirUpper);
            mb.AddSculptedBox(pUpper + sideOut * 0.03f + Vector3.up * 0.02f, armRot, new Vector3(0.035f, 0.055f, 0.048f), (int)bUpper, (int)bShoulder, 0.92f, 1);

            // Elbow Slider (Submesh 1)
            mb.AddSculptedBox(pLower - Vector3.forward * 0.035f, armRot, new Vector3(0.028f, 0.042f, 0.022f), (int)bLower, (int)bUpper, 0.95f, 1);

            // Gloved Hand + Knuckle Guard + Curled Fingers (Submesh 1)
            Quaternion handRot = Quaternion.LookRotation(Vector3.forward, -dirLower);
            Vector3 palmCenter = pHand + dirLower * 0.055f;
            mb.AddSculptedBox(palmCenter, handRot, new Vector3(0.020f, 0.048f, 0.042f), (int)bHand, (int)bLower, 0.95f, 1);

            if (res.IncludeFingers)
            {
                for (int f = 0; f < 4; f++)
                {
                    float zOff = Mathf.Lerp(-0.028f, 0.028f, f / 3f);
                    Vector3 fingerPos = pHand + dirLower * 0.115f + Vector3.forward * zOff + sideOut * -0.012f;
                    mb.AddSculptedBox(fingerPos, handRot * Quaternion.Euler(0f, 0f, isLeft ? -25f : 25f), new Vector3(0.011f, 0.032f, 0.010f), (int)bHand, (int)bHand, 1f, 1);
                }
            }
            else
            {
                Vector3 mittenPos = pHand + dirLower * 0.110f + sideOut * -0.010f;
                mb.AddSculptedBox(mittenPos, handRot * Quaternion.Euler(0f, 0f, isLeft ? -22f : 22f), new Vector3(0.014f, 0.030f, 0.036f), (int)bHand, (int)bHand, 1f, 1);
            }
        }

        private static void BuildLeg(MeshBuilder mb, Transform[] bones, bool isLeft, LodResolution res)
        {
            BoneId bUpper = isLeft ? BoneId.LeftUpperLeg : BoneId.RightUpperLeg;
            BoneId bLower = isLeft ? BoneId.LeftLowerLeg : BoneId.RightLowerLeg;
            BoneId bFoot = isLeft ? BoneId.LeftFoot : BoneId.RightFoot;
            BoneId bToes = isLeft ? BoneId.LeftToes : BoneId.RightToes;

            Vector3 pUpper = bones[(int)bUpper].position;
            Vector3 pLower = bones[(int)bLower].position;
            Vector3 pFoot = bones[(int)bFoot].position;
            Vector3 pToes = bones[(int)bToes].position;

            Vector3 dirThigh = (pLower - pUpper).normalized;
            Vector3 dirShin = (pFoot - pLower).normalized;

            // Thigh + Knee + Upper Shin (Suit Fabric, Submesh 0)
            var legSections = new List<CrossSection>();
            AddLimbRing(legSections, pUpper + new Vector3(0f, 0.04f, 0f), dirThigh, 0.098f, 0.098f, (int)BoneId.Hips, (int)bUpper, 0.60f);
            AddLimbRing(legSections, pUpper, dirThigh, 0.095f, 0.095f, (int)BoneId.Hips, (int)bUpper, 0.40f);

            int segs = res.LimbRings;
            for (int i = 1; i < segs; i++)
            {
                float t = (float)i / segs;
                Vector3 pos = Vector3.Lerp(pUpper, pLower, t);
                float r = Mathf.Lerp(0.092f, 0.062f, t);
                int boneB = t > 0.75f ? (int)bLower : (int)bUpper;
                float wA = t > 0.75f ? Mathf.Lerp(0.9f, 0.55f, (t - 0.75f) / 0.25f) : 1f;
                AddLimbRing(legSections, pos, dirThigh, r, r * 1.04f, (int)bUpper, boneB, wA);
            }

            AddLimbRing(legSections, pLower, (dirThigh + dirShin).normalized, 0.060f, 0.064f, (int)bUpper, (int)bLower, 0.5f);

            // Upper shin down to boot cuff (60% of shin)
            Vector3 bootCuff = Vector3.Lerp(pLower, pFoot, 0.45f);
            AddLimbRing(legSections, Vector3.Lerp(pLower, bootCuff, 0.5f), dirShin, 0.062f, 0.066f, (int)bLower, (int)bUpper, 0.85f);
            AddLimbRing(legSections, bootCuff, dirShin, 0.058f, 0.060f, (int)bLower, (int)bLower, 1f);
            mb.AddLoft(legSections, res.RadialLimb, 0, closeEnds: true, vScale: 2f);

            // Rigid Knee Slider Puck (>= 95% LowerLeg, Submesh 1)
            Vector3 sideOut = isLeft ? Vector3.left : Vector3.right;
            Quaternion kneeRot = Quaternion.LookRotation(Vector3.forward, -dirShin);
            mb.AddSculptedBox(pLower + sideOut * 0.055f + Vector3.forward * 0.032f, kneeRot, new Vector3(0.022f, 0.048f, 0.036f), (int)bLower, (int)bUpper, 0.96f, 1);

            // Sculpted Racing Boot (Boot Cuff -> Ankle -> Foot -> Toes, Submesh 1)
            var bootSections = new List<CrossSection>();
            AddLimbRing(bootSections, bootCuff + Vector3.up * 0.01f, dirShin, 0.062f, 0.064f, (int)bLower, (int)bFoot, 0.95f);
            AddLimbRing(bootSections, Vector3.Lerp(bootCuff, pFoot, 0.55f), dirShin, 0.056f, 0.058f, (int)bLower, (int)bFoot, 0.75f);
            AddLimbRing(bootSections, pFoot, dirShin, 0.054f, 0.062f, (int)bLower, (int)bFoot, 0.40f);
            mb.AddLoft(bootSections, res.RadialLimb, 1, closeEnds: true);

            // Boot Foot & Sole resting cleanly at Y = 0.00m
            Vector3 heelCenter = new Vector3(pFoot.x, 0.045f, pFoot.z - 0.035f);
            Vector3 toeCenter = new Vector3(pToes.x, 0.038f, pToes.z + 0.035f);
            Vector3 footFwd = (toeCenter - heelCenter).normalized;
            var footSections = new List<CrossSection>
            {
                new CrossSection(heelCenter, Vector3.right, Vector3.up, 0.046f, 0.045f, (int)bFoot, (int)bToes, 0.95f),
                new CrossSection(Vector3.Lerp(heelCenter, toeCenter, 0.5f), Vector3.right, Vector3.up, 0.050f, 0.040f, (int)bFoot, (int)bToes, 0.55f),
                new CrossSection(toeCenter, Vector3.right, Vector3.up, 0.045f, 0.032f, (int)bToes, (int)bFoot, 0.90f),
                new CrossSection(toeCenter + footFwd * 0.04f, Vector3.right, Vector3.up, 0.030f, 0.022f, (int)bToes, (int)bToes, 1f)
            };
            mb.AddLoft(footSections, Mathf.Max(8, res.RadialLimb - 2), 1, closeEnds: true);
        }

        private static void AddLimbRing(
            List<CrossSection> list,
            Vector3 center,
            Vector3 tangent,
            float rx,
            float rz,
            int boneA,
            int boneB,
            float weightA)
        {
            Vector3 t = tangent.normalized;
            Vector3 fwd = Vector3.Cross(Vector3.right, t);
            if (fwd.sqrMagnitude < 1e-4f)
            {
                fwd = Vector3.forward;
            }
            fwd.Normalize();
            Vector3 right = Vector3.Cross(t, fwd).normalized;
            list.Add(new CrossSection(center, right, fwd, rx, rz, boneA, boneB, weightA));
        }

        private static Mesh BuildHelmetShellMesh(string name, LodResolution res)
        {
            var mb = new MeshBuilder(2); // Submesh 0: Clearcoat Shell, Submesh 1: Carbon Vents / Spoiler

            // Full-face helmet in Head local space (Head pivot at skull base, HeadVisorMount at (0, 0.06, 0.14))
            var shellSections = new List<CrossSection>
            {
                new CrossSection(new Vector3(0f, -0.02f, -0.01f), Vector3.right, Vector3.forward, 0.095f, 0.115f, 0, 0, 1f),
                new CrossSection(new Vector3(0f, 0.02f, 0.005f), Vector3.right, Vector3.forward, 0.112f, 0.135f, 0, 0, 1f),
                new CrossSection(new Vector3(0f, 0.06f, 0.005f), Vector3.right, Vector3.forward, 0.116f, 0.140f, 0, 0, 1f),
                new CrossSection(new Vector3(0f, 0.11f, -0.005f), Vector3.right, Vector3.forward, 0.112f, 0.136f, 0, 0, 1f),
                new CrossSection(new Vector3(0f, 0.155f, -0.015f), Vector3.right, Vector3.forward, 0.092f, 0.112f, 0, 0, 1f),
                new CrossSection(new Vector3(0f, 0.185f, -0.020f), Vector3.right, Vector3.forward, 0.052f, 0.064f, 0, 0, 1f),
                new CrossSection(new Vector3(0f, 0.195f, -0.022f), Vector3.right, Vector3.forward, 0.018f, 0.022f, 0, 0, 1f)
            };
            mb.AddLoft(shellSections, res.RadialHelmet, 0, closeEnds: true);

            // Chin bar guard (Submesh 0)
            mb.AddSculptedBox(new Vector3(0f, 0.010f, 0.115f), Quaternion.Euler(-12f, 0f, 0f), new Vector3(0.088f, 0.032f, 0.042f), 0, 0, 1f, 0);

            // Rear aero spoiler (Submesh 1: Carbon Fibre)
            mb.AddSculptedBox(new Vector3(0f, 0.125f, -0.145f), Quaternion.Euler(22f, 0f, 0f), new Vector3(0.068f, 0.018f, 0.055f), 0, 0, 1f, 1);

            // Chin & Brow intake vents (Submesh 1: Carbon Fibre)
            mb.AddSculptedBox(new Vector3(0f, 0.008f, 0.155f), Quaternion.identity, new Vector3(0.036f, 0.014f, 0.012f), 0, 0, 1f, 1);
            mb.AddSculptedBox(new Vector3(-0.042f, 0.140f, 0.098f), Quaternion.Euler(28f, -15f, 0f), new Vector3(0.018f, 0.010f, 0.022f), 0, 0, 1f, 1);
            mb.AddSculptedBox(new Vector3(0.042f, 0.140f, 0.098f), Quaternion.Euler(28f, 15f, 0f), new Vector3(0.018f, 0.010f, 0.022f), 0, 0, 1f, 1);

            return mb.ToMesh(name, includeSkinWeights: false);
        }

        private static Mesh BuildHelmetVisorMesh(string name, LodResolution res)
        {
            var mb = new MeshBuilder(1); // Submesh 0: Tinted Polycarbonate Visor

            int arcSegments = Mathf.Max(8, res.RadialHelmet / 2);
            float visorRadiusX = 0.114f;
            float visorRadiusZ = 0.144f; // Slightly in front of HeadVisorMount (0, 0.06, 0.14)
            float yMin = 0.038f;
            float yMax = 0.105f;
            float arcHalfRad = 68f * Mathf.Deg2Rad;

            for (int a = 0; a < arcSegments; a++)
            {
                float t0 = (float)a / arcSegments;
                float t1 = (float)(a + 1) / arcSegments;
                float ang0 = Mathf.Lerp(-arcHalfRad, arcHalfRad, t0);
                float ang1 = Mathf.Lerp(-arcHalfRad, arcHalfRad, t1);
                float midAng = (ang0 + ang1) * 0.5f;

                Vector3 p0 = new Vector3(Mathf.Sin(ang0) * visorRadiusX, (yMin + yMax) * 0.5f, Mathf.Cos(ang0) * visorRadiusZ);
                Vector3 p1 = new Vector3(Mathf.Sin(ang1) * visorRadiusX, (yMin + yMax) * 0.5f, Mathf.Cos(ang1) * visorRadiusZ);
                Vector3 center = (p0 + p1) * 0.5f;
                float segWidth = Vector3.Distance(p0, p1) * 0.54f;

                Quaternion rot = Quaternion.Euler(0f, midAng * Mathf.Rad2Deg, 0f);
                mb.AddSculptedBox(center, rot, new Vector3(segWidth, (yMax - yMin) * 0.5f, 0.004f), 0, 0, 1f, 0, bevel: 0.05f);
            }

            return mb.ToMesh(name, includeSkinWeights: false);
        }

        private static Material LoadMaterialWithFallback(string primaryName, string fallbackName)
        {
            string primaryPath = $"{MaterialsFolder}/{primaryName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(primaryPath);
            if (mat != null)
            {
                return mat;
            }

            string fallbackPath = $"{MaterialsFolder}/{fallbackName}.mat";
            mat = AssetDatabase.LoadAssetAtPath<Material>(fallbackPath);
            if (mat != null)
            {
                Debug.LogWarning($"[RiderMeshAndAvatarGenerator] Primary material '{primaryPath}' not found; using fallback '{fallbackPath}'.");
                return mat;
            }

            Debug.LogWarning($"[RiderMeshAndAvatarGenerator] Neither '{primaryPath}' nor '{fallbackPath}' found; using default URP Lit material.");
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            return new Material(urpLit);
        }

        private static void SaveMeshAsset(Mesh mesh, string assetPath)
        {
            if (AssetDatabase.LoadAssetAtPath<Mesh>(assetPath) != null)
            {
                AssetDatabase.DeleteAsset(assetPath);
            }
            AssetDatabase.CreateAsset(mesh, assetPath);
        }

        private static void EnsureFolderExists(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath))
            {
                return;
            }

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
    }
}
