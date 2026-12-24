using System;
using System.Text.Json.Nodes;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// The ribbon of light that something leaves behind it: it drops points on its way, that rise slowly, and the ribbon follows them from the newest one to the oldest.
    /// </summary>
    public sealed class StageVfxTrail
    {
        // Between the middles of two parts, the ribbon turns in that many steps.
        private const int TurnSteps = 8;
        // That many points are dropped first, one at each frame.
        private const int FirstPoints = 3;

        // Where the one who leaves the ribbon is in the scene at each frame of the effect.
        private readonly StageVfxCurve Path;
        // How much each point rises in a frame; after the last one, the first one again.
        private readonly float[] ArrayRise;
        // The number of frames between two points.
        private readonly int Interval;
        private readonly float MostLength;

        private readonly Vector3[] ArrayPoint;
        // The ribbon as short straight parts, and how far each one is from the start.
        private readonly Vector3[] ArraySpot;
        private readonly float[] ArrayDistance;
        private int SpotCount;
        private int CurrentSpot;

        public StageVfxTrail(JsonNode Settings)
        {
            Path = StageVfxCurve.Read(Settings, "Path", 3);
            ArrayRise = StageVfxCurve.ReadNumbers(Settings["Rises"]);
            Interval = Settings["Interval"].GetValue<int>();
            MostLength = Settings["Length"].GetValue<float>();
            ArrayPoint = new Vector3[Settings["Most"].GetValue<int>()];
            ArraySpot = new Vector3[ArrayPoint.Length * TurnSteps + 2];
            ArrayDistance = new float[ArraySpot.Length];
        }

        /// <summary>
        /// Finds the ribbon of a frame. False when it has no length yet.
        /// </summary>
        public bool Read(float Time)
        {
            int PointCount = ReadPoints(Time);
            SpotCount = 0;
            CurrentSpot = 0;
            AddSpot(ArrayPoint[0]);
            if (PointCount < 2)
            {
                return false;
            }

            AddSpot((ArrayPoint[0] + ArrayPoint[1]) / 2);
            for (int P = 1; P < PointCount - 1; P++)
            {
                AddTurn((ArrayPoint[P - 1] + ArrayPoint[P]) / 2, ArrayPoint[P], (ArrayPoint[P] + ArrayPoint[P + 1]) / 2);
            }

            return ArrayDistance[SpotCount - 1] > 0;
        }

        // From the newest point, which is still with the one who drops them, to the oldest one.
        private int ReadPoints(float Time)
        {
            int Newest = GetLastPoint(Time);
            int PointCount = Math.Min(Newest + 1, ArrayPoint.Length);
            ArrayPoint[0] = Path.GetVector(Time);
            for (int P = 1; P < PointCount; P++)
            {
                int Point = Newest - P;
                float LeftTime = GetDropTime(Point + 1) - 1;
                ArrayPoint[P] = Path.GetVector(LeftTime) + new Vector3(0, ArrayRise[Point % ArrayRise.Length] * (Time - LeftTime), 0);
            }

            return PointCount;
        }

        private int GetLastPoint(float Time)
        {
            if (Time < FirstPoints)
            {
                return (int)Time;
            }

            return FirstPoints - 1 + (int)(Time - FirstPoints + 1) / Interval;
        }

        private float GetDropTime(int Point)
        {
            if (Point < FirstPoints)
            {
                return Point;
            }

            return FirstPoints - 1 + (Point - FirstPoints + 1) * Interval;
        }

        private void AddTurn(Vector3 First, Vector3 Corner, Vector3 Last)
        {
            for (int S = 1; S <= TurnSteps; S++)
            {
                float Share = S / (float)TurnSteps;
                AddSpot(Vector3.Lerp(Vector3.Lerp(First, Corner, Share), Vector3.Lerp(Corner, Last, Share), Share));
            }
        }

        private void AddSpot(Vector3 Spot)
        {
            ArraySpot[SpotCount] = Spot;
            ArrayDistance[SpotCount] = 0;
            if (SpotCount > 0)
            {
                ArrayDistance[SpotCount] = ArrayDistance[SpotCount - 1] + Vector3.Distance(ArraySpot[SpotCount - 1], Spot);
            }

            SpotCount++;
        }

        /// <summary>
        /// Bends something flat along the ribbon: X goes from its start to its end, from 0 to 1, and Y is how far it is from the middle, facing the camera.
        /// </summary>
        public Vector3 Bend(Vector3 FlatPlace, Vector3 CameraPosition)
        {
            float Distance = FlatPlace.X * Math.Min(ArrayDistance[SpotCount - 1], MostLength);
            // The places are asked from the start to the end.
            if (ArrayDistance[CurrentSpot] > Distance)
            {
                CurrentSpot = 0;
            }

            while (CurrentSpot < SpotCount - 2 && ArrayDistance[CurrentSpot + 1] < Distance)
            {
                CurrentSpot++;
            }

            Vector3 Way = ArraySpot[CurrentSpot + 1] - ArraySpot[CurrentSpot];
            float PartLength = ArrayDistance[CurrentSpot + 1] - ArrayDistance[CurrentSpot];
            Vector3 Place = ArraySpot[CurrentSpot];
            if (PartLength > 0)
            {
                Place += Way * ((Distance - ArrayDistance[CurrentSpot]) / PartLength);
            }

            Vector3 Across = Vector3.Cross(Way, CameraPosition - Place);
            return Place + Across / Math.Max(Across.Length(), 0.000001f) * FlatPlace.Y;
        }
    }
}
