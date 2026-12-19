using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One building grid of a town (CEditArea): its cells, each with the placed part standing on it, its plot, its ground kind and code,
    /// and its height in units. A point is in cell (X - Origin.X + 0.1) / UnitSize across and the same along Z (GetPos).
    /// </summary>
    public class GeoramaArea
    {
        public const int NoPart = -1;
        public const int NoExtra = -1;
        public const int NoCode = -1;
        public const int MaximumAltitude = 127;
        public const int RoadPieceCount = 6;

        /// <summary>
        /// How far a grid ground cell reaches past its sides, in cells.
        /// </summary>
        private const float GroundOverlap = 0.01f;

        /// <summary>
        /// MapConnectionShape: a road cell by how many neighbours are roads and where (EncodeNeighbors).
        /// </summary>
        public const int CornerShape = 1;
        public const int StraightShape = 2;
        public const int ThreeWayShape = 3;
        public const int FourWayShape = 4;
        public const int IsolatedShape = 5;
        public const int EndShape = 6;

        private const float CellNudge = 0.1f;
        private const int ShapeShift = 4;
        private const int ShapeMask = 0xFF0;
        private const int DirectionMask = 0xF;

        public readonly int Columns;
        public readonly int Rows;
        public readonly float UnitSize;
        public readonly float UnitAltitude;
        public readonly Vector3 Origin;
        private readonly int[,] ArrayPlot;
        private readonly int[,] ArrayPlacedIndex;
        private readonly int[,] ArrayExtra;
        private readonly int[,] ArrayCode;
        private readonly int[,] ArrayAltitude;

        /// <summary>
        /// CEditArea::SetMapInfo's fixed river ends of this grid (Matataki's): the cells off the grid that answer "river" and the cells inside
        /// that hold the town's own river.
        /// </summary>
        public readonly List<Point> ListRiverOutside;
        public readonly List<Point> ListRiverInside;
        private const int ChainWorkSize = 16;

        public GeoramaArea(GeoramaAreaInfo Info)
        {
            Columns = Info.Columns;
            Rows = Info.Rows;
            UnitSize = Info.UnitSize;
            UnitAltitude = Info.UnitAltitude;
            Origin = Info.Origin;
            ArrayPlot = new int[Columns, Rows];
            ArrayPlacedIndex = new int[Columns, Rows];
            ArrayExtra = new int[Columns, Rows];
            ArrayCode = new int[Columns, Rows];
            ArrayAltitude = new int[Columns, Rows];
            ListRiverOutside = new List<Point>();
            ListRiverInside = new List<Point>();
            Clear();
        }

        /// <summary>
        /// The town's river ends that lie on this grid.
        /// </summary>
        public void SetRiverEnds(List<GeoramaRiverEnd> ListEnd)
        {
            foreach (GeoramaRiverEnd ActiveEnd in ListEnd)
            {
                ListRiverOutside.Add(ActiveEnd.Outside);
                ListRiverInside.Add(ActiveEnd.Inside);
            }
        }

        /// <summary>
        /// CheckDelete's cells: a fixed river end inside the grid.
        /// </summary>
        public bool IsFixedRiverEnd(int X, int Y)
        {
            return ListRiverInside.Contains(new Point(X, Y));
        }

        public bool IsFixedRiverEnd(Vector3 Position)
        {
            return IsFixedRiverEnd(GetColumn(Position), GetRow(Position));
        }

        /// <summary>
        /// ChainWorkClear then CheckRiverChain: an unbroken run of river, bridge or mill cells, side to side, from the start cell to the target,
        /// within the 16 by 16 work table (so the off-grid ends at non-negative places are walked into, as dead ends).
        /// </summary>
        public bool CheckRiverChain(int StartX, int StartY, int TargetX, int TargetY)
        {
            return CheckRiverChain(new bool[ChainWorkSize, ChainWorkSize], StartX, StartY, TargetX, TargetY);
        }

        private bool CheckRiverChain(bool[,] ArrayVisited, int X, int Y, int TargetX, int TargetY)
        {
            if (X < 0 || Y < 0 || X >= ChainWorkSize || Y >= ChainWorkSize || ArrayVisited[X, Y])
            {
                return false;
            }

            ArrayVisited[X, Y] = true;
            if (!IsRiverJoin(X, Y))
            {
                return false;
            }

            if (X == TargetX && Y == TargetY)
            {
                return true;
            }

            return CheckRiverChain(ArrayVisited, X - 1, Y, TargetX, TargetY) || CheckRiverChain(ArrayVisited, X + 1, Y, TargetX, TargetY)
                || CheckRiverChain(ArrayVisited, X, Y - 1, TargetX, TargetY) || CheckRiverChain(ArrayVisited, X, Y + 1, TargetX, TargetY);
        }

        public void Clear()
        {
            for (int X = 0; X < Columns; ++X)
            {
                for (int Y = 0; Y < Rows; ++Y)
                {
                    ArrayPlot[X, Y] = NoPart;
                    ArrayPlacedIndex[X, Y] = NoPart;
                    ArrayExtra[X, Y] = NoExtra;
                    ArrayCode[X, Y] = NoCode;
                    ArrayAltitude[X, Y] = 0;
                }
            }
        }

        public int GetColumn(Vector3 Position)
        {
            return (int)((Position.X - Origin.X + CellNudge) / UnitSize);
        }

        public int GetRow(Vector3 Position)
        {
            return (int)((Position.Z - Origin.Z + CellNudge) / UnitSize);
        }

        /// <summary>
        /// CheckArea: whether a point is over the grid, its far edges included.
        /// </summary>
        public bool Contains(Vector3 Position)
        {
            return Position.X >= Origin.X && Position.Z >= Origin.Z && Position.X <= Origin.X + UnitSize * Columns && Position.Z <= Origin.Z + UnitSize * Rows;
        }

        /// <summary>
        /// CheckAreaRect: whether Width by Height cells centred on a point's cell are all on the grid.
        /// </summary>
        public bool ContainsRect(Vector3 Position, int Width, int Height)
        {
            int Left = GetColumn(Position) - (Width >> 1);
            int Top = GetRow(Position) - (Height >> 1);
            return Left >= 0 && Top >= 0 && Left + Width - 1 < Columns && Top + Height - 1 < Rows;
        }

        /// <summary>
        /// GetGrid: the north-west corner of a point's cell, at the grid's height.
        /// </summary>
        public Vector3 GetCellCorner(Vector3 Position)
        {
            return new Vector3(Origin.X + GetColumn(Position) * UnitSize, Origin.Y, Origin.Z + GetRow(Position) * UnitSize);
        }

        public bool IsCell(int X, int Y)
        {
            return X >= 0 && X < Columns && Y >= 0 && Y < Rows;
        }

        public int GetAltitudeUnits(int X, int Y)
        {
            if (!IsCell(X, Y))
            {
                return 0;
            }

            return ArrayAltitude[X, Y];
        }

        /// <summary>
        /// GetAlt: the ground's height on a cell, the grid's own off it.
        /// </summary>
        public float GetAltitude(int X, int Y)
        {
            if (!IsCell(X, Y))
            {
                return 0f;
            }

            return Origin.Y + ArrayAltitude[X, Y] * UnitAltitude;
        }

        public float GetAltitude(Vector3 Position)
        {
            return GetAltitude(GetColumn(Position), GetRow(Position));
        }

        public int GetPlacedIndex(int X, int Y)
        {
            if (!IsCell(X, Y))
            {
                return NoPart;
            }

            return ArrayPlacedIndex[X, Y];
        }

        public int GetPlacedIndex(Vector3 Position)
        {
            return GetPlacedIndex(GetColumn(Position), GetRow(Position));
        }

        public int GetPlot(int X, int Y)
        {
            if (!IsCell(X, Y))
            {
                return NoPart;
            }

            return ArrayPlot[X, Y];
        }

        /// <summary>
        /// GetPartsExtra: the kind of ground of the part on a cell (GeoramaMapInfo.PartSubtypes), -1 on a free cell or off the grid; a fixed
        /// river end's cell off the grid is river, as the channel of the scenery runs on there.
        /// </summary>
        public int GetExtra(int X, int Y)
        {
            if (ListRiverOutside.Contains(new Point(X, Y)))
            {
                return (int)GeoramaMapInfo.PartSubtypes.River;
            }

            if (!IsCell(X, Y))
            {
                return NoExtra;
            }

            return ArrayExtra[X, Y];
        }

        public int GetExtra(Vector3 Position)
        {
            return GetExtra(GetColumn(Position), GetRow(Position));
        }

        /// <summary>
        /// CEditArea::PickUpPoly: the ground the grid gives, two triangles a cell at the grid's height, each a hundredth of a cell wider on every
        /// side, save under flat cells (roads and the oasis), whose parts bring their own. Three positions a triangle, facing up.
        /// </summary>
        public List<Vector3> GetGroundTriangles()
        {
            List<Vector3> ListPosition = new List<Vector3>();
            float Overlap = GroundOverlap * UnitSize;
            float Span = UnitSize + 2f * Overlap;
            for (int X = 0; X < Columns; ++X)
            {
                for (int Y = 0; Y < Rows; ++Y)
                {
                    if (ArrayCode[X, Y] == GeoramaShape.FlatCell)
                    {
                        continue;
                    }

                    Vector3 First = new Vector3(Origin.X + X * UnitSize - Overlap, Origin.Y, Origin.Z + Y * UnitSize - Overlap);
                    Vector3 AlongX = First + new Vector3(Span, 0f, 0f);
                    Vector3 AlongZ = First + new Vector3(0f, 0f, Span);
                    Vector3 Far = First + new Vector3(Span, 0f, Span);
                    ListPosition.Add(First);
                    ListPosition.Add(AlongZ);
                    ListPosition.Add(AlongX);
                    ListPosition.Add(AlongX);
                    ListPosition.Add(AlongZ);
                    ListPosition.Add(Far);
                }
            }

            return ListPosition;
        }

        public int GetCode(int X, int Y)
        {
            if (!IsCell(X, Y))
            {
                return NoCode;
            }

            return ArrayCode[X, Y];
        }

        /// <summary>
        /// CEditArea::CheckParts: every cell of the turned part centred on the point's cell is on the grid, and a cell it stands on is free,
        /// though a part other than a road may stand on a road; a river or lake needs flat ground with no bridge, lake or crossing beside it,
        /// and a crossing needs a river cell.
        /// </summary>
        public bool CheckParts(GeoramaShape Shape, GeoramaMapInfo.PartSubtypes Subtype, Vector3 Position, int Turn)
        {
            int Column = GetColumn(Position);
            int Row = GetRow(Position);
            if (Subtype == GeoramaMapInfo.PartSubtypes.OnRiver)
            {
                return GetExtra(Column, Row) == (int)GeoramaMapInfo.PartSubtypes.River;
            }

            int Width = Shape.GetTurnedWidth(Turn);
            int Height = Shape.GetTurnedHeight(Turn);
            int Left = Column - (Width >> 1);
            int Top = Row - (Height >> 1);
            for (int I = 0; I < Width; ++I)
            {
                for (int J = 0; J < Height; ++J)
                {
                    int CellX = I + Left;
                    int CellY = J + Top;
                    if (!IsCell(CellX, CellY))
                    {
                        return false;
                    }

                    if (Shape.GetCell(I, J, Turn) == GeoramaShape.FreeCell)
                    {
                        continue;
                    }

                    bool IsOnRoad = GetExtra(CellX, CellY) == (int)GeoramaMapInfo.PartSubtypes.Road;
                    if ((Subtype == GeoramaMapInfo.PartSubtypes.Road || !IsOnRoad) && ArrayPlot[CellX, CellY] >= 0)
                    {
                        return false;
                    }
                }
            }

            if (Subtype == GeoramaMapInfo.PartSubtypes.River)
            {
                if (GetAltitudeUnits(Column, Row) > 0)
                {
                    return false;
                }

                int[] ArrayNeighbour = new int[] { GetExtra(Column + 1, Row), GetExtra(Column - 1, Row), GetExtra(Column, Row - 1), GetExtra(Column, Row + 1) };
                foreach (int Neighbour in ArrayNeighbour)
                {
                    if (Neighbour == (int)GeoramaMapInfo.PartSubtypes.Bridge || Neighbour == (int)GeoramaMapInfo.PartSubtypes.Lake
                        || Neighbour == (int)GeoramaMapInfo.PartSubtypes.OnRiver)
                    {
                        return false;
                    }
                }
            }

            if (Subtype == GeoramaMapInfo.PartSubtypes.Lake)
            {
                if (GetAltitudeUnits(Column, Row) > 0)
                {
                    return false;
                }

                for (int I = -1; I < Width + 1; ++I)
                {
                    for (int J = -1; J < Height + 1; ++J)
                    {
                        int Extra = GetExtra(I + Left, J + Top);
                        if (Extra == (int)GeoramaMapInfo.PartSubtypes.Bridge || Extra == (int)GeoramaMapInfo.PartSubtypes.River
                            || Extra == (int)GeoramaMapInfo.PartSubtypes.OnRiver)
                        {
                            return false;
                        }
                    }
                }
            }

            return true;
        }

        /// <summary>
        /// CEditArea::SetMapParts: the part's cells take its code; a cell below 0x80 raises the ground, one from 0x80 takes the part.
        /// </summary>
        public void SetParts(int PlacedIndex, GeoramaPlacedPart Part, Vector3 Position)
        {
            int Left = GetColumn(Position) - (Part.Width >> 1);
            int Top = GetRow(Position) - (Part.Height >> 1);
            for (int I = 0; I < Part.Width; ++I)
            {
                for (int J = 0; J < Part.Height; ++J)
                {
                    int Code = Part.GetCell(I, J);
                    int CellX = I + Left;
                    int CellY = J + Top;
                    if (Code == GeoramaShape.FreeCell || !IsCell(CellX, CellY))
                    {
                        continue;
                    }

                    ArrayCode[CellX, CellY] = Code;
                    if (Code < GeoramaShape.StandCell)
                    {
                        ArrayAltitude[CellX, CellY] = MathHelper.Clamp(ArrayAltitude[CellX, CellY] + Code, 0, MaximumAltitude);
                    }
                    else
                    {
                        ArrayPlot[CellX, CellY] = Part.Plot;
                        ArrayPlacedIndex[CellX, CellY] = PlacedIndex;
                        ArrayExtra[CellX, CellY] = (int)Part.Subtype;
                    }
                }
            }
        }

        /// <summary>
        /// CEditArea::DeleteMapParts: the part's cells are freed and the ground it raised comes down again. Returns the placed parts standing on
        /// lowered cells, which the caller (it holds them) moves down.
        /// </summary>
        public List<int> DeleteParts(GeoramaPlacedPart Part, Vector3 Position)
        {
            List<int> ListLowered = new List<int>();
            int Left = GetColumn(Position) - (Part.Width >> 1);
            int Top = GetRow(Position) - (Part.Height >> 1);
            for (int I = 0; I < Part.Width; ++I)
            {
                for (int J = 0; J < Part.Height; ++J)
                {
                    int Code = Part.GetCell(I, J);
                    int CellX = I + Left;
                    int CellY = J + Top;
                    if (Code == GeoramaShape.FreeCell || !IsCell(CellX, CellY))
                    {
                        continue;
                    }

                    if (Code < GeoramaShape.StandCell)
                    {
                        ArrayAltitude[CellX, CellY] = MathHelper.Clamp(ArrayAltitude[CellX, CellY] - Code, 0, MaximumAltitude);
                        if (ArrayPlacedIndex[CellX, CellY] >= 0 && !ListLowered.Contains(ArrayPlacedIndex[CellX, CellY]))
                        {
                            ListLowered.Add(ArrayPlacedIndex[CellX, CellY]);
                        }
                    }
                    else
                    {
                        ArrayPlot[CellX, CellY] = NoPart;
                        ArrayPlacedIndex[CellX, CellY] = NoPart;
                        ArrayExtra[CellX, CellY] = NoExtra;
                        ArrayCode[CellX, CellY] = NoCode;
                    }
                }
            }

            return ListLowered;
        }

        /// <summary>
        /// CEditArea::SetRoadParts: a road cell's shape and turn from its four neighbours (-Z, +X, +Z, -X), as (shape &lt;&lt; 4) | turn; -1 off
        /// the grid or on a cell that is not a road.
        /// </summary>
        public int GetRoadCode(int X, int Y)
        {
            if (!IsCell(X, Y) || GetExtra(X, Y) != (int)GeoramaMapInfo.PartSubtypes.Road)
            {
                return -1;
            }

            int Road = (int)GeoramaMapInfo.PartSubtypes.Road;
            bool[] ArrayNeighbour = new bool[] { GetExtra(X, Y - 1) == Road, GetExtra(X + 1, Y) == Road, GetExtra(X, Y + 1) == Road, GetExtra(X - 1, Y) == Road };
            return EncodeNeighbours(ArrayNeighbour, new int[] { 0, 3, 2, 1 }, new int[] { 1, 0, 3, 2 });
        }

        /// <summary>
        /// CEditArea::SetRiverParts: a river cell's shape and turn from its four neighbours (-Z, +X, +Z, -X), as GetRoadCode, a bridge or a
        /// part on the river joining it too, with the river's own turn tables (three ways 3, 2, 1, 0; corners 0, 3, 2, 1); -1 off the grid or
        /// on a cell that is not a river.
        /// </summary>
        public int GetRiverCode(int X, int Y)
        {
            if (!IsCell(X, Y) || GetExtra(X, Y) != (int)GeoramaMapInfo.PartSubtypes.River)
            {
                return -1;
            }

            bool[] ArrayNeighbour = new bool[] { IsRiverJoin(X, Y - 1), IsRiverJoin(X + 1, Y), IsRiverJoin(X, Y + 1), IsRiverJoin(X - 1, Y) };
            return EncodeNeighbours(ArrayNeighbour, new int[] { 3, 2, 1, 0 }, new int[] { 0, 3, 2, 1 });
        }

        private bool IsRiverJoin(int X, int Y)
        {
            int Extra = GetExtra(X, Y);
            return Extra == (int)GeoramaMapInfo.PartSubtypes.River || Extra == (int)GeoramaMapInfo.PartSubtypes.Bridge
                || Extra == (int)GeoramaMapInfo.PartSubtypes.OnRiver;
        }

        public static int GetRoadShape(int Code)
        {
            return (Code & ShapeMask) >> ShapeShift;
        }

        public static int GetRoadDirection(int Code)
        {
            return Code & DirectionMask;
        }

        /// <summary>
        /// EncodeNeighbors: four ways; three, turned by the missing one; two across, straight along X or Z; two at a corner, turned by its
        /// first side; one, an end turned toward it; none, alone.
        /// </summary>
        private static int EncodeNeighbours(bool[] ArrayNeighbour, int[] ArrayThreeWayDirection, int[] ArrayCornerDirection)
        {
            int[] ArrayEndDirection = new int[] { 2, 1, 0, 3 };
            int Count = 0;
            for (int S = 0; S < ArrayNeighbour.Length; ++S)
            {
                if (ArrayNeighbour[S])
                {
                    ++Count;
                }
            }

            if (Count == 4)
            {
                return Encode(FourWayShape, 0);
            }

            if (Count == 3)
            {
                for (int S = 0; S < ArrayNeighbour.Length; ++S)
                {
                    if (!ArrayNeighbour[S])
                    {
                        return Encode(ThreeWayShape, ArrayThreeWayDirection[S]);
                    }
                }
            }

            if (Count == 2)
            {
                if ((ArrayNeighbour[0] && ArrayNeighbour[2]) || (ArrayNeighbour[1] && ArrayNeighbour[3]))
                {
                    int StraightDirection = 0;
                    if (ArrayNeighbour[1])
                    {
                        StraightDirection = 1;
                    }

                    return Encode(StraightShape, StraightDirection);
                }

                int First = 3;
                for (int S = 0; S < 3; ++S)
                {
                    if (ArrayNeighbour[S] && ArrayNeighbour[S + 1])
                    {
                        First = S;
                        break;
                    }
                }

                return Encode(CornerShape, ArrayCornerDirection[First]);
            }

            if (Count == 1)
            {
                for (int S = 0; S < ArrayNeighbour.Length; ++S)
                {
                    if (ArrayNeighbour[S])
                    {
                        return Encode(EndShape, ArrayEndDirection[S]);
                    }
                }
            }

            return Encode(IsolatedShape, 0);
        }

        private static int Encode(int Shape, int Direction)
        {
            return ((Shape << ShapeShift) & ShapeMask) | (Direction & DirectionMask);
        }

        /// <summary>
        /// GetPartsRect: whether a placed part of the plot stands on a cell of the rectangle (columns X to X + Width, rows Y to Y + Height).
        /// </summary>
        /// <summary>
        /// GetPartsRect: the placed parts in the rectangle, each once, column by column.
        /// </summary>
        public List<int> GetPlacedIndicesInRect(int X, int Y, int Width, int Height)
        {
            List<int> ListIndex = new List<int>();
            for (int I = X; I < X + Width; ++I)
            {
                for (int J = Y; J < Y + Height; ++J)
                {
                    int Index = GetPlacedIndex(I, J);
                    if (Index >= 0 && !ListIndex.Contains(Index))
                    {
                        ListIndex.Add(Index);
                    }
                }
            }

            return ListIndex;
        }

        public bool HasPlotInRect(int Plot, int X, int Y, int Width, int Height)
        {
            for (int I = X; I < X + Width; ++I)
            {
                for (int J = Y; J < Y + Height; ++J)
                {
                    if (GetPlot(I, J) == Plot && GetPlacedIndex(I, J) >= 0)
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
