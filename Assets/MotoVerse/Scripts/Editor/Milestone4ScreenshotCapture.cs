using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MotoVerse.Editor
{
    /// <summary>
    /// Captures genuine Unity Editor rendered screenshots for Milestone 4.1
    /// under <c>docs/evidence/milestone-4/</c>.
    /// </summary>
    public static class Milestone4ScreenshotCapture
    {
        private const string EvidenceDir = "docs/evidence/milestone-4";

        [MenuItem("MotoVerse/Validation/Capture Milestone 4 City Screenshots")]
        public static void CaptureAll()
        {
            if (!Directory.Exists(EvidenceDir))
            {
                Directory.CreateDirectory(EvidenceDir);
            }

            EditorSceneManager.OpenScene(CityProductionSceneBuilder.ScenePath, OpenSceneMode.Single);

            GameObject bikeRoot = GameObject.Find("HeroBike_Greybox");
            Vector3 bikePos = bikeRoot != null ? bikeRoot.transform.position : new Vector3(3.2f, 0.02f, -320f);

            // Pose rider cleanly in seated position for static Editor shots
            Transform riderTf = bikeRoot != null
                ? bikeRoot.transform.Find("HeroBike_Sport01/Chassis_Main/Rider_Sport01")
                : null;
            PoseRiderSeated(riderTf);

            // 1. City Overview (elevated aerial shot looking down the Main Boulevard & Skyline)
            CaptureAngle(
                new Vector3(-78f, 68f, -210f),
                new Vector3(0f, 8f, 180f),
                52f,
                $"{EvidenceDir}/01_city_overview.png");

            // 2. Street-level motorcycle view (front 3/4 with boulevard & buildings behind)
            CaptureAngle(
                bikePos + new Vector3(2.2f, 1.05f, 3.2f),
                bikePos + new Vector3(0f, 0.72f, 0f),
                42f,
                $"{EvidenceDir}/02_street_level_motorcycle.png");

            // 3. Main boulevard vista (looking North toward Skybridge, towers, palms & alpine backdrop)
            CaptureAngle(
                new Vector3(0f, 4.5f, -45f),
                new Vector3(0f, 12f, 320f),
                56f,
                $"{EvidenceDir}/03_main_boulevard.png");

            // 4. Intersection & Traffic Signals (at Z = 0 Cross-Street intersection, inside boulevard corridor)
            CaptureAngle(
                new Vector3(-4.5f, 3.2f, -36f),
                new Vector3(1.5f, 2.2f, 8f),
                56f,
                $"{EvidenceDir}/04_intersection_and_traffic.png");

            // 6. Night / Atmospheric City Lighting (Switch to NightRain preset, capture, then restore Golden Hour)
            CityProductionSceneBuilder.ApplyCityLightingPreset(true);
            CaptureAngle(
                bikePos + new Vector3(-2.6f, 1.45f, -4.8f),
                bikePos + new Vector3(0f, 1.0f, 25f),
                54f,
                $"{EvidenceDir}/06_night_atmospheric_city.png");
            CityProductionSceneBuilder.ApplyCityLightingPreset(false);

            Debug.Log($"[Milestone4ScreenshotCapture] Captured Editor city screenshots to {EvidenceDir}");
        }

        private static void PoseRiderSeated(Transform r)
        {
            if (r == null) return;
            Transform hips = r.Find("Hips");
            if (hips == null) return;
            hips.localPosition = new Vector3(0f, 0.84f, -0.14f);
            hips.localRotation = Quaternion.Euler(6f, 0f, 0f);
            SetRot(hips, "Spine", Quaternion.Euler(14f, 0f, 0f));
            SetRot(hips, "Spine/Chest", Quaternion.Euler(12f, 0f, 0f));
            SetRot(hips, "Spine/Chest/UpperChest", Quaternion.Euler(10f, 0f, 0f));
            SetRot(hips, "Spine/Chest/UpperChest/Neck", Quaternion.Euler(-16f, 0f, 0f));
            SetRot(hips, "Spine/Chest/UpperChest/Neck/Head", Quaternion.Euler(-14f, 0f, 0f));
            SetRot(hips, "Spine/Chest/UpperChest/LeftShoulder/LeftUpperArm", Quaternion.Euler(-52f, 18f, 22f));
            SetRot(hips, "Spine/Chest/UpperChest/LeftShoulder/LeftUpperArm/LeftLowerArm", Quaternion.Euler(-38f, 0f, 0f));
            SetRot(hips, "Spine/Chest/UpperChest/RightShoulder/RightUpperArm", Quaternion.Euler(-52f, -18f, -22f));
            SetRot(hips, "Spine/Chest/UpperChest/RightShoulder/RightUpperArm/RightLowerArm", Quaternion.Euler(-38f, 0f, 0f));
            SetRot(hips, "LeftUpperLeg", Quaternion.Euler(-66f, -16f, -10f));
            SetRot(hips, "LeftUpperLeg/LeftLowerLeg", Quaternion.Euler(96f, 0f, 0f));
            SetRot(hips, "LeftUpperLeg/LeftLowerLeg/LeftFoot", Quaternion.Euler(-20f, 0f, 0f));
            SetRot(hips, "RightUpperLeg", Quaternion.Euler(-66f, 16f, 10f));
            SetRot(hips, "RightUpperLeg/RightLowerLeg", Quaternion.Euler(96f, 0f, 0f));
            SetRot(hips, "RightUpperLeg/RightLowerLeg/RightFoot", Quaternion.Euler(-20f, 0f, 0f));
        }

        private static void SetRot(Transform root, string path, Quaternion rot)
        {
            Transform t = root.Find(path);
            if (t != null) t.localRotation = rot;
        }

        private static void CaptureAngle(Vector3 camPos, Vector3 lookAt, float fov, string outputPath)
        {
            var go = new GameObject("TempM4CaptureCam");
            var cam = go.AddComponent<UnityEngine.Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 2000f;
            cam.transform.position = camPos;
            cam.transform.LookAt(lookAt);

            int w = 1280;
            int h = 720;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            var prevActive = RenderTexture.active;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;

            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes(outputPath, tex.EncodeToPNG());

            cam.targetTexture = null;
            RenderTexture.active = prevActive;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(go);
        }
    }
}
