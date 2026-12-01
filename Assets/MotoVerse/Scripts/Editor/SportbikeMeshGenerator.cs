using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MotoVerse.Editor
{
    /// <summary>
    /// Procedural 3D mesh generator for Hero Sportbike (<c>MV_Sport01</c>).
    /// Produces smooth-shaded, UV0/UV1-mapped lofted, revolved, and swept meshes
    /// for LOD0, LOD1, and LOD2 saved under <c>Assets/MotoVerse/Art/Motorcycles/MV_Sport01/Meshes/</c>.
    /// </summary>
    public static class SportbikeMeshGenerator
    {
        public const string MeshOutputDir = "Assets/MotoVerse/Art/Motorcycles/MV_Sport01/Meshes";

        private sealed class MeshBuilder
        {
            private readonly List<Vector3> _verts = new List<Vector3>(2048);
            private readonly List<Vector2> _uv0 = new List<Vector2>(2048);
            private readonly List<Vector2> _uv1 = new List<Vector2>(2048);
            private readonly List<List<int>> _submeshes = new List<List<int>>();

            public int VertexCount => _verts.Count;

            public void EnsureSubmesh(int submesh)
            {
                while (_submeshes.Count <= submesh)
                    _submeshes.Add(new List<int>(1024));
            }

            public int AddVertex(Vector3 pos, Vector2 uv0, Vector2 uv1)
            {
                int idx = _verts.Count;
                _verts.Add(pos);
                _uv0.Add(uv0);
                _uv1.Add(uv1);
                return idx;
            }

            public void AddTri(int a, int b, int c, int submesh = 0)
            {
                EnsureSubmesh(submesh);
                _submeshes[submesh].Add(a);
                _submeshes[submesh].Add(b);
                _submeshes[submesh].Add(c);
            }

            public void AddQuad(int a, int b, int c, int d, int submesh = 0)
            {
                AddTri(a, b, c, submesh);
                AddTri(a, c, d, submesh);
            }

            /// <summary>
            /// Lofts a sequence of closed or open cross-section rings.
            /// Each ring must have the same vertex count.
            /// </summary>
            public void AddLoft(IReadOnlyList<Vector3[]> rings, bool closedLoopU, bool capEnds, int submesh = 0, float uScale = 1f, float vScale = 1f)
            {
                if (rings == null || rings.Count < 2) return;
                int ringCount = rings.Count;
                int segU = rings[0].Length;
                if (segU < 2) return;

                int cols = closedLoopU ? segU + 1 : segU;
                int[,] grid = new int[ringCount, cols];

                for (int r = 0; r < ringCount; r++)
                {
                    float v = (float)r / (ringCount - 1) * vScale;
                    Vector3[] ring = rings[r];
                    for (int c = 0; c < cols; c++)
                    {
                        int srcIdx = c % segU;
                        float u = (float)c / (cols - 1) * uScale;
                        grid[r, c] = AddVertex(ring[srcIdx], new Vector2(u, v), new Vector2(u, v));
                    }
                }

                for (int r = 0; r < ringCount - 1; r++)
                {
                    for (int c = 0; c < cols - 1; c++)
                    {
                        int a = grid[r, c];
                        int b = grid[r + 1, c];
                        int d = grid[r, c + 1];
                        int e = grid[r + 1, c + 1];
                        AddQuad(a, b, e, d, submesh);
                    }
                }

                if (capEnds && closedLoopU && segU >= 3)
                {
                    AddCap(rings[0], true, submesh);
                    AddCap(rings[ringCount - 1], false, submesh);
                }
            }

            private void AddCap(Vector3[] ring, bool flip, int submesh)
            {
                Vector3 center = Vector3.zero;
                for (int i = 0; i < ring.Length; i++) center += ring[i];
                center /= ring.Length;

                int cIdx = AddVertex(center, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
                int[] rim = new int[ring.Length];
                for (int i = 0; i < ring.Length; i++)
                {
                    float ang = (float)i / ring.Length * Mathf.PI * 2f;
                    Vector2 uv = new Vector2(0.5f + 0.5f * Mathf.Cos(ang), 0.5f + 0.5f * Mathf.Sin(ang));
                    rim[i] = AddVertex(ring[i], uv, uv);
                }

                for (int i = 0; i < ring.Length; i++)
                {
                    int next = (i + 1) % ring.Length;
                    if (flip)
                        AddTri(cIdx, rim[i], rim[next], submesh);
                    else
                        AddTri(cIdx, rim[next], rim[i], submesh);
                }
            }

            /// <summary>
            /// Sweeps an elliptical/polygonal cross-section along a 3D spine.
            /// </summary>
            public void AddTube(IReadOnlyList<Vector3> spine, Func<float, float> radiusXFn, Func<float, float> radiusYFn, int radialSegs, bool capEnds, int submesh = 0, float uScale = 1f, float vScale = 1f)
            {
                if (spine == null || spine.Count < 2) return;
                var rings = new Vector3[spine.Count][];

                Vector3 prevUp = Vector3.up;
                for (int i = 0; i < spine.Count; i++)
                {
                    float t = (float)i / (spine.Count - 1);
                    Vector3 tangent;
                    if (i == 0) tangent = (spine[1] - spine[0]).normalized;
                    else if (i == spine.Count - 1) tangent = (spine[i] - spine[i - 1]).normalized;
                    else tangent = (spine[i + 1] - spine[i - 1]).normalized;

                    if (tangent.sqrMagnitude < 1e-6f) tangent = Vector3.forward;

                    Vector3 right = Vector3.Cross(prevUp, tangent);
                    if (right.sqrMagnitude < 1e-5f)
                        right = Vector3.Cross(Vector3.right, tangent);
                    right.Normalize();
                    Vector3 up = Vector3.Cross(tangent, right).normalized;
                    prevUp = up;

                    float rx = radiusXFn(t);
                    float ry = radiusYFn(t);
                    var ring = new Vector3[radialSegs];
                    for (int s = 0; s < radialSegs; s++)
                    {
                        float a = (float)s / radialSegs * Mathf.PI * 2f;
                        ring[s] = spine[i] + right * (Mathf.Cos(a) * rx) + up * (Mathf.Sin(a) * ry);
                    }
                    rings[i] = ring;
                }

                AddLoft(rings, true, capEnds, submesh, uScale, vScale);
            }

            /// <summary>
            /// Revolves a 2D profile (x = radial distance from X-axis, y = axial offset along X) around the X-axis.
            /// </summary>
            public void AddLatheX(IReadOnlyList<Vector2> profile, int radialSegs, bool closedProfile, int submesh = 0, float uRepeat = 1f)
            {
                if (profile == null || profile.Count < 2) return;
                int profCount = closedProfile ? profile.Count + 1 : profile.Count;
                int[,] grid = new int[radialSegs + 1, profCount];

                for (int r = 0; r <= radialSegs; r++)
                {
                    float u = (float)r / radialSegs * uRepeat;
                    float theta = (float)r / radialSegs * Mathf.PI * 2f;
                    float cosT = Mathf.Cos(theta);
                    float sinT = Mathf.Sin(theta);

                    for (int p = 0; p < profCount; p++)
                    {
                        Vector2 pt = profile[p % profile.Count];
                        float v = (float)p / (profCount - 1);
                        Vector3 pos = new Vector3(pt.y, pt.x * cosT, pt.x * sinT);
                        grid[r, p] = AddVertex(pos, new Vector2(u, v), new Vector2((float)r / radialSegs, v));
                    }
                }

                for (int r = 0; r < radialSegs; r++)
                {
                    for (int p = 0; p < profCount - 1; p++)
                    {
                        int a = grid[r, p];
                        int b = grid[r + 1, p];
                        int c = grid[r + 1, p + 1];
                        int d = grid[r, p + 1];
                        AddQuad(a, b, c, d, submesh);
                    }
                }
            }

            /// <summary>
            /// Adds a sculpted beveled box/prism from a 2D rounded-rect profile extruded along an axis.
            /// </summary>
            public void AddBeveledBox(Vector3 center, Vector3 size, Quaternion rot, float bevel, int bevelSegs, int submesh = 0)
            {
                Vector3 half = size * 0.5f;
                float b = Mathf.Min(bevel, Mathf.Min(half.x, Mathf.Min(half.y, half.z)) * 0.45f);
                int stepsZ = Mathf.Max(2, bevelSegs + 2);
                int radial = Mathf.Max(8, (bevelSegs + 1) * 4);

                var rings = new Vector3[stepsZ][];
                for (int iz = 0; iz < stepsZ; iz++)
                {
                    float tz = (float)iz / (stepsZ - 1);
                    float z = Mathf.Lerp(-half.z, half.z, tz);
                    float edgeT = Mathf.Min(tz, 1f - tz) * size.z;
                    float inset = edgeT < b ? b - Mathf.Sqrt(Mathf.Max(0f, b * b - (b - edgeT) * (b - edgeT))) : 0f;

                    float rx = Mathf.Max(0.002f, half.x - inset);
                    float ry = Mathf.Max(0.002f, half.y - inset);
                    float cornerR = Mathf.Max(0.001f, b - inset * 0.5f);

                    var ring = new Vector3[radial];
                    for (int ir = 0; ir < radial; ir++)
                    {
                        float a = (float)ir / radial * Mathf.PI * 2f;
                        float ca = Mathf.Cos(a);
                        float sa = Mathf.Sin(a);
                        // Superellipse / squircle for smooth beveled corners
                        float px = Mathf.Sign(ca) * Mathf.Pow(Mathf.Abs(ca), 0.45f) * rx;
                        float py = Mathf.Sign(sa) * Mathf.Pow(Mathf.Abs(sa), 0.45f) * ry;
                        ring[ir] = center + rot * new Vector3(px, py, z);
                    }
                    rings[iz] = ring;
                }

                AddLoft(rings, true, true, submesh);
            }

            public Mesh Build(string name)
            {
                Mesh mesh = new Mesh { name = name };
                if (_verts.Count > 65535)
                    mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;

                mesh.SetVertices(_verts);
                mesh.SetUVs(0, _uv0);
                mesh.SetUVs(1, _uv1);
                mesh.subMeshCount = _submeshes.Count;
                for (int i = 0; i < _submeshes.Count; i++)
                    mesh.SetTriangles(_submeshes[i], i);

                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        private static int LodSeg(int lod, int lod0, int lod1, int lod2)
        {
            return lod switch
            {
                0 => lod0,
                1 => lod1,
                _ => lod2
            };
        }

        public static void EnsureOutputDirectory()
        {
            if (!Directory.Exists(MeshOutputDir))
                Directory.CreateDirectory(MeshOutputDir);
        }

        public static Mesh SaveMeshAsset(Mesh mesh, string fileNameNoExt)
        {
            EnsureOutputDirectory();
            string path = $"{MeshOutputDir}/{fileNameNoExt}.asset";
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(mesh, existing);
                EditorUtility.SetDirty(existing);
                UnityEngine.Object.DestroyImmediate(mesh);
                return existing;
            }

            AssetDatabase.CreateAsset(mesh, path);
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static List<Vector3> SampleCatmullRom(Vector3[] ctrl, int samples)
        {
            var pts = new List<Vector3>(samples);
            if (ctrl.Length < 2) return pts;

            for (int i = 0; i < samples; i++)
            {
                float u = (float)i / (samples - 1) * (ctrl.Length - 1);
                int idx = Mathf.Min(Mathf.FloorToInt(u), ctrl.Length - 2);
                float t = u - idx;

                Vector3 p0 = ctrl[Mathf.Max(0, idx - 1)];
                Vector3 p1 = ctrl[idx];
                Vector3 p2 = ctrl[idx + 1];
                Vector3 p3 = ctrl[Mathf.Min(ctrl.Length - 1, idx + 2)];

                Vector3 p = 0.5f * (
                    (2f * p1) +
                    (-p0 + p2) * t +
                    (2f * p0 - 5f * p1 + 4f * p2 - p3) * (t * t) +
                    (-p0 + 3f * p1 - 3f * p2 + p3) * (t * t * t));
                pts.Add(p);
            }
            return pts;
        }

        // =====================================================================
        // 1. SCULPTED FUEL TANK (Lofted with knee cutouts, airbox scoop, filler)
        // =====================================================================
        public static Mesh CreateSculptedFuelTank(int lod)
        {
            var mb = new MeshBuilder();
            int lenSegs = LodSeg(lod, 28, 18, 10);
            int radSegs = LodSeg(lod, 32, 20, 12);

            var rings = new Vector3[lenSegs][];
            for (int iz = 0; iz < lenSegs; iz++)
            {
                float t = (float)iz / (lenSegs - 1); // 0 = rear (-0.08m), 1 = front (+0.42m)
                float z = Mathf.Lerp(-0.08f, 0.42f, t);

                // Width envelope: narrow at rider crotch, wide at mid-tank shoulders, tapered at triple clamp
                float halfW = Mathf.Sin(Mathf.Pow(t, 0.72f) * Mathf.PI) * 0.145f + 0.055f;
                // Height envelope: rises smoothly toward front airbox hump
                float topY = 0.815f + Mathf.Sin(t * Mathf.PI * 0.85f) * 0.175f + t * 0.03f;
                float botY = 0.735f + t * 0.055f;
                float midY = (topY + botY) * 0.5f;
                float halfH = (topY - botY) * 0.5f;

                // Knee cutout indentation on rear-lower flanks
                float kneeCut = Mathf.Exp(-Mathf.Pow((t - 0.30f) / 0.18f, 2f)) * 0.032f;
                // Filler cap recess near t = 0.62
                float fillerDip = Mathf.Exp(-Mathf.Pow((t - 0.62f) / 0.06f, 2f)) * 0.012f;

                var ring = new Vector3[radSegs];
                for (int ir = 0; ir < radSegs; ir++)
                {
                    float a = (float)ir / radSegs * Mathf.PI * 2f;
                    float ca = Mathf.Cos(a);
                    float sa = Mathf.Sin(a);

                    float x = ca * halfW;
                    float y = midY + sa * halfH;

                    // Sculpted knee recess on lower sides
                    if (sa < 0.15f && Mathf.Abs(ca) > 0.45f)
                        x -= Mathf.Sign(ca) * kneeCut * (1f - Mathf.Abs(sa));

                    // Top spine crease & filler recess
                    if (sa > 0.75f)
                    {
                        y -= fillerDip * Mathf.Pow(sa, 3f);
                        // Subtle airbox intake scoop ridge near front
                        if (t > 0.70f)
                            y += (t - 0.70f) * 0.04f * Mathf.Abs(ca);
                    }

                    ring[ir] = new Vector3(x, y, z);
                }
                rings[iz] = ring;
            }

            mb.AddLoft(rings, true, true, 0);

            // Submesh 1: Carbon airbox front cover & filler ring
            if (lod <= 1)
            {
                int capSegs = LodSeg(lod, 20, 12, 8);
                var capPts = new List<Vector3>
                {
                    new Vector3(0f, 0.985f, 0.23f),
                    new Vector3(0f, 0.996f, 0.23f)
                };
                mb.AddTube(capPts, _ => 0.038f, _ => 0.038f, capSegs, true, 1);
            }

            return mb.Build($"MV_Sport01_FuelTank_LOD{lod}");
        }

        // =====================================================================
        // 2. FRONT COWL & SIDE FAIRINGS (Swept nose, dual ram-air, side wings)
        // =====================================================================
        public static Mesh CreateFrontCowlAndFairing(int lod)
        {
            var mb = new MeshBuilder();
            int lenSegs = LodSeg(lod, 24, 16, 10);
            int radSegs = LodSeg(lod, 28, 18, 12);

            // Upper nose cowl loft (Z = 0.40 -> 0.78)
            var noseRings = new Vector3[lenSegs][];
            for (int iz = 0; iz < lenSegs; iz++)
            {
                float t = (float)iz / (lenSegs - 1);
                float z = Mathf.Lerp(0.38f, 0.79f, t);
                float halfW = Mathf.Lerp(0.21f, 0.05f, Mathf.Pow(t, 1.35f));
                float centerY = Mathf.Lerp(0.86f, 0.77f, t) + Mathf.Sin(t * Mathf.PI) * 0.025f;
                float halfH = Mathf.Lerp(0.145f, 0.035f, Mathf.Pow(t, 1.15f));

                var ring = new Vector3[radSegs];
                for (int ir = 0; ir < radSegs; ir++)
                {
                    float a = (float)ir / radSegs * Mathf.PI * 2f;
                    float ca = Mathf.Cos(a);
                    float sa = Mathf.Sin(a);

                    // Sharp supersport beak crease at sides & headlight recess
                    float x = Mathf.Sign(ca) * Mathf.Pow(Mathf.Abs(ca), 0.75f) * halfW;
                    float y = centerY + sa * halfH;

                    // Dual air-ram intake indent on front face
                    if (t > 0.65f && sa < 0.2f && sa > -0.6f && Mathf.Abs(ca) > 0.25f && Mathf.Abs(ca) < 0.85f)
                        z -= 0.025f * (t - 0.65f);

                    ring[ir] = new Vector3(x, y, z);
                }
                noseRings[iz] = ring;
            }
            mb.AddLoft(noseRings, true, true, 0);

            // Left & Right aerodynamic side fairing panels (layered MotoGP winglets)
            int sideSegs = LodSeg(lod, 18, 12, 8);
            int sideProf = LodSeg(lod, 16, 10, 6);
            for (int side = -1; side <= 1; side += 2)
            {
                var sideRings = new Vector3[sideSegs][];
                for (int iz = 0; iz < sideSegs; iz++)
                {
                    float t = (float)iz / (sideSegs - 1);
                    float z = Mathf.Lerp(0.02f, 0.56f, t);
                    float bulge = Mathf.Sin(t * Mathf.PI);
                    float outerX = side * (0.155f + bulge * 0.055f);
                    float innerX = side * (0.130f + bulge * 0.042f);
                    float topY = Mathf.Lerp(0.64f, 0.84f, Mathf.Pow(t, 0.75f));
                    float botY = t < 0.5f
                        ? Mathf.Lerp(0.46f, 0.27f, t * 2f)
                        : Mathf.Lerp(0.27f, 0.45f, (t - 0.5f) * 2f);

                    var ring = new Vector3[sideProf];
                    for (int ip = 0; ip < sideProf; ip++)
                    {
                        float a = (float)ip / sideProf * Mathf.PI * 2f;
                        float ca = Mathf.Cos(a);
                        float sa = Mathf.Sin(a);
                        float x = Mathf.Lerp(innerX, outerX, (ca + 1f) * 0.5f);
                        float y = Mathf.Lerp(botY, topY, (sa + 1f) * 0.5f);
                        ring[ip] = new Vector3(x, y, z);
                    }
                    sideRings[iz] = ring;
                }
                mb.AddLoft(sideRings, true, true, 0);

                // Aerodynamic downforce winglet on upper side fairing
                if (lod <= 1)
                {
                    mb.AddBeveledBox(
                        new Vector3(side * 0.245f, 0.74f, 0.50f),
                        new Vector3(0.085f, 0.018f, 0.14f),
                        Quaternion.Euler(8f, side * -12f, side * -10f),
                        0.005f,
                        LodSeg(lod, 2, 1, 0),
                        1); // Matte carbon winglet
                }
            }

            return mb.Build($"MV_Sport01_FrontFairing_LOD{lod}");
        }

        // =====================================================================
        // 3. TAIL SECTION & SCULPTED SEAT (Split tail cowl + rider saddle pad)
        // =====================================================================
        public static Mesh CreateTailSectionAndSeat(int lod)
        {
            var mb = new MeshBuilder();
            int lenSegs = LodSeg(lod, 22, 14, 8);
            int radSegs = LodSeg(lod, 24, 16, 10);

            // Submesh 0: Upswept MotoGP-style split tail cowl (Z = -0.32 -> -0.88)
            var tailRings = new Vector3[lenSegs][];
            for (int iz = 0; iz < lenSegs; iz++)
            {
                float t = (float)iz / (lenSegs - 1); // 0 = front (-0.32), 1 = tail tip (-0.88)
                float z = Mathf.Lerp(-0.32f, -0.88f, t);
                float centerY = Mathf.Lerp(0.80f, 0.96f, Mathf.Pow(t, 0.85f));
                float halfW = Mathf.Lerp(0.145f, 0.045f, Mathf.Pow(t, 0.95f));
                float halfH = Mathf.Lerp(0.055f, 0.025f, t);

                var ring = new Vector3[radSegs];
                for (int ir = 0; ir < radSegs; ir++)
                {
                    float a = (float)ir / radSegs * Mathf.PI * 2f;
                    float ca = Mathf.Cos(a);
                    float sa = Mathf.Sin(a);

                    float x = ca * halfW;
                    float y = centerY + sa * halfH;

                    // Split aero vent channel on top of tail cowl
                    if (sa > 0.5f && Mathf.Abs(ca) < 0.35f && t > 0.25f)
                        y -= 0.018f * (1f - Mathf.Abs(ca) / 0.35f);

                    ring[ir] = new Vector3(x, y, z);
                }
                tailRings[iz] = ring;
            }
            mb.AddLoft(tailRings, true, true, 0);

            // Submesh 1: Sculpted Rider Saddle Pad (Z = -0.05 -> -0.38, top at Y ~0.825m)
            int seatLen = LodSeg(lod, 14, 10, 6);
            int seatRad = LodSeg(lod, 20, 14, 8);
            var seatRings = new Vector3[seatLen][];
            for (int iz = 0; iz < seatLen; iz++)
            {
                float t = (float)iz / (seatLen - 1);
                float z = Mathf.Lerp(-0.05f, -0.38f, t);
                float halfW = Mathf.Lerp(0.095f, 0.135f, Mathf.Sin(t * Mathf.PI * 0.75f));
                float topY = Mathf.Lerp(0.815f, 0.835f, t);
                float botY = topY - 0.045f;
                float midY = (topY + botY) * 0.5f;

                var ring = new Vector3[seatRad];
                for (int ir = 0; ir < seatRad; ir++)
                {
                    float a = (float)ir / seatRad * Mathf.PI * 2f;
                    float ca = Mathf.Cos(a);
                    float sa = Mathf.Sin(a);
                    // Concave dish on top for rider pelvis support
                    float dish = sa > 0.4f ? -0.010f * (1f - Mathf.Abs(ca)) : 0f;
                    ring[ir] = new Vector3(ca * halfW, midY + sa * 0.023f + dish, z);
                }
                seatRings[iz] = ring;
            }
            mb.AddLoft(seatRings, true, true, 1);

            return mb.Build($"MV_Sport01_TailAndSeat_LOD{lod}");
        }

        // =====================================================================
        // 4. WINDSCREEN (Curved double-bubble)
        // =====================================================================
        public static Mesh CreateWindscreen(int lod)
        {
            var mb = new MeshBuilder();
            int lenSegs = LodSeg(lod, 16, 10, 6);
            int widSegs = LodSeg(lod, 18, 12, 8);
            float thickness = 0.005f;

            // Build thin double-bubble shell as lofted thin cross-sections
            var rings = new Vector3[lenSegs][];
            int ringPts = widSegs * 2;
            for (int iz = 0; iz < lenSegs; iz++)
            {
                float t = (float)iz / (lenSegs - 1); // 0 = rear top (0.36, 1.12), 1 = front base (0.64, 0.90)
                float z = Mathf.Lerp(0.36f, 0.64f, t);
                float baseY = Mathf.Lerp(1.13f, 0.90f, Mathf.Pow(t, 0.9f));
                float halfW = Mathf.Lerp(0.115f, 0.145f, Mathf.Sin(t * Mathf.PI * 0.85f));
                float bubbleArch = Mathf.Sin(t * Mathf.PI) * 0.042f;

                var ring = new Vector3[ringPts];
                for (int iw = 0; iw < widSegs; iw++)
                {
                    float u = (float)iw / (widSegs - 1) * 2f - 1f; // -1 .. +1
                    float x = u * halfW;
                    float arch = (1f - u * u) * bubbleArch;
                    float y = baseY + arch - Mathf.Abs(u) * 0.04f;
                    ring[iw] = new Vector3(x, y, z);
                    ring[ringPts - 1 - iw] = new Vector3(x, y - thickness, z - thickness * 0.5f);
                }
                rings[iz] = ring;
            }

            mb.AddLoft(rings, true, true, 0);
            return mb.Build($"MV_Sport01_Windscreen_LOD{lod}");
        }

        // =====================================================================
        // 5. PERIMETER FRAME, V4 ENGINE & RADIATOR
        // =====================================================================
        public static Mesh CreatePerimeterFrameAndEngine(int lod)
        {
            var mb = new MeshBuilder();
            int tubeSteps = LodSeg(lod, 18, 12, 8);
            int tubeRad = LodSeg(lod, 12, 8, 6);

            // Submesh 0: Twin-spar aluminum perimeter frame rails (L & R)
            for (int side = -1; side <= 1; side += 2)
            {
                var mainSpar = SampleCatmullRom(new[]
                {
                    new Vector3(side * 0.09f, 0.88f, 0.44f),
                    new Vector3(side * 0.155f, 0.78f, 0.22f),
                    new Vector3(side * 0.165f, 0.60f, -0.04f),
                    new Vector3(side * 0.145f, 0.38f, -0.22f)
                }, tubeSteps);
                mb.AddTube(mainSpar, _ => 0.022f, _ => 0.036f, tubeRad, true, 0);

                // Subframe trellis rails
                var subRail = SampleCatmullRom(new[]
                {
                    new Vector3(side * 0.135f, 0.74f, -0.14f),
                    new Vector3(side * 0.115f, 0.78f, -0.40f),
                    new Vector3(side * 0.085f, 0.86f, -0.68f)
                }, LodSeg(lod, 10, 7, 5));
                mb.AddTube(subRail, _ => 0.012f, _ => 0.012f, tubeRad, true, 0);
            }

            // Curved radiator core + shrouds
            mb.AddBeveledBox(new Vector3(0f, 0.51f, 0.35f), new Vector3(0.32f, 0.24f, 0.05f), Quaternion.Euler(-18f, 0f, 0f), 0.01f, LodSeg(lod, 2, 1, 0), 0);

            // Submesh 1: V4 Crankcase, Clutch Cover & Belly Pan
            mb.AddBeveledBox(new Vector3(0f, 0.44f, 0.04f), new Vector3(0.30f, 0.28f, 0.42f), Quaternion.identity, 0.035f, LodSeg(lod, 3, 2, 1), 1);

            // Sculpted round clutch cover on right side & stator cover on left side
            int coverSegs = LodSeg(lod, 20, 14, 8);
            var clutchPts = new List<Vector3>
            {
                new Vector3(0.145f, 0.40f, -0.02f),
                new Vector3(0.185f, 0.40f, -0.02f)
            };
            mb.AddTube(clutchPts, t => Mathf.Lerp(0.085f, 0.072f, t), t => Mathf.Lerp(0.085f, 0.072f, t), coverSegs, true, 1);

            var statorPts = new List<Vector3>
            {
                new Vector3(-0.145f, 0.40f, 0.02f),
                new Vector3(-0.178f, 0.40f, 0.02f)
            };
            mb.AddTube(statorPts, t => Mathf.Lerp(0.078f, 0.066f, t), t => Mathf.Lerp(0.078f, 0.066f, t), coverSegs, true, 1);

            // Aerodynamic lower belly pan (ground clearance >= 0.145m)
            mb.AddBeveledBox(new Vector3(0f, 0.22f, 0.06f), new Vector3(0.26f, 0.11f, 0.64f), Quaternion.Euler(-4f, 0f, 0f), 0.03f, LodSeg(lod, 2, 1, 0), 1);

            return mb.Build($"MV_Sport01_FrameEngine_LOD{lod}");
        }

        // =====================================================================
        // 6. SWEPT EXHAUST SYSTEM (Curved mid-pipe + Hex titanium muffler + Carbon endcap)
        // =====================================================================
        public static Mesh CreateExhaustSystem(int lod)
        {
            var mb = new MeshBuilder();
            int pipeSteps = LodSeg(lod, 24, 16, 10);
            int pipeRad = LodSeg(lod, 14, 10, 6);

            // Swept header & mid-pipe from under engine to right-side tail
            var midPipe = SampleCatmullRom(new[]
            {
                new Vector3(0.04f, 0.25f, 0.20f),
                new Vector3(0.09f, 0.20f, 0.02f),
                new Vector3(0.14f, 0.22f, -0.18f),
                new Vector3(0.18f, 0.29f, -0.32f)
            }, pipeSteps);
            mb.AddTube(midPipe, _ => 0.026f, _ => 0.026f, pipeRad, true, 0);

            // Hexagonal titanium muffler canister (6-sided with slight chamfer)
            int hexSegs = 6;
            var mufflerSpine = SampleCatmullRom(new[]
            {
                new Vector3(0.185f, 0.30f, -0.32f),
                new Vector3(0.205f, 0.36f, -0.48f),
                new Vector3(0.215f, 0.42f, -0.62f)
            }, LodSeg(lod, 10, 6, 4));
            mb.AddTube(mufflerSpine, t => Mathf.Lerp(0.046f, 0.058f, t), t => Mathf.Lerp(0.056f, 0.068f, t), hexSegs, true, 0);

            // Submesh 1: Matte carbon endcap
            var endcapSpine = new List<Vector3>
            {
                new Vector3(0.215f, 0.42f, -0.62f),
                new Vector3(0.220f, 0.44f, -0.67f)
            };
            mb.AddTube(endcapSpine, t => Mathf.Lerp(0.058f, 0.036f, t), t => Mathf.Lerp(0.068f, 0.042f, t), hexSegs, true, 1);

            return mb.Build($"MV_Sport01_Exhaust_LOD{lod}");
        }

        // =====================================================================
        // 7. CONTOURED SPORT TYRE (Rounded radial cross-section)
        // =====================================================================
        public static Mesh CreateContouredTyre(float radius, float width, float rimRadius, int lod)
        {
            var mb = new MeshBuilder();
            int radialSegs = LodSeg(lod, 48, 32, 18);
            int profSegs = LodSeg(lod, 20, 14, 8);

            float halfW = width * 0.5f;
            float rimBeadW = halfW * 0.78f;
            float sectionH = radius - rimRadius;

            var profile = new List<Vector2>(profSegs);
            for (int i = 0; i < profSegs; i++)
            {
                float t = (float)i / (profSegs - 1); // 0 = inner left bead -> 0.5 = crown -> 1 = inner right bead
                float ang = (t - 0.5f) * Mathf.PI * 1.18f; // > 180 deg wrap for realistic sidewall tuck
                float r = rimRadius + Mathf.Cos(ang * 0.85f) * sectionH;
                if (i == 0 || i == profSegs - 1) r = rimRadius - 0.004f;
                float y = Mathf.Sin(ang) * halfW;
                if (i == 0) y = -rimBeadW;
                if (i == profSegs - 1) y = rimBeadW;
                profile.Add(new Vector2(r, y));
            }

            mb.AddLatheX(profile, radialSegs, true, 0, 6f);
            return mb.Build($"MV_Sport01_Tyre_{Mathf.RoundToInt(width * 1000f)}_LOD{lod}");
        }

        // =====================================================================
        // 8. 10-SPOKE Y-PATTERN ALLOY RIM + HUB BARREL
        // =====================================================================
        public static Mesh CreateTenSpokeAlloyRim(float rimRadius, float width, int lod)
        {
            var mb = new MeshBuilder();
            int radialSegs = LodSeg(lod, 40, 28, 16);
            float halfW = width * 0.36f;

            // Outer rim barrel profile (with lip flanges)
            var barrel = new List<Vector2>
            {
                new Vector2(rimRadius - 0.012f, -halfW),
                new Vector2(rimRadius + 0.004f, -halfW),
                new Vector2(rimRadius + 0.004f, -halfW + 0.012f),
                new Vector2(rimRadius - 0.010f, -halfW + 0.016f),
                new Vector2(rimRadius - 0.010f,  halfW - 0.016f),
                new Vector2(rimRadius + 0.004f,  halfW - 0.012f),
                new Vector2(rimRadius + 0.004f,  halfW),
                new Vector2(rimRadius - 0.012f,  halfW)
            };
            mb.AddLatheX(barrel, radialSegs, true, 0);

            // Center axle hub barrel
            var hub = new List<Vector2>
            {
                new Vector2(0.022f, -halfW * 0.85f),
                new Vector2(0.052f, -halfW * 0.85f),
                new Vector2(0.052f,  halfW * 0.85f),
                new Vector2(0.022f,  halfW * 0.85f)
            };
            mb.AddLatheX(hub, LodSeg(lod, 24, 16, 10), true, 0);

            // 5 Y-pairs = 10 spokes radiating from hub to outer barrel
            int spokePairs = 5;
            int spokeRad = LodSeg(lod, 8, 6, 4);
            for (int p = 0; p < spokePairs; p++)
            {
                float baseAng = p * (Mathf.PI * 2f / spokePairs);
                for (int branch = -1; branch <= 1; branch += 2)
                {
                    float rimAng = baseAng + branch * 0.24f;
                    Vector3 p0 = new Vector3(0f, Mathf.Cos(baseAng) * 0.048f, Mathf.Sin(baseAng) * 0.048f);
                    Vector3 p1 = new Vector3(0f, Mathf.Cos(baseAng + branch * 0.09f) * 0.11f, Mathf.Sin(baseAng + branch * 0.09f) * 0.11f);
                    Vector3 p2 = new Vector3(0f, Mathf.Cos(rimAng) * (rimRadius - 0.010f), Mathf.Sin(rimAng) * (rimRadius - 0.010f));
                    mb.AddTube(new[] { p0, p1, p2 }, _ => 0.010f, _ => 0.007f, spokeRad, false, 0);
                }
            }

            return mb.Build($"MV_Sport01_Rim_{Mathf.RoundToInt(rimRadius * 1000f)}_LOD{lod}");
        }

        // =====================================================================
        // 9. FLOATING PERFORATED BRAKE ROTOR & RADIAL 4-PISTON CALIPER
        // =====================================================================
        public static Mesh CreateBrakeRotor(float outerRadius, float innerRadius, float thickness, int lod)
        {
            var mb = new MeshBuilder();
            int radialSegs = LodSeg(lod, 40, 28, 16);
            float ht = thickness * 0.5f;

            // Main swept steel braking track
            var disc = new List<Vector2>
            {
                new Vector2(innerRadius, -ht),
                new Vector2(outerRadius, -ht),
                new Vector2(outerRadius,  ht),
                new Vector2(innerRadius,  ht)
            };
            mb.AddLatheX(disc, radialSegs, true, 0);

            // Floating bobbins (buttons) around inner carrier ring at LOD0/LOD1
            if (lod <= 1)
            {
                int bobbins = LodSeg(lod, 10, 8, 0);
                int bobRad = LodSeg(lod, 8, 6, 4);
                for (int i = 0; i < bobbins; i++)
                {
                    float a = (float)i / bobbins * Mathf.PI * 2f;
                    float cy = Mathf.Cos(a) * innerRadius;
                    float cz = Mathf.Sin(a) * innerRadius;
                    mb.AddTube(
                        new[] { new Vector3(-ht * 1.6f, cy, cz), new Vector3(ht * 1.6f, cy, cz) },
                        _ => 0.007f, _ => 0.007f, bobRad, true, 0);
                }
            }

            return mb.Build($"MV_Sport01_Rotor_{Mathf.RoundToInt(outerRadius * 1000f)}_LOD{lod}");
        }

        public static Mesh CreateRadialCaliper(int lod)
        {
            var mb = new MeshBuilder();
            int bSegs = LodSeg(lod, 2, 1, 0);
            // Main monoblock caliper body
            mb.AddBeveledBox(Vector3.zero, new Vector3(0.048f, 0.095f, 0.068f), Quaternion.identity, 0.010f, bSegs, 0);
            // Twin piston bridge bosses on outer face at LOD0/LOD1
            if (lod <= 1)
            {
                int cylSegs = LodSeg(lod, 12, 8, 6);
                for (int p = -1; p <= 1; p += 2)
                {
                    mb.AddTube(
                        new[] { new Vector3(-0.020f, p * 0.022f, 0f), new Vector3(0.028f, p * 0.022f, 0f) },
                        _ => 0.017f, _ => 0.017f, cylSegs, true, 0);
                }
            }
            return mb.Build($"MV_Sport01_RadialCaliper_LOD{lod}");
        }

        // =====================================================================
        // 10. SWINGARM & MONOSHOCK
        // =====================================================================
        public static Mesh CreateSwingarmAndMonoshock(int lod)
        {
            var mb = new MeshBuilder();
            AppendSwingarmGeometry(mb, lod, 0);
            AppendMonoshockGeometry(mb, lod, 0, new Vector3(0f, 0.14f, -0.09f));
            return mb.Build($"MV_Sport01_SwingarmAndShock_LOD{lod}");
        }

        public static Mesh CreateSwingarm(int lod)
        {
            var mb = new MeshBuilder();
            AppendSwingarmGeometry(mb, lod, 0);
            return mb.Build($"MV_Sport01_Swingarm_LOD{lod}");
        }

        public static Mesh CreateMonoshock(int lod)
        {
            var mb = new MeshBuilder();
            AppendMonoshockGeometry(mb, lod, 0, Vector3.zero);
            return mb.Build($"MV_Sport01_Monoshock_LOD{lod}");
        }

        private static void AppendSwingarmGeometry(MeshBuilder mb, int lod, int submesh)
        {
            int steps = LodSeg(lod, 14, 10, 6);
            int rad = LodSeg(lod, 10, 8, 6);

            // Pivot cross-tube
            mb.AddTube(
                new[] { new Vector3(-0.135f, 0f, 0f), new Vector3(0.135f, 0f, 0f) },
                _ => 0.032f, _ => 0.032f, rad, true, submesh);

            // Twin-sided tapered gull-wing beams extending from pivot (0,0,0) to rear axle (0, -0.05, -0.50)
            for (int side = -1; side <= 1; side += 2)
            {
                var beam = SampleCatmullRom(new[]
                {
                    new Vector3(side * 0.115f, 0.00f, 0.00f),
                    new Vector3(side * 0.130f, 0.02f, -0.18f),
                    new Vector3(side * 0.135f, -0.02f, -0.36f),
                    new Vector3(side * 0.132f, -0.05f, -0.50f)
                }, steps);
                mb.AddTube(beam, t => Mathf.Lerp(0.022f, 0.016f, t), t => Mathf.Lerp(0.042f, 0.026f, t), rad, true, submesh);
            }
        }

        private static void AppendMonoshockGeometry(MeshBuilder mb, int lod, int submesh, Vector3 centerOffset)
        {
            // Damper body
            Vector3 top = centerOffset + new Vector3(0f, 0.11f, 0.06f);
            Vector3 bot = centerOffset + new Vector3(0f, -0.11f, -0.06f);
            mb.AddTube(new[] { bot, top }, _ => 0.022f, _ => 0.022f, LodSeg(lod, 12, 8, 6), true, submesh);

            // Helical coil spring around damper
            int coils = 6;
            int helixPts = LodSeg(lod, 60, 36, 18);
            int wireRadSegs = LodSeg(lod, 8, 6, 4);
            var helix = new List<Vector3>(helixPts);
            Vector3 axis = (top - bot).normalized;
            Vector3 right = Vector3.right;
            Vector3 fwd = Vector3.Cross(axis, right).normalized;

            for (int i = 0; i < helixPts; i++)
            {
                float t = (float)i / (helixPts - 1);
                float a = t * coils * Mathf.PI * 2f;
                Vector3 c = Vector3.Lerp(bot, top, 0.15f + t * 0.70f);
                helix.Add(c + (right * Mathf.Cos(a) + fwd * Mathf.Sin(a)) * 0.034f);
            }
            mb.AddTube(helix, _ => 0.0065f, _ => 0.0065f, wireRadSegs, true, submesh);
        }

        // =====================================================================
        // 11. USD FORK, TRIPLE CLAMPS, CLIP-ONS, LEVERS, MIRRORS, FENDER
        // =====================================================================
        public static Mesh CreateUsdForkAndTripleClamp(int lod)
        {
            var mb = new MeshBuilder();
            AppendTripleClampGeometry(mb, lod, 0);
            AppendForkUpperGeometry(mb, lod, 1);
            AppendHandlebarsGeometry(mb, lod, 0, 2);
            return mb.Build($"MV_Sport01_UsdForkTripleClamp_LOD{lod}");
        }

        public static Mesh CreateTripleClamp(int lod)
        {
            var mb = new MeshBuilder();
            AppendTripleClampGeometry(mb, lod, 0);
            return mb.Build($"MV_Sport01_TripleClamp_LOD{lod}");
        }

        private static void AppendTripleClampGeometry(MeshBuilder mb, int lod, int submesh)
        {
            int bSegs = LodSeg(lod, 2, 1, 0);
            mb.AddBeveledBox(Vector3.zero, new Vector3(0.25f, 0.028f, 0.085f), Quaternion.identity, 0.008f, bSegs, submesh);
            mb.AddBeveledBox(new Vector3(0f, -0.17f, 0f), new Vector3(0.25f, 0.032f, 0.085f), Quaternion.identity, 0.008f, bSegs, submesh);
            // Steering stem nut
            mb.AddTube(new[] { new Vector3(0f, 0.014f, 0f), new Vector3(0f, 0.028f, 0f) }, _ => 0.018f, _ => 0.018f, 6, true, submesh);
        }

        public static Mesh CreateForkUpper(int lod)
        {
            var mb = new MeshBuilder();
            AppendForkUpperGeometry(mb, lod, 0);
            return mb.Build($"MV_Sport01_ForkUpper_LOD{lod}");
        }

        private static void AppendForkUpperGeometry(MeshBuilder mb, int lod, int submesh)
        {
            int rad = LodSeg(lod, 18, 12, 8);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 0.105f;
                mb.AddTube(new[] { new Vector3(x, 0.02f, 0f), new Vector3(x, -0.40f, 0f) }, _ => 0.027f, _ => 0.027f, rad, true, submesh);
            }
        }

        public static Mesh CreateForkLower(int lod)
        {
            var mb = new MeshBuilder();
            int rad = LodSeg(lod, 16, 12, 8);
            int bSegs = LodSeg(lod, 2, 1, 0);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 0.105f;
                // Inner chrome slider + radial fork bottom lug
                mb.AddTube(new[] { new Vector3(x, 0.34f, 0f), new Vector3(x, -0.02f, 0f) }, _ => 0.0215f, _ => 0.0215f, rad, true, 0);
                mb.AddBeveledBox(new Vector3(x, 0f, -0.02f), new Vector3(0.044f, 0.07f, 0.075f), Quaternion.identity, 0.008f, bSegs, 0);
            }
            return mb.Build($"MV_Sport01_ForkLower_LOD{lod}");
        }

        public static Mesh CreateHandlebars(int lod)
        {
            var mb = new MeshBuilder();
            AppendHandlebarsGeometry(mb, lod, 0, 1);
            return mb.Build($"MV_Sport01_Handlebars_LOD{lod}");
        }

        private static void AppendHandlebarsGeometry(MeshBuilder mb, int lod, int metalSubmesh, int gripSubmesh)
        {
            int rad = LodSeg(lod, 12, 8, 6);
            for (int side = -1; side <= 1; side += 2)
            {
                // Clip-on bar from fork clamp to grip
                var bar = new[]
                {
                    new Vector3(side * 0.105f, 0.02f, 0f),
                    new Vector3(side * 0.22f,  0.025f, -0.022f),
                    new Vector3(side * 0.36f,  0.032f, -0.048f)
                };
                mb.AddTube(bar, _ => 0.011f, _ => 0.011f, rad, true, metalSubmesh);

                // Textured rubber grip
                var grip = new[]
                {
                    new Vector3(side * 0.25f, 0.027f, -0.028f),
                    new Vector3(side * 0.355f, 0.032f, -0.047f)
                };
                mb.AddTube(grip, _ => 0.0165f, _ => 0.0165f, rad, true, gripSubmesh);
            }
        }

        public static Mesh CreateLever(int lod, bool isRight)
        {
            var mb = new MeshBuilder();
            float s = isRight ? 1f : -1f;
            var spine = SampleCatmullRom(new[]
            {
                new Vector3(0f, 0f, 0f),
                new Vector3(s * 0.055f, -0.004f, 0.024f),
                new Vector3(s * 0.115f, -0.008f, 0.016f)
            }, LodSeg(lod, 10, 6, 4));
            mb.AddTube(spine, _ => 0.006f, _ => 0.009f, LodSeg(lod, 8, 6, 4), true, 0);
            return mb.Build($"MV_Sport01_Lever_{(isRight ? "R" : "L")}_LOD{lod}");
        }

        public static Mesh CreateAeroMirror(int lod, bool isRight)
        {
            var mb = new MeshBuilder();
            float s = isRight ? 1f : -1f;
            var stalk = new[]
            {
                new Vector3(0f, 0f, 0f),
                new Vector3(s * 0.055f, 0.065f, 0.015f),
                new Vector3(s * 0.095f, 0.095f, 0.010f)
            };
            mb.AddTube(stalk, _ => 0.007f, _ => 0.010f, LodSeg(lod, 8, 6, 4), true, 0);
            mb.AddBeveledBox(new Vector3(s * 0.115f, 0.098f, 0.005f), new Vector3(0.095f, 0.048f, 0.028f), Quaternion.Euler(0f, s * -12f, 0f), 0.009f, LodSeg(lod, 2, 1, 0), 0);
            return mb.Build($"MV_Sport01_Mirror_{(isRight ? "R" : "L")}_LOD{lod}");
        }

        public static Mesh CreateFrontFender(int lod)
        {
            var mb = new MeshBuilder();
            int arcSegs = LodSeg(lod, 16, 10, 6);
            int widSegs = LodSeg(lod, 12, 8, 6);
            float rOuter = 0.322f;
            float rInner = 0.314f;
            float halfW = 0.072f;

            var rings = new Vector3[arcSegs][];
            int ringPts = widSegs * 2;
            for (int ia = 0; ia < arcSegs; ia++)
            {
                float t = (float)ia / (arcSegs - 1);
                float ang = Mathf.Lerp(-35f, 55f, t) * Mathf.Deg2Rad;
                var ring = new Vector3[ringPts];
                for (int iw = 0; iw < widSegs; iw++)
                {
                    float u = (float)iw / (widSegs - 1) * 2f - 1f;
                    float x = u * halfW;
                    float arch = (1f - u * u) * 0.015f;
                    ring[iw] = new Vector3(x, Mathf.Cos(ang) * (rOuter + arch), Mathf.Sin(ang) * (rOuter + arch));
                    ring[ringPts - 1 - iw] = new Vector3(x, Mathf.Cos(ang) * (rInner + arch), Mathf.Sin(ang) * (rInner + arch));
                }
                rings[ia] = ring;
            }
            mb.AddLoft(rings, true, true, 0);
            return mb.Build($"MV_Sport01_FrontFender_LOD{lod}");
        }

        public static Mesh CreateRearSprocket(float outerRadius, int lod)
        {
            var mb = new MeshBuilder();
            int radialSegs = LodSeg(lod, 42, 28, 16);
            var prof = new List<Vector2>
            {
                new Vector2(0.055f, -0.004f),
                new Vector2(outerRadius, -0.004f),
                new Vector2(outerRadius,  0.004f),
                new Vector2(0.055f,  0.004f)
            };
            mb.AddLatheX(prof, radialSegs, true, 0);
            return mb.Build($"MV_Sport01_RearSprocket_LOD{lod}");
        }

        public static Mesh CreateFootPeg(int lod, bool isRight)
        {
            var mb = new MeshBuilder();
            float s = isRight ? 1f : -1f;
            mb.AddBeveledBox(new Vector3(s * -0.045f, 0.01f, 0.01f), new Vector3(0.022f, 0.065f, 0.11f), Quaternion.identity, 0.005f, LodSeg(lod, 2, 1, 0), 0);
            mb.AddTube(new[] { new Vector3(s * -0.035f, 0f, 0f), new Vector3(s * 0.045f, 0f, 0f) }, _ => 0.013f, _ => 0.013f, LodSeg(lod, 10, 8, 6), true, 0);
            return mb.Build($"MV_Sport01_FootPeg_{(isRight ? "R" : "L")}_LOD{lod}");
        }

        public static Mesh CreateDashClusterScreen(int lod)
        {
            var mb = new MeshBuilder();
            mb.AddBeveledBox(Vector3.zero, new Vector3(0.145f, 0.082f, 0.018f), Quaternion.identity, 0.005f, LodSeg(lod, 2, 1, 0), 0);
            return mb.Build($"MV_Sport01_DashCluster_LOD{lod}");
        }

        // =====================================================================
        // 12. TENSIONED DRIVE CHAIN STRIP (UV0.x mapped for scrolling)
        // =====================================================================
        public static Mesh CreateChainStrip(int lod)
        {
            var mb = new MeshBuilder();
            int segs = LodSeg(lod, 20, 12, 6);
            float xCenter = -0.112f;
            float halfW = 0.012f;

            // Closed loop wrapping front drive sprocket (0, 0.02, 0.04) to rear sprocket (0, -0.05, -0.50)
            var loop = new Vector3[segs];
            for (int i = 0; i < segs; i++)
            {
                float t = (float)i / segs;
                float a = t * Mathf.PI * 2f;
                float z = Mathf.Lerp(-0.50f, 0.04f, (Mathf.Cos(a) + 1f) * 0.5f);
                float yBase = Mathf.Lerp(-0.05f, 0.02f, (Mathf.Cos(a) + 1f) * 0.5f);
                float r = Mathf.Lerp(0.10f, 0.045f, (Mathf.Cos(a) + 1f) * 0.5f);
                loop[i] = new Vector3(xCenter, yBase + Mathf.Sin(a) * r, z);
            }

            // Extrude ribbon along X with UV0.x mapped continuously 0 -> 12 repeats
            int[,] grid = new int[segs + 1, 2];
            for (int i = 0; i <= segs; i++)
            {
                Vector3 p = loop[i % segs];
                float u = (float)i / segs * 12f;
                grid[i, 0] = mb.AddVertex(p + new Vector3(-halfW, 0f, 0f), new Vector2(u, 0f), new Vector2((float)i / segs, 0f));
                grid[i, 1] = mb.AddVertex(p + new Vector3( halfW, 0f, 0f), new Vector2(u, 1f), new Vector2((float)i / segs, 1f));
            }

            for (int i = 0; i < segs; i++)
                mb.AddQuad(grid[i, 0], grid[i + 1, 0], grid[i + 1, 1], grid[i, 1], 0);

            return mb.Build($"MV_Sport01_ChainScroll_LOD{lod}");
        }

        // =====================================================================
        // 13. LED HEADLIGHT DRL, MAIN BEAM & SPLIT REAR TAILLIGHT
        // =====================================================================
        public static Mesh CreateLedHeadlightAndTaillight(int lod)
        {
            var mb = new MeshBuilder();
            int bSegs = LodSeg(lod, 2, 1, 0);
            // Dual-bar DRL blades
            for (int side = -1; side <= 1; side += 2)
                mb.AddBeveledBox(new Vector3(side * 0.085f, -0.03f, 0.25f), new Vector3(0.085f, 0.018f, 0.024f), Quaternion.Euler(10f, side * 14f, side * -8f), 0.004f, bSegs, 0);
            // Split rear LED taillight blade
            for (int side = -1; side <= 1; side += 2)
                mb.AddBeveledBox(new Vector3(side * 0.048f, 0.945f, -0.865f), new Vector3(0.068f, 0.022f, 0.022f), Quaternion.Euler(-16f, side * -12f, side * 8f), 0.004f, bSegs, 0);
            return mb.Build($"MV_Sport01_LightsCombined_LOD{lod}");
        }

        public static Mesh CreateLedHeadlightDrl(int lod)
        {
            var mb = new MeshBuilder();
            int bSegs = LodSeg(lod, 2, 1, 0);
            for (int side = -1; side <= 1; side += 2)
                mb.AddBeveledBox(new Vector3(side * 0.085f, 0f, 0f), new Vector3(0.088f, 0.016f, 0.024f), Quaternion.Euler(10f, side * 14f, side * -8f), 0.004f, bSegs, 0);
            return mb.Build($"MV_Sport01_HeadlightDRL_LOD{lod}");
        }

        public static Mesh CreateLedHeadlightMain(int lod)
        {
            var mb = new MeshBuilder();
            int bSegs = LodSeg(lod, 2, 1, 0);
            for (int side = -1; side <= 1; side += 2)
                mb.AddBeveledBox(new Vector3(side * 0.052f, 0f, 0f), new Vector3(0.055f, 0.032f, 0.028f), Quaternion.Euler(8f, side * 8f, 0f), 0.006f, bSegs, 0);
            return mb.Build($"MV_Sport01_HeadlightMain_LOD{lod}");
        }

        public static Mesh CreateLedTaillight(int lod)
        {
            var mb = new MeshBuilder();
            int bSegs = LodSeg(lod, 2, 1, 0);
            for (int side = -1; side <= 1; side += 2)
                mb.AddBeveledBox(new Vector3(side * 0.048f, 0f, 0f), new Vector3(0.068f, 0.022f, 0.022f), Quaternion.Euler(-14f, side * -12f, side * 8f), 0.004f, bSegs, 0);
            return mb.Build($"MV_Sport01_Taillight_LOD{lod}");
        }

        public static Mesh CreateTurnSignal(int lod)
        {
            var mb = new MeshBuilder();
            mb.AddBeveledBox(Vector3.zero, new Vector3(0.045f, 0.016f, 0.022f), Quaternion.identity, 0.004f, LodSeg(lod, 1, 0, 0), 0);
            return mb.Build($"MV_Sport01_TurnSignal_LOD{lod}");
        }
    }
}
