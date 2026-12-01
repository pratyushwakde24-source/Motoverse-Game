using System;
using MotoVerse.Traffic;
using MotoVerse.World;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MotoVerse.Tests.EditMode
{
    public sealed class Milestone4_CitySystemsTests
    {
        [Test]
        public void CityTrafficSignalController_EvaluatePhase_CyclesThroughAllFourPhasesCleanly()
        {
            const float greenSec = 10.0f;
            const float amberSec = 2.5f;
            const float cycleSec = 2.0f * (greenSec + amberSec); // 25.0s

            Assert.AreEqual(TrafficSignalPhase.NorthSouthGreen,
                CityTrafficSignalController.EvaluatePhase(0.0f, greenSec, amberSec));
            Assert.AreEqual(TrafficSignalPhase.NorthSouthGreen,
                CityTrafficSignalController.EvaluatePhase(9.99f, greenSec, amberSec));

            Assert.AreEqual(TrafficSignalPhase.NorthSouthAmber,
                CityTrafficSignalController.EvaluatePhase(10.0f, greenSec, amberSec));
            Assert.AreEqual(TrafficSignalPhase.NorthSouthAmber,
                CityTrafficSignalController.EvaluatePhase(12.49f, greenSec, amberSec));

            Assert.AreEqual(TrafficSignalPhase.EastWestGreen,
                CityTrafficSignalController.EvaluatePhase(12.5f, greenSec, amberSec));
            Assert.AreEqual(TrafficSignalPhase.EastWestGreen,
                CityTrafficSignalController.EvaluatePhase(22.49f, greenSec, amberSec));

            Assert.AreEqual(TrafficSignalPhase.EastWestAmber,
                CityTrafficSignalController.EvaluatePhase(22.5f, greenSec, amberSec));
            Assert.AreEqual(TrafficSignalPhase.EastWestAmber,
                CityTrafficSignalController.EvaluatePhase(24.99f, greenSec, amberSec));

            // Wraps back to NorthSouthGreen on next cycle
            Assert.AreEqual(TrafficSignalPhase.NorthSouthGreen,
                CityTrafficSignalController.EvaluatePhase(cycleSec + 0.5f, greenSec, amberSec));
        }

        [Test]
        public void CityTrafficSignalController_IsRedForGroup_NeverGrantsSimultaneousGreen()
        {
            var signalGo = new GameObject("CitySignal_Test");
            try
            {
                var signal = signalGo.AddComponent<CityTrafficSignalController>();
                signal.Configure(10.0f, 2.5f, 0.0f);

                // Sample across two full cycles in 0.5s increments
                for (int step = 0; step < 100; step++)
                {
                    bool nsRed = signal.IsRedForGroup(0);
                    bool ewRed = signal.IsRedForGroup(1);

                    // Conflicting directions must never both be non-red simultaneously
                    Assert.IsTrue(nsRed || ewRed,
                        $"Simultaneous green/amber detected at step {step}, phase {signal.CurrentPhase}.");

                    signal.StepTimer(0.5f);
                }
            }
            finally
            {
                Object.DestroyImmediate(signalGo);
            }
        }

        [Test]
        public void CityTrafficVisualPool_1000Ticks_AllocatesZeroBytesOnManagedHeap()
        {
            var simGo = new GameObject("CityTrafficSim_GC_Test");
            var signalGo = new GameObject("CityTrafficSignal_GC_Test");
            var playerGo = new GameObject("CityPlayer_GC_Test");

            try
            {
                playerGo.transform.position = new Vector3(0.0f, 0.0f, -150.0f);

                var sim = simGo.AddComponent<TrafficSimulationController>();
                var signals = signalGo.AddComponent<CityTrafficSignalController>();
                signals.Configure(10.0f, 2.5f, 0.0f);

                var pool = simGo.AddComponent<CityTrafficVisualPool>();
                pool.Configure(sim, null, null, signals, playerGo.transform);
                pool.InitializeVisualPool();

                Assert.IsTrue(pool.IsInitialized);
                Assert.AreEqual(24, pool.PoolSize);

                float3 playerPos = (float3)playerGo.transform.position;

                // Warm up JIT/caches before measuring allocations
                for (int w = 0; w < 10; w++)
                {
                    signals.StepTimer(0.016f);
                    sim.StepSimulation(0.016f, playerPos);
                    pool.StepVisualsAndTrafficRules(0.016f);
                }

                long beforeBytes = GC.GetAllocatedBytesForCurrentThread();
                for (int tick = 0; tick < 1000; tick++)
                {
                    signals.StepTimer(0.016f);
                    sim.StepSimulation(0.016f, playerPos);
                    pool.StepVisualsAndTrafficRules(0.016f);
                }
                long afterBytes = GC.GetAllocatedBytesForCurrentThread();

                Assert.AreEqual(0L, afterBytes - beforeBytes,
                    $"Expected 0 B managed heap allocation across 1,000 traffic ticks, got {afterBytes - beforeBytes} B.");
            }
            finally
            {
                Object.DestroyImmediate(simGo);
                Object.DestroyImmediate(signalGo);
                Object.DestroyImmediate(playerGo);
            }
        }

        [Test]
        public void CityRouteCheckpointSystem_ProgressesLapsAndAllocatesZeroBytes()
        {
            var routeGo = new GameObject("CityRoute_Test");
            try
            {
                var route = routeGo.AddComponent<CityRouteCheckpointSystem>();
                Assert.AreEqual(5, route.CheckpointCount);
                Assert.AreEqual("StartGate", route.GetCheckpoint(0).Name);
                Assert.AreEqual("SouthWetIntersection", route.GetCheckpoint(1).Name);
                Assert.AreEqual("DowntownCross", route.GetCheckpoint(2).Name);
                Assert.AreEqual("SkybridgeGate", route.GetCheckpoint(3).Name);
                Assert.AreEqual("NorthBoulevardTurn", route.GetCheckpoint(4).Name);

                route.ResetRoute();
                Assert.AreEqual(0, route.CurrentCheckpointIndex);
                Assert.AreEqual(0, route.CompletedLaps);

                // Drive through all 5 checkpoints to complete 1 lap
                for (int cp = 0; cp < 5; cp++)
                {
                    route.EvaluatePlayerPosition(route.GetCheckpoint(cp).Position);
                }

                Assert.AreEqual(0, route.CurrentCheckpointIndex);
                Assert.AreEqual(1, route.CompletedLaps);
                Assert.Greater(route.DistanceToNextM, 100.0f);

                // Warm up & verify 0 B GC across 1,000 frames
                Vector3 testPos = new Vector3(0.0f, 0.0f, -200.0f);
                for (int w = 0; w < 10; w++)
                {
                    route.EvaluatePlayerPosition(testPos);
                }

                long beforeBytes = GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < 1000; i++)
                {
                    route.EvaluatePlayerPosition(testPos);
                }
                long afterBytes = GC.GetAllocatedBytesForCurrentThread();

                Assert.AreEqual(0L, afterBytes - beforeBytes,
                    $"Expected 0 B managed heap allocation across 1,000 route ticks, got {afterBytes - beforeBytes} B.");
            }
            finally
            {
                Object.DestroyImmediate(routeGo);
            }
        }
    }
}
