using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Stands the centerpieces of the rooms in the open, each as near as it can to its place, where people still walk around them. The same floor always gets the same ones.
    public sealed class DungeonCenterpieceLayout
    {
        // A room keeps this many cells of ground for each one its centerpieces take.
        const int GroundPerCell = 4;

        public readonly List<FurnitureItem> ListCenterpiece;
        // The cell that each centerpiece belongs to the room of.
        public readonly List<DungeonCell> ListCenterpieceCell;
        // All the ground they take.
        public readonly HashSet<DungeonCell> SetCell;
        readonly DungeonFloorPlan Plan;
        readonly DungeonClearance Clearance;

        public DungeonCenterpieceLayout(DungeonFloorPlan Plan, DungeonClearance Clearance)
        {
            this.Plan = Plan;
            this.Clearance = Clearance;
            ListCenterpiece = new List<FurnitureItem>();
            ListCenterpieceCell = new List<DungeonCell>();
            SetCell = new HashSet<DungeonCell>();
            for (int R = 0; R < Plan.Floor.Rooms.Count; R++)
            {
                StandCenterpieces(R);
            }
        }

        void StandCenterpieces(int RoomId)
        {
            List<DungeonCenterpiece> ListKindCenterpiece = Plan.Floor.GetRoomKind(RoomId).ListCenterpiece;
            if (ListKindCenterpiece.Count == 0)
            {
                return;
            }

            DungeonRoomFacing Facing = new DungeonRoomFacing(Plan, RoomId);
            int GroundLeft = CountGround(RoomId);
            foreach (DungeonCenterpiece Centerpiece in ListKindCenterpiece)
            {
                int GroundTaken = Centerpiece.CellsAcross * Centerpiece.CellsAlong * GroundPerCell;
                int Left = Centerpiece.MostPerRoom;
                Rectangle Block = GetNearestBlock(RoomId, Facing, Centerpiece);
                while (Left > 0 && GroundLeft >= GroundTaken && !Block.IsEmpty)
                {
                    Stand(Centerpiece, Block, Facing);
                    GroundLeft -= GroundTaken;
                    Left--;
                    Block = GetNearestBlock(RoomId, Facing, Centerpiece);
                }
            }
        }

        int CountGround(int RoomId)
        {
            int Count = 0;
            foreach (DungeonCell RoomCell in Plan.Floor.Cells)
            {
                if (RoomCell.RoomId == RoomId && RoomCell.Walkable())
                {
                    Count++;
                }
            }

            return Count;
        }

        // The free ground nearest to where the centerpiece stands best. Empty when the room has none.
        Rectangle GetNearestBlock(int RoomId, DungeonRoomFacing Facing, DungeonCenterpiece Centerpiece)
        {
            Rectangle Room = Plan.Floor.Rooms[RoomId];
            Rectangle NearestBlock = Rectangle.Empty;
            float ShortestDistance = float.MaxValue;
            for (int Y = Room.Top; Y < Room.Bottom; Y++)
            {
                for (int X = Room.Left; X < Room.Right; X++)
                {
                    Rectangle Block = Facing.GetBlock(new Point(X, Y), Centerpiece);
                    float Distance = Facing.GetDistance(GetMiddle(Block), Centerpiece.Place);
                    if (Distance < ShortestDistance && Clearance.IsFreeBlock(Block, RoomId))
                    {
                        ShortestDistance = Distance;
                        NearestBlock = Block;
                    }
                }
            }

            return NearestBlock;
        }

        static Vector2 GetMiddle(Rectangle Block)
        {
            return Block.Location.ToVector2() + Block.Size.ToVector2() * 0.5f;
        }

        void Stand(DungeonCenterpiece Centerpiece, Rectangle Block, DungeonRoomFacing Facing)
        {
            Vector2 Front = Facing.GetDirection();
            if (Centerpiece.LooksBack)
            {
                Front = -Front;
            }

            DungeonCell FirstCell = Plan.Floor.At(Block.X, Block.Y);
            FurnitureItem Piece = BuildPlan.MakeFurniture(Centerpiece.Name, Vector3.Zero, 0, false, PracticeMath.UnitsPerMeter);
            Piece.Angle = DungeonKit.GetAngle(Front);
            Piece.Position = new Vector3(GetMiddle(Block) * DungeonKit.CellSize, Plan.GetLevel(FirstCell));
            ListCenterpiece.Add(Piece);
            ListCenterpieceCell.Add(FirstCell);
            for (int Y = Block.Top; Y < Block.Bottom; Y++)
            {
                for (int X = Block.Left; X < Block.Right; X++)
                {
                    Clearance.Take(Plan.Floor.At(X, Y));
                    SetCell.Add(Plan.Floor.At(X, Y));
                }
            }
        }
    }
}
