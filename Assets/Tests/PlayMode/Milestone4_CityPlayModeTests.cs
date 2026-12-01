using System.Collections;
using System.IO;
using MotoVerse.Camera;
using MotoVerse.Contracts;
using MotoVerse.Physics;
using MotoVerse.RiderIK;
using MotoVerse.Traffic;
using MotoVerse.UI;
using NUnit.Framework;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MotoVerse.Tests.PlayMode
{
    public class Milestone4_CityPlayModeTests
    {
        [UnityTest]
        public IEnumerator CityProduction_SceneLoadsWithBikeRiderHudAndTraffic()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync("City_Production", LoadSceneMode.Single);
            yield return load;
            yield return null; // Allow Start() and first Update() for traffic pool initialization

            var bike = Object.FindFirstObjectByType<MotorcyclePhysicsController>();
            var chaseRig = Object.FindFirstObjectByType<ChaseCameraRig>();
            var cmCam = Object.FindFirstObjectByType<CinemachineCamera>();
            var riderIk = Object.FindFirstObjectByType<RiderIkController>();
            var hud = Object.FindFirstObjectByType<MotoHudPresenter>();
            var trafficSim = Object.FindFirstObjectByType<TrafficSimulationController>();
            var trafficSignals = Object.FindFirstObjectByType<CityTrafficSignalController>();
            var trafficPool = Object.FindFirstObjectByType<CityTrafficVisualPool>();

            Assert.IsNotNull(bike, "MotorcyclePhysicsController must exist in City_Production.");
            Assert.IsNotNull(chaseRig, "ChaseCameraRig must exist in City_Production.");
            Assert.IsNotNull(cmCam, "CinemachineCamera must exist in City_Production.");
            Assert.IsNotNull(riderIk, "RiderIkController must exist in City_Production.");
            Assert.IsNotNull(hud, "MotoHudPresenter must exist in City_Production.");
            Assert.IsNotNull(trafficSim, "TrafficSimulationController must exist in City_Production.");
            Assert.IsNotNull(trafficSignals, "CityTrafficSignalController must exist in City_Production.");
            Assert.IsNotNull(trafficPool, "CityTrafficVisualPool must exist in City_Production.");
            Assert.Greater(trafficSim.ActiveAgentCount, 0, "City traffic pool must spawn active traffic agents.");
        }

        [UnityTest]
        public IEnumerator CityProduction_MotorcycleRidesAndSteersOnBoulevardWithoutFallingThrough()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync("City_Production", LoadSceneMode.Single);
            yield return load;
            yield return null; // Allow Start() and first Update() for traffic pool initialization

            var bike = Object.FindFirstObjectByType<MotorcyclePhysicsController>();
            var trafficSim = Object.FindFirstObjectByType<TrafficSimulationController>();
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

            Vector3 startPos = bike.transform.position;
            float agent0StartDist = trafficSim != null ? trafficSim.GetAgentState(0).SplineDistanceM : 0f;

            // Accelerate along Main Boulevard for 2.0 s (240 ticks at 120 Hz)
            for (int i = 0; i < 240; i++)
            {
                bike.SetControlFrame(new BikeControlFrame(0f, 0.85f, 0f, 0f, 0f, false, false, false, false));
                yield return waitFixed;
                if (i % 4 == 0) yield return null;
            }

            BikeTelemetrySnapshot afterAccel = bike.Current;
            Assert.IsTrue(afterAccel.IsGrounded, "Motorcycle must stay grounded on City_Production road.");
            Assert.Greater(bike.transform.position.y, -0.05f, "Motorcycle must not fall through city road.");
            Assert.Greater(afterAccel.SpeedMs, 10f, "Motorcycle must accelerate cleanly on Main Boulevard.");
            Assert.Greater(bike.transform.position.z, startPos.z + 10f, "Motorcycle must advance North along Main Boulevard.");

            // Slight lane-change steer and capture genuine riding screenshot
            for (int i = 0; i < 60; i++)
            {
                bike.SetControlFrame(new BikeControlFrame(-0.35f, 0.65f, 0f, 0f, 0f, false, false, false, false));
                yield return waitFixed;
                if (i % 2 == 0) yield return null;
            }
            yield return null;

            string dir = "docs/evidence/milestone-4";
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            CaptureCameraPng(mainCam, $"{dir}/05_motorcycle_riding_city.png", 1280, 720);

            if (trafficSim != null)
            {
                float agent0EndDist = trafficSim.GetAgentState(0).SplineDistanceM;
                Assert.AreNotEqual(agent0StartDist, agent0EndDist, "Traffic agent must advance along lane spline.");
            }
        }

        [TearDown]
        public void TearDown()
        {
            System.GC.Collect();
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
            File.WriteAllBytes(path, tex.EncodeToPNG());
            cam.targetTexture = prevT;
            RenderTexture.active = prevA;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
        }
    }
}
