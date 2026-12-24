using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Sets the stairs and the chests of a floor, each with its back to a wall where it can and its front toward ground people walk to.
    public sealed class DungeonFurnishing
    {
        // How far a chest stands from the wall behind it: its lid opens there.
        const float ChestWallGap = 0.21f * PracticeMath.UnitsPerMeter;

        public readonly FurnitureItem StairsUp;
        // Null on the last floor.
        public readonly FurnitureItem StairsDown;
        // The loot of each chest, by its furniture.
        public readonly Dictionary<FurnitureItem, DungeonObject> DicLootByChest;
        // The cells the furniture stands on. Nobody walks across them.
        public readonly HashSet<DungeonCell> SetFurnishedCell;
        readonly DungeonFloorPlan Plan;

        public DungeonFurnishing(DungeonFloorPlan Plan)
        {
            this.Plan = Plan;
            DicLootByChest = new Dictionary<FurnitureItem, DungeonObject>();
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

            if (Floor.EntryLeaves)
            {
                StairsUp = CreateFurniture(DungeonStairs.ExitName, UpCell, GetUseDirection(UpCell).ToVector2());
            }
            else
            {
                StairsUp = CreateFurniture(DungeonStairs.UpName, UpCell, GetUseDirection(UpCell).ToVector2());
            }

            StairsUp.Model = Plan.GetTheme(UpCell).StairsUpModel;

            if (DownCell != null)
            {
                // These are taken from their top step, which is their back.
                StairsDown = CreateFurniture(DungeonStairs.DownName, DownCell, -GetUseDirection(DownCell).ToVector2());
            }

            foreach (DungeonObject FloorChest in Floor.Objects)
            {
                DicLootByChest.Add(CreateChest(FloorChest), FloorChest);
            }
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

        // Against the wall behind it, or in the corner when it is used from across the corner.
        FurnitureItem CreateChest(DungeonObject FloorChest)
        {
            DungeonCell ChestCell = Plan.Floor.At(FloorChest.X, FloorChest.Y);
            Point UseDirection = GetUseDirection(ChestCell);
            Vector2 Front = Vector2.Normalize(UseDirection.ToVector2());
            FurnitureItem Chest = CreateFurniture(DungeonKit.ChestName, ChestCell, Front);
            float BackDistance = DungeonKit.CellSize * 0.5f;
            if (UseDirection.X != 0 && UseDirection.Y != 0)
            {
                // Its two back edges touch the walls of the corner.
                BackDistance = BackDistance * MathF.Sqrt(2f) - Chest.Width * 0.5f;
            }

            if (HasWallBehind(ChestCell, UseDirection))
            {
                Chest.Position -= new Vector3(Front * (BackDistance - Chest.Length * 0.5f - ChestWallGap), 0f);
            }

            if (FloorChest.Opened)
            {
                DungeonKit.OpenChest(Chest);
            }

            return Chest;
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
