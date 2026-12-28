using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Hangs the gates of a floor and sets its stairs, its chests and its fountains, each with its back to a wall where it can and its front toward ground people walk to.
    public sealed class DungeonFurnishing
    {
        // How far a chest stands from the wall behind it: its lid opens there.
        const float ChestWallGap = 0.21f * PracticeMath.UnitsPerMeter;
        // How many cells deep the doorway of the stairs is under the open sky.
        const int EntranceCells = 3;
        static readonly Vector3 WaterLight = new Vector3(0.36f, 0.86f, 0.96f);
        // Next to the lamps, it only tints what is close.
        const float WaterLightIntensity = 0.45f;

        public readonly FurnitureItem StairsUp;
        // Null on the last floor.
        public readonly FurnitureItem StairsDown;
        // The loot of each chest, by its furniture.
        public readonly Dictionary<FurnitureItem, DungeonObject> DicLootByChest;
        // The lock of each gate, by its furniture.
        public readonly Dictionary<FurnitureItem, DungeonLock> DicLockByGate;
        // By its furniture.
        public readonly Dictionary<FurnitureItem, DungeonFountain> DicFountainByFurniture;
        // The cells the furniture stands on. Nobody walks across them.
        public readonly HashSet<DungeonCell> SetFurnishedCell;
        readonly DungeonFloorPlan Plan;

        public DungeonFurnishing(DungeonFloorPlan Plan)
        {
            this.Plan = Plan;
            DicLootByChest = new Dictionary<FurnitureItem, DungeonObject>();
            DicLockByGate = new Dictionary<FurnitureItem, DungeonLock>();
            DicFountainByFurniture = new Dictionary<FurnitureItem, DungeonFountain>();
            SetFurnishedCell = new HashSet<DungeonCell>();
            DungeonFloor Floor = Plan.Floor;
            DungeonCell UpCell = Floor.At(Floor.UpX, Floor.UpY);
            DungeonCell DownCell = Floor.At(Floor.DownX, Floor.DownY);
            SetFurnishedCell.Add(UpCell);
            if (DownCell != null)
            {
                SetFurnishedCell.Add(DownCell);
            }

            foreach (DungeonObject FloorChest in Floor.Objects)
            {
                SetFurnishedCell.Add(Floor.At(FloorChest.X, FloorChest.Y));
            }

            foreach (DungeonFountain FloorFountain in Floor.ListFountain)
            {
                SetFurnishedCell.Add(Floor.At(FloorFountain.X, FloorFountain.Y));
            }

            if (Floor.EntryLeaves)
            {
                StairsUp = CreateFurniture(DungeonStairs.ExitName, UpCell, GetUseDirection(UpCell).ToVector2());
            }
            else
            {
                StairsUp = CreateFurniture(DungeonStairs.UpName, UpCell, GetUseDirection(UpCell).ToVector2());
            }

            StairsUp.Model = Plan.GetTheme(UpCell).StairsUpModel;
            if (Floor.GetLand() != null)
            {
                if (Floor.EntryLeaves)
                {
                    StairsUp = CreateEntrance(DungeonStairs.ExitDoorwayName, UpCell);
                }
                else
                {
                    StairsUp = CreateEntrance(DungeonStairs.UpDoorwayName, UpCell);
                }
            }

            if (DownCell != null)
            {
                // These are taken from their top step, which is their back.
                StairsDown = CreateFurniture(DungeonStairs.DownName, DownCell, -GetUseDirection(DownCell).ToVector2());
                if (Floor.GetLand() != null)
                {
                    StairsDown = CreateEntrance(DungeonStairs.DownDoorwayName, DownCell);
                }
            }

            foreach (DungeonObject FloorChest in Floor.Objects)
            {
                DicLootByChest.Add(CreateChest(FloorChest), FloorChest);
            }

            foreach (DungeonFountain FloorFountain in Floor.ListFountain)
            {
                DicFountainByFurniture.Add(CreateFountain(FloorFountain), FloorFountain);
            }

            foreach (DungeonLock FloorLock in Floor.ListLock)
            {
                foreach (DungeonGate LockedGate in FloorLock.ListGate)
                {
                    DicLockByGate.Add(CreateGate(LockedGate, FloorLock.IsOpen), FloorLock);
                }
            }
        }

        // Under the open sky, the stairs are in a doorway of their own, like the one on the map. Its front is that of their cell, and it stands on those behind.
        FurnitureItem CreateEntrance(string Name, DungeonCell StairCell)
        {
            Point Front = GetUseDirection(StairCell);
            FurnitureItem Entrance = CreateFurniture(Name, StairCell, Front.ToVector2());
            Entrance.Position -= new Vector3(Front.ToVector2() * (Entrance.Length - DungeonKit.CellSize) * 0.5f, 0f);
            Point Aside = new Point(Front.Y, Front.X);
            for (int B = 0; B < EntranceCells; B++)
            {
                for (int A = -1; A <= 1; A++)
                {
                    SetFurnishedCell.Add(Plan.Floor.At(StairCell.X - Front.X * B + Aside.X * A, StairCell.Y - Front.Y * B + Aside.Y * A));
                }
            }

            return Entrance;
        }

        // The cell people stand on to use the furniture of the cell: across from a wall, and out of the doorways, when there is one like that.
        public DungeonCell GetUseCell(DungeonCell FurnishedCell)
        {
            DungeonCell UseCell = null;
            int HighestScore = 0;
            foreach (DungeonCell NextCell in Plan.GetNextCells(FurnishedCell))
            {
                if (SetFurnishedCell.Contains(NextCell))
                {
                    continue;
                }

                int Score = 1;
                if (HasWallBehind(FurnishedCell, GetDirection(FurnishedCell, NextCell)))
                {
                    Score += 2;
                }

                if (NextCell.Role == DungeonRole.Floor)
                {
                    Score += 4;
                }

                if (Score > HighestScore)
                {
                    HighestScore = Score;
                    UseCell = NextCell;
                }
            }

            return UseCell;
        }

        // From the furniture of the cell toward the cell people use it from.
        public Point GetUseDirection(DungeonCell FurnishedCell)
        {
            return GetDirection(FurnishedCell, GetUseCell(FurnishedCell));
        }

        static Point GetDirection(DungeonCell From, DungeonCell To)
        {
            return new Point(To.X - From.X, To.Y - From.Y);
        }

        bool HasWallBehind(DungeonCell FurnishedCell, Point UseDirection)
        {
            DungeonCell CellBehind = Plan.Floor.At(FurnishedCell.X - UseDirection.X, FurnishedCell.Y - UseDirection.Y);
            return CellBehind == null || !CellBehind.Walkable();
        }

        FurnitureItem CreateChest(DungeonObject FloorChest)
        {
            FurnitureItem Chest = CreateLeaningFurniture(DungeonKit.ChestName, Plan.Floor.At(FloorChest.X, FloorChest.Y), ChestWallGap);
            if (FloorChest.Opened)
            {
                DungeonKit.OpenChest(Chest);
            }

            return Chest;
        }

        // Its water shines on the room as the lamps do.
        FurnitureItem CreateFountain(DungeonFountain FloorFountain)
        {
            DungeonCell FountainCell = Plan.Floor.At(FloorFountain.X, FloorFountain.Y);
            FurnitureItem Fountain = CreateLeaningFurniture(Plan.GetTheme(FountainCell).FountainName, FountainCell, 0f);
            Fountain.LightColor = WaterLight;
            Fountain.LightIntensity = WaterLightIntensity;
            DungeonKit.ShowWater(Fountain, FloorFountain.IsDry);
            return Fountain;
        }

        // Against the wall behind it, or in the corner when it is used from across the corner.
        FurnitureItem CreateLeaningFurniture(string Name, DungeonCell FurnishedCell, float WallGap)
        {
            Point UseDirection = GetUseDirection(FurnishedCell);
            Vector2 Front = Vector2.Normalize(UseDirection.ToVector2());
            FurnitureItem Piece = CreateFurniture(Name, FurnishedCell, Front);
            float BackDistance = DungeonKit.CellSize * 0.5f;
            if (UseDirection.X != 0 && UseDirection.Y != 0)
            {
                // Its two back edges touch the walls of the corner.
                BackDistance = BackDistance * MathF.Sqrt(2f) - Piece.Width * 0.5f;
            }

            if (HasWallBehind(FurnishedCell, UseDirection))
            {
                Piece.Position -= new Vector3(Front * (BackDistance - Piece.Length * 0.5f - WallGap), 0f);
            }

            return Piece;
        }

        // In the middle of the wall it closes, its front toward those who come to it.
        static FurnitureItem CreateGate(DungeonGate LockedGate, bool IsOpen)
        {
            Vector2 Outward = DungeonSides.GetOutward(LockedGate.ClosedSide).ToVector2();
            FurnitureItem Gate = BuildPlan.MakeFurniture(LockedGate.GetFurnitureName(), Vector3.Zero, 0, false, PracticeMath.UnitsPerMeter);
            Gate.Angle = DungeonKit.GetAngle(-Outward);
            Gate.Position = new Vector3(LockedGate.GetMiddle() + Outward * (DungeonKit.CellSize - DungeonKit.WallThickness) * 0.5f, 0f);
            if (IsOpen)
            {
                Gate.Position += new Vector3(0f, 0f, DungeonKit.GateLift);
            }

            return Gate;
        }

        FurnitureItem CreateFurniture(string Name, DungeonCell FurnishedCell, Vector2 Front)
        {
            FurnitureItem Piece = BuildPlan.MakeFurniture(Name, Vector3.Zero, 0, false, PracticeMath.UnitsPerMeter);
            Piece.Angle = DungeonKit.GetAngle(Front);
            Piece.Position = new Vector3(DungeonFloorLayout.GetCenter(FurnishedCell), Plan.GetLevel(FurnishedCell));
            return Piece;
        }
    }
}
