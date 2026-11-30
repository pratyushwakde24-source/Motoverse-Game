using System;
using System.Collections;
using MotoVerse.Camera;
using MotoVerse.Contracts;
using MotoVerse.Physics;
using MotoVerse.RiderIK;
using MotoVerse.UI;
using NUnit.Framework;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MotoVerse.Tests.PlayMode
{
    public class MotorcyclePlayModeTests
    {
        [Test]
        public void FixedTimestep_IsConfiguredTo120Hz()
        {
            Assert.AreEqual(1f / 120f, Time.fixedDeltaTime, 0.0001f);
        }

        [UnityTest]
        public IEnumerator TestTrackGreybox_SceneLoadsWithBikeAndCinemachineCamera()
        {
            // Act
            AsyncOperation load = SceneManager.LoadSceneAsync("TestTrack_Greybox", LoadSceneMode.Single);
            yield return load;

            var bike = UnityEngine.Object.FindFirstObjectByType<MotorcyclePhysicsController>();
            var chaseRig = UnityEngine.Object.FindFirstObjectByType<ChaseCameraRig>();
            var cmCam = UnityEngine.Object.FindFirstObjectByType<CinemachineCamera>();
            var riderIk = UnityEngine.Object.FindFirstObjectByType<RiderIkController>();
            var hudPresenter = UnityEngine.Object.FindFirstObjectByType<MotoHudPresenter>();

            // Assert
            Assert.IsNotNull(bike, "HeroBike_Greybox MotorcyclePhysicsController must exist in TestTrack_Greybox.");
            Assert.IsNotNull(chaseRig, "ChaseCameraRig must exist in TestTrack_Greybox.");
            Assert.IsNotNull(cmCam, "CinemachineCamera must exist in TestTrack_Greybox.");
            Assert.IsNotNull(riderIk, "RiderIkController must exist in TestTrack_Greybox.");
            Assert.IsNotNull(hudPresenter, "MotoHudPresenter must exist in TestTrack_Greybox.");

            hudPresenter.ToggleDebugPanel();
            Assert.IsTrue(hudPresenter.IsDebugPanelVisible, "ToggleDebugPanel must show debug telemetry drawer.");
        }

        [UnityTest]
        public IEnumerator Motorcycle_FullThrottleAndSteer_AcceleratesAndLeansWithoutNaN()
        {
            // Arrange
            AsyncOperation load = SceneManager.LoadSceneAsync("TestTrack_Greybox", LoadSceneMode.Single);
            yield return load;

            var bike = UnityEngine.Object.FindFirstObjectByType<MotorcyclePhysicsController>();
            Assert.IsNotNull(bike);

            // Detach live input polling so test controls BikeControlFrame deterministically
            bike.SetInputService(null);
            bike.SetAssistPreset(AssistPreset.Standard);

            var waitFixed = new WaitForFixedUpdate();
            // Settle onto road
            for (int i = 0; i < 24; i++)
            {
                bike.SetControlFrame(BikeControlFrame.Zero);
                yield return waitFixed;
            }

            // Act: Full throttle for 1.5 s (180 fixed steps at 120 Hz)
            for (int i = 0; i < 180; i++)
            {
                bike.SetControlFrame(new BikeControlFrame(0f, 1.0f, 0f, 0f, 0f, false, false, false, false));
                yield return waitFixed;
            }

            BikeTelemetrySnapshot afterAccel = bike.Current;
            Assert.IsFalse(float.IsNaN(afterAccel.SpeedMs), "SpeedMs must not be NaN.");
            Assert.Greater(afterAccel.SpeedMs, 8.0f,
                $"Motorcycle must accelerate cleanly under full throttle. Grounded={afterAccel.IsGrounded}, FzF={afterAccel.FrontNormalForceN:F1}, FzR={afterAccel.RearNormalForceN:F1}, RPM={afterAccel.EngineRpm:F0}, Gear={afterAccel.GearIndex}, SlipR={afterAccel.SlipRatioRear:F3}, PosY={bike.transform.position.y:F3}");
            Assert.IsFalse(afterAccel.IsCrashed, "Motorcycle must not crash during straight acceleration.");

            // Act: Right steer at speed for 0.75 s (90 fixed steps)
            using var gcRecorder = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Memory, "GC Allocated In Frame");
            for (int i = 0; i < 90; i++)
            {
                bike.SetControlFrame(new BikeControlFrame(0.6f, 0.7f, 0f, 0f, 0f, false, false, false, false));
                yield return waitFixed;
            }
            long lastFrameGc = gcRecorder.LastValue;

            BikeTelemetrySnapshot afterSteer = bike.Current;
            Assert.IsFalse(float.IsNaN(afterSteer.LeanAngleDeg), "LeanAngleDeg must not be NaN.");
            Assert.Greater(afterSteer.LeanAngleDeg, 5.0f, "Right steer input at speed must induce positive right lean.");
            Assert.IsFalse(afterSteer.IsCrashed, "Controlled turn must remain stable without crashing.");
            Assert.LessOrEqual(lastFrameGc, 4096, $"Per-frame GC allocation should stay minimal (observed {lastFrameGc} B).");
        }

        [UnityTest]
        public IEnumerator VisualInspection_ManeuversAndCameraFollow_LogsAndCaptures()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync("TestTrack_Greybox", LoadSceneMode.Single);
            yield return load;

            var bike = UnityEngine.Object.FindFirstObjectByType<MotorcyclePhysicsController>();
            var cmCam = UnityEngine.Object.FindFirstObjectByType<CinemachineCamera>();
            var mainCam = UnityEngine.Camera.main;
            Assert.IsNotNull(bike);
            Assert.IsNotNull(mainCam);

            bike.SetInputService(null);
            bike.SetAssistPreset(AssistPreset.Standard);

            var waitFixed = new WaitForFixedUpdate();
            for (int i = 0; i < 24; i++)
            {
                bike.SetControlFrame(BikeControlFrame.Zero);
                yield return waitFixed;
            }

            Vector3 camStart = mainCam.transform.position;
            // 1. Acceleration (1.5 s = 180 ticks)
            for (int i = 0; i < 180; i++)
            {
                bike.SetControlFrame(new BikeControlFrame(0f, 1.0f, 0f, 0f, 0f, false, false, false, false));
                yield return waitFixed;
            }
            yield return null;
            var sAccel = bike.Current;
            float camMovedAccel = Vector3.Distance(mainCam.transform.position, camStart);

            Time.captureFramerate = 60;
            try
            {
                // 2. Right Countersteer & Lean across fixed + render frames at deterministic 60 FPS
                for (int i = 0; i < 120; i++)
                {
                    bike.SetControlFrame(new BikeControlFrame(0.8f, 0.7f, 0f, 0f, 0f, false, false, false, false));
                    yield return waitFixed;
                    if (i % 2 == 0) yield return null;
                }
                // Step 15 render frames so LateUpdate + CinemachineBrain flush after the final fixed step
                for (int f = 0; f < 15; f++)
                {
                    bike.SetControlFrame(new BikeControlFrame(0.8f, 0.7f, 0f, 0f, 0f, false, false, false, false));
                    yield return null;
                }
                var sTurn = bike.Current;
                float turnDutch = cmCam != null ? cmCam.Lens.Dutch : 0f;
                float turnFov = cmCam != null ? cmCam.Lens.FieldOfView : 0f;
                float turnBikeY = bike.transform.position.y;
                CaptureCameraPng(mainCam, "E:/Unity/Temp/inspect_after_play_turn.png", 1280, 720);
                CaptureSidePng(bike.transform.position, "E:/Unity/Temp/inspect_after_play_side.png");

                // 3. Lean Recovery
                for (int i = 0; i < 120; i++)
                {
                    bike.SetControlFrame(new BikeControlFrame(0f, 0.4f, 0f, 0f, 0f, false, false, false, false));
                    yield return waitFixed;
                    if (i % 2 == 0) yield return null;
                }
                for (int f = 0; f < 10; f++) yield return null;
                var sRecover = bike.Current;

                // 4. Braking
                for (int i = 0; i < 120; i++)
                {
                    bike.SetControlFrame(new BikeControlFrame(0f, 0f, 0.85f, 0.4f, 0f, false, false, false, false));
                    yield return waitFixed;
                    if (i % 2 == 0) yield return null;
                }
                yield return null;
                var sBrake = bike.Current;

                var hud = UnityEngine.Object.FindFirstObjectByType<MotoHudPresenter>();
                string hudSpeedText = hud != null ? hud.DisplayedSpeedText : "";
                string hudGearText = hud != null ? hud.DisplayedGearText : "";

                var frontWheel = GameObject.Find("FrontWheel_Greybox") ?? GameObject.Find("FrontWheel_Hub");
                var rearWheel = GameObject.Find("RearWheel_Greybox") ?? GameObject.Find("RearWheel_Hub");

                string summary =
                    $"[Accel] Speed={sAccel.SpeedKmh:F1}km/h, Gear={sAccel.GearIndex}, RPM={sAccel.EngineRpm:F0}, CamMoved={camMovedAccel:F2}m\n" +
                    $"[Turn] Speed={sTurn.SpeedKmh:F1}km/h, Lean={sTurn.LeanAngleDeg:F1}deg, ForkSteer={sTurn.SteerForkAngleDeg:F1}deg, Dutch={turnDutch:F2}deg, FOV={turnFov:F2}, BikePosY={turnBikeY:F3}, FrontWheelEuler={(frontWheel != null ? frontWheel.transform.localEulerAngles.ToString() : "N/A")}, RearWheelEuler={(rearWheel != null ? rearWheel.transform.localEulerAngles.ToString() : "N/A")}, MainCamEuler={mainCam.transform.eulerAngles}\n" +
                    $"[Recover] Speed={sRecover.SpeedKmh:F1}km/h, Lean={sRecover.LeanAngleDeg:F1}deg\n" +
                    $"[Brake] Speed={sBrake.SpeedKmh:F1}km/h, CompF={sBrake.FrontCompression01:F2}, CompR={sBrake.RearCompression01:F2}, ABS={sBrake.AbsActive}, HudSpeed={hudSpeedText}, HudGear={hudGearText}";
                System.IO.File.WriteAllText("E:/Unity/Temp/play_maneuver_telemetry.txt", summary);
                Debug.Log(summary);

                if (hud != null) hud.ToggleDebugPanel();
                yield return null;
                CaptureCameraPng(mainCam, "E:/Unity/Temp/inspect_after_play_hud.png", 1280, 720);

                Assert.Greater(sAccel.SpeedKmh, 30f);
                Assert.Greater(sTurn.LeanAngleDeg, 10f);
                Assert.Greater(Mathf.Abs(turnDutch), 1.0f, "Cinemachine Lens.Dutch must tilt smoothly with lean.");
                Assert.LessOrEqual(Mathf.Abs(turnDutch), 15.0f, "Cinemachine Lens.Dutch must stay clamped <= 15 deg.");
                Assert.Greater(turnBikeY, -0.045f, "Bike chassis/wheels must not sink below road surface.");
                Assert.Less(Mathf.Abs(sRecover.LeanAngleDeg), Mathf.Abs(sTurn.LeanAngleDeg));
                Assert.Less(sBrake.SpeedKmh, sRecover.SpeedKmh);
                Assert.IsFalse(string.IsNullOrEmpty(hudSpeedText), "UI Toolkit HUD speed-value label must populate.");
                Assert.AreEqual("1", hudGearText, "UI Toolkit HUD gear-value label must show Gear 1.");
            }
            finally
            {
                Time.captureFramerate = 0;
            }
        }

        private static void CaptureCameraPng(UnityEngine.Camera cam, string path, int w, int h)
        {
            var rt = new RenderTexture(w, h, 24);
            var prevT = cam.targetTexture;
            var prevA = RenderTexture.active;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            cam.targetTexture = prevT;
            RenderTexture.active = prevA;
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(tex);
        }

        private static void CaptureSidePng(Vector3 bikePos, string path)
        {
            var go = new GameObject("TempSideCam");
            var cam = go.AddComponent<UnityEngine.Camera>();
            cam.transform.position = bikePos + new Vector3(2.8f, 0.75f, 0.1f);
            cam.transform.LookAt(bikePos + new Vector3(0f, 0.55f, 0f));
            cam.fieldOfView = 42f;
            CaptureCameraPng(cam, path, 1024, 576);
            UnityEngine.Object.DestroyImmediate(go);
        }
    }
}
