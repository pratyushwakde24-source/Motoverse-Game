using System;
using MotoVerse.Contracts;
using UnityEngine;

namespace MotoVerse.World
{
    /// <summary>
    /// Pure C# greybox spatial specifications and validation helpers for Region A (City),
    /// Region C (Mountain Pass), and Region G (Racing Circuit).
    /// </summary>
    public static class BiomeGreyboxSpec
    {
        public readonly struct RoadSegment
        {
            public readonly string Name;
            public readonly Vector3 Start;
            public readonly Vector3 End;
            public readonly float Width;
            public readonly SurfaceTypeId Surface;

            public RoadSegment(string name, Vector3 start, Vector3 end, float width, SurfaceTypeId surface)
            {
                Name = name;
                Start = start;
                End = end;
                Width = width;
                Surface = surface;
            }
        }

        public readonly struct ElevationWaypoint
        {
            public readonly string Label;
            public readonly Vector3 Position;
            public readonly float RoadWidth;
            public readonly SurfaceTypeId Surface;

            public ElevationWaypoint(string label, Vector3 position, float roadWidth, SurfaceTypeId surface)
            {
                Label = label;
                Position = position;
                RoadWidth = roadWidth;
                Surface = surface;
            }
        }

        public readonly struct CircuitTurn
        {
            public readonly int TurnNumber;
            public readonly string Name;
            public readonly Vector3 ApexPosition;
            public readonly float RadiusM;
            public readonly float AngleDeg;

            public CircuitTurn(int turnNumber, string name, Vector3 apexPosition, float radiusM, float angleDeg)
            {
                TurnNumber = turnNumber;
                Name = name;
                ApexPosition = apexPosition;
                RadiusM = radiusM;
                AngleDeg = angleDeg;
            }
        }

        /// <summary>
        /// Region A (Urban Metro Grid): 4-lane arterial boulevards (13.5 m), 2-lane cross streets (7.0 m),
        /// 45-degree swept connector, and WetPuddle intersection zones.
        /// </summary>
        public static readonly RoadSegment[] CityMainBoulevard =
        {
            new RoadSegment("City_Boulevard_South", new Vector3(0f, 0f, -500f), new Vector3(0f, 0f, -125f), 13.5f, SurfaceTypeId.Asphalt),
            new RoadSegment("City_WetIntersection_South", new Vector3(0f, 0f, -125f), new Vector3(0f, 0f, -75f), 13.5f, SurfaceTypeId.WetPuddle),
            new RoadSegment("City_Boulevard_Mid", new Vector3(0f, 0f, -75f), new Vector3(0f, 0f, 250f), 13.5f, SurfaceTypeId.Asphalt),
            new RoadSegment("City_WetIntersection_Skybridge", new Vector3(0f, 0f, 250f), new Vector3(0f, 0f, 300f), 13.5f, SurfaceTypeId.WetPuddle),
            new RoadSegment("City_Boulevard_North", new Vector3(0f, 0f, 300f), new Vector3(0f, 0f, 750f), 13.5f, SurfaceTypeId.Asphalt),
            new RoadSegment("City_CrossStreet_West", new Vector3(-500f, 0f, 0f), new Vector3(0f, 0f, 0f), 7.0f, SurfaceTypeId.Asphalt),
            new RoadSegment("City_CrossStreet_East", new Vector3(0f, 0f, 0f), new Vector3(500f, 0f, 0f), 7.0f, SurfaceTypeId.Asphalt),
            new RoadSegment("City_Swept45_Connector", new Vector3(0f, 0f, 250f), new Vector3(350f, 0f, 600f), 13.5f, SurfaceTypeId.Asphalt),
            new RoadSegment("City_Waterfront_2Lane", new Vector3(-250f, 0f, -500f), new Vector3(250f, 0f, -500f), 7.0f, SurfaceTypeId.Asphalt)
        };

        /// <summary>
        /// Region C (Alpine Switchback Pass): Sea level (0 m) to 1,850 m summit across an 18 km alpine climb
        /// (+ coastal approach), strictly <= 10% grade on every segment.
        /// </summary>
        public static readonly ElevationWaypoint[] MountainPass =
        {
            new ElevationWaypoint("WP00_SeaLevel_Gate", new Vector3(0f, 0f, 0f), 7.0f, SurfaceTypeId.Asphalt),
            new ElevationWaypoint("WP01_Coastal_Foothill", new Vector3(0f, 50f, 1200f), 7.0f, SurfaceTypeId.Asphalt),
            new ElevationWaypoint("WP02_Switchback_01", new Vector3(400f, 220f, 2900f), 7.0f, SurfaceTypeId.Asphalt),
            new ElevationWaypoint("WP03_Switchback_02", new Vector3(1200f, 400f, 4600f), 7.0f, SurfaceTypeId.Asphalt),
            new ElevationWaypoint("WP04_Granite_Tunnel_Portal", new Vector3(1600f, 580f, 6500f), 7.0f, SurfaceTypeId.ConcreteTunnel),
            new ElevationWaypoint("WP05_Gorge_Arch_Bridge", new Vector3(1000f, 760f, 8400f), 7.0f, SurfaceTypeId.Asphalt),
            new ElevationWaypoint("WP06_Switchback_03", new Vector3(1400f, 940f, 10300f), 7.0f, SurfaceTypeId.Asphalt),
            new ElevationWaypoint("WP07_Watchtower_Overlook", new Vector3(2200f, 1130f, 12100f), 7.0f, SurfaceTypeId.GravelShoulder),
            new ElevationWaypoint("WP08_Switchback_04", new Vector3(1800f, 1320f, 14000f), 7.0f, SurfaceTypeId.Asphalt),
            new ElevationWaypoint("WP09_Avalanche_Tunnel", new Vector3(2400f, 1500f, 15900f), 7.0f, SurfaceTypeId.ConcreteTunnel),
            new ElevationWaypoint("WP10_Ridge_Approach", new Vector3(3000f, 1680f, 17700f), 7.0f, SurfaceTypeId.Asphalt),
            new ElevationWaypoint("WP11_Alpine_Summit_1850m", new Vector3(3400f, 1850f, 19500f), 7.0f, SurfaceTypeId.Asphalt)
        };

        /// <summary>
        /// Region G (Moto-Verse International Circuit): 12 named turns with FIA-compliant apex radii.
        /// </summary>
        public static readonly CircuitTurn[] CircuitTurns =
        {
            new CircuitTurn(1, "T1_GantryHairpin", new Vector3(0f, 0f, 900f), 35f, 160f),
            new CircuitTurn(2, "T2_GarageSweeper", new Vector3(320f, 0f, 620f), 65f, 75f),
            new CircuitTurn(3, "T3_MetroChicane_Left", new Vector3(520f, 0f, 580f), 42f, 65f),
            new CircuitTurn(4, "T4_MetroChicane_Right", new Vector3(620f, 0f, 650f), 42f, 65f),
            new CircuitTurn(5, "T5_SunsetCurve", new Vector3(720f, 0f, 720f), 120f, 55f),
            new CircuitTurn(6, "T6_HorizonSweeper_Entry", new Vector3(1100f, 0f, 120f), 140f, 45f),
            new CircuitTurn(7, "T7_HorizonSweeper_Exit", new Vector3(1010f, 0f, -50f), 140f, 45f),
            new CircuitTurn(8, "T8_CanyonEsses_Left", new Vector3(920f, 0f, -220f), 55f, 60f),
            new CircuitTurn(9, "T9_CanyonEsses_Right", new Vector3(760f, 0f, -280f), 55f, 60f),
            new CircuitTurn(10, "T10_StadiumBend", new Vector3(600f, 0f, -340f), 80f, 50f),
            new CircuitTurn(11, "T11_PaddockHairpin", new Vector3(320f, 0f, -460f), 38f, 145f),
            new CircuitTurn(12, "T12_PitEntryCorner", new Vector3(100f, 0f, -380f), 90f, 80f)
        };

        /// <summary>
        /// Region G closed-loop ~4.23 km circuit centerline segments including the 900 m Pit Straight.
        /// </summary>
        public static readonly RoadSegment[] CircuitSegments =
        {
            new RoadSegment("Seg00_PitStraight_900m", new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 900f), 16.0f, SurfaceTypeId.Asphalt),
            new RoadSegment("Seg01_T1_Hairpin", new Vector3(0f, 0f, 900f), new Vector3(110f, 0f, 860f), 14.0f, SurfaceTypeId.CircuitKerb),
            new RoadSegment("Seg02_T1_T2_Chute", new Vector3(110f, 0f, 860f), new Vector3(320f, 0f, 620f), 14.0f, SurfaceTypeId.Asphalt),
            new RoadSegment("Seg03_T2_Sweeper", new Vector3(320f, 0f, 620f), new Vector3(520f, 0f, 580f), 14.0f, SurfaceTypeId.CircuitKerb),
            new RoadSegment("Seg04_T3_T4_Chicane", new Vector3(520f, 0f, 580f), new Vector3(720f, 0f, 720f), 14.0f, SurfaceTypeId.CircuitKerb),
            new RoadSegment("Seg05_T5_FastRight", new Vector3(720f, 0f, 720f), new Vector3(1020f, 0f, 560f), 14.0f, SurfaceTypeId.Asphalt),
            new RoadSegment("Seg06_BackStraight", new Vector3(1020f, 0f, 560f), new Vector3(1100f, 0f, 120f), 14.0f, SurfaceTypeId.Asphalt),
            new RoadSegment("Seg07_T6_T7_Sweeper", new Vector3(1100f, 0f, 120f), new Vector3(920f, 0f, -220f), 14.0f, SurfaceTypeId.Asphalt),
            new RoadSegment("Seg08_T8_T9_Esses", new Vector3(920f, 0f, -220f), new Vector3(600f, 0f, -340f), 14.0f, SurfaceTypeId.CircuitKerb),
            new RoadSegment("Seg09_T10_Stadium", new Vector3(600f, 0f, -340f), new Vector3(320f, 0f, -460f), 14.0f, SurfaceTypeId.Asphalt),
            new RoadSegment("Seg10_T11_Hairpin", new Vector3(320f, 0f, -460f), new Vector3(100f, 0f, -380f), 14.0f, SurfaceTypeId.CircuitKerb),
            new RoadSegment("Seg11_T12_FinalCorner", new Vector3(100f, 0f, -380f), new Vector3(0f, 0f, 0f), 14.0f, SurfaceTypeId.Asphalt)
        };

        /// <summary>
        /// Returns the minimum turning radius across all provided circuit turns, or 0 if null/empty.
        /// </summary>
        public static float ComputeMinTurningRadius(CircuitTurn[] turns)
        {
            if (turns == null || turns.Length == 0)
            {
                return 0f;
            }

            float minRadius = float.MaxValue;
            for (int i = 0; i < turns.Length; i++)
            {
                if (turns[i].RadiusM < minRadius)
                {
                    minRadius = turns[i].RadiusM;
                }
            }

            return minRadius;
        }

        /// <summary>
        /// Validates that a sequence of road segments forms a continuous closed loop within <paramref name="toleranceM"/>.
        /// </summary>
        public static bool ValidateCircuitClosed(RoadSegment[] segs, float toleranceM)
        {
            if (segs == null || segs.Length < 3 || toleranceM < 0f)
            {
                return false;
            }

            for (int i = 0; i < segs.Length; i++)
            {
                Vector3 end = segs[i].End;
                Vector3 nextStart = segs[(i + 1) % segs.Length].Start;
                if (Vector3.Distance(end, nextStart) > toleranceM)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Validates that every consecutive waypoint segment has a vertical grade <= <paramref name="maxGradientPct"/>.
        /// </summary>
        public static bool ValidateGradients(ElevationWaypoint[] waypoints, float maxGradientPct)
        {
            if (waypoints == null || waypoints.Length < 2 || maxGradientPct < 0f)
            {
                return false;
            }

            for (int i = 0; i < waypoints.Length - 1; i++)
            {
                Vector3 a = waypoints[i].Position;
                Vector3 b = waypoints[i + 1].Position;

                float dx = b.x - a.x;
                float dz = b.z - a.z;
                float dy = b.y - a.y;

                float horizontalDist = MathF.Sqrt(dx * dx + dz * dz);
                if (horizontalDist <= 0.0001f)
                {
                    return false;
                }

                float gradientPct = MathF.Abs(dy) / horizontalDist * 100f;
                if (gradientPct > maxGradientPct)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
