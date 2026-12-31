using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The ground of a dungeon floor under the open sky, and of the land around it: an island. It rolls gently where people walk, and is level and beaten bare where they stay. Banks too
    // steep to climb close it, and past them hills and mountains go on until the sea, which may come to one side of the floor itself. Points are in the floor's units.
    public sealed class OpenLand : FloorLand
    {
        const float Meter = PracticeMath.UnitsPerMeter;
        // Where the banks begin and where they reach their height, past the ground people walk on.
        const float BankStart = 0.9f;
        const float BankEnd = 2.3f;
        // Lower, someone could jump over the part of it that is too steep to stand on.
        const float LowestBank = 3.5f;
        // Past the banks the ground still climbs a little, so that a rock standing by itself is no table.
        const float CrownEnd = 7f;
        const float CrownHeight = 1.4f;
        // The rock of the banks goes on over the level ground this far on both sides, where the edge of the grass shows less.
        const float RockFringe = 0.6f;
        // Nobody walks further than this from the floor's own cells, in meters.
        const float WalkedReach = 6f;
        // How wide a trail is on each side of the cells people follow, and how bare it is.
        const float TrailStart = 0.1f;
        const float TrailEnd = 0.95f;
        const float TrailShare = 0.92f;
        const float BeatenStart = 0.35f;
        const float BeatenEnd = 0.95f;
        const float BeatenShare = 0.8f;
        // The land goes under the sea this far from its sides.
        const float ShoreStart = 25f;
        const float ShoreEnd = 140f;
        const float SeaBed = -7f;
        // The mountains rise from here to there, past the ground people walk on.
        const float RangeStart = 30f;
        const float RangeEnd = 200f;
        const float SnowStart = 74f;
        const float SnowEnd = 96f;
        // On a coast, the hills get as high as they are this far from the water, and the dunes rise from here to there.
        const float CoastHills = 70f;
        const float DuneStart = 9f;
        const float DuneEnd = 46f;
        const float DuneHeight = 0.3f;
        // Near the water, nothing grows on the rock this far from its foot.
        const float BareRockReach = 5f;

        readonly LandShape Shape;
        // Null when the sea is far from the floor.
        readonly CoastLine Coast;
        readonly CellDistances Edges;
        readonly CellDistances Trails;
        // Two corners of the land.
        readonly Vector2 LandStart;
        readonly Vector2 LandEnd;
        // Each floor has its own part of the endless hills.
        readonly Vector2 Drift;
        readonly List<LevelGround> ListLevelGround;

        public OpenLand(DungeonFloor Floor, LandShape Shape, Vector2 LandStart, Vector2 LandEnd)
        {
            this.Shape = Shape;
            this.LandStart = LandStart;
            this.LandEnd = LandEnd;
            if (Shape.HasCoast)
            {
                Coast = CoastLine.GetCoast(Floor);
            }

            HashSet<DungeonCell> SetOpenCell = new HashSet<DungeonCell>();
            HashSet<DungeonCell> SetTrailCell = new HashSet<DungeonCell>();
            foreach (DungeonCell FloorCell in Floor.Cells)
            {
                if (!Floor.IsRock(FloorCell.X, FloorCell.Y))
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
                if (Shipwreck.FindIn(Floor, R) == null)
                {
                    ListLevelGround.Add(new LevelGround(Floor.Rooms[R], GetNaturalGround(Middle.X, Middle.Y, Middle / Meter + Drift), IsBeaten));
                }
            }
        }

        // How far past the ground people walk on the point lies, in meters.
        public override float GetEdge(float X, float Y)
        {
            return Edges.Get(X, Y);
        }

        // How far from the edge of the water a point is, in meters: under 0 in the sea. Only for a land with a coast.
        public override float GetInland(float X, float Y)
        {
            return Coast.GetInland(X, Y);
        }

        public override float GetHeight(float X, float Y)
        {
            Vector2 Place = new Vector2(X, Y) / Meter + Drift;
            float Edge = GetBankEdge(X, Y, Place);
            float Height = GetNaturalGround(X, Y, Place);
            if (Edge < WalkedReach)
            {
                Height = GetWalkedGround(X, Y, Height);
            }

            float BankShare = Fade(Edge, BankStart, BankEnd) * GetBankShare(X, Y);
            if (Coast != null)
            {
                // The rock of the sea stands on its own foot, however deep the water is.
                Height = MathF.Max(Height, MathHelper.Lerp(Height, Ocean.Level / Meter, BankShare));
            }

            Height += BankShare * MathF.Max(LowestBank, Shape.BankHeight * (1f + GetWave(Place, 34f) * 0.4f + GetWave(Place, 11f) * 0.12f + GetWave(Place, 4.3f) * 0.08f));
            float HillShare = GetHillShare(X, Y);
            Height += Fade(Edge, BankEnd, CrownEnd) * GetBankShare(X, Y) * CrownHeight;
            Height += Fade(Edge, 5f, 75f) * HillShare * Shape.HillHeight * (0.9f + GetWave(Place, 95f) * 0.7f + GetWave(Place, 31f) * 0.22f);
            float RangeShare = Fade(Edge, RangeStart, RangeEnd) * HillShare * (0.22f + 0.78f * Fade(GetWave(Place, 410f), -0.4f, 0.4f));
            if (RangeShare > 0f)
            {
                Height += RangeShare * Shape.RangeHeight * GetRidges(Place);
            }

            float Shore = Fade(GetSeaDistance(X, Y) + GetWave(Place, 260f) * 38f + GetWave(Place, 88f) * 14f + GetWave(Place, 31f) * 5f, ShoreStart, ShoreEnd);
            return MathHelper.Lerp(SeaBed, Height, Shore) * Meter;
        }

        // Grass, bare earth, rock and snow, for a point this high on a slope this steep.
        public override Vector4 GetPaint(float X, float Y, float Height, float Slope)
        {
            Vector2 Place = new Vector2(X, Y) / Meter + Drift;
            float Snow = Fade(Height / Meter + GetWave(Place, 26f) * 7f, SnowStart, SnowEnd) * (1f - Fade(Slope, 0.9f, 1.5f));
            float Edge = GetBankEdge(X, Y, Place) + GetWave(Place, 2.1f) * 0.2f;
            float RockEnd = BankEnd;
            if (Coast != null)
            {
                RockEnd += BareRockReach * (1f - Fade(Coast.GetInland(X, Y), 0f, CoastHills));
            }

            float BankRock = Fade(Edge, BankStart - RockFringe, BankStart) * (1f - Fade(Edge, RockEnd, RockEnd + RockFringe));
            float Rock = MathF.Max(BankRock, Fade(Slope + GetWave(Place, 7f) * 0.08f, 0.62f, 1.05f)) * (1f - Snow);
            float Cover = MathF.Max(0f, 1f - Snow - Rock);
            float Earth = Cover * MathF.Max(GetBareShare(X, Y), GetSandShare(Height, Place));
            return new Vector4(Cover - Earth, Earth, Rock, Snow);
        }

        // From 0 where only grass grows to 1 for bare earth: here and there on the hills, and where people walk or stay.
        public override float GetBareShare(float X, float Y)
        {
            Vector2 Place = new Vector2(X, Y) / Meter + Drift;
            float Bare = Fade(GetWave(Place, 29f) * 0.7f + GetWave(Place, 8f) * 0.3f, 0.42f, 0.8f) * 0.7f;
            if (Edges.Get(X, Y) < WalkedReach)
            {
                Bare = MathF.Max(Bare, GetBeaten(X, Y, Place));
            }

            if (Coast != null)
            {
                Bare = MathF.Max(Bare, GetSandShare(GetHeight(X, Y), Place));
            }

            return Bare;
        }

        // From 0 where the land is too high for sand to 1 near the sea. On a coast, grass takes hold here and there on the dunes.
        float GetSandShare(float Height, Vector2 Place)
        {
            float OverSea = (Height - Ocean.Level) / Meter;
            if (Coast != null)
            {
                OverSea += GetWave(Place, 9f) * 0.34f + GetWave(Place, 3.1f) * 0.22f;
            }

            return 1f - Fade(OverSea, Shape.SandStart, Shape.SandEnd);
        }

        // There is ground everywhere.
        public override HeightField.Covers GetCover(float X, float Y, float Side)
        {
            return HeightField.Covers.Soil;
        }

        // How much of the rock of the banks stands there: all of it but for a coast, where the sea ends it.
        float GetBankShare(float X, float Y)
        {
            if (Coast == null)
            {
                return 1f;
            }

            return Coast.GetBankShare(X, Y);
        }

        float GetHillShare(float X, float Y)
        {
            if (Coast == null)
            {
                return 1f;
            }

            return Fade(Coast.GetInland(X, Y), 0f, CoastHills);
        }

        // The same as GetEdge, for banks that are not as straight as the floor's cells.
        float GetBankEdge(float X, float Y, Vector2 Place)
        {
            return MathF.Max(0f, Edges.Get(X, Y) + GetWave(Place, 6.5f) * 0.3f);
        }

        // How high the land lies without its banks, its hills and the places people come to, in meters.
        float GetNaturalGround(float X, float Y, Vector2 Place)
        {
            float Roll = (GetWave(Place, 63f) * 0.8f + GetWave(Place, 19f) * 0.2f) * Shape.RollHeight;
            if (Coast == null)
            {
                return Shape.Level + Roll;
            }

            float Inland = Coast.GetInland(X, Y);
            float DuneShare = Fade(Inland, DuneStart, DuneEnd);
            return CoastLine.GetGround(Inland, Shape.Level, SeaBed) + (Roll + GetWave(Place, 12f) * DuneHeight) * DuneShare;
        }

        // Natural is how high the land would be there without the places people come to.
        float GetWalkedGround(float X, float Y, float Natural)
        {
            float Walked = Natural;
            foreach (LevelGround PlaceGround in ListLevelGround)
            {
                Walked = MathHelper.Lerp(PlaceGround.Level, Walked, PlaceGround.GetLandShare(X, Y));
            }

            return Walked;
        }

        // How bare the ground is on the trails and in the places people stay at, where grass still grows here and there.
        float GetBeaten(float X, float Y, Vector2 Place)
        {
            float Ragged = GetWave(Place, 2.6f) * 0.3f + GetWave(Place, 0.9f) * 0.16f;
            float Beaten = (1f - Fade(Trails.Get(X, Y) + Ragged, TrailStart, TrailEnd)) * TrailShare;
            foreach (LevelGround PlaceGround in ListLevelGround)
            {
                if (PlaceGround.IsBeaten)
                {
                    Beaten = MathF.Max(Beaten, (1f - Fade(PlaceGround.GetOffCenter(X, Y) + Ragged, BeatenStart, BeatenEnd)) * BeatenShare);
                }
            }

            return Beaten;
        }

        // From 0 in the valleys to 1 on the crests.
        static float GetRidges(Vector2 Place)
        {
            float Ridges = 0f;
            float Share = 0.62f;
            float Length = 270f;
            for (int R = 0; R < 4; R++)
            {
                float Ridge = 1f - MathF.Abs(GetWave(Place + new Vector2(R * 913f), Length));
                Ridges += Ridge * Ridge * Share;
                Share *= 0.42f;
                Length *= 0.46f;
            }

            return Ridges;
        }

        // How far the side of the land is, in meters, for a land with round corners.
        float GetSeaDistance(float X, float Y)
        {
            Vector2 Half = (LandEnd - LandStart) * 0.5f;
            Vector2 Share = (new Vector2(X, Y) - LandStart - Half) / Half;
            float Reach = MathF.Pow(MathF.Pow(MathF.Abs(Share.X), 3f) + MathF.Pow(MathF.Abs(Share.Y), 3f), 1f / 3f);
            return (1f - Reach) * Half.X / Meter;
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
