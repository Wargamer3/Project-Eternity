using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Leaves what the sea brought along the shore of an open floor, away from its places and its trails, and where people still walk around it. The same floor always gets the same things.
    public sealed class ShoreLayout
    {
        // How many cells are looked at for each piece.
        const int CellAttempts = 90;

        // The larger ones first.
        static readonly ShorePiece[] ArrayPiece = new ShorePiece[]
        {
            new ShorePiece("Shore Rocks", 3, -7f, 3f, 7),
            new ShorePiece("Shore Driftwood", 2, 0.5f, 9f, 8),
            new ShorePiece("Shore Flotsam", 2, -1f, 5f, 5),
            new ShorePiece("Shore Boulders", 2, 6f, 45f, 7),
            new ShorePiece("Shore Shells", 1, -1f, 6f, 26),
        };

        public readonly List<FurnitureItem> ListPiece;
        // The room each piece is built with: the nearest one.
        public readonly List<int> ListPieceRoomId;
        readonly DungeonFloorPlan Plan;
        readonly DungeonClearance Clearance;
        readonly CoastLine Coast;
        readonly Random Dice;

        public ShoreLayout(DungeonFloorPlan Plan, DungeonClearance Clearance)
        {
            this.Plan = Plan;
            this.Clearance = Clearance;
            Coast = CoastLine.GetCoast(Plan.Floor);
            Dice = new Random(Plan.Floor.VisualSeed);
            ListPiece = new List<FurnitureItem>();
            ListPieceRoomId = new List<int>();
            foreach (ShorePiece LeftPiece in ArrayPiece)
            {
                for (int P = 0; P < LeftPiece.Count; P++)
                {
                    LeavePiece(LeftPiece);
                }
            }
        }

        void LeavePiece(ShorePiece LeftPiece)
        {
            for (int C = 0; C < CellAttempts; C++)
            {
                Rectangle Block = new Rectangle(Dice.Next(Plan.Floor.Width), Dice.Next(Plan.Floor.Height), LeftPiece.Cells, LeftPiece.Cells);
                float Inland = Coast.GetInland(Block.Center);
                if (Inland >= LeftPiece.LeastInland && Inland <= LeftPiece.MostInland && !IsOnTrail(Block) && Clearance.IsFreeBlock(Block, -1))
                {
                    Leave(LeftPiece, Block);
                    return;
                }
            }
        }

        bool IsOnTrail(Rectangle Block)
        {
            for (int Y = Block.Top; Y < Block.Bottom; Y++)
            {
                for (int X = Block.Left; X < Block.Right; X++)
                {
                    DungeonCell BlockCell = Plan.Floor.At(X, Y);
                    if (BlockCell == null || BlockCell.Reserved)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        void Leave(ShorePiece LeftPiece, Rectangle Block)
        {
            FurnitureItem Piece = BuildPlan.MakeFurniture(LeftPiece.Name, Vector3.Zero, 0, false, PracticeMath.UnitsPerMeter);
            Piece.Position = new Vector3((Block.Location.ToVector2() + Block.Size.ToVector2() * 0.5f) * DungeonKit.CellSize, 0f);
            Piece.Angle = Convert.ToSingle(Dice.NextDouble()) * MathHelper.TwoPi;
            ListPiece.Add(Piece);
            ListPieceRoomId.Add(GetNearestRoomId(Block.Center));
            for (int Y = Block.Top; Y < Block.Bottom; Y++)
            {
                for (int X = Block.Left; X < Block.Right; X++)
                {
                    Clearance.Take(Plan.Floor.At(X, Y));
                }
            }
        }

        int GetNearestRoomId(Point Cell)
        {
            int NearestId = 0;
            for (int R = 1; R < Plan.Floor.Rooms.Count; R++)
            {
                if (DungeonGenerator.GetWalkLength(Cell, Plan.Floor.Rooms[R].Center) < DungeonGenerator.GetWalkLength(Cell, Plan.Floor.Rooms[NearestId].Center))
                {
                    NearestId = R;
                }
            }

            return NearestId;
        }
    }
}
