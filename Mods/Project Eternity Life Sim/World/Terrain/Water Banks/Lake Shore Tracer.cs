using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Follows the edges of a lake: the line where its ground crosses the level of its water, around the lake and around each of its islands. Where a river
    // joins it, the edge turns into the banks of the river. Between the samples of the ground that line goes straight, so it is evened out into a round one.
    internal sealed class LakeShoreTracer
    {
        // How far apart the columns are, in samples of the ground. The edge goes straight from one to the next, and a lake bends more than a river.
        private const float ColumnStep = 0.5f;
        // Over how many columns the edge is evened out, and how much of a small lake's radius that can be.
        private const float EvenColumns = 3f;
        private const float EvenRadiusShare = 0.35f;
        // How many times what the evening out takes away from the shape of the lake is given back.
        private const int ReturnPasses = 3;
        // The shortest edge worth a bank, in samples of the ground.
        private const float ShortestEdge = 10f;
        // Ground this far under the water where it ends, in samples: the round limit of a basin ends it, not the land.
        private const float OpenDepth = 0.04f;
        // How many columns a bank takes to go away beside a place without one.
        private const int EndColumns = 5;
        // How far past the limit of the lake its edge goes on along a river, in samples. The banks of the river itself start before the end.
        private const float RiverSamples = 7f;
        // Over how many columns the edge goes back to the ground's own line where it crosses into another chunk: the far ground shows no bank there.
        private const int CrossingColumns = 4;
        private const float CrossingDistance = 0.01f;

        private readonly CliffGround Ground;
        private readonly Lake ShoreLake;
        private readonly float Spacing;
        private readonly int FirstColumn;
        private readonly int FirstRow;
        private readonly int Columns;
        private readonly int Rows;
        // How deep the water is at each sample of the ground around the lake, under 0 out of it.
        private readonly float[] ArrayDepth;
        // The crossing the edge goes to after each one. A crossing is known by the two samples it lies between.
        private readonly Dictionary<long, long> DicNextCrossing;
        private readonly Dictionary<long, Vector2> DicPlaceByCrossing;

        // Ground must hold all the chunks of the lake.
        internal LakeShoreTracer(CliffGround Ground, Lake ShoreLake)
        {
            this.Ground = Ground;
            this.ShoreLake = ShoreLake;
            DicNextCrossing = new Dictionary<long, long>();
            DicPlaceByCrossing = new Dictionary<long, Vector2>();
            Vector2 Low = new Vector2(float.MaxValue);
            Vector2 High = new Vector2(float.MinValue);
            foreach (WaterVolume Basin in ShoreLake.ListBasin)
            {
                Vector2 Middle = new Vector2(Basin.Start.X, Basin.Start.Y);
                Low = Vector2.Min(Low, Middle - new Vector2(Basin.Radius));
                High = Vector2.Max(High, Middle + new Vector2(Basin.Radius));
            }

            WaterVolume FirstBasin = ShoreLake.ListBasin[0];
            Spacing = Ground.GetSpacing(FirstBasin.Start.X, FirstBasin.Start.Y);
            Low -= new Vector2(RiverSamples * Spacing);
            High += new Vector2(RiverSamples * Spacing);
            FirstColumn = Convert.ToInt32(MathF.Floor(Low.X / Spacing)) - 1;
            FirstRow = Convert.ToInt32(MathF.Floor(Low.Y / Spacing)) - 1;
            Columns = Convert.ToInt32(MathF.Ceiling(High.X / Spacing)) + 2 - FirstColumn;
            Rows = Convert.ToInt32(MathF.Ceiling(High.Y / Spacing)) + 2 - FirstRow;
            ArrayDepth = new float[Columns * Rows];
            for (int S = 0; S < ArrayDepth.Length; S++)
            {
                Vector2 Place = GetPlace(S);
                ShoreLake.GetSurface(Place, Ground.GetHeight(Place.X, Place.Y), RiverSamples * Spacing, out ArrayDepth[S]);
            }
        }

        private Vector2 GetPlace(int Sample)
        {
            return new Vector2(FirstColumn + Sample % Columns, FirstRow + Sample / Columns) * Spacing;
        }

        private float GetLevel(Vector2 Place)
        {
            return ShoreLake.GetSurface(Place, Ground.GetHeight(Place.X, Place.Y), RiverSamples * Spacing, out _);
        }

        internal List<WaterEdgeLine> GetEdges()
        {
            // The two faces of each square of the ground, cut as the ground draws them.
            for (int Z = 0; Z < Rows - 1; Z++)
            {
                for (int X = 0; X < Columns - 1; X++)
                {
                    int Corner = Z * Columns + X;
                    AddFace(Corner, Corner + 1, Corner + Columns);
                    AddFace(Corner + 1, Corner + Columns + 1, Corner + Columns);
                }
            }

            List<WaterEdgeLine> ListEdge = new List<WaterEdgeLine>();
            List<long> ListCrossing = new List<long>(DicNextCrossing.Keys);
            foreach (long FirstCrossing in ListCrossing)
            {
                List<Vector2> ListPlace = TakeLoop(FirstCrossing);
                float Length = GetLength(ListPlace);
                if (Length >= ShortestEdge * Spacing)
                {
                    ListEdge.Add(CreateEdge(ListPlace, Length));
                }
            }

            return ListEdge;
        }

        // The edge crosses a face that is wet on one side, with the water on its right.
        private void AddFace(int First, int Second, int Third)
        {
            int[] ArrayCorner = new int[] { First, Second, Third };
            long LeavingCrossing = -1;
            long EnteringCrossing = -1;
            for (int C = 0; C < ArrayCorner.Length; C++)
            {
                int From = ArrayCorner[C];
                int To = ArrayCorner[(C + 1) % ArrayCorner.Length];
                if (ArrayDepth[From] > 0f && ArrayDepth[To] <= 0f)
                {
                    LeavingCrossing = AddCrossing(From, To);
                }
                else if (ArrayDepth[From] <= 0f && ArrayDepth[To] > 0f)
                {
                    EnteringCrossing = AddCrossing(To, From);
                }
            }

            if (LeavingCrossing >= 0)
            {
                DicNextCrossing[LeavingCrossing] = EnteringCrossing;
            }
        }

        private long AddCrossing(int Wet, int Dry)
        {
            long Crossing = Math.Min(Wet, Dry) * Convert.ToInt64(ArrayDepth.Length) + Math.Max(Wet, Dry);
            float Share = ArrayDepth[Wet] / (ArrayDepth[Wet] - ArrayDepth[Dry]);
            DicPlaceByCrossing[Crossing] = Vector2.Lerp(GetPlace(Wet), GetPlace(Dry), Share);
            return Crossing;
        }

        // The places of the edge that goes through a crossing, or none when it is already taken.
        private List<Vector2> TakeLoop(long FirstCrossing)
        {
            List<Vector2> ListPlace = new List<Vector2>();
            long Crossing = FirstCrossing;
            while (DicNextCrossing.Remove(Crossing, out long NextCrossing))
            {
                ListPlace.Add(DicPlaceByCrossing[Crossing]);
                Crossing = NextCrossing;
            }

            return ListPlace;
        }

        private static float GetLength(List<Vector2> ListPlace)
        {
            float Length = 0f;
            for (int P = 0; P < ListPlace.Count; P++)
            {
                Length += Vector2.Distance(ListPlace[P], ListPlace[(P + 1) % ListPlace.Count]);
            }

            return Length;
        }

        private WaterEdgeLine CreateEdge(List<Vector2> ListPlace, float Length)
        {
            int Count = Convert.ToInt32(MathF.Round(Length / (Spacing * ColumnStep)));
            Vector2[] ArrayRough = GetEvenPlaces(ListPlace, Length / Count, Count);
            float[] ArrayRoundShare = SetCrossings(ListPlace, Length / Count, ArrayRough);
            float[] ArrayShare = GetShares(ArrayRough);
            Vector2[] ArrayRound = GetRoundPlaces(ArrayRough);
            for (int P = 0; P < Count; P++)
            {
                ArrayRound[P] = Vector2.Lerp(ArrayRough[P], ArrayRound[P], Math.Min(ArrayShare[P], ArrayRoundShare[P]));
            }

            WaterEdgeLine Edge = new WaterEdgeLine(true, -1f, float.MaxValue);
            for (int P = 0; P < Count; P++)
            {
                Vector2 Along = ArrayRound[(P + 1) % Count] - ArrayRound[(P + Count - 1) % Count];
                float Level = GetLevel(ArrayRound[P]);
                Edge.Add(ArrayRound[P], Vector2.Normalize(new Vector2(Along.Y, -Along.X)), Level, ArrayShare[P]);
            }

            return Edge;
        }

        // Places the same distance apart around the edge.
        private static Vector2[] GetEvenPlaces(List<Vector2> ListPlace, float Step, int Count)
        {
            Vector2[] ArrayPlace = new Vector2[Count];
            int Reach = 0;
            float Passed = 0f;
            for (int P = 0; P < Count; P++)
            {
                float Wanted = P * Step;
                float Length = Vector2.Distance(ListPlace[Reach], ListPlace[(Reach + 1) % ListPlace.Count]);
                while (Reach < ListPlace.Count - 1 && Passed + Length < Wanted)
                {
                    Passed += Length;
                    Reach++;
                    Length = Vector2.Distance(ListPlace[Reach], ListPlace[(Reach + 1) % ListPlace.Count]);
                }

                float Share = Math.Clamp((Wanted - Passed) / Math.Max(Length, 0.001f), 0f, 1f);
                ArrayPlace[P] = Vector2.Lerp(ListPlace[Reach], ListPlace[(Reach + 1) % ListPlace.Count], Share);
            }

            return ArrayPlace;
        }

        // Puts a column right on each place where the edge crosses into another chunk. Returns how much the edge can be evened out at each column, from 0 there.
        private float[] SetCrossings(List<Vector2> ListPlace, float Step, Vector2[] ArrayPlace)
        {
            float[] ArrayRoundShare = new float[ArrayPlace.Length];
            Array.Fill(ArrayRoundShare, 1f);
            float Passed = 0f;
            for (int L = 0; L < ListPlace.Count; L++)
            {
                if (ShoreLake.GetSideDistance(ListPlace[L]) < CrossingDistance)
                {
                    int Crossing = Convert.ToInt32(MathF.Round(Passed / Step));
                    ArrayPlace[Crossing % ArrayPlace.Length] = ListPlace[L];
                    for (int C = 1 - CrossingColumns; C < CrossingColumns; C++)
                    {
                        int Column = (Crossing + C + ArrayPlace.Length) % ArrayPlace.Length;
                        ArrayRoundShare[Column] = Math.Min(ArrayRoundShare[Column], RowFilter.Ease(MathF.Abs(C) / CrossingColumns));
                    }
                }

                Passed += Vector2.Distance(ListPlace[L], ListPlace[(L + 1) % ListPlace.Count]);
            }

            return ArrayRoundShare;
        }

        // Evening out a line pulls its bends inward. Evening out what is missing and giving it back leaves them where they were.
        private static Vector2[] GetRoundPlaces(Vector2[] ArrayPlace)
        {
            float[] ArrayX = new float[ArrayPlace.Length];
            float[] ArrayZ = new float[ArrayPlace.Length];
            for (int P = 0; P < ArrayPlace.Length; P++)
            {
                ArrayX[P] = ArrayPlace[P].X;
                ArrayZ[P] = ArrayPlace[P].Y;
            }

            float Sigma = Math.Min(EvenColumns, ArrayPlace.Length / MathHelper.TwoPi * EvenRadiusShare);
            ArrayX = GetEvenedValues(ArrayX, Sigma);
            ArrayZ = GetEvenedValues(ArrayZ, Sigma);
            Vector2[] ArrayRound = new Vector2[ArrayPlace.Length];
            for (int P = 0; P < ArrayPlace.Length; P++)
            {
                ArrayRound[P] = new Vector2(ArrayX[P], ArrayZ[P]);
            }

            return ArrayRound;
        }

        private static float[] GetEvenedValues(float[] ArrayValue, float Sigma)
        {
            float[] ArrayEven = RowFilter.Blur(ArrayValue, Sigma, true);
            for (int P = 0; P < ReturnPasses; P++)
            {
                float[] ArrayMissing = new float[ArrayValue.Length];
                for (int V = 0; V < ArrayValue.Length; V++)
                {
                    ArrayMissing[V] = ArrayValue[V] - ArrayEven[V];
                }

                ArrayMissing = RowFilter.Blur(ArrayMissing, Sigma, true);
                for (int V = 0; V < ArrayValue.Length; V++)
                {
                    ArrayEven[V] += ArrayMissing[V];
                }
            }

            return ArrayEven;
        }

        private float[] GetShares(Vector2[] ArrayPlace)
        {
            float[] ArrayOpen = new float[ArrayPlace.Length];
            for (int P = 0; P < ArrayPlace.Length; P++)
            {
                float Depth = GetLevel(ArrayPlace[P]) - Ground.GetHeight(ArrayPlace[P].X, ArrayPlace[P].Y);
                if (Depth > OpenDepth * Spacing || ShoreLake.IsUnderOtherWater(ArrayPlace[P]))
                {
                    ArrayOpen[P] = 1f;
                }
            }

            float[] ArrayShare = RowFilter.Blur(RowFilter.Highest(ArrayOpen, EndColumns, true), EndColumns * 0.5f, true);
            for (int P = 0; P < ArrayShare.Length; P++)
            {
                ArrayShare[P] = 1f - ArrayShare[P];
            }

            return ArrayShare;
        }
    }
}
