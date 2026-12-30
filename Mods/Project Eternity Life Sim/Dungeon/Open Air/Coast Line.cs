using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Where the sea of an open dungeon floor meets its sand, along one of the floor's sides: a bay between two headlands. The same floor always gets the same one. Points are in the
    // floor's units, and every other length is in meters.
    public sealed class CoastLine
    {
        const float Meter = PracticeMath.UnitsPerMeter;
        const float CellMeters = DungeonKit.CellSize / Meter;
        // How far the water is from the side of the floor, at the tip of the headlands and in the middle of the bay.
        const float HeadlandReach = 19f;
        const float BayReach = 56f;
        // The bay opens this far from the two other sides.
        const float BayStart = 6f;
        const float BayEnd = 58f;
        // People walk into the water this far from its edge. Past it, it soon gets too deep.
        public const float WadeReach = 9f;
        // How fast the sand goes down into the sea and rises out of it, and how much slower it goes on past the reach of the waves.
        const float BedSlope = 0.052f;
        const float SandSlope = 0.045f;
        const float FlatSlope = 0.011f;
        const float WaveReach = 14f;
        // How far from the water the bed falls away and is as deep as it gets, and how far the sand gives way to higher land.
        const float DropStart = 12f;
        const float DropEnd = 48f;
        const float DuneStart = 46f;
        const float DuneEnd = 96f;
        // Far from the floor, the coast has bays and headlands of its own, this deep on average.
        const float OuterBay = 42f;
        const float OuterStart = 12f;
        const float OuterEnd = 110f;
        // A hash of the coast's own.
        const int SideShift = 6007;
        const int DriftRange = 4096;

        // The side of the floor the sea is on.
        public readonly DungeonSides.Sides Side;
        readonly Vector2 Outward;
        readonly Vector2 Along;
        // The first corner of that side.
        readonly Vector2 Corner;
        readonly float SideLength;
        // Each floor has its own part of the endless waves of the shore.
        readonly float Drift;

        // Arrival is the cell people come to from the floor above, or negative on the first floor: the sea is as far from it as it can.
        public CoastLine(DungeonFloor Floor, Point Arrival)
        {
            Side = Enum.GetValues<DungeonSides.Sides>()[Floor.VisualHash(SideShift, 0) % DungeonSides.SideCount];
            if (Arrival.X >= 0)
            {
                Side = GetFarthestSide(Floor, Arrival);
            }

            Outward = DungeonSides.GetOutward(Side).ToVector2();
            Along = DungeonSides.GetAlong(Side).ToVector2();
            Vector2 Size = new Vector2(Floor.Width, Floor.Height) * DungeonKit.CellSize;
            Corner = DungeonSides.GetStart(Point.Zero, Side).ToVector2() * Size;
            SideLength = MathF.Abs(Vector2.Dot(Size, Along)) / Meter;
            Drift = Floor.VisualHash(0, SideShift) % DriftRange;
        }

        // Of a floor that is dug already.
        public static CoastLine GetCoast(DungeonFloor Floor)
        {
            Point Arrival = new Point(-1, -1);
            if (Floor.Index > 0)
            {
                Arrival = new Point(Floor.UpX, Floor.UpY);
            }

            return new CoastLine(Floor, Arrival);
        }

        static DungeonSides.Sides GetFarthestSide(DungeonFloor Floor, Point Cell)
        {
            DungeonSides.Sides FarthestSide = DungeonSides.Sides.North;
            int LongestDistance = -1;
            foreach (DungeonSides.Sides FloorSide in Enum.GetValues<DungeonSides.Sides>())
            {
                Point SideOutward = DungeonSides.GetOutward(FloorSide);
                Point SideStart = DungeonSides.GetStart(Point.Zero, FloorSide);
                Point FromSide = new Point(SideStart.X * (Floor.Width - 1) - Cell.X, SideStart.Y * (Floor.Height - 1) - Cell.Y);
                int Distance = FromSide.X * SideOutward.X + FromSide.Y * SideOutward.Y;
                if (Distance > LongestDistance)
                {
                    LongestDistance = Distance;
                    FarthestSide = FloorSide;
                }
            }

            return FarthestSide;
        }

        // How far from the edge of the water a point is, about: over 0 on the sand and under 0 in the sea.
        public float GetInland(float X, float Y)
        {
            Vector2 FromCorner = (new Vector2(X, Y) - Corner) / Meter;
            float Place = Vector2.Dot(FromCorner, Along);
            float SideDistance = MathF.Min(Place, SideLength - Place);
            float Reach = MathHelper.Lerp(HeadlandReach, BayReach, MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp((SideDistance - BayStart) / (BayEnd - BayStart), 0f, 1f)));
            Reach += LandNoise.Get(Place / 46f, Drift) * 6f + LandNoise.Get(Place / 15f, Drift + 0.5f) * 1.6f;
            Reach += LandNoise.Get(Place / 150f, Drift + 0.25f) * OuterBay * MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp((-SideDistance - OuterStart) / (OuterEnd - OuterStart), 0f, 1f));
            return -Vector2.Dot(FromCorner, Outward) - Reach;
        }

        public float GetInland(Point Cell)
        {
            Vector2 Middle = DungeonKit.GetCenter(Cell);
            return GetInland(Middle.X, Middle.Y);
        }

        // Whether the water over the cell is too deep to walk in.
        public bool IsSea(Point Cell)
        {
            return GetInland(Cell) < -WadeReach;
        }

        // How much of the rock of the edges stands at a point. On the floor, its cells say where it does. Past it, the rock goes on along the coast and ends at the sea.
        public float GetBankShare(float X, float Y)
        {
            Vector2 FromCorner = (new Vector2(X, Y) - Corner) / Meter;
            float Place = Vector2.Dot(FromCorner, Along);
            float Depth = -Vector2.Dot(FromCorner, Outward);
            if (Place >= 0f && Place <= SideLength && Depth >= 0f)
            {
                return 1f;
            }

            return MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp((GetInland(X, Y) + WadeReach + CellMeters * 0.5f) / CellMeters, 0f, 1f));
        }

        // How high the ground lies over the bottom of the world's sea at this distance from the water, before its dunes, when the land behind the beach is this high.
        public static float GetGround(float Inland, float LandLevel, float SeaBed)
        {
            const float SeaLevel = Ocean.Level / Meter;
            if (Inland < 0f)
            {
                float Fall = MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp((-Inland - DropStart) / (DropEnd - DropStart), 0f, 1f));
                return MathHelper.Lerp(SeaLevel + MathF.Max(Inland, -DropStart) * BedSlope, SeaBed, Fall);
            }

            float Rise = MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp((Inland - DuneStart) / (DuneEnd - DuneStart), 0f, 1f));
            float Sand = MathF.Min(Inland, WaveReach) * SandSlope + MathHelper.Clamp(Inland - WaveReach, 0f, DuneEnd) * FlatSlope;
            return MathHelper.Lerp(SeaLevel + Sand, LandLevel, Rise);
        }
    }
}
