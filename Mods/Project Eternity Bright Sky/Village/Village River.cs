using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The river the party digs in the village's ground (CEditGrid): square cells, each made of four corner pieces chosen by the river cells around it.
    /// </summary>
    public class VillageRiver
    {
        public const float CellSize = 160f;
        public const int CornerCount = 4;

        /// <summary>
        /// CreateGrid leaves this much of the ground around the grid.
        /// </summary>
        private const float GroundMargin = 80f;

        /// <summary>
        /// The pieces of EDIT_RIVER, each with another look this much further in the list.
        /// </summary>
        private const int PieceOuter = 0;
        private const int PieceEdge = 1;
        private const int PieceInner = 2;
        private const int PieceFull = 3;
        private const int PieceVariant = 4;
        private const int LookSeed = 0x10DCD;

        /// <summary>
        /// GetRiverNum: a cell counts as near when its center is within the distance plus this many cells.
        /// </summary>
        private const float NearCells = 1.4f;

        /// <summary>
        /// GetRiverPoly: walls this high keep walkers out of the water.
        /// </summary>
        private const float WallHeight = 2000f;

        private readonly float OriginX;
        private readonly float OriginZ;
        public readonly int ColumnCount;
        public readonly int RowCount;
        private readonly bool[] ArrayIsRiver;

        /// <summary>
        /// The grid of the drawn ground's bounds.
        /// </summary>
        public VillageRiver(BoundingBox GroundBounds)
        {
            OriginX = GroundBounds.Min.X + GroundMargin;
            OriginZ = GroundBounds.Min.Z + GroundMargin;
            ColumnCount = (int)((GroundBounds.Max.X - OriginX) / CellSize);
            RowCount = (int)((GroundBounds.Max.Z - OriginZ) / CellSize);
            ArrayIsRiver = new bool[ColumnCount * RowCount];
        }

        /// <summary>
        /// GetLPos: the cell of a place, false outside of the grid.
        /// </summary>
        public bool GetCell(Vector3 Position, out int Column, out int Row)
        {
            float CellX = (Position.X - OriginX) / CellSize;
            float CellZ = (Position.Z - OriginZ) / CellSize;
            Column = (int)CellX;
            Row = (int)CellZ;
            return CellX >= 0f && CellZ >= 0f && IsCell(Column, Row);
        }

        public bool IsCell(int Column, int Row)
        {
            return Column >= 0 && Column < ColumnCount && Row >= 0 && Row < RowCount;
        }

        public bool IsRiver(int Column, int Row)
        {
            return IsCell(Column, Row) && ArrayIsRiver[Column + Row * ColumnCount];
        }

        public void SetRiver(int Column, int Row, bool IsRiver)
        {
            ArrayIsRiver[Column + Row * ColumnCount] = IsRiver;
        }

        public Vector3 GetCellCenter(int Column, int Row)
        {
            return new Vector3(OriginX + (Column + 0.5f) * CellSize, 0f, OriginZ + (Row + 0.5f) * CellSize);
        }

        /// <summary>
        /// UpdateRiver and GetRiverPos: the four pieces of a river's cell.
        /// </summary>
        public List<VillageRiverPiece> GetPieces(int Column, int Row)
        {
            List<VillageRiverPiece> ListPiece = new List<VillageRiverPiece>();
            Vector3 Center = GetCellCenter(Column, Row);
            float Quarter = CellSize / 4f;
            int Look = LookSeed;
            for (int C = 0; C < CornerCount; ++C)
            {
                Look = unchecked(Look * ((Column + C) * (Row + C + 1)));
                bool IsFirstSide;
                bool IsSecondSide;
                bool IsDiagonal;
                Vector3 Offset;
                switch (C)
                {
                    case 0:
                        IsFirstSide = IsRiver(Column - 1, Row);
                        IsSecondSide = IsRiver(Column, Row - 1);
                        IsDiagonal = IsRiver(Column - 1, Row - 1);
                        Offset = new Vector3(-Quarter, 0f, -Quarter);
                        break;

                    case 1:
                        IsFirstSide = IsRiver(Column, Row - 1);
                        IsSecondSide = IsRiver(Column + 1, Row);
                        IsDiagonal = IsRiver(Column + 1, Row - 1);
                        Offset = new Vector3(Quarter, 0f, -Quarter);
                        break;

                    case 2:
                        IsFirstSide = IsRiver(Column + 1, Row);
                        IsSecondSide = IsRiver(Column, Row + 1);
                        IsDiagonal = IsRiver(Column + 1, Row + 1);
                        Offset = new Vector3(Quarter, 0f, Quarter);
                        break;

                    default:
                        IsFirstSide = IsRiver(Column, Row + 1);
                        IsSecondSide = IsRiver(Column - 1, Row);
                        IsDiagonal = IsRiver(Column - 1, Row + 1);
                        Offset = new Vector3(-Quarter, 0f, Quarter);
                        break;
                }

                int Shape;
                int Turn;
                if (IsFirstSide && IsSecondSide)
                {
                    Shape = PieceInner;
                    Turn = C;
                    if (IsDiagonal)
                    {
                        Shape = PieceFull;
                        Turn = 0;
                    }
                }
                else if (IsFirstSide || IsSecondSide)
                {
                    Shape = PieceEdge;
                    Turn = C;
                    if (IsFirstSide)
                    {
                        Turn = (C + 1) % CornerCount;
                    }
                }
                else
                {
                    Shape = PieceOuter;
                    Turn = (C + 2) % CornerCount;
                }

                if (Look < 0)
                {
                    Shape += PieceVariant;
                }

                ListPiece.Add(new VillageRiverPiece(Shape, Turn, Center + Offset));
            }

            return ListPiece;
        }

        /// <summary>
        /// GetRiverNum: every cell of the river, or the ones near a place.
        /// </summary>
        public int GetCellCount()
        {
            int CellCount = 0;
            foreach (bool IsRiverCell in ArrayIsRiver)
            {
                if (IsRiverCell)
                {
                    ++CellCount;
                }
            }

            return CellCount;
        }

        public int GetCellCount(Vector3 Position, float Distance)
        {
            int CellCount = 0;
            for (int R = 0; R < RowCount; ++R)
            {
                for (int C = 0; C < ColumnCount; ++C)
                {
                    Vector3 Offset = GetCellCenter(C, R) - Position;
                    if (IsRiver(C, R) && new Vector2(Offset.X, Offset.Z).Length() < Distance + NearCells * CellSize)
                    {
                        ++CellCount;
                    }
                }
            }

            return CellCount;
        }

        /// <summary>
        /// GetRiverPoly: the walls round a cell, Margin inside of it on the sides without river.
        /// </summary>
        public DungeonCollisionMesh GetWallMesh(int Column, int Row, float Margin)
        {
            Vector3 Center = GetCellCenter(Column, Row);
            float Left = Center.X - CellSize / 2f;
            float Right = Center.X + CellSize / 2f;
            float Back = Center.Z - CellSize / 2f;
            float Front = Center.Z + CellSize / 2f;
            if (!IsRiver(Column + 1, Row))
            {
                Right -= Margin;
            }

            if (!IsRiver(Column - 1, Row))
            {
                Left += Margin;
            }

            if (!IsRiver(Column, Row + 1))
            {
                Front -= Margin;
            }

            if (!IsRiver(Column, Row - 1))
            {
                Back += Margin;
            }

            Vector3[] ArrayCorner = { new Vector3(Left, 0f, Back), new Vector3(Right, 0f, Back), new Vector3(Right, 0f, Front), new Vector3(Left, 0f, Front) };
            Vector3 Top = new Vector3(0f, WallHeight, 0f);
            List<Vector3> ListPosition = new List<Vector3>();
            for (int C = 0; C < CornerCount; ++C)
            {
                Vector3 First = ArrayCorner[C];
                Vector3 Second = ArrayCorner[(C + 1) % CornerCount];
                ListPosition.Add(First);
                ListPosition.Add(Second);
                ListPosition.Add(Second + Top);
                ListPosition.Add(Second + Top);
                ListPosition.Add(First + Top);
                ListPosition.Add(First);
            }

            return new DungeonCollisionMesh(ListPosition, new List<int>(new int[CornerCount * 2]), new List<int>(new int[CornerCount * 2]));
        }
    }
}
