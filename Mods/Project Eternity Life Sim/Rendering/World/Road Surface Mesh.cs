using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class RoadSurfaceMesh
    {
        sealed class RoadEnd
        {
            public Vector2 Center;
            public float Heading;
            public float Overhang;
            public bool Crossing;
            public Vector2 Direction;
            public Vector2 Left;
            public Vector2 Right;
            public float LeftHeight;
            public float RightHeight;
        }

        readonly Dictionary<Vector2, List<RoadEnd>> DicEnds;
        readonly Dictionary<Vector2, int> DicVertices;
        readonly List<RoadEnd> ListSpanEnds;
        internal readonly List<Vector2> ListVertices;
        internal readonly List<int> ListIndices;
        internal readonly Dictionary<Vector2, float> DicShoulderHeights;

        internal RoadSurfaceMesh()
        {
            DicEnds = new Dictionary<Vector2, List<RoadEnd>>();
            DicVertices = new Dictionary<Vector2, int>();
            ListSpanEnds = new List<RoadEnd>();
            ListVertices = new List<Vector2>();
            ListIndices = new List<int>();
            DicShoulderHeights = new Dictionary<Vector2, float>();
        }

        internal static RoadSurfaceMesh FromRoutes(Vector2[][] ArrayRoutes, float Radius)
        {
            RoadSurfaceMesh Surface = new RoadSurfaceMesh();
            foreach (Vector2[] ArrayRoute in ArrayRoutes)
            {
                for (int P = 1; P < ArrayRoute.Length; P++)
                {
                    Surface.AddSpan(ArrayRoute[P - 1], ArrayRoute[P], Radius, 0f, true);
                }
            }
            Surface.JoinEnds();
            for (int E = 0; E < Surface.ListSpanEnds.Count; E += 2)
            {
                RoadEnd First = Surface.ListSpanEnds[E];
                RoadEnd Last = Surface.ListSpanEnds[E + 1];
                Surface.Face(First.Center, First.Right, Last.Left);
                Surface.Face(First.Center, Last.Left, Last.Center);
                Surface.Face(First.Center, Last.Center, Last.Right);
                Surface.Face(First.Center, Last.Right, First.Left);
            }
            return Surface;
        }

        // Whether a vertex is where spans meet, on the road's centre line, rather than on a shoulder.
        public bool IsJoint(Vector2 Position)
        {
            return DicEnds.ContainsKey(Position);
        }

        internal void AddTile(BuildingItem Tile, Vector2 Center, float Height, Vector2 Slope)
        {
            float Overhang = 4f;
            if (Tile.Interaction == RoadTile.FrontPathName)
            {
                Overhang = 0f;
            }
            if (Tile.Interaction == "Paved Road")
            {
                Overhang = 1f;
            }
            if (Tile.Interaction == "Bridge")
            {
                Overhang = 2f;
            }
            Vector2 Direction = new Vector2(-MathF.Sin(Tile.Angle), MathF.Cos(Tile.Angle));
            Vector2 Reach = Direction * (Tile.Length * 0.5f - Overhang);
            bool Crossing = Tile.Interaction == "Bridge" || Tile.Interaction == "Ford";
            AddSpan(Center - Reach, Center + Reach, Tile.Width * 0.5f, Overhang, false, Crossing, Height, Slope);
        }

        void AddSpan(Vector2 Start, Vector2 End, float Radius, float Overhang, bool DrawSpan, bool Crossing = false, float Height = 0f, Vector2 Slope = default)
        {
            if (DrawSpan)
            {
                Start = EndpointKey(Start);
                End = EndpointKey(End);
            }
            Vector2 Delta = End - Start;
            if (Delta.LengthSquared() < 0.0001f)
            {
                return;
            }
            Vector2 Direction = Vector2.Normalize(Delta);
            RoadEnd First = AddEnd(Start, Direction, Radius, Overhang);
            RoadEnd Last = AddEnd(End, -Direction, Radius, Overhang);
            First.Crossing = Crossing;
            Last.Crossing = Crossing;
            if (DrawSpan)
            {
                ListSpanEnds.Add(First);
                ListSpanEnds.Add(Last);
            }
            else
            {
                Vector2 Center = (Start + End) * 0.5f;
                First.LeftHeight = Height + Vector2.Dot(First.Left - Center, Slope);
                First.RightHeight = Height + Vector2.Dot(First.Right - Center, Slope);
                Last.LeftHeight = Height + Vector2.Dot(Last.Left - Center, Slope);
                Last.RightHeight = Height + Vector2.Dot(Last.Right - Center, Slope);
            }
        }

        static Vector2 EndpointKey(Vector2 At)
        {
            return new Vector2(MathF.Round(At.X * 64f), MathF.Round(At.Y * 64f)) / 64f;
        }

        RoadEnd AddEnd(Vector2 At, Vector2 Direction, float Radius, float Overhang)
        {
            // Reconstructing endpoints from saved tile transforms introduces sub-millimetre roundoff.
            Vector2 Key = EndpointKey(At);
            if (!DicEnds.TryGetValue(Key, out List<RoadEnd> ListEnds))
            {
                ListEnds = new List<RoadEnd>();
                DicEnds.Add(Key, ListEnds);
            }
            Vector2 Shoulder = new Vector2(-Direction.Y, Direction.X) * Radius;
            Vector2 Cap = At - Direction * Overhang;
            RoadEnd Joining = new RoadEnd { Center = At, Overhang = Overhang, Direction = Direction, Heading = MathF.Atan2(Direction.Y, Direction.X), Left = Cap + Shoulder, Right = Cap - Shoulder };
            ListEnds.Add(Joining);
            return Joining;
        }

        internal void JoinEnds()
        {
            foreach (KeyValuePair<Vector2, List<RoadEnd>> Joint in DicEnds)
            {
                List<RoadEnd> ListEnds = Joint.Value;
                if (ListEnds.Count < 2)
                {
                    continue;
                }
                if (ListSpanEnds.Count > 0 && ListEnds.Count == 2)
                {
                    RoadEnd First = ListEnds[0];
                    RoadEnd Second = ListEnds[1];
                    float Denominator = 1f - Vector2.Dot(First.Direction, Second.Direction);
                    if (Denominator >= 0.5f)
                    {
                        // Both spans reference this one cross-section, including its two shoulder indices.
                        Vector2 Shoulder = (First.Left - First.Center + Second.Center - Second.Left) / Denominator;
                        First.Left = Joint.Key + Shoulder;
                        First.Right = Joint.Key - Shoulder;
                        Second.Left = First.Right;
                        Second.Right = First.Left;
                        continue;
                    }
                }
                ListEnds.Sort((RoadEnd Left, RoadEnd Right) => Left.Heading.CompareTo(Right.Heading));
                RoadEnd Previous = ListEnds[ListEnds.Count - 1];
                float Heading = Previous.Heading - MathHelper.TwoPi;
                foreach (RoadEnd Next in ListEnds)
                {
                    float Gap = Next.Heading - Heading;
                    if (!Previous.Crossing && !Next.Crossing && Gap > MathHelper.Pi + 0.0001f && Gap < MathHelper.TwoPi - 0.0001f)
                    {
                        if (Vector2.Dot(Previous.Left - Joint.Key, Next.Direction) < -Next.Overhang || Vector2.Dot(Next.Right - Joint.Key, Previous.Direction) < -Previous.Overhang)
                        {
                            Face(Joint.Key, Previous.Left, Next.Right);
                            if (ListSpanEnds.Count == 0)
                            {
                                DicShoulderHeights[Previous.Left] = Previous.LeftHeight;
                                DicShoulderHeights[Next.Right] = Next.RightHeight;
                            }
                        }
                    }
                    Previous = Next;
                    Heading = Next.Heading;
                }
            }
        }

        void Face(Vector2 A, Vector2 B, Vector2 C)
        {
            float Cross = (B.X - A.X) * (C.Y - A.Y) - (B.Y - A.Y) * (C.X - A.X);
            if (MathF.Abs(Cross) < 0.0001f)
            {
                return;
            }
            if (Cross > 0f)
            {
                Vector2 Swap = C;
                C = B;
                B = Swap;
            }
            ListIndices.Add(Vertex(A));
            ListIndices.Add(Vertex(B));
            ListIndices.Add(Vertex(C));
        }

        internal Color[] Pixels(int Width, int Height, Color Ink)
        {
            byte[] ArrayCoverage = new byte[Width * Height];
            for (int I = 0; I < ListIndices.Count; I += 3)
            {
                Vector2 A = ListVertices[ListIndices[I]];
                Vector2 B = ListVertices[ListIndices[I + 1]];
                Vector2 C = ListVertices[ListIndices[I + 2]];
                Vector2 Minimum = Vector2.Min(A, Vector2.Min(B, C));
                Vector2 Maximum = Vector2.Max(A, Vector2.Max(B, C));
                int Left = Math.Max(0, Convert.ToInt32(MathF.Floor(Minimum.X)));
                int Top = Math.Max(0, Convert.ToInt32(MathF.Floor(Minimum.Y)));
                int Right = Math.Min(Width, Convert.ToInt32(MathF.Ceiling(Maximum.X)));
                int Bottom = Math.Min(Height, Convert.ToInt32(MathF.Ceiling(Maximum.Y)));
                for (int Y = Top; Y < Bottom; Y++)
                {
                    for (int X = Left; X < Right; X++)
                    {
                        for (int S = 0; S < 4; S++)
                        {
                            Vector2 Sample = new Vector2(X + 0.25f + (S % 2) * 0.5f, Y + 0.25f + (S / 2) * 0.5f);
                            if (InsideEdge(A, B, Sample) && InsideEdge(B, C, Sample) && InsideEdge(C, A, Sample))
                            {
                                ArrayCoverage[Y * Width + X] |= Convert.ToByte(1 << S);
                            }
                        }
                    }
                }
            }
            Color[] ArrayPixels = new Color[ArrayCoverage.Length];
            for (int P = 0; P < ArrayPixels.Length; P++)
            {
                ArrayPixels[P] = Ink * (System.Numerics.BitOperations.PopCount(Convert.ToUInt32(ArrayCoverage[P])) * 0.25f);
            }
            return ArrayPixels;
        }

        static bool InsideEdge(Vector2 A, Vector2 B, Vector2 Sample)
        {
            return (B.X - A.X) * (Sample.Y - A.Y) <= (B.Y - A.Y) * (Sample.X - A.X);
        }

        int Vertex(Vector2 At)
        {
            if (!DicVertices.TryGetValue(At, out int Index))
            {
                Index = ListVertices.Count;
                DicVertices.Add(At, Index);
                ListVertices.Add(At);
            }
            return Index;
        }
    }
}
