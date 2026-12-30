using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Follows the lines where a grid of values crosses a level, from one cell to the next.
    internal sealed class ContourTracer
    {
        private readonly float[] ArrayValue;
        private readonly int Columns;
        private readonly int Rows;
        private readonly float Level;
        // The one or two crossings each crossing leads to. A crossing is numbered after the grid edge it lies on.
        private readonly Dictionary<int, int> DicFirstLink;
        private readonly Dictionary<int, int> DicSecondLink;

        internal ContourTracer(float[] ArrayValue, int Columns, int Rows, float Level)
        {
            this.ArrayValue = ArrayValue;
            this.Columns = Columns;
            this.Rows = Rows;
            this.Level = Level;
            DicFirstLink = new Dictionary<int, int>();
            DicSecondLink = new Dictionary<int, int>();
        }

        // The lines, in columns and rows of the grid.
        internal List<List<Vector2>> Trace()
        {
            for (int R = 0; R + 1 < Rows; R++)
            {
                for (int C = 0; C + 1 < Columns; C++)
                {
                    LinkCell(C, R);
                }
            }

            List<List<Vector2>> ListLine = new List<List<Vector2>>();
            HashSet<int> SetFollowed = new HashSet<int>();
            // The open lines first, from one of their ends. What is left goes around.
            foreach (int Crossing in DicFirstLink.Keys)
            {
                if (!DicSecondLink.ContainsKey(Crossing) && !SetFollowed.Contains(Crossing))
                {
                    ListLine.Add(Follow(Crossing, SetFollowed));
                }
            }

            foreach (int Crossing in DicFirstLink.Keys)
            {
                if (!SetFollowed.Contains(Crossing))
                {
                    List<Vector2> ListPlace = Follow(Crossing, SetFollowed);
                    ListPlace.Add(ListPlace[0]);
                    ListLine.Add(ListPlace);
                }
            }

            return ListLine;
        }

        private List<Vector2> Follow(int Start, HashSet<int> SetFollowed)
        {
            List<Vector2> ListPlace = new List<Vector2>();
            int Crossing = Start;
            bool Ended = false;
            while (!Ended)
            {
                SetFollowed.Add(Crossing);
                ListPlace.Add(GetPlace(Crossing));
                int Next = DicFirstLink[Crossing];
                if (SetFollowed.Contains(Next) && DicSecondLink.ContainsKey(Crossing))
                {
                    Next = DicSecondLink[Crossing];
                }

                Ended = SetFollowed.Contains(Next);
                Crossing = Next;
            }

            return ListPlace;
        }

        private void LinkCell(int Column, int Row)
        {
            bool A = IsAbove(Column, Row);
            bool B = IsAbove(Column + 1, Row);
            bool C = IsAbove(Column + 1, Row + 1);
            bool D = IsAbove(Column, Row + 1);
            int Low = GetEdge(Column, Row, false);
            int Right = GetEdge(Column + 1, Row, true);
            int High = GetEdge(Column, Row + 1, false);
            int Left = GetEdge(Column, Row, true);
            if (A != B && B != C && C != D)
            {
                // Two opposite corners stand above: the middle of the cell tells which ones are joined.
                float Middle = (Read(Column, Row) + Read(Column + 1, Row) + Read(Column + 1, Row + 1) + Read(Column, Row + 1)) * 0.25f;
                if (Middle >= Level == A)
                {
                    Link(Low, Right);
                    Link(High, Left);
                }
                else
                {
                    Link(Low, Left);
                    Link(Right, High);
                }

                return;
            }

            List<int> ListCrossing = new List<int>();
            if (A != B)
            {
                ListCrossing.Add(Low);
            }
            if (B != C)
            {
                ListCrossing.Add(Right);
            }
            if (C != D)
            {
                ListCrossing.Add(High);
            }
            if (D != A)
            {
                ListCrossing.Add(Left);
            }

            if (ListCrossing.Count == 2)
            {
                Link(ListCrossing[0], ListCrossing[1]);
            }
        }

        private void Link(int First, int Second)
        {
            AddLink(First, Second);
            AddLink(Second, First);
        }

        private void AddLink(int From, int To)
        {
            if (DicFirstLink.ContainsKey(From))
            {
                DicSecondLink[From] = To;
            }
            else
            {
                DicFirstLink.Add(From, To);
            }
        }

        private float Read(int Column, int Row)
        {
            return ArrayValue[Row * Columns + Column];
        }

        private bool IsAbove(int Column, int Row)
        {
            return Read(Column, Row) >= Level;
        }

        // An edge starts at a sample and goes to the next column, or to the next row.
        private int GetEdge(int Column, int Row, bool ToNextRow)
        {
            int Edge = (Row * Columns + Column) * 2;
            if (ToNextRow)
            {
                return Edge + 1;
            }

            return Edge;
        }

        private Vector2 GetPlace(int Edge)
        {
            int Sample = Edge / 2;
            int Column = Sample % Columns;
            int Row = Sample / Columns;
            float From = ArrayValue[Sample];
            if (Edge % 2 == 1)
            {
                float NextRow = ArrayValue[Sample + Columns];
                return new Vector2(Column, Row + (Level - From) / (NextRow - From));
            }

            float NextColumn = ArrayValue[Sample + 1];
            return new Vector2(Column + (Level - From) / (NextColumn - From), Row);
        }
    }
}
