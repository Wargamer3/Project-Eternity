using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Leaves what stood on the terraces of a city along the rims of the islands it broke into, away from their places and their trails. The same floor always gets the same things.
    public sealed class RimLayout
    {
        // How many cells are looked at for each piece.
        const int CellAttempts = 60;

        // The larger ones first.
        static readonly RimPiece[] ArrayPiece = new RimPiece[]
        {
            new RimPiece("Sky Fallen Column", 4, 3.2f, 9f, 5, false),
            new RimPiece("Sky Rail", 3, 2f, 2.7f, 9, true),
            new RimPiece("Sky Broken Rail", 3, 2f, 2.7f, 12, true),
            new RimPiece("Sky Broken Column", 1, 1.4f, 6f, 9, false),
            new RimPiece("Sky Column", 1, 1.6f, 6f, 6, false),
            new RimPiece("Sky Rubble", 2, 1.8f, 8f, 9, false),
        };

        public readonly List<FurnitureItem> ListPiece;
        // The room each piece is built with: the one of its island.
        public readonly List<int> ListPieceRoomId;
        readonly DungeonFloorPlan Plan;
        readonly DungeonClearance Clearance;
        readonly IslandChain Chain;
        readonly Random Dice;

        public RimLayout(DungeonFloorPlan Plan, DungeonClearance Clearance)
        {
            this.Plan = Plan;
            this.Clearance = Clearance;
            Chain = IslandChain.GetChain(Plan.Floor);
            Dice = new Random(Plan.Floor.VisualSeed);
            ListPiece = new List<FurnitureItem>();
            ListPieceRoomId = new List<int>();
            foreach (RimPiece LeftPiece in ArrayPiece)
            {
                for (int P = 0; P < LeftPiece.Count; P++)
                {
                    LeavePiece(LeftPiece);
                }
            }
        }

        void LeavePiece(RimPiece LeftPiece)
        {
            for (int C = 0; C < CellAttempts; C++)
            {
                SkyIsland Island = Chain.ListIsland[Dice.Next(Chain.ListIsland.Count)];
                float Angle = Convert.ToSingle(Dice.NextDouble()) * MathHelper.TwoPi;
                Vector2 Outward = new Vector2(MathF.Cos(Angle), MathF.Sin(Angle));
                float Inside = MathHelper.Lerp(LeftPiece.LeastInside, LeftPiece.MostInside, Convert.ToSingle(Dice.NextDouble()));
                Vector2 Middle = Island.Center + Outward * (Island.GetRim(Outward) - Inside);
                Point Corner = new Point(Convert.ToInt32(MathF.Round(Middle.X - LeftPiece.Cells * 0.5f)), Convert.ToInt32(MathF.Round(Middle.Y - LeftPiece.Cells * 0.5f)));
                Rectangle Block = new Rectangle(Corner, new Point(LeftPiece.Cells));
                if (!IsOnTrail(Block) && Clearance.IsFreeBlock(Block, -1))
                {
                    if (!LeftPiece.FacesSky)
                    {
                        Angle = Convert.ToSingle(Dice.NextDouble()) * MathHelper.TwoPi;
                    }

                    Leave(LeftPiece, Block, new Vector2(MathF.Cos(Angle), MathF.Sin(Angle)), Chain.ListIsland.IndexOf(Island));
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

        void Leave(RimPiece LeftPiece, Rectangle Block, Vector2 Facing, int RoomId)
        {
            FurnitureItem Piece = BuildPlan.MakeFurniture(LeftPiece.Name, Vector3.Zero, 0, false, PracticeMath.UnitsPerMeter);
            Piece.Position = new Vector3((Block.Location.ToVector2() + Block.Size.ToVector2() * 0.5f) * DungeonKit.CellSize, 0f);
            Piece.Angle = DungeonKit.GetAngle(Facing);
            ListPiece.Add(Piece);
            ListPieceRoomId.Add(RoomId);
            for (int Y = Block.Top; Y < Block.Bottom; Y++)
            {
                for (int X = Block.Left; X < Block.Right; X++)
                {
                    Clearance.Take(Plan.Floor.At(X, Y));
                }
            }
        }
    }
}
