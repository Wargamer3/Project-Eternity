using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Stands the walls around a place of an open floor, along the middle of their cells: an arch over a way in that a gate can close, or what is left of the walls. The same floor always gets
    // the same ones.
    public sealed class RuinLayout
    {
        const float WallLength = RuinPieces.WallMeters * PracticeMath.UnitsPerMeter;
        const float ShortWallLength = RuinPieces.ShortWallMeters * PracticeMath.UnitsPerMeter;
        // A wall shorter than this is made of a short one.
        const float ShortestWall = WallLength * 0.72f;
        const float ShortestShortWall = ShortWallLength * 0.45f;
        // Where the side of a broken arch stands in its wall, from the middle, and how much of the wall it takes.
        const float BrokenArchMiddle = 0.95f * PracticeMath.UnitsPerMeter;
        const float BrokenArchLength = 1.05f * PracticeMath.UnitsPerMeter;
        // Two torches light the arch, this far from its middle in shares of its width, this high.
        const string TorchName = "Fortress Torch";
        const float TorchShare = 0.36f;
        const float TorchHeight = 2.1f * PracticeMath.UnitsPerMeter;
        const float TorchGap = 0.38f * PracticeMath.UnitsPerMeter;
        const float TorchReach = 7f * DungeonKit.CellSize;
        const float TorchIntensity = 0.7f;
        const int QuarterTurns = 4;
        // Hashes of the same cell for its wall and for the way its wall ends, and one of the rooms' own.
        const int EndShift = 1511;
        const int PalisadeShift = 5003;
        // One of the camps with walls out of this many is in a ruin. The others have a palisade.
        const int RuinedCampEvery = 3;

        static readonly Vector3 TorchColor = new Vector3(1f, 0.78f, 0.54f);

        readonly DungeonFloorPlan Plan;
        readonly int RoomId;
        readonly DungeonRoomLayout Room;
        // The cells of the walls are those along its sides.
        readonly Rectangle Ring;
        readonly RuinPieces Pieces;

        public RuinLayout(DungeonFloorPlan Plan, int RoomId, DungeonRoomLayout Room)
        {
            this.Plan = Plan;
            this.RoomId = RoomId;
            this.Room = Room;
            Ring = Plan.Floor.Rooms[RoomId];
            Ring.Inflate(1, 1);
            Pieces = Plan.Floor.RoomDetails[RoomId].Theme.BrokenWalls;
            if (CountHoles() <= DungeonGate.WidestCells)
            {
                Pieces = Plan.Floor.RoomDetails[RoomId].Theme.WholeWalls;
            }
            else if (Plan.Floor.RoomDetails[RoomId].Purpose == DungeonPurpose.Guard && Plan.Floor.VisualHash(RoomId, PalisadeShift) % RuinedCampEvery != 0)
            {
                Pieces = Plan.Floor.RoomDetails[RoomId].Theme.CampWalls;
            }
        }

        // Nothing for a place in the open.
        public void LayWalls()
        {
            foreach (DungeonSides.Sides Side in Enum.GetValues<DungeonSides.Sides>())
            {
                LayPost(RuinSide.GetCell(Ring, Side, 0));
                int CellCount = RuinSide.CountCells(Ring, Side);
                int First = 0;
                while (First < CellCount)
                {
                    int End = First + 1;
                    while (End < CellCount && IsWall(Side, End) == IsWall(Side, First))
                    {
                        End++;
                    }

                    if (IsWall(Side, First))
                    {
                        LayWall(Side, First, End - 1, CellCount - 1);
                    }
                    else if (HasArch(End - First))
                    {
                        LayArch(Side, (First + End - 1) * 0.5f, End - First);
                    }

                    First = End;
                }

                // It is dark between walls that high.
                if (Pieces.HasTorches && IsWall(Side, CellCount / 2))
                {
                    HangTorch(DungeonKit.GetCenter(RuinSide.GetCell(Ring, Side, CellCount / 2)), -DungeonSides.GetOutward(Side).ToVector2());
                }
            }
        }

        bool HasArch(int HoleCellCount)
        {
            return Pieces.ListArch.Count > 0 && HoleCellCount <= DungeonGate.WidestCells;
        }

        int CountHoles()
        {
            int HoleCount = 0;
            foreach (DungeonSides.Sides Side in Enum.GetValues<DungeonSides.Sides>())
            {
                for (int C = 1; C < RuinSide.CountCells(Ring, Side); C++)
                {
                    if (!IsWall(Side, C))
                    {
                        HoleCount++;
                    }
                }
            }

            return HoleCount;
        }

        bool IsWall(DungeonSides.Sides Side, int CellIndex)
        {
            return IsWall(RuinSide.GetCell(Ring, Side, CellIndex));
        }

        bool IsWall(Point Cell)
        {
            DungeonCell WallCell = Plan.Floor.At(Cell.X, Cell.Y);
            return WallCell != null && WallCell.RoomId == RoomId && !WallCell.Walkable();
        }

        void LayPost(Point Cell)
        {
            if (!IsWall(Cell) || Pieces.ListPost.Count == 0)
            {
                return;
            }

            int Hash = Plan.Floor.VisualHash(Cell.X, Cell.Y);
            float Angle = Hash % QuarterTurns * MathHelper.PiOver2;
            Room.ListBuilding.Add(Pieces.ListPost[Hash / QuarterTurns % Pieces.ListPost.Count].Create(BuildingKind.Wall, DungeonKit.GetCenter(Cell), 0f, Angle));
        }

        // From the first cell to the last one, along the side. A wall that ends before the corner of the ruin ends in a hole, or beside the arch.
        void LayWall(DungeonSides.Sides Side, int First, int Last, int LastOnSide)
        {
            Vector2 Along = DungeonSides.GetAlong(Side).ToVector2();
            Vector2 Corner = DungeonKit.GetCenter(RuinSide.GetCell(Ring, Side, 0));
            float Start = First * DungeonKit.CellSize;
            float End = Last * DungeonKit.CellSize;
            bool StartsAtHole = First > 0;
            bool EndsAtHole = Last < LastOnSide;
            if (StartsAtHole)
            {
                Start += GetHoleSide(Side, First - 1, -1) - DungeonKit.CellSize * 0.5f;
            }

            if (EndsAtHole)
            {
                End += DungeonKit.CellSize * 0.5f - GetHoleSide(Side, Last + 1, 1);
            }

            int Hash = Plan.Floor.VisualHash(RuinSide.GetCell(Ring, Side, First).X + EndShift, RuinSide.GetCell(Ring, Side, First).Y);
            if (StartsAtHole && Pieces.ListArch.Count == 0)
            {
                Start += LayEnd(Corner + Along * Start, -Along, End - Start, Hash);
            }

            if (EndsAtHole && Pieces.ListArch.Count == 0)
            {
                End -= LayEnd(Corner + Along * End, Along, End - Start, Hash / 7);
            }

            FillWall(Corner + Along * Start, Along, End - Start, DungeonSides.GetOutward(Side).ToVector2(), Hash / 49);
        }

        // How much of the wall beside the hole the arch over it takes. The step goes through the hole, away from the wall.
        float GetHoleSide(DungeonSides.Sides Side, int HoleCell, int Step)
        {
            int HoleCellCount = 0;
            while (HoleCellCount < RuinSide.CountCells(Ring, Side) && !IsWall(Side, HoleCell + HoleCellCount * Step))
            {
                HoleCellCount++;
            }

            if (!HasArch(HoleCellCount))
            {
                return 0f;
            }

            return HoleCellCount * DungeonKit.CellSize * (Pieces.WallShare - 1f) * 0.5f;
        }

        // Ends the wall at a hole, which is on the way from it. Returns how much of the wall it takes.
        float LayEnd(Vector2 HoleEdge, Vector2 Way, float LeftLength, int Hash)
        {
            // The pieces fall away on the left of who sees their front.
            Vector2 Facing = new Vector2(Way.Y, -Way.X);
            if (Hash % 2 == 0 && LeftLength > BrokenArchLength)
            {
                DungeonPiece BrokenArch = Pieces.ListBrokenArch[Hash / 2 % Pieces.ListBrokenArch.Count];
                Room.ListBuilding.Add(BrokenArch.Create(BuildingKind.Door, HoleEdge + Way * BrokenArchMiddle, 0f, DungeonKit.GetAngle(Facing)));
                return BrokenArchLength;
            }

            if (LeftLength < ShortestWall)
            {
                return 0f;
            }

            float Length = MathF.Min(LeftLength, WallLength);
            AddWall(Pieces.ListSlope[Hash / 2 % Pieces.ListSlope.Count], HoleEdge - Way * Length * 0.5f, Facing, Length);
            return Length;
        }

        void FillWall(Vector2 Start, Vector2 Along, float Length, Vector2 Outward, int Hash)
        {
            if (Length < ShortestShortWall)
            {
                return;
            }

            List<DungeonPiece> ListPiece = Pieces.ListWall;
            int PieceCount = Math.Max(1, Convert.ToInt32(MathF.Round(Length / WallLength)));
            if (Length < ShortestWall)
            {
                ListPiece = Pieces.ListShortWall;
            }

            float PieceLength = Length / PieceCount;
            for (int P = 0; P < PieceCount; P++)
            {
                int PieceHash = Plan.Floor.VisualHash(Hash + P, RoomId);
                Vector2 Facing = Outward;
                if (PieceHash % 2 == 0)
                {
                    Facing = -Outward;
                }

                AddWall(ListPiece[PieceHash / 2 % ListPiece.Count], Start + Along * PieceLength * (P + 0.5f), Facing, PieceLength);
            }
        }

        void AddWall(DungeonPiece Wall, Vector2 Center, Vector2 Facing, float Length)
        {
            BuildingItem Stone = Wall.Create(BuildingKind.Wall, Center, 0f, DungeonKit.GetAngle(Facing));
            Stone.Width = Length;
            Room.ListBuilding.Add(Stone);
        }

        void LayArch(DungeonSides.Sides Side, float MiddleCell, int CellCount)
        {
            Vector2 Along = DungeonSides.GetAlong(Side).ToVector2();
            Vector2 Outward = DungeonSides.GetOutward(Side).ToVector2();
            Vector2 Middle = DungeonKit.GetCenter(RuinSide.GetCell(Ring, Side, 0)) + Along * MiddleCell * DungeonKit.CellSize;
            float Width = CellCount * DungeonKit.CellSize * Pieces.ArchShare;
            BuildingItem Arch = Pieces.ListArch[0].Create(BuildingKind.Door, Middle, 0f, DungeonKit.GetAngle(Outward));
            Arch.Width = Width;
            Room.ListBuilding.Add(Arch);
            if (Pieces.HasTorches)
            {
                HangTorch(Middle - Along * Width * TorchShare, Outward);
                HangTorch(Middle + Along * Width * TorchShare, Outward);
            }
        }

        void HangTorch(Vector2 WallPoint, Vector2 Facing)
        {
            FurnitureItem Torch = BuildPlan.MakeFurniture(TorchName, Vector3.Zero, 0, false, PracticeMath.UnitsPerMeter);
            Torch.Angle = DungeonKit.GetAngle(Facing);
            Torch.Position = new Vector3(WallPoint + Facing * (TorchGap + Torch.Length * 0.5f), TorchHeight);
            Torch.LightColor = TorchColor;
            Torch.LightReach = TorchReach;
            Torch.LightIntensity = TorchIntensity;
            Room.ListFurniture.Add(Torch);
        }
    }
}
