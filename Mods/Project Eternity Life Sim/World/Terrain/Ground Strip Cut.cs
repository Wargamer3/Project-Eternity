using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The part of a strip over the square of one chunk, cut along its edges. Past them, it would hide what is drawn for the chunk beside it.
    internal sealed class GroundStripCut
    {
        private readonly Vector3 Corner;
        private readonly float ChunkSize;
        private readonly List<Vector3> ListPosition;
        private readonly List<Vector3> ListNormal;
        private readonly List<Vector4> ListPaint;
        private readonly List<int> ListIndex;
        private readonly Dictionary<Vector3, int> DicPointByPosition;

        // The strip is read in the frame of the world. Corner is where the chunk starts in it.
        internal GroundStripCut(Vector3 Corner, float ChunkSize)
        {
            this.Corner = Corner;
            this.ChunkSize = ChunkSize;
            ListPosition = new List<Vector3>();
            ListNormal = new List<Vector3>();
            ListPaint = new List<Vector4>();
            ListIndex = new List<int>();
            DicPointByPosition = new Dictionary<Vector3, int>();
        }

        internal void AddFace(HeightVertex First, HeightVertex Second, HeightVertex Third)
        {
            First.Position -= Corner;
            Second.Position -= Corner;
            Third.Position -= Corner;
            Vector3 Low = Vector3.Min(First.Position, Vector3.Min(Second.Position, Third.Position));
            Vector3 High = Vector3.Max(First.Position, Vector3.Max(Second.Position, Third.Position));
            if (High.X <= 0f || High.Z <= 0f || Low.X >= ChunkSize || Low.Z >= ChunkSize)
            {
                return;
            }

            // Most faces lie over a single chunk.
            if (Low.X >= 0f && Low.Z >= 0f && High.X <= ChunkSize && High.Z <= ChunkSize)
            {
                ListIndex.Add(GetPoint(First));
                ListIndex.Add(GetPoint(Second));
                ListIndex.Add(GetPoint(Third));
                return;
            }

            List<HeightVertex> ListInside = new List<HeightVertex> { First, Second, Third };
            ListInside = KeepInside(ListInside, Vector3.UnitX, 0f);
            ListInside = KeepInside(ListInside, -Vector3.UnitX, ChunkSize);
            ListInside = KeepInside(ListInside, Vector3.UnitZ, 0f);
            ListInside = KeepInside(ListInside, -Vector3.UnitZ, ChunkSize);
            for (int V = 2; V < ListInside.Count; V++)
            {
                ListIndex.Add(GetPoint(ListInside[0]));
                ListIndex.Add(GetPoint(ListInside[V - 1]));
                ListIndex.Add(GetPoint(ListInside[V]));
            }
        }

        // The part of the face on the inner side of an edge. Inward points to that side.
        private static List<HeightVertex> KeepInside(List<HeightVertex> ListFace, Vector3 Inward, float Offset)
        {
            List<HeightVertex> ListInside = new List<HeightVertex>();
            for (int V = 0; V < ListFace.Count; V++)
            {
                HeightVertex Here = ListFace[V];
                HeightVertex Next = ListFace[(V + 1) % ListFace.Count];
                float HereAway = Vector3.Dot(Here.Position, Inward) + Offset;
                float NextAway = Vector3.Dot(Next.Position, Inward) + Offset;
                if (HereAway >= 0f)
                {
                    ListInside.Add(Here);
                }

                // Read from the inner point to the outer one, so the two faces along a side are cut at the same place.
                if (HereAway >= 0f && NextAway < 0f)
                {
                    ListInside.Add(GetPointBetween(Here, Next, HereAway / (HereAway - NextAway)));
                }
                else if (HereAway < 0f && NextAway >= 0f)
                {
                    ListInside.Add(GetPointBetween(Next, Here, NextAway / (NextAway - HereAway)));
                }
            }

            return ListInside;
        }

        private static HeightVertex GetPointBetween(HeightVertex Inner, HeightVertex Outer, float Share)
        {
            Vector3 Position = Vector3.Lerp(Inner.Position, Outer.Position, Share);
            Vector3 Normal = Vector3.Normalize(Vector3.Lerp(Inner.Normal, Outer.Normal, Share));
            return new HeightVertex(Position, Normal, Vector4.Lerp(Inner.Blend, Outer.Blend, Share));
        }

        private int GetPoint(HeightVertex FacePoint)
        {
            if (!DicPointByPosition.TryGetValue(FacePoint.Position, out int Point))
            {
                Point = ListPosition.Count;
                DicPointByPosition.Add(FacePoint.Position, Point);
                ListPosition.Add(FacePoint.Position);
                ListNormal.Add(FacePoint.Normal);
                ListPaint.Add(FacePoint.Blend);
            }

            return Point;
        }

        // Nothing is drawn of it when the strip does not come over the chunk.
        internal GroundStrip GetStrip()
        {
            return new GroundStrip(ListPosition.ToArray(), ListNormal.ToArray(), ListPaint.ToArray(), ListIndex.ToArray(), 0f);
        }
    }
}
