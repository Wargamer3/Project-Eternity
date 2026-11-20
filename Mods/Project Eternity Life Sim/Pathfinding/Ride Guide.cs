using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The road line from the rider to a town or a person. It follows the saved road where one connects.
    /// The near piece is drawn only on ground already open. Heights ahead still open without trees, physics, or people.
    /// </summary>
    public static class RideGuide
    {
        public const float Pass = 240f;
        const float HalfWidth = 20f;
        const float Lift = 12f;
        const int OpenLimit = 6;

        static readonly List<Vector2> Points;
        static readonly List<int> AheadX;
        static readonly List<int> AheadZ;
        static int Next;
        static int Stamp;
        static string Label = string.Empty;
        static float LastX;
        static float LastZ;
        static bool HasLast;
        static readonly List<Vector2> Scratch;
        static VertexBuffer Vertices;
        static IndexBuffer Indices;
        static int Triangles;
        static bool MeshReady;
        static int BuiltStamp = -1;
        static int BuiltX;
        static int BuiltZ;
        static VertexBuffer NearVertices;
        static IndexBuffer NearIndices;
        static int NearTriangles;
        static bool NearReady;
        static int NearStamp = -1;
        static int NearX;
        static int NearZ;
        static int NearOpen;

        static readonly List<Vector2> ScratchLink;
        static readonly List<Walk> Search;

        public static bool Active
        {
            get
            {
                return Next < Points.Count;
            }
        }

        public static string Name
        {
            get
            {
                return Label;
            }
        }

        static RideGuide()
        {
            Points = new List<Vector2>();
            AheadX = new List<int>();
            AheadZ = new List<int>();
            Scratch = new List<Vector2>();
            ScratchLink = new List<Vector2>();
            Search = new List<Walk>();
        }


        public static bool Aim(PlayerCharacter Who, float ToX, float ToZ, string Called)
        {
            float X;
            float Z;
            if (!WorldOf(Who, out X, out Z))
            {
                return false;
            }

            return Aim(TownLife.Book, X, Z, ToX, ToZ, Called);
        }

        public static bool Aim(TownBook Book, float FromX, float FromZ, float ToX, float ToZ, string Called)
        {
            Points.Clear();
            Next = 0;
            Label = string.Empty;
            Stamp++;
            if (Book == null || !Book.Ride(FromX, FromZ, ToX, ToZ, Points))
            {
                Points.Clear();
                return false;
            }

            if (Called != null)
            {
                Label = Called;
            }
            else
            {
                Label = string.Empty;
            }
            Bend(Points, RoadRibbon.Routes, Scratch);
            if (Scratch.Count >= 2)
            {
                Points.Clear();
                Points.AddRange(Scratch);
            }

            LastX = FromX;
            LastZ = FromZ;
            HasLast = true;
            Trim(FromX, FromZ);
            return Active;
        }

        public static void Bend(IList<Vector2> Stops, Vector2[][] Routes, List<Vector2> Into)
        {
            if (Into == null)
            {
                return;
            }

            Into.Clear();
            if (Stops == null || Stops.Count == 0)
            {
                return;
            }

            Push(Into, Stops[0]);
            for (int S = 1; S < Stops.Count; S++)
            {
                if (Link(Stops[S - 1], Stops[S], Routes, ScratchLink))
                {
                    for (int P = 0; P < ScratchLink.Count; P++)
                    {
                        Push(Into, ScratchLink[P]);
                    }
                }

                Push(Into, Stops[S]);
            }
        }

        public static bool Link(Vector2 From, Vector2 To, Vector2[][] Routes, List<Vector2> Into)
        {
            if (Into == null)
            {
                return false;
            }

            Into.Clear();
            if (Routes == null || Routes.Length == 0)
            {
                return false;
            }

            float Reach2 = RoadRibbon.OnRoad * RoadRibbon.OnRoad;
            float Join2 = RoadRibbon.Join * RoadRibbon.Join;
            Search.Clear();
            bool[] ArraySeen = new bool[Routes.Length * 2];
            for (int R = 0; R < Routes.Length; R++)
            {
                Vector2[] ArrayLine = Routes[R];
                if (ArrayLine == null || ArrayLine.Length < 2)
                {
                    continue;
                }

                int Near = Nearest(ArrayLine, From, 0, ArrayLine.Length - 1, 1, Reach2);
                if (Near < 0)
                {
                    continue;
                }

                if (Near < ArrayLine.Length - 1)
                {
                    Seed(ArraySeen, R, true, Near, -1);
                }

                if (Near > 0)
                {
                    Seed(ArraySeen, R, false, Near, -1);
                }
            }

            for (int S = 0; S < Search.Count; S++)
            {
                Walk Step = Search[S];
                Vector2[] ArrayLine = Routes[Step.Span];
                int Dir;
                if (Step.TowardEnd)
                {
                    Dir = 1;
                }
                else
                {
                    Dir = -1;
                }
                int Exit;
                if (Step.TowardEnd)
                {
                    Exit = ArrayLine.Length - 1;
                }
                else
                {
                    Exit = 0;
                }
                int Goal = Nearest(ArrayLine, To, Step.Entry, Exit, Dir, Reach2);
                if (Goal >= 0)
                {
                    Write(Routes, S, Goal, Into);
                    return Into.Count > 0;
                }

                Vector2 End = ArrayLine[Exit];
                for (int R = 0; R < Routes.Length; R++)
                {
                    Vector2[] ArrayOther = Routes[R];
                    if (R == Step.Span || ArrayOther == null || ArrayOther.Length < 2)
                    {
                        continue;
                    }

                    if (Vector2.DistanceSquared(End, ArrayOther[0]) <= Join2)
                    {
                        Seed(ArraySeen, R, true, 0, S);
                    }

                    if (Vector2.DistanceSquared(End, ArrayOther[ArrayOther.Length - 1]) <= Join2)
                    {
                        Seed(ArraySeen, R, false, ArrayOther.Length - 1, S);
                    }
                }
            }

            return false;
        }

        public static bool Overlap(Vector2 A, Vector2 B, float MinX, float MinZ, float MaxX, float MaxZ, out Vector2 Left, out Vector2 Right)
        {
            float DX = B.X - A.X;
            float DZ = B.Y - A.Y;
            float T0 = 0f;
            float T1 = 1f;
            if (!Slice(-DX, A.X - MinX, ref T0, ref T1) || !Slice(DX, MaxX - A.X, ref T0, ref T1) || !Slice(-DZ, A.Y - MinZ, ref T0, ref T1) || !Slice(DZ, MaxZ - A.Y, ref T0, ref T1))
            {
                Left = A;
                Right = B;
                return false;
            }

            Left = new Vector2(A.X + DX * T0, A.Y + DZ * T0);
            Right = new Vector2(A.X + DX * T1, A.Y + DZ * T1);
            return Vector2.DistanceSquared(Left, Right) > 1f;
        }

        public static void Clear()
        {
            if (Points.Count == 0 && Next == 0)
            {
                return;
            }

            Points.Clear();
            Next = 0;
            Label = string.Empty;
            Stamp++;
        }

        public static void Follow(PlayerCharacter Who)
        {
            float X;
            float Z;
            if (!WorldOf(Who, out X, out Z))
            {
                return;
            }

            LastX = X;
            LastZ = Z;
            HasLast = true;
            Trim(X, Z);
        }

        public static void Survey(PlayerCharacter Who, float Lead)
        {
            float X;
            float Z;
            if (!Active || WorldStream.Slot == null || !WorldOf(Who, out X, out Z))
            {
                return;
            }

            Chunks(Remaining(X, Z), Lead, WorldStream.Slot.ChunkSize, AheadX, AheadZ);
            for (int A = 0; A < AheadX.Count; A++)
            {
                WorldStream.Survey(AheadX[A], AheadZ[A]);
            }
        }

        public static void Trim(float X, float Z)
        {
            int Was = Next;
            while (Next < Points.Count)
            {
                float DX = Points[Next].X - X;
                float DZ = Points[Next].Y - Z;
                if (DX * DX + DZ * DZ > Pass * Pass)
                {
                    break;
                }

                Next++;
            }

            if (Next >= Points.Count)
            {
                Points.Clear();
                Next = 0;
                Label = string.Empty;
                Stamp++;
                return;
            }

            if (Next != Was)
            {
                Stamp++;
            }
        }

        public static Vector2[] Remaining(float X, float Z)
        {
            if (Next >= Points.Count)
            {
                return Array.Empty<Vector2>();
            }

            Vector2[] ArrayLine = new Vector2[Points.Count - Next + 1];
            ArrayLine[0] = new Vector2(X, Z);
            for (int P = Next; P < Points.Count; P++)
            {
                ArrayLine[P - Next + 1] = Points[P];
            }

            return ArrayLine;
        }

        public static void Chunks(Vector2[] Line, float Lead, float ChunkSize, List<int> Xs, List<int> Zs)
        {
            if (Xs == null || Zs == null)
            {
                return;
            }

            Xs.Clear();
            Zs.Clear();
            if (Line == null || Line.Length < 2 || Lead <= 0f || ChunkSize < 1f)
            {
                return;
            }

            int HomeX = (int)Math.Floor(Line[0].X / ChunkSize);
            int HomeZ = (int)Math.Floor(Line[0].Y / ChunkSize);
            float Left = Lead;
            for (int L = 1; L < Line.Length && Left > 0f && Xs.Count < OpenLimit; L++)
            {
                float DX = Line[L].X - Line[L - 1].X;
                float DZ = Line[L].Y - Line[L - 1].Y;
                float Len = (float)Math.Sqrt(DX * DX + DZ * DZ);
                if (Len < 1f)
                {
                    continue;
                }

                float Use;
                if (Len < Left)
                {
                    Use = Len;
                }
                else
                {
                    Use = Left;
                }
                int Steps = (int)Math.Ceiling(Use / (ChunkSize * 0.5f));
                if (Steps < 1)
                {
                    Steps = 1;
                }

                for (int X = 1; X <= Steps && Xs.Count < OpenLimit; X++)
                {
                    float T = X / (float)Steps * (Use / Len);
                    int CX = (int)Math.Floor((Line[L - 1].X + DX * T) / ChunkSize);
                    int CZ = (int)Math.Floor((Line[L - 1].Y + DZ * T) / ChunkSize);
                    if ((CX == HomeX && CZ == HomeZ) || Listed(Xs, Zs, CX, CZ))
                    {
                        continue;
                    }

                    Xs.Add(CX);
                    Zs.Add(CZ);
                }

                Left -= Use;
            }
        }

        public static bool WorldOf(PlayerCharacter Who, out float X, out float Z)
        {
            X = 0f;
            Z = 0f;
            MapInfo Chunk;
            if (Who == null || Who.SharedMapContex == null)
            {
                Chunk = null;
            }
            else
            {
                Chunk = Who.SharedMapContex.CurrentMapInfo;
            }
            if (Chunk == null || Chunk.MapMapContainer == null)
            {
                return false;
            }

            X = (float)(Chunk.MapMapContainer.OffsetX + Who.Position.X);
            Z = (float)(Chunk.MapMapContainer.OffsetY + Who.Position.Y);
            return true;
        }

        public static void Draw(GraphicsDevice Device, Matrix View, Matrix Projection, Vector3 Origin, float FogStart, float FogSpan, Vector3 FogTint, PlayerCharacter Who)
        {
            if (Device == null || !Active || !HorizonSheet.Ready)
            {
                Release();
                return;
            }

            float X = LastX;
            float Z = LastZ;
            float LiveX;
            float LiveZ;
            if (WorldOf(Who, out LiveX, out LiveZ))
            {
                X = LiveX;
                Z = LiveZ;
            }
            else if (!HasLast)
            {
                return;
            }

            int CellX = (int)Math.Floor(X / 64f);
            int CellZ = (int)Math.Floor(Z / 64f);
            if (!MeshReady || BuiltStamp != Stamp || BuiltX != CellX || BuiltZ != CellZ)
            {
                Rebuild(Device, Remaining(X, Z));
                BuiltStamp = Stamp;
                BuiltX = CellX;
                BuiltZ = CellZ;
            }

            if (!MeshReady)
            {
                return;
            }

            HeightDraw.DrawSheet(Device, Vertices, Indices, Triangles, View, Projection, Origin, FogStart, FogSpan, FogTint);
        }

        public static void DrawNear(GraphicsDevice Device, Matrix View, Matrix Projection, IList<MapInfo> Open, PlayerCharacter Who)
        {
            if (Device == null || !Active || Open == null || Open.Count == 0)
            {
                ReleaseNear();
                return;
            }

            float X = LastX;
            float Z = LastZ;
            float LiveX;
            float LiveZ;
            if (WorldOf(Who, out LiveX, out LiveZ))
            {
                X = LiveX;
                Z = LiveZ;
            }
            else if (!HasLast)
            {
                return;
            }

            int CellX = (int)Math.Floor(X / 64f);
            int CellZ = (int)Math.Floor(Z / 64f);
            int Mark = Open.Count;
            for (int O = 0; O < Open.Count; O++)
            {
                MapInfo Info = Open[O];
                if (Info != null)
                {
                    Mark = Mark * 31 + Info.ChunkX * 17 + Info.ChunkZ;
                }
            }

            if (!NearReady || NearStamp != Stamp || NearX != CellX || NearZ != CellZ || NearOpen != Mark)
            {
                RebuildNear(Device, Remaining(X, Z), Open);
                NearStamp = Stamp;
                NearX = CellX;
                NearZ = CellZ;
                NearOpen = Mark;
            }

            if (!NearReady)
            {
                return;
            }

            Vector3 Origin = new Vector3(-(float)WorldAnchor.X, 0f, -(float)WorldAnchor.Z);
            HeightDraw.DrawSheet(Device, NearVertices, NearIndices, NearTriangles, View, Projection, Origin, 520f, 1400f, SkyDraw.FogColor);
        }

        static void Rebuild(GraphicsDevice Device, Vector2[] Line)
        {
            Release();
            if (Line == null || Line.Length < 2)
            {
                return;
            }

            List<HeightVertex> ListMesh = new List<HeightVertex>();
            List<int> ListTris = new List<int>();
            Vector4 Ink = new Vector4(0.05f, 0.45f, 0.05f, 0.45f);
            for (int L = 0; L < Line.Length - 1; L++)
            {
                Vector2 A = Line[L];
                Vector2 B = Line[L + 1];
                Vector2 Delta = B - A;
                if (Delta.LengthSquared() < 1f)
                {
                    continue;
                }

                float HeightA;
                float HeightB;
                if (!HorizonSheet.HeightAt(A.X, A.Y, out HeightA) || !HorizonSheet.HeightAt(B.X, B.Y, out HeightB))
                {
                    continue;
                }

                Delta.Normalize();
                Vector2 Side = new Vector2(-Delta.Y, Delta.X) * HalfWidth;
                int Base = ListMesh.Count;
                ListMesh.Add(new HeightVertex(new Vector3(A.X + Side.X, HeightA + Lift, A.Y + Side.Y), Vector3.Up, Ink));
                ListMesh.Add(new HeightVertex(new Vector3(A.X - Side.X, HeightA + Lift, A.Y - Side.Y), Vector3.Up, Ink));
                ListMesh.Add(new HeightVertex(new Vector3(B.X + Side.X, HeightB + Lift, B.Y + Side.Y), Vector3.Up, Ink));
                ListMesh.Add(new HeightVertex(new Vector3(B.X - Side.X, HeightB + Lift, B.Y - Side.Y), Vector3.Up, Ink));
                ListTris.Add(Base);
                ListTris.Add(Base + 2);
                ListTris.Add(Base + 1);
                ListTris.Add(Base + 1);
                ListTris.Add(Base + 2);
                ListTris.Add(Base + 3);
            }

            if (ListTris.Count < 3)
            {
                return;
            }

            Vertices = new VertexBuffer(Device, HeightVertex.Declaration, ListMesh.Count, BufferUsage.WriteOnly);
            Vertices.SetData(ListMesh.ToArray());
            Indices = new IndexBuffer(Device, IndexElementSize.ThirtyTwoBits, ListTris.Count, BufferUsage.WriteOnly);
            Indices.SetData(ListTris.ToArray());
            Triangles = ListTris.Count / 3;
            MeshReady = true;
        }

        static void RebuildNear(GraphicsDevice Device, Vector2[] Line, IList<MapInfo> Open)
        {
            ReleaseNear();
            if (Line == null || Line.Length < 2)
            {
                return;
            }

            List<HeightVertex> ListMesh = new List<HeightVertex>();
            List<int> ListTris = new List<int>();
            Vector4 Ink = new Vector4(0.05f, 0.45f, 0.05f, 0.45f);
            for (int L = 0; L < Line.Length - 1; L++)
            {
                for (int O = 0; O < Open.Count; O++)
                {
                    MapInfo Info = Open[O];
                    if (Info == null || !Info.BodyReady || Info.Heights == null || Info.MapMapContainer == null)
                    {
                        continue;
                    }

                    float MinX = (float)Info.MapMapContainer.OffsetX;
                    float MinZ = (float)Info.MapMapContainer.OffsetY;
                    float MaxX = MinX + Info.MapMapContainer.SpanX;
                    float MaxZ = MinZ + Info.MapMapContainer.SpanY;
                    Vector2 A;
                    Vector2 B;
                    if (!Overlap(Line[L], Line[L + 1], MinX, MinZ, MaxX, MaxZ, out A, out B))
                    {
                        continue;
                    }

                    float HeightA;
                    float HeightB;
                    if (!Ground(Info, A.X, A.Y, out HeightA) || !Ground(Info, B.X, B.Y, out HeightB))
                    {
                        continue;
                    }

                    Vector2 Delta = B - A;
                    Delta.Normalize();
                    Vector2 Side = new Vector2(-Delta.Y, Delta.X) * HalfWidth;
                    int Base = ListMesh.Count;
                    ListMesh.Add(new HeightVertex(new Vector3(A.X + Side.X, HeightA + Lift, A.Y + Side.Y), Vector3.Up, Ink));
                    ListMesh.Add(new HeightVertex(new Vector3(A.X - Side.X, HeightA + Lift, A.Y - Side.Y), Vector3.Up, Ink));
                    ListMesh.Add(new HeightVertex(new Vector3(B.X + Side.X, HeightB + Lift, B.Y + Side.Y), Vector3.Up, Ink));
                    ListMesh.Add(new HeightVertex(new Vector3(B.X - Side.X, HeightB + Lift, B.Y - Side.Y), Vector3.Up, Ink));
                    ListTris.Add(Base);
                    ListTris.Add(Base + 2);
                    ListTris.Add(Base + 1);
                    ListTris.Add(Base + 1);
                    ListTris.Add(Base + 2);
                    ListTris.Add(Base + 3);
                }
            }

            if (ListTris.Count < 3)
            {
                return;
            }

            NearVertices = new VertexBuffer(Device, HeightVertex.Declaration, ListMesh.Count, BufferUsage.WriteOnly);
            NearVertices.SetData(ListMesh.ToArray());
            NearIndices = new IndexBuffer(Device, IndexElementSize.ThirtyTwoBits, ListTris.Count, BufferUsage.WriteOnly);
            NearIndices.SetData(ListTris.ToArray());
            NearTriangles = ListTris.Count / 3;
            NearReady = true;
        }

        static bool Ground(MapInfo Info, float WorldX, float WorldZ, out float Height)
        {
            Height = 0f;
            float GradeX;
            float GradeZ;
            float LocalX = WorldX - (float)Info.MapMapContainer.OffsetX;
            float LocalZ = WorldZ - (float)Info.MapMapContainer.OffsetY;
            return Info.Heights.Sample(LocalX, LocalZ, out Height, out GradeX, out GradeZ);
        }

        struct Walk
        {
            public int Span;
            public bool TowardEnd;
            public int Entry;
            public int Parent;
        }

        static void Seed(bool[] Seen, int Span, bool TowardEnd, int Entry, int Parent)
        {
            int Key = Span * 2 + (Convert.ToInt32(TowardEnd));
            if (Key < 0 || Key >= Seen.Length || Seen[Key])
            {
                return;
            }

            Seen[Key] = true;
            Walk Step = new Walk();
            Step.Span = Span;
            Step.TowardEnd = TowardEnd;
            Step.Entry = Entry;
            Step.Parent = Parent;
            Search.Add(Step);
        }

        static int Nearest(Vector2[] Line, Vector2 At, int From, int To, int Dir, float Reach2)
        {
            if (Line == null || Dir == 0)
            {
                return -1;
            }

            int Best = -1;
            float BestD = Reach2;
            for (int L = From; Dir > 0 && L <= To || Dir <= 0 && L >= To; L += Dir)
            {
                if (L < 0 || L >= Line.Length)
                {
                    break;
                }

                float D = Vector2.DistanceSquared(Line[L], At);
                if (D <= BestD)
                {
                    BestD = D;
                    Best = L;
                }
            }

            return Best;
        }

        static void Write(Vector2[][] Routes, int Head, int Goal, List<Vector2> Into)
        {
            int[] ArrayChain = new int[Search.Count];
            int Count = 0;
            for (int C = Head; C >= 0 && Count < ArrayChain.Length; C = Search[C].Parent)
            {
                ArrayChain[Count++] = C;
            }

            for (int C = Count - 1; C >= 0; C--)
            {
                Walk Step = Search[ArrayChain[C]];
                Vector2[] ArrayLine = Routes[Step.Span];
                int Dir;
                if (Step.TowardEnd)
                {
                    Dir = 1;
                }
                else
                {
                    Dir = -1;
                }
                int Stop;
                if (Step.TowardEnd)
                {
                    Stop = ArrayLine.Length - 1;
                }
                else
                {
                    Stop = 0;
                }
                if (ArrayChain[C] == Head)
                {
                    Stop = Goal;
                }

                for (int L = Step.Entry; Dir > 0 && L <= Stop || Dir <= 0 && L >= Stop; L += Dir)
                {
                    if (L < 0 || L >= ArrayLine.Length)
                    {
                        break;
                    }

                    Push(Into, ArrayLine[L]);
                }
            }
        }

        static void Push(List<Vector2> Into, Vector2 At)
        {
            if (Into.Count > 0 && Vector2.DistanceSquared(Into[Into.Count - 1], At) <= 1f)
            {
                return;
            }

            Into.Add(At);
        }

        static bool Slice(float P, float Q, ref float T0, ref float T1)
        {
            if (Math.Abs(P) < 0.00001f)
            {
                return Q >= 0f;
            }

            float T = Q / P;
            if (P < 0f)
            {
                if (T > T1)
                {
                    return false;
                }

                if (T > T0)
                {
                    T0 = T;
                }
            }
            else
            {
                if (T < T0)
                {
                    return false;
                }

                if (T < T1)
                {
                    T1 = T;
                }
            }

            return true;
        }

        static bool Listed(List<int> Xs, List<int> Zs, int X, int Z)
        {
            for (int I = 0; I < Xs.Count; I++)
            {
                if (Xs[I] == X && Zs[I] == Z)
                {
                    return true;
                }
            }

            return false;
        }

        static void Release()
        {
            if (Vertices != null)
            {
                Vertices.Dispose();
                Vertices = null;
            }

            if (Indices != null)
            {
                Indices.Dispose();
                Indices = null;
            }

            Triangles = 0;
            MeshReady = false;
        }

        static void ReleaseNear()
        {
            if (NearVertices != null)
            {
                NearVertices.Dispose();
                NearVertices = null;
            }

            if (NearIndices != null)
            {
                NearIndices.Dispose();
                NearIndices = null;
            }

            NearTriangles = 0;
            NearReady = false;
        }
    }
}
