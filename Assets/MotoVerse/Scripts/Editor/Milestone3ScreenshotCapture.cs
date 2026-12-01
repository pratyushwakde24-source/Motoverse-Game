using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MotoVerse.Editor
{
    /// <summary>
    /// Captures genuine Unity Editor rendered screenshots for Milestone 3 verification
    /// under <c>docs/evidence/milestone-3/</c>.
    /// </summary>
    public static class Milestone3ScreenshotCapture
    {
        private const string EvidenceDir = "docs/evidence/milestone-3";
        private const string ScenePath = "Assets/MotoVerse/Scenes/TestTrack_Greybox.unity";

        [MenuItem("MotoVerse/Validation/Capture Milestone 3 Screenshots")]
        public static void CaptureAll()
        {
            if (!Directory.Exists(EvidenceDir))
            {
                Directory.CreateDirectory(EvidenceDir);
            }

            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            GameObject bikeRoot = GameObject.Find("HeroBike_Greybox");
            if (bikeRoot == null)
            {
                Debug.LogError("[Milestone3ScreenshotCapture] HeroBike_Greybox not found in TestTrack_Greybox.");
                return;
            }

            Transform bikeTf = bikeRoot.transform;
            Transform riderTf = bikeTf.Find("HeroBike_Sport01/Chassis_Main/Rider_Sport01")
                             ?? bikeTf.Find("HeroBike_Sport01/Chassis_Main/Pelvis_Seat/Rider_Sport01");

            Vector3 center = bikeTf.position + new Vector3(0f, 0.72f, 0f);

            // 1-3: Motorcycle studio angles (hide rider temporarily)
            bool riderWasActive = riderTf != null && riderTf.gameObject.activeSelf;
            if (riderTf != null) riderTf.gameObject.SetActive(false);

            CaptureAngle(
                center + new Vector3(1.85f, 0.55f, 2.15f),
                center + new Vector3(0f, -0.08f, 0.05f),
                38f,
                $"{EvidenceDir}/01_motorcycle_front_3q.png");

            CaptureAngle(
                center + new Vector3(2.65f, 0.12f, 0.0f),
                center + new Vector3(0f, -0.08f, 0.0f),
                36f,
                $"{EvidenceDir}/02_motorcycle_side.png");

            CaptureAngle(
                center + new Vector3(-1.75f, 0.55f, -2.20f),
                center + new Vector3(0f, -0.08f, -0.05f),
                38f,
                $"{EvidenceDir}/03_motorcycle_rear.png");

            // 4: Seated rider posture
            if (riderTf != null) riderTf.gameObject.SetActive(riderWasActive);

            PoseSnapshot snap = CaptureRiderPose(riderTf);
            ApplyRidingPose(riderTf, leanSign: 0f, hangOff01: 0f);

            CaptureAngle(
                center + new Vector3(2.15f, 0.52f, 1.45f),
                center + new Vector3(0f, 0.12f, 0.0f),
                40f,
                $"{EvidenceDir}/04_rider_seated.png");

            // 5: Cornering posture (32 deg right lean + inside knee hang-off)
            Quaternion origRot = bikeTf.rotation;
            Vector3 origPos = bikeTf.position;
            bikeTf.rotation = Quaternion.Euler(0f, 0f, -32f);
            bikeTf.position = origPos + new Vector3(0f, 0.04f, 0f);
            ApplyRidingPose(riderTf, leanSign: 1f, hangOff01: 0.85f);

            CaptureAngle(
                center + new Vector3(1.90f, 0.48f, 2.25f),
                center + new Vector3(0.05f, 0.05f, 0.0f),
                40f,
                $"{EvidenceDir}/05_rider_cornering.png");

            // 6: Motorcycle + seated rider in TestTrack_Greybox chase perspective
            bikeTf.rotation = origRot;
            bikeTf.position = origPos;
            ApplyRidingPose(riderTf, leanSign: 0f, hangOff01: 0f);

            CaptureAngle(
                bikeTf.position + new Vector3(-0.75f, 1.45f, -3.40f),
                bikeTf.position + new Vector3(0f, 0.85f, 4.5f),
                58f,
                $"{EvidenceDir}/06_motorcycle_test_track.png");

            RestoreRiderPose(riderTf, snap);
            Debug.Log($"[Milestone3ScreenshotCapture] Captured 6 screenshots to {EvidenceDir}");
        }

        private struct PoseSnapshot
        {
            public Vector3 hipsPos;
            public Quaternion hipsRot, spineRot, chestRot, upperChestRot, neckRot, headRot;
            public Quaternion uArmL, lArmL, uArmR, lArmR;
            public Quaternion uLegL, lLegL, footL, uLegR, lLegR, footR;
        }

        private static PoseSnapshot CaptureRiderPose(Transform r)
        {
            var s = new PoseSnapshot();
            if (r == null) return s;
            Transform hips = r.Find("Hips");
            if (hips == null) return s;
            s.hipsPos = hips.localPosition;
            s.hipsRot = hips.localRotation;
            s.spineRot = GetRot(hips, "Spine");
            s.chestRot = GetRot(hips, "Spine/Chest");
            s.upperChestRot = GetRot(hips, "Spine/Chest/UpperChest");
            s.neckRot = GetRot(hips, "Spine/Chest/UpperChest/Neck");
            s.headRot = GetRot(hips, "Spine/Chest/UpperChest/Neck/Head");
            s.uArmL = GetRot(hips, "Spine/Chest/UpperChest/LeftShoulder/LeftUpperArm");
            s.lArmL = GetRot(hips, "Spine/Chest/UpperChest/LeftShoulder/LeftUpperArm/LeftLowerArm");
            s.uArmR = GetRot(hips, "Spine/Chest/UpperChest/RightShoulder/RightUpperArm");
            s.lArmR = GetRot(hips, "Spine/Chest/UpperChest/RightShoulder/RightUpperArm/RightLowerArm");
            s.uLegL = GetRot(hips, "LeftUpperLeg");
            s.lLegL = GetRot(hips, "LeftUpperLeg/LeftLowerLeg");
            s.footL = GetRot(hips, "LeftUpperLeg/LeftLowerLeg/LeftFoot");
            s.uLegR = GetRot(hips, "RightUpperLeg");
            s.lLegR = GetRot(hips, "RightUpperLeg/RightLowerLeg");
            s.footR = GetRot(hips, "RightUpperLeg/RightLowerLeg/RightFoot");
            return s;
        }

        private static void RestoreRiderPose(Transform r, PoseSnapshot s)
        {
            if (r == null) return;
            Transform hips = r.Find("Hips");
            if (hips == null) return;
            hips.localPosition = s.hipsPos;
            hips.localRotation = s.hipsRot;
            SetRot(hips, "Spine", s.spineRot);
            SetRot(hips, "Spine/Chest", s.chestRot);
            SetRot(hips, "Spine/Chest/UpperChest", s.upperChestRot);
            SetRot(hips, "Spine/Chest/UpperChest/Neck", s.neckRot);
            SetRot(hips, "Spine/Chest/UpperChest/Neck/Head", s.headRot);
            SetRot(hips, "Spine/Chest/UpperChest/LeftShoulder/LeftUpperArm", s.uArmL);
            SetRot(hips, "Spine/Chest/UpperChest/LeftShoulder/LeftUpperArm/LeftLowerArm", s.lArmL);
            SetRot(hips, "Spine/Chest/UpperChest/RightShoulder/RightUpperArm", s.uArmR);
            SetRot(hips, "Spine/Chest/UpperChest/RightShoulder/RightUpperArm/RightLowerArm", s.lArmR);
            SetRot(hips, "LeftUpperLeg", s.uLegL);
            SetRot(hips, "LeftUpperLeg/LeftLowerLeg", s.lLegL);
            SetRot(hips, "LeftUpperLeg/LeftLowerLeg/LeftFoot", s.footL);
            SetRot(hips, "RightUpperLeg", s.uLegR);
            SetRot(hips, "RightUpperLeg/RightLowerLeg", s.lLegR);
            SetRot(hips, "RightUpperLeg/RightLowerLeg/RightFoot", s.footR);
        }

        private static void ApplyRidingPose(Transform r, float leanSign, float hangOff01)
        {
            if (r == null) return;
            Transform hips = r.Find("Hips");
            if (hips == null) return;

            hips.localPosition = new Vector3(leanSign * 0.13f * hangOff01, 0.84f - 0.03f * hangOff01, -0.14f);
            hips.localRotation = Quaternion.Euler(6f, 0f, leanSign * 10f * hangOff01);

            SetRot(hips, "Spine", Quaternion.Euler(14f, 0f, leanSign * 4f * hangOff01));
            SetRot(hips, "Spine/Chest", Quaternion.Euler(12f, 0f, leanSign * 4f * hangOff01));
            SetRot(hips, "Spine/Chest/UpperChest", Quaternion.Euler(10f, 0f, 0f));
            SetRot(hips, "Spine/Chest/UpperChest/Neck", Quaternion.Euler(-16f, leanSign * 12f * hangOff01, 0f));
            SetRot(hips, "Spine/Chest/UpperChest/Neck/Head", Quaternion.Euler(-14f, leanSign * 14f * hangOff01, -leanSign * 10f * hangOff01));

            // Arms reaching forward to handlebars
            SetRot(hips, "Spine/Chest/UpperChest/LeftShoulder/LeftUpperArm", Quaternion.Euler(-52f, 18f, 22f));
            SetRot(hips, "Spine/Chest/UpperChest/LeftShoulder/LeftUpperArm/LeftLowerArm", Quaternion.Euler(-38f, 0f, 0f));
            SetRot(hips, "Spine/Chest/UpperChest/RightShoulder/RightUpperArm", Quaternion.Euler(-52f, -18f, -22f));
            SetRot(hips, "Spine/Chest/UpperChest/RightShoulder/RightUpperArm/RightLowerArm", Quaternion.Euler(-38f, 0f, 0f));

            // Legs tucked on rearset footpegs, inside knee flared out during cornering
            float flareR = leanSign > 0f ? 28f * hangOff01 : 0f;
            float flareL = leanSign < 0f ? 28f * hangOff01 : 0f;
            SetRot(hips, "LeftUpperLeg", Quaternion.Euler(-66f, -16f - flareL, -10f));
            SetRot(hips, "LeftUpperLeg/LeftLowerLeg", Quaternion.Euler(96f, 0f, 0f));
            SetRot(hips, "LeftUpperLeg/LeftLowerLeg/LeftFoot", Quaternion.Euler(-20f, 0f, 0f));

            SetRot(hips, "RightUpperLeg", Quaternion.Euler(-66f, 16f + flareR, 10f));
            SetRot(hips, "RightUpperLeg/RightLowerLeg", Quaternion.Euler(96f, 0f, 0f));
            SetRot(hips, "RightUpperLeg/RightLowerLeg/RightFoot", Quaternion.Euler(-20f, 0f, 0f));
        }

        private static Quaternion GetRot(Transform root, string path)
        {
            Transform t = root.Find(path);
            return t != null ? t.localRotation : Quaternion.identity;
        }

        private static void SetRot(Transform root, string path, Quaternion rot)
        {
            Transform t = root.Find(path);
            if (t != null) t.localRotation = rot;
        }

        private static void CaptureAngle(Vector3 camPos, Vector3 lookAt, float fov, string outputPath)
        {
            var go = new GameObject("TempM3CaptureCam");
            var cam = go.AddComponent<UnityEngine.Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.05f;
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
