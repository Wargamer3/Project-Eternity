using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The ground of a dungeon floor made of islands in the open sky: soft hills that fall a little at the rim, level where people stay and before the bridges.
    public sealed class SkyLand : FloorLand
    {
        const float Meter = PracticeMath.UnitsPerMeter;
        const float CellMeters = DungeonKit.CellSize / Meter;
        // How much higher the middle of an island is than its rim, and how far from the rim the ground stops rising, in meters.
        const float DomeHeight = 1.5f;
        const float DomeReach = 13f;
        // The ground curls down over the last of these.
        const float RimReach = 1.7f;
        const float RimDrop = 0.4f;
        // The ground is as high as the bridge this close to its ends, and has its own height again from there.
        const float LandingStart = 0.6f;
        const float LandingEnd = 5f;
        // The bare rock of the rim, in patches.
        const float RimRockReach = 1.3f;
        const float TrailStart = 0.1f;
        const float TrailEnd = 0.95f;
        const float TrailShare = 0.92f;
        const float BeatenStart = 0.35f;
        const float BeatenEnd = 0.95f;
        const float BeatenShare = 0.8f;
        // Trees and grass stand this far inside the rim at least, and the ground is drawn up to there: its rim has its own shape.
        public const float DrawnInside = 0.12f;

        public readonly IslandChain Chain;
        readonly LandShape Shape;
        readonly CellDistances Edges;
        readonly CellDistances Trails;
        // Each floor has its own part of the endless hills.
        readonly Vector2 Drift;
        readonly List<LevelGround> ListLevelGround;

        public SkyLand(DungeonFloor Floor, LandShape Shape)
        {
            this.Shape = Shape;
            Chain = IslandChain.GetChain(Floor);
            HashSet<DungeonCell> SetOpenCell = new HashSet<DungeonCell>();
            HashSet<DungeonCell> SetTrailCell = new HashSet<DungeonCell>();
            foreach (DungeonCell FloorCell in Floor.Cells)
            {
                if (!FloorCell.IsGap())
                {
                    SetOpenCell.Add(FloorCell);
                }

                if (FloorCell.Walkable() && FloorCell.Reserved)
                {
                    SetTrailCell.Add(FloorCell);
                }
            }

            Edges = new CellDistances(Floor, SetOpenCell);
            Trails = new CellDistances(Floor, SetTrailCell);
            Drift = new Vector2(Floor.VisualHash(1, 0) % 8192, Floor.VisualHash(0, 1) % 8192);
            ListLevelGround = new List<LevelGround>();
            for (int R = 0; R < Floor.Rooms.Count; R++)
            {
                Vector2 Middle = DungeonKit.GetCenter(Floor.Rooms[R].Center);
                bool IsBeaten = Floor.RoomDetails[R].Purpose != DungeonPurpose.Entrance && Floor.RoomDetails[R].Purpose != DungeonPurpose.Shrine;
                ListLevelGround.Add(new LevelGround(Floor.Rooms[R], GetNaturalGround(Middle.X, Middle.Y), IsBeaten));
            }
        }

        // How far inside the rim of its island a point is, in meters. Under 0 in the open sky.
        public float GetInside(float X, float Y)
        {
            float Inside;
            Chain.GetNearestIsland(new Vector2(X, Y) / DungeonKit.CellSize, out Inside);
            return Inside * CellMeters;
        }

        public override float GetEdge(float X, float Y)
        {
            return Edges.Get(X, Y);
        }

        public override float GetHeight(float X, float Y)
        {
            Vector2 Cell = new Vector2(X, Y) / DungeonKit.CellSize;
            float Height = GetWalkedGround(X, Y);
            foreach (SkyBridge Bridge in Chain.ListBridge)
            {
                Vector2 Nearest = Vector2.Clamp(Cell, Bridge.Cells.Location.ToVector2(), new Vector2(Bridge.Cells.Right, Bridge.Cells.Bottom));
                float Distance = Vector2.Distance(Cell, Nearest) * CellMeters;
                if (Distance < LandingEnd)
                {
                    Height = MathHelper.Lerp(GetDeckHeight(Bridge, Nearest), Height, Fade(Distance, LandingStart, LandingEnd));
                }
            }

            return Height * Meter;
        }

        // How high the bridge is at a point on it, in meters.
        public float GetDeckHeight(SkyBridge Bridge, Vector2 Cell)
        {
            Vector2 Start = Bridge.Cells.Location.ToVector2() + new Vector2(SkyBridge.Width * 0.5f);
            Vector2 End = new Vector2(Bridge.Cells.Right, Bridge.Cells.Bottom) - new Vector2(SkyBridge.Width * 0.5f);
            float Share = Bridge.GetShare(Cell);
            float StartHeight = GetWalkedGround(Start.X * DungeonKit.CellSize, Start.Y * DungeonKit.CellSize);
            float EndHeight = GetWalkedGround(End.X * DungeonKit.CellSize, End.Y * DungeonKit.CellSize);
            return MathHelper.Lerp(StartHeight, EndHeight, Share) - Bridge.GetSag(Share) * CellMeters;
        }

        // How high the ground is without the bridges, in meters.
        float GetWalkedGround(float X, float Y)
        {
            float Walked = GetNaturalGround(X, Y);
            foreach (LevelGround PlaceGround in ListLevelGround)
            {
                Walked = MathHelper.Lerp(PlaceGround.Level, Walked, PlaceGround.GetLandShare(X, Y));
            }

            return Walked;
        }

        // How high the ground is without the places people come to, in meters. In the open sky, it goes on from the nearest rim.
        float GetNaturalGround(float X, float Y)
        {
            float Inside;
            SkyIsland Island = Chain.GetNearestIsland(new Vector2(X, Y) / DungeonKit.CellSize, out Inside);
            float RimDistance = MathF.Max(0f, Inside) * CellMeters;
            Vector2 Place = new Vector2(X, Y) / Meter + Drift;
            float Roll = (GetWave(Place, 24f) * 0.75f + GetWave(Place, 9f) * 0.25f) * Shape.RollHeight * Fade(RimDistance, 0f, 5f);
            return Shape.Level + Island.Lift + Roll + Fade(RimDistance, 0f, DomeReach) * DomeHeight - (1f - Fade(RimDistance, 0f, RimReach)) * RimDrop;
        }

        public override Vector4 GetPaint(float X, float Y, float Height, float Slope)
        {
            Vector2 Place = new Vector2(X, Y) / Meter + Drift;
            float RimDistance = GetInside(X, Y);
            if (RimDistance < DrawnInside && Chain.GetBridge(new Vector2(X, Y) / DungeonKit.CellSize) != null)
            {
                // No grass grows on a bridge.
                return new Vector4(0f, 1f, 0f, 0f);
            }

            float RimRock = (1f - Fade(RimDistance + GetWave(Place, 2.3f) * 0.5f, 0f, RimRockReach)) * Fade(GetWave(Place, 5.5f), 0.05f, 0.4f);
            float Rock = MathF.Max(RimRock, Fade(Slope + GetWave(Place, 7f) * 0.08f, 0.62f, 1.05f));
            float Earth = (1f - Rock) * GetBareShare(X, Y);
            return new Vector4(1f - Rock - Earth, Earth, Rock, 0f);
        }

        public override float GetBareShare(float X, float Y)
        {
            Vector2 Place = new Vector2(X, Y) / Meter + Drift;
            float Bare = Fade(GetWave(Place, 29f) * 0.7f + GetWave(Place, 8f) * 0.3f, 0.42f, 0.8f) * 0.7f;
            float Ragged = GetWave(Place, 2.6f) * 0.3f + GetWave(Place, 0.9f) * 0.16f;
            Bare = MathF.Max(Bare, (1f - Fade(Trails.Get(X, Y) + Ragged, TrailStart, TrailEnd)) * TrailShare);
            foreach (LevelGround PlaceGround in ListLevelGround)
            {
                if (PlaceGround.IsBeaten)
                {
                    Bare = MathF.Max(Bare, (1f - Fade(PlaceGround.GetOffCenter(X, Y) + Ragged, BeatenStart, BeatenEnd)) * BeatenShare);
                }
            }

            return Bare;
        }

        // The sea is far under it.
        public override float GetInland(float X, float Y)
        {
            return float.MaxValue;
        }

        // The ground bears people up to the rim itself, and gives way to the rim's own shape just before it.
        public override HeightField.Covers GetCover(float X, float Y, float Side)
        {
            float Half = Side * 0.5f;
            float LeastInside = MathF.Min(MathF.Min(GetInside(X - Half, Y - Half), GetInside(X + Half, Y - Half)), MathF.Min(GetInside(X - Half, Y + Half), GetInside(X + Half, Y + Half)));
            if (LeastInside >= DrawnInside)
            {
                return HeightField.Covers.Soil;
            }

            if (GetInside(X, Y) >= 0f || Chain.GetBridge(new Vector2(X, Y) / DungeonKit.CellSize) != null)
            {
                return HeightField.Covers.Covered;
            }

            return HeightField.Covers.None;
        }

        // From -1 to 1, over waves about this long, in meters.
        static float GetWave(Vector2 Place, float Length)
        {
            return LandNoise.Get(Place.X / Length, Place.Y / Length);
        }

        static float Fade(float Value, float Start, float End)
        {
            return MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp((Value - Start) / (End - Start), 0f, 1f));
        }
    }
}
