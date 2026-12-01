using MotoVerse.World;
using NUnit.Framework;
using UnityEngine;

namespace MotoVerse.Tests.EditMode
{
    public class AgentD_EnvironmentLayoutTests
    {
        [Test]
        public void Circuit_MinTurningRadius_ExceedsMinimum()
        {
            float minRadius = BiomeGreyboxSpec.ComputeMinTurningRadius(BiomeGreyboxSpec.CircuitTurns);
            Assert.GreaterOrEqual(minRadius, 35f, "Circuit minimum turning radius must be >= 35 m.");
        }

        [Test]
        public void Circuit_IsClosed_WithinTolerance()
        {
            bool isClosed = BiomeGreyboxSpec.ValidateCircuitClosed(BiomeGreyboxSpec.CircuitSegments, 1.0f);
            Assert.IsTrue(isClosed, "CircuitSegments must form a closed loop within 1.0 m tolerance.");
        }

        [Test]
        public void Mountain_MaxGradient_IsWithinSpec()
        {
            bool validGradients = BiomeGreyboxSpec.ValidateGradients(BiomeGreyboxSpec.MountainPass, 10f);
            Assert.IsTrue(validGradients, "MountainPass segment grades must not exceed 10%.");
        }

        [Test]
        public void City_LaneWidths_AreValid()
        {
            Assert.IsNotEmpty(BiomeGreyboxSpec.CityMainBoulevard);
            foreach (BiomeGreyboxSpec.RoadSegment seg in BiomeGreyboxSpec.CityMainBoulevard)
            {
                Assert.GreaterOrEqual(seg.Width, 7f, $"Segment '{seg.Name}' width ({seg.Width} m) must be >= 7 m.");
            }
        }

        [Test]
        public void AllBiomeSpecs_HaveNonNaNPositions()
        {
            foreach (BiomeGreyboxSpec.RoadSegment seg in BiomeGreyboxSpec.CityMainBoulevard)
            {
                AssertVectorFinite(seg.Start, $"CityMainBoulevard.{seg.Name}.Start");
                AssertVectorFinite(seg.End, $"CityMainBoulevard.{seg.Name}.End");
            }

            foreach (BiomeGreyboxSpec.ElevationWaypoint wp in BiomeGreyboxSpec.MountainPass)
            {
                AssertVectorFinite(wp.Position, $"MountainPass.{wp.Label}.Position");
            }

            foreach (BiomeGreyboxSpec.CircuitTurn turn in BiomeGreyboxSpec.CircuitTurns)
            {
                AssertVectorFinite(turn.ApexPosition, $"CircuitTurns.{turn.Name}.ApexPosition");
            }

            foreach (BiomeGreyboxSpec.RoadSegment seg in BiomeGreyboxSpec.CircuitSegments)
            {
                AssertVectorFinite(seg.Start, $"CircuitSegments.{seg.Name}.Start");
                AssertVectorFinite(seg.End, $"CircuitSegments.{seg.Name}.End");
            }
        }

        private static void AssertVectorFinite(Vector3 v, string label)
        {
            Assert.IsFalse(float.IsNaN(v.x) || float.IsInfinity(v.x), $"{label}.x is invalid.");
            Assert.IsFalse(float.IsNaN(v.y) || float.IsInfinity(v.y), $"{label}.y is invalid.");
            Assert.IsFalse(float.IsNaN(v.z) || float.IsInfinity(v.z), $"{label}.z is invalid.");
        }
    }
}
