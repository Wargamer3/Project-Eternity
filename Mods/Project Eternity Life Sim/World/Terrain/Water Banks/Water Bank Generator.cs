using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Builds the banks of the rivers and the lakes over some chunks, from the ground those chunks have now. They are drawn with the ground, over it.
    internal sealed class WaterBankGenerator
    {
        private const int LongestStrip = 100;
        // How many columns past the chunks are read, so the banks go on evenly into the next chunk.
        private const int MarginColumns = 40;

        private readonly WorldSlot Slot;
        private readonly List<Point> ListCell;
        private readonly CliffGround RiverGround;
        private readonly List<Lake> ListLake;
        private readonly WaterBankWalls Walls;
        private readonly Dictionary<Point, List<GroundStrip>> DicBankByCell;

        internal WaterBankGenerator(WorldSlot Slot, List<Point> ListCell)
        {
            this.Slot = Slot;
            this.ListCell = ListCell;
            RiverGround = new CliffGround(Slot, ListCell);
            ListLake = Lake.GetLakes(Slot, ListCell);
            Walls = new WaterBankWalls(Slot, ListCell);
            DicBankByCell = new Dictionary<Point, List<GroundStrip>>();
            foreach (Point Cell in ListCell)
            {
                DicBankByCell[Cell] = new List<GroundStrip>();
            }
        }

        internal Dictionary<Point, List<GroundStrip>> Build()
        {
            HashSet<Guid> SetBuiltRiver = new HashSet<Guid>();
            foreach (Point Cell in ListCell)
            {
                // The bank of a river can come over a chunk its water does not reach.
                for (int N = 0; N < 9; N++)
                {
                    Point RiverCell = new Point(Cell.X + N % 3 - 1, Cell.Y + N / 3 - 1);
                    if (Slot.Holds(RiverCell.X, RiverCell.Y))
                    {
                        AddRivers(RiverCell, SetBuiltRiver);
                    }
                }
            }

            foreach (Lake BuiltLake in ListLake)
            {
                AddLake(BuiltLake);
            }

            return DicBankByCell;
        }

        private void AddRivers(Point Cell, HashSet<Guid> SetBuiltRiver)
        {
            foreach (WaterVolume River in WorldStream.ChunkAt(Cell.X, Cell.Y, true).Water)
            {
                // Each chunk a river crosses holds its whole course.
                if (River.Course == null || !SetBuiltRiver.Add(River.Course.Id))
                {
                    continue;
                }

                foreach (WaterEdgeLine Edge in RiverEdges.GetEdges(River, new Vector2(Cell.X, Cell.Y) * Slot.ChunkSize, RiverGround, ListLake))
                {
                    AddEdge(Edge, RiverGround);
                }
            }
        }

        // The edge of a lake is known from all its ground, wherever the chunks to build are.
        private void AddLake(Lake BuiltLake)
        {
            if (BuiltLake.IsInPit())
            {
                return;
            }

            CliffGround LakeGround = new CliffGround(Slot, BuiltLake.SetCell);
            foreach (WaterEdgeLine Edge in new LakeShoreTracer(LakeGround, BuiltLake).GetEdges())
            {
                AddEdge(Edge, LakeGround);
            }
        }

        private void AddEdge(WaterEdgeLine Edge, CliffGround Ground)
        {
            int Column = 0;
            while (Column < Edge.GetColumnCount())
            {
                if (GetBuiltCells(Edge, Ground, Column, Column).Count == 0)
                {
                    Column++;
                    continue;
                }

                int FirstColumn = Column;
                while (Column < Edge.GetColumnCount() && GetBuiltCells(Edge, Ground, Column, Column).Count > 0)
                {
                    Column++;
                }

                AddPart(Edge, Ground, FirstColumn, Column);
            }
        }

        // The chunks to build that the bank can come over between two columns.
        private List<Point> GetBuiltCells(WaterEdgeLine Edge, CliffGround Ground, int First, int Last)
        {
            Vector2 Low = new Vector2(float.MaxValue);
            Vector2 High = new Vector2(float.MinValue);
            for (int C = First; C <= Last; C++)
            {
                Vector2 Place = Edge.GetPlace(C);
                Vector2 Reach = new Vector2(Ground.GetSpacing(Place.X, Place.Y) * WaterBankSurface.FarthestRow);
                Low = Vector2.Min(Low, Place - Reach);
                High = Vector2.Max(High, Place + Reach);
            }

            Point LowCell = GetCell(Low);
            Point HighCell = GetCell(High);
            List<Point> ListBuiltCell = new List<Point>();
            for (int Z = LowCell.Y; Z <= HighCell.Y; Z++)
            {
                for (int X = LowCell.X; X <= HighCell.X; X++)
                {
                    if (DicBankByCell.ContainsKey(new Point(X, Z)))
                    {
                        ListBuiltCell.Add(new Point(X, Z));
                    }
                }
            }

            return ListBuiltCell;
        }

        // The part of the edge between two columns whose chunks all get their banks. End is the column after the last one.
        private void AddPart(WaterEdgeLine Edge, CliffGround Ground, int First, int End)
        {
            int FirstRead = First - MarginColumns;
            int EndRead = End + MarginColumns;
            int Last = End;
            if (!Edge.IsClosed)
            {
                FirstRead = Math.Max(0, FirstRead);
                EndRead = Math.Min(Edge.GetColumnCount(), EndRead);
                Last = Math.Min(End, EndRead - 1);
            }

            if (EndRead - FirstRead < 2)
            {
                return;
            }

            AddStrips(Edge, Ground, new WaterBankSurface(Ground, Walls, Edge, FirstRead, EndRead - FirstRead), FirstRead, First, Last);
        }

        private void AddStrips(WaterEdgeLine Edge, CliffGround Ground, WaterBankSurface Bank, int FirstRead, int First, int Last)
        {
            int Column = First;
            while (Column < Last)
            {
                if (!Bank.IsStanding(Column - FirstRead) && !Bank.IsStanding(Column + 1 - FirstRead))
                {
                    Column++;
                    continue;
                }

                // The strips are cut at the same columns whatever the chunks to build are, so banks built again are the same ones.
                int StripFirst = Column;
                int StripEnd = Math.Min(Last, (Column / LongestStrip + 1) * LongestStrip);
                while (Column < StripEnd && (Bank.IsStanding(Column - FirstRead) || Bank.IsStanding(Column + 1 - FirstRead)))
                {
                    Column++;
                }

                foreach (Point Cell in GetBuiltCells(Edge, Ground, StripFirst, Column))
                {
                    Vector3 Corner = new Vector3(Cell.X * Slot.ChunkSize, 0f, Cell.Y * Slot.ChunkSize);
                    GroundStrip Strip = Bank.GetStrip(StripFirst - FirstRead, Column - FirstRead, Corner, Slot.ChunkSize);
                    if (Strip.IsDrawn())
                    {
                        DicBankByCell[Cell].Add(Strip);
                    }
                }
            }
        }

        private Point GetCell(Vector2 Place)
        {
            return new Point(Convert.ToInt32(MathF.Floor(Place.X / Slot.ChunkSize)), Convert.ToInt32(MathF.Floor(Place.Y / Slot.ChunkSize)));
        }
    }
}
