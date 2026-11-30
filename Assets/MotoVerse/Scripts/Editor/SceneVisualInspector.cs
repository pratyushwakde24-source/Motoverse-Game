using System;
using System.IO;
using System.Text;
using MotoVerse.Contracts;
using MotoVerse.Physics;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MotoVerse.Editor
{
    /// <summary>
    /// Interactive Unity Editor visual &amp; PlayMode inspector for <c>TestTrack_Greybox.unity</c>.
    /// Captures rendered URP camera PNGs and verifies acceleration, braking, countersteering,
    /// lean recovery, and camera tracking inside Play Mode.
    /// </summary>
    [InitializeOnLoad]
    public static class SceneVisualInspector
    {
        private const string ScenePath = "Assets/MotoVerse/Scenes/TestTrack_Greybox.unity";
        private const string OutDir = "E:/Unity/Temp";
        private const string StateKey = "MotoVerse_VisualInspect_Phase";
        private const string TagKey = "MotoVerse_VisualInspect_Tag";

        private static int _frameCounter;
        private static string _activeTag = "inspect";
        private static readonly StringBuilder ReportLog = new StringBuilder();
        private static MotorcyclePhysicsController _bike;
        private static Transform _camTransform;
        private static CinemachineCamera _cmCam;
        private static Vector3 _prevCamPos;

        static SceneVisualInspector()
        {
            EditorApplication.update += OnEditorUpdate;
        }

        [MenuItem("MotoVerse/Diagnostics/Run Visual & PlayMode Inspection (Before)")]
        public static void RunBeforeInspection() => StartInspection("before");

        [MenuItem("MotoVerse/Diagnostics/Run Visual & PlayMode Inspection (After)")]
        public static void RunAfterInspection() => StartInspection("after");

        private static void StartInspection(string tag)
        {
            Directory.CreateDirectory(OutDir);
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            ReportLog.Clear();
            ReportLog.AppendLine($"=== MOTO-VERSE Visual & PlayMode Inspection ({tag}) ===");
            InspectEditModeScene(tag);

            SessionState.SetString(TagKey, tag);
            SessionState.SetInt(StateKey, 1);
            _frameCounter = 0;
            EditorApplication.isPlaying = true;
        }

        private static void InspectEditModeScene(string tag)
        {
            var bike = UnityEngine.Object.FindFirstObjectByType<MotorcyclePhysicsController>();
            var rb = bike != null ? bike.GetComponent<Rigidbody>() : null;
            var mainCam = UnityEngine.Camera.main;
            var cmCam = UnityEngine.Object.FindFirstObjectByType<CinemachineCamera>();
            var ground = GameObject.Find("Ground_Apron");
            var straight = GameObject.Find("MainStraight_1000m");

            ReportLog.AppendLine($"[EditMode] BikePos={bike?.transform.position}, BikeRot={bike?.transform.eulerAngles}");
            if (rb != null)
            {
                ReportLog.AppendLine($"[EditMode] Rigidbody mass={rb.mass}, collision={rb.collisionDetectionMode}, interp={rb.interpolation}");
            }
            if (ground != null && straight != null)
            {
                float groundTop = ground.transform.position.y + ground.transform.localScale.y * 0.5f;
                float roadTop = straight.transform.position.y + straight.transform.localScale.y * 0.5f;
                ReportLog.AppendLine($"[EditMode] GroundTopY={groundTop:F3}, RoadTopY={roadTop:F3}, CoplanarZFightRisk={Mathf.Abs(groundTop - roadTop) < 0.005f}");
            }
            if (mainCam != null)
            {
                var brain = mainCam.GetComponent<CinemachineBrain>();
                ReportLog.AppendLine($"[EditMode] MainCamera pos={mainCam.transform.position}, HasBrain={brain != null}");
                CaptureCameraView(mainCam, $"{OutDir}/inspect_{tag}_edit_main.png", 1280, 720);
            }
            if (cmCam != null)
            {
                var follow = cmCam.GetComponent<CinemachineFollow>();
                ReportLog.AppendLine($"[EditMode] CM_ChaseCamera BindingMode={follow?.TrackerSettings.BindingMode}, FollowOffset={follow?.FollowOffset}");
            }
            if (bike != null)
            {
                CaptureSideProfile(bike.transform.position, $"{OutDir}/inspect_{tag}_edit_side.png");
            }
        }

        private static void OnEditorUpdate()
        {
            int state = SessionState.GetInt(StateKey, 0);
            if (state == 0) return;

            _activeTag = SessionState.GetString(TagKey, "inspect");

            if (state == 1)
            {
                if (!EditorApplication.isPlaying) return;

                _bike = UnityEngine.Object.FindFirstObjectByType<MotorcyclePhysicsController>();
                _cmCam = UnityEngine.Object.FindFirstObjectByType<CinemachineCamera>();
                _camTransform = UnityEngine.Camera.main != null ? UnityEngine.Camera.main.transform : null;
                if (_bike == null)
                {
                    FinishInspection("ERROR: Bike not found in Play Mode");
                    return;
                }

                _bike.SetInputService(null);
                _bike.SetAssistPreset(AssistPreset.Standard);
                _prevCamPos = _camTransform != null ? _camTransform.position : Vector3.zero;
                _frameCounter = 0;
                SessionState.SetInt(StateKey, 2);
                return;
            }

            if (state == 2)
            {
                if (!EditorApplication.isPlaying || _bike == null) return;

                _frameCounter++;

                // Phase A (frames 1..15): Settle
                // Phase B (frames 16..110): Full Throttle Acceleration
                // Phase C (frames 111..180): Right Steer + Countersteer & Lean
                // Phase D (frames 181..235): Release Steer -> Lean Recovery
                // Phase E (frames 236..295): Front+Rear Braking
                if (_frameCounter <= 15)
                {
                    _bike.SetControlFrame(BikeControlFrame.Zero);
                }
                else if (_frameCounter <= 110)
                {
                    _bike.SetControlFrame(new BikeControlFrame(0f, 1.0f, 0f, 0f, 0f, false, false, false, false));
                    if (_frameCounter == 110) LogPhase("AfterAccel");
                }
                else if (_frameCounter <= 180)
                {
                    _bike.SetControlFrame(new BikeControlFrame(0.8f, 0.7f, 0f, 0f, 0f, false, false, false, false));
                    if (_frameCounter == 145)
                    {
                        LogPhase("MidTurn_Countersteer");
                        if (UnityEngine.Camera.main != null)
                            CaptureCameraView(UnityEngine.Camera.main, $"{OutDir}/inspect_{_activeTag}_play_turn.png", 1280, 720);
                        CaptureSideProfile(_bike.transform.position, $"{OutDir}/inspect_{_activeTag}_play_side.png");
                    }
                    if (_frameCounter == 180) LogPhase("EndTurn_Lean");
                }
                else if (_frameCounter <= 235)
                {
                    _bike.SetControlFrame(new BikeControlFrame(0f, 0.4f, 0f, 0f, 0f, false, false, false, false));
                    if (_frameCounter == 235) LogPhase("AfterLeanRecovery");
                }
                else if (_frameCounter <= 295)
                {
                    _bike.SetControlFrame(new BikeControlFrame(0f, 0f, 0.85f, 0.4f, 0f, false, false, false, false));
                    if (_frameCounter == 295)
                    {
                        LogPhase("AfterBraking");
                        if (UnityEngine.Camera.main != null)
                            CaptureCameraView(UnityEngine.Camera.main, $"{OutDir}/inspect_{_activeTag}_play_brake.png", 1280, 720);
                    }
                }
                else
                {
                    SessionState.SetInt(StateKey, 3);
                    EditorApplication.isPlaying = false;
                }
            }
            else if (state == 3 && !EditorApplication.isPlaying)
            {
                FinishInspection("COMPLETE");
            }
        }

        private static void LogPhase(string label)
        {
            var s = _bike.Current;
            Vector3 camPos = _camTransform != null ? _camTransform.position : Vector3.zero;
            float camMoved = Vector3.Distance(camPos, _prevCamPos);
            _prevCamPos = camPos;
            float fov = _cmCam != null ? _cmCam.Lens.FieldOfView : 0f;
            float dutch = _cmCam != null ? _cmCam.Lens.Dutch : 0f;

            var frontWheel = GameObject.Find("FrontWheel_Greybox") ?? GameObject.Find("FrontWheel_Hub");
            var rearWheel = GameObject.Find("RearWheel_Greybox") ?? GameObject.Find("RearWheel_Hub");

            ReportLog.AppendLine(
                $"[Play:{label}] Speed={s.SpeedKmh:F1}km/h, Gear={s.GearIndex}, RPM={s.EngineRpm:F0}, " +
                $"Lean={s.LeanAngleDeg:F1}deg (Target={s.TargetLeanDeg:F1}), ForkSteer={s.SteerForkAngleDeg:F1}deg, " +
                $"CompF={s.FrontCompression01:F2}, CompR={s.RearCompression01:F2}, Grounded={s.IsGrounded}, Crashed={s.IsCrashed}, " +
                $"BikePosY={_bike.transform.position.y:F3}, FrontWheelRot={(frontWheel != null ? frontWheel.transform.localEulerAngles.ToString() : "N/A")}, " +
                $"RearWheelRot={(rearWheel != null ? rearWheel.transform.localEulerAngles.ToString() : "N/A")}, " +
                $"CamMoved={camMoved:F2}m, FOV={fov:F1}, Dutch={dutch:F1}");
        }

        private static void FinishInspection(string status)
        {
            SessionState.SetInt(StateKey, 0);
            ReportLog.AppendLine($"=== Status: {status} ===");
            string logPath = $"{OutDir}/visual_inspect_{_activeTag}.txt";
            File.WriteAllText(logPath, ReportLog.ToString());
            Debug.Log(ReportLog.ToString());
            if (Environment.CommandLine.Contains("-executeMethod"))
            {
                EditorApplication.Exit(0);
            }
        }

        private static void CaptureCameraView(UnityEngine.Camera cam, string filePath, int width, int height)
        {
            var rt = new RenderTexture(width, height, 24);
            var prevTarget = cam.targetTexture;
            var prevActive = RenderTexture.active;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            File.WriteAllBytes(filePath, tex.EncodeToPNG());
            cam.targetTexture = prevTarget;
            RenderTexture.active = prevActive;
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(tex);
        }

        private static void CaptureSideProfile(Vector3 bikePos, string filePath)
        {
            var go = new GameObject("TempSideInspectCam");
            var cam = go.AddComponent<UnityEngine.Camera>();
            cam.transform.position = bikePos + new Vector3(2.8f, 0.75f, 0.1f);
            cam.transform.LookAt(bikePos + new Vector3(0f, 0.55f, 0f));
            cam.fieldOfView = 42f;
            CaptureCameraView(cam, filePath, 1024, 576);
            UnityEngine.Object.DestroyImmediate(go);
        }
    }
}
