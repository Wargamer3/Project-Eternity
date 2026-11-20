using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Town roads drawn on the horizon sheet. The ribbon is wider than the path piece so it still reads past the near world.
    /// Heights under the stretch ahead of the bike open without trees, physics, or people.
    /// </summary>
    public static class RoadRibbon
    {
        const int Format = 1;
        const float HalfWidth = 64f;
        const float Lift = 4f;
        const float Keep = 256f;
        const float Bend = 0.35f;
        public const float OnRoad = 160f;
        public const float Join = 80f;

        static readonly List<Vector2[]> Lines;
        static readonly List<int> AheadX;
        static readonly List<int> AheadZ;
        static Vector2[][] Cache;

        public static Vector2[][] Routes
        {
            get
            {
                return Cache;
            }
        }
        static VertexBuffer Vertices;
        static IndexBuffer Indices;
        static int Triangles;
        static bool MeshReady;

        static RoadRibbon()
        {
            Lines = new List<Vector2[]>();
            AheadX = new List<int>();
            AheadZ = new List<int>();
            Cache = Array.Empty<Vector2[]>();
        }


        public static void Clear()
        {
            Lines.Clear();
            Cache = Array.Empty<Vector2[]>();
            MeshReady = false;
            Release();
        }

        public static void Add(IList<Vector2> Points)
        {
            Vector2[] ArrayKept = Thin(Points);
            if (ArrayKept.Length >= 2)
            {
                Lines.Add(ArrayKept);
            }
        }

        public static void Write(WorldSlot Slot)
        {
            if (Slot == null || string.IsNullOrEmpty(Slot.Folder))
            {
                return;
            }
        
        
            Directory.CreateDirectory(Slot.Folder);
            using (FileStream Stream = new FileStream(Slot.RoadsPath, FileMode.Create, FileAccess.Write))
            {
                using (BinaryWriter BW = new BinaryWriter(Stream))
                {
                    BW.Write((byte)'L');
                    BW.Write((byte)'R');
                    BW.Write((byte)'D');
                    BW.Write((byte)'1');
                    BW.Write(Format);
                    BW.Write(Lines.Count);
                    for (int L = 0; L < Lines.Count; L++)
                    {
                        Vector2[] ArrayLine = Lines[L];
                        BW.Write(ArrayLine.Length);
                        for (int I = 0; I < ArrayLine.Length; I++)
                        {
                            BW.Write(ArrayLine[I].X);
                            BW.Write(ArrayLine[I].Y);
                        }
                    }
                }
            }
        
        
            Cache = Lines.ToArray();
        }

        public static void Load(WorldSlot Slot)
        {
            Clear();
            if (Slot == null || string.IsNullOrEmpty(Slot.Folder))
            {
                return;
            }

            if (!File.Exists(Slot.RoadsPath))
            {
                Gather(Slot);
                Write(Slot);
                return;
            }

            Read(Slot.RoadsPath);
        }

        public static void Draw(GraphicsDevice Device, Matrix View, Matrix Projection, Vector3 Origin, float FogStart, float FogSpan, Vector3 FogTint)
        {
            if (Device == null || Cache.Length == 0 || !HorizonSheet.Ready)
            {
                return;
            }

            EnsureMesh(Device);
            if (!MeshReady)
            {
                return;
            }

            HeightDraw.DrawSheet(Device, Vertices, Indices, Triangles, View, Projection, Origin, FogStart, FogSpan, FogTint);
        }

        public static void SurveyAhead(PlayerCharacter Who, float Lead)
        {
            if (Who == null || Cache.Length == 0 || WorldStream.Slot == null || Who.SharedMapContex == null)
            {
                return;
            }

            MapInfo Here = Who.SharedMapContex.CurrentMapInfo;
            if (Here == null || Here.MapMapContainer == null)
            {
                return;
            }

            float Yaw = ThirdPersonRig.YawOf(Who.RotationMatrix);
            float WorldX = (float)Here.MapMapContainer.OffsetX + Who.Position.X;
            float WorldZ = (float)Here.MapMapContainer.OffsetY + Who.Position.Y;
            AheadX.Clear();
            AheadZ.Clear();
            AheadChunks(Cache, WorldX, WorldZ, (float)Math.Sin(Yaw), (float)Math.Cos(Yaw), Lead, WorldStream.Slot.ChunkSize, AheadX, AheadZ);
            int Limit;
            if (AheadX.Count < 6)
            {
                Limit = AheadX.Count;
            }
            else
            {
                Limit = 6;
            }
            for (int A = 0; A < Limit; A++)
            {
                if (AheadX[A] == Here.ChunkX && AheadZ[A] == Here.ChunkZ)
                {
                    continue;
                }

                WorldStream.Survey(AheadX[A], AheadZ[A]);
            }
        }

        public static Vector2[] Thin(IList<Vector2> Points)
        {
            if (Points == null || Points.Count == 0)
            {
                return Array.Empty<Vector2>();
            }

            List<Vector2> ListKept = new List<Vector2>();
            ListKept.Add(Points[0]);
            for (int P = 1; P < Points.Count - 1; P++)
            {
                Vector2 Previous = Points[P - 1];
                Vector2 At = Points[P];
                Vector2 Next = Points[P + 1];
                Vector2 In = At - Previous;
                Vector2 Out = Next - At;
                float InLen = In.Length();
                float OutLen = Out.Length();
                bool Turn = false;
                if (InLen > 0.01f && OutLen > 0.01f)
                {
                    float Cross = Math.Abs(In.X * Out.Y - In.Y * Out.X) / (InLen * OutLen);
                    Turn = Cross > (float)Math.Sin(Bend);
                }

                if (Turn || Vector2.Distance(ListKept[ListKept.Count - 1], At) >= Keep)
                {
                    ListKept.Add(At);
                }
            }

            Vector2 Last = Points[Points.Count - 1];
            if (Vector2.DistanceSquared(ListKept[ListKept.Count - 1], Last) > 1f)
            {
                ListKept.Add(Last);
            }

            return ListKept.ToArray();
        }

        public static Vector2[][] Chain(IList<Vector2> Marks)
        {
            if (Marks == null || Marks.Count == 0)
            {
                return Array.Empty<Vector2[]>();
            }

            const float Cell = 64f;
            const float Reach = 56f;
            Dictionary<long, List<int>> DicGrid = new Dictionary<long, List<int>>();
            for (int M = 0; M < Marks.Count; M++)
            {
                long Key = CellKey(Marks[M], Cell);
                List<int> ListBin;
                if (!DicGrid.TryGetValue(Key, out ListBin))
                {
                    ListBin = new List<int>();
                    DicGrid.Add(Key, ListBin);
                }

                ListBin.Add(M);
            }

            List<int>[] ArrayNeighbors = new List<int>[Marks.Count];
            for (int M = 0; M < Marks.Count; M++)
            {
                ArrayNeighbors[M] = new List<int>();
                int CX = (int)Math.Floor(Marks[M].X / Cell);
                int CZ = (int)Math.Floor(Marks[M].Y / Cell);
                for (int D = -1; D <= 1; D++)
                {
                    for (int I = -1; I <= 1; I++)
                    {
                        List<int> ListBin;
                        if (!DicGrid.TryGetValue(((long)(CX + I) << 32) ^ (uint)(CZ + D), out ListBin))
                        {
                            continue;
                        }

                        for (int B = 0; B < ListBin.Count; B++)
                        {
                            int Other = ListBin[B];
                            if (Other == M || ArrayNeighbors[M].Count >= 8)
                            {
                                continue;
                            }

                            if (Vector2.DistanceSquared(Marks[M], Marks[Other]) <= Reach * Reach)
                            {
                                ArrayNeighbors[M].Add(Other);
                            }
                        }
                    }
                }
            }

            HashSet<long> Used = new HashSet<long>();
            List<Vector2[]> ListSpans = new List<Vector2[]>();
            for (int P = 0; P < 2; P++)
            {
                for (int M = 0; M < Marks.Count; M++)
                {
                    if (P == 0 && ArrayNeighbors[M].Count != 1)
                    {
                        continue;
                    }

                    for (int N = 0; N < ArrayNeighbors[M].Count; N++)
                    {
                        int Next = ArrayNeighbors[M][N];
                        if (Used.Contains(EdgeKey(M, Next)))
                        {
                            continue;
                        }

                        List<Vector2> ListSpan = new List<Vector2>();
                        ListSpan.Add(Marks[M]);
                        int Previous = M;
                        int At = Next;
                        Used.Add(EdgeKey(Previous, At));
                        ListSpan.Add(Marks[At]);
                        while (ArrayNeighbors[At].Count > 0)
                        {
                            int Best = -1;
                            float BestDot = -2f;
                            Vector2 Incoming = Marks[At] - Marks[Previous];
                            if (Incoming.LengthSquared() > 0.01f)
                            {
                                Incoming.Normalize();
                            }

                            for (int K = 0; K < ArrayNeighbors[At].Count; K++)
                            {
                                int Candidate = ArrayNeighbors[At][K];
                                if (Candidate == Previous || Used.Contains(EdgeKey(At, Candidate)))
                                {
                                    continue;
                                }

                                Vector2 Out = Marks[Candidate] - Marks[At];
                                if (Out.LengthSquared() < 0.01f)
                                {
                                    continue;
                                }

                                Out.Normalize();
                                float Dot = Incoming.X * Out.X + Incoming.Y * Out.Y;
                                if (Dot > BestDot)
                                {
                                    BestDot = Dot;
                                    Best = Candidate;
                                }
                            }

                            if (Best < 0)
                            {
                                break;
                            }

                            Used.Add(EdgeKey(At, Best));
                            Previous = At;
                            At = Best;
                            ListSpan.Add(Marks[At]);
                        }

                        if (ListSpan.Count >= 2)
                        {
                            ListSpans.Add(Thin(ListSpan));
                        }
                    }
                }
            }

            return ListSpans.ToArray();
        }

        public static void AheadChunks(Vector2[][] Spans, float X, float Z, float FaceX, float FaceZ, float Lead, float ChunkSize, List<int> Xs, List<int> Zs)
        {
            if (Spans == null || Spans.Length == 0 || ChunkSize < 1f || Lead <= 0f || Xs == null || Zs == null)
            {
                return;
            }

            float FaceLen = (float)Math.Sqrt(FaceX * FaceX + FaceZ * FaceZ);
            if (FaceLen < 0.01f)
            {
                return;
            }

            FaceX /= FaceLen;
            FaceZ /= FaceLen;
            int Count = Spans.Length;
            int[] ArrayStartSpan = new int[Count];
            int[] ArrayEndSpan = new int[Count];
            bool[] ArrayStartAt = new bool[Count];
            bool[] ArrayEndAt = new bool[Count];
            for (int S = 0; S < Count; S++)
            {
                ArrayStartSpan[S] = -1;
                ArrayEndSpan[S] = -1;
            }

            for (int S = 0; S < Count; S++)
            {
                if (Spans[S] == null || Spans[S].Length < 2)
                {
                    continue;
                }

                Consider(Spans, S, true, ArrayStartSpan, ArrayStartAt);
                Consider(Spans, S, false, ArrayEndSpan, ArrayEndAt);
            }

            int BestSpan = -1;
            int BestIndex = 0;
            float BestT = 0f;
            float BestDist = OnRoad * OnRoad;
            for (int S = 0; S < Count; S++)
            {
                Vector2[] ArrayLine = Spans[S];
                if (ArrayLine == null)
                {
                    continue;
                }

                for (int L = 0; L < ArrayLine.Length - 1; L++)
                {
                    float T;
                    float Dist = DistanceToSegment(new Vector2(X, Z), ArrayLine[L], ArrayLine[L + 1], out T);
                    if (Dist < BestDist)
                    {
                        BestDist = Dist;
                        BestSpan = S;
                        BestIndex = L;
                        BestT = T;
                    }
                }
            }

            if (BestSpan < 0)
            {
                return;
            }

            int HomeX = (int)Math.Floor(X / ChunkSize);
            int HomeZ = (int)Math.Floor(Z / ChunkSize);
            Vector2[] ArrayChosen = Spans[BestSpan];
            Vector2 Along = ArrayChosen[BestIndex + 1] - ArrayChosen[BestIndex];
            bool TowardEnd = Along.X * FaceX + Along.Y * FaceZ >= 0f;
            Vector2 At = Vector2.Lerp(ArrayChosen[BestIndex], ArrayChosen[BestIndex + 1], BestT);
            bool[] ArraySeen = new bool[Count];
            float Traveled = 0f;
            int Span = BestSpan;
            int Index = BestIndex;
            for (int G = 0; G < 32 && Traveled < Lead; G++)
            {
                if (Span < 0 || Span >= Count || ArraySeen[Span] || Spans[Span] == null)
                {
                    break;
                }

                ArraySeen[Span] = true;
                Vector2[] ArrayLine = Spans[Span];
                int Begin;
                if (TowardEnd)
                {
                    Begin = Index + 1;
                }
                else
                {
                    Begin = Index;
                }
                int Step;
                if (TowardEnd)
                {
                    Step = 1;
                }
                else
                {
                    Step = -1;
                }
                int Stop;
                if (TowardEnd)
                {
                    Stop = ArrayLine.Length;
                }
                else
                {
                    Stop = -1;
                }
                for (int L = Begin; L != Stop && Traveled < Lead; L += Step)
                {
                    Traveled += Cover(At, ArrayLine[L], Traveled, Lead, ChunkSize, HomeX, HomeZ, Xs, Zs);
                    At = ArrayLine[L];
                }

                if (Traveled >= Lead)
                {
                    break;
                }

                int Next;
                if (TowardEnd)
                {
                    Next = ArrayEndSpan[Span];
                }
                else
                {
                    Next = ArrayStartSpan[Span];
                }
                bool AtStart;
                if (TowardEnd)
                {
                    AtStart = ArrayEndAt[Span];
                }
                else
                {
                    AtStart = ArrayStartAt[Span];
                }
                if (Next < 0 || Next >= Count || Spans[Next] == null || Spans[Next].Length < 2)
                {
                    break;
                }

                Vector2[] ArrayOther = Spans[Next];
                Vector2 JoinAt;
                if (AtStart)
                {
                    JoinAt = ArrayOther[0];
                }
                else
                {
                    JoinAt = ArrayOther[ArrayOther.Length - 1];
                }
                Traveled += Cover(At, JoinAt, Traveled, Lead, ChunkSize, HomeX, HomeZ, Xs, Zs);
                At = JoinAt;
                Span = Next;
                TowardEnd = AtStart;
                if (AtStart)
                {
                    Index = 0;
                }
                else
                {
                    Index = ArrayOther.Length - 1;
                }
            }
        }

        static void Consider(Vector2[][] Spans, int Span, bool AtStart, int[] LinkSpan, bool[] LinkAtStart)
        {
            Vector2[] ArrayLine = Spans[Span];
            Vector2 End;
            if (AtStart)
            {
                End = ArrayLine[0];
            }
            else
            {
                End = ArrayLine[ArrayLine.Length - 1];
            }
            float Best = Join * Join;
            int Found = -1;
            bool FoundStart = false;
            for (int S = 0; S < Spans.Length; S++)
            {
                if (S == Span || Spans[S] == null || Spans[S].Length < 2)
                {
                    continue;
                }

                float StartDist = Vector2.DistanceSquared(End, Spans[S][0]);
                float EndDist = Vector2.DistanceSquared(End, Spans[S][Spans[S].Length - 1]);
                if (StartDist < Best)
                {
                    Best = StartDist;
                    Found = S;
                    FoundStart = true;
                }

                if (EndDist < Best)
                {
                    Best = EndDist;
                    Found = S;
                    FoundStart = false;
                }
            }

            LinkSpan[Span] = Found;
            LinkAtStart[Span] = FoundStart;
        }

        static float Cover(Vector2 From, Vector2 To, float Traveled, float Lead, float ChunkSize, int HomeX, int HomeZ, List<int> Xs, List<int> Zs)
        {
            float DX = To.X - From.X;
            float DZ = To.Y - From.Y;
            float Len = (float)Math.Sqrt(DX * DX + DZ * DZ);
            if (Len < 0.01f)
            {
                return 0f;
            }

            float Budget = Lead - Traveled;
            if (Budget <= 0f)
            {
                return 0f;
            }

            float Use;
            if (Len < Budget)
            {
                Use = Len;
            }
            else
            {
                Use = Budget;
            }
            int Steps = (int)Math.Ceiling(Use / 128f);
            if (Steps < 1)
            {
                Steps = 1;
            }

            for (int S = 1; S <= Steps; S++)
            {
                float T = (S / (float)Steps) * (Use / Len);
                int CX = (int)Math.Floor((From.X + DX * T) / ChunkSize);
                int CZ = (int)Math.Floor((From.Y + DZ * T) / ChunkSize);
                if (CX == HomeX && CZ == HomeZ)
                {
                    continue;
                }

                bool Have = false;
                for (int X = 0; X < Xs.Count; X++)
                {
                    if (Xs[X] == CX && Zs[X] == CZ)
                    {
                        Have = true;
                        break;
                    }
                }

                if (!Have && Xs.Count < 6)
                {
                    Xs.Add(CX);
                    Zs.Add(CZ);
                }
            }

            return Use;
        }

        static float DistanceToSegment(Vector2 Point, Vector2 A, Vector2 B, out float T)
        {
            Vector2 Delta = B - A;
            float Len = Delta.LengthSquared();
            if (Len < 0.01f)
            {
                T = 0f;
            }
            else
            {
                T = ((Point.X - A.X) * Delta.X + (Point.Y - A.Y) * Delta.Y) / Len;
            }
            if (T < 0f)
            {
                T = 0f;
            }

            if (T > 1f)
            {
                T = 1f;
            }

            Vector2 Closest = A + Delta * T;
            return Vector2.DistanceSquared(Point, Closest);
        }

        static void Gather(WorldSlot Slot)
        {
            if (Slot.ChunkSize < 1f || Slot.ChunkMaxX < Slot.ChunkMinX || !Directory.Exists(Slot.ChunkFolder))
            {
                return;
            }

            List<Vector2> ListMarks = new List<Vector2>();
            MapInfo Info = new MapInfo(new MapContainer("Roads", null), null, null);
            int Wide = Slot.ChunkMaxX - Slot.ChunkMinX + 1;
            int Deep = Slot.ChunkMaxZ - Slot.ChunkMinZ + 1;
            int Total = Wide * Deep;
            int Done = 0;
            for (int Z = Slot.ChunkMinZ; Z <= Slot.ChunkMaxZ; Z++)
            {
                for (int X = Slot.ChunkMinX; X <= Slot.ChunkMaxX; X++)
                {
                    Done++;
                    if ((Done & 63) == 0)
                    {
                        LifeSimLoadScreen.Report("Roads", Done, Total);
                    }

                    Info.ChunkX = X;
                    Info.ChunkZ = Z;
                    Info.Heights = null;
                    Info.Structures = new StructureWorld();
                    Info.LooseBuildings.Clear();
                    if (!ChunkFile.Read(Slot, Info, true, false))
                    {
                        continue;
                    }

                    float OriginX = X * Slot.ChunkSize;
                    float OriginZ = Z * Slot.ChunkSize;
                    for (int L = 0; L < Info.LooseBuildings.Count; L++)
                    {
                        BuildingItem Item = Info.LooseBuildings[L];
                        if (Item == null || (Item.Interaction != "Dirt Road" && Item.Interaction != "Paved Road"))
                        {
                            continue;
                        }

                        ListMarks.Add(new Vector2(OriginX + Item.Position.X, OriginZ + Item.Position.Y));
                    }
                }
            }

            Vector2[][] ArraySpans = Chain(ListMarks);
            for (int S = 0; S < ArraySpans.Length; S++)
            {
                if (ArraySpans[S].Length >= 2)
                {
                    Lines.Add(ArraySpans[S]);
                }
            }
        }

        static void Read(string PathName)
        {
            using (FileStream Stream = new FileStream(PathName, FileMode.Open, FileAccess.Read))
            {
                using (BinaryReader BR = new BinaryReader(Stream))
                {
                    byte[] ArrayMagic = BR.ReadBytes(4);
                    if (ArrayMagic.Length < 4 || ArrayMagic[0] != (byte)'L' || ArrayMagic[1] != (byte)'R' || ArrayMagic[2] != (byte)'D' || ArrayMagic[3] != (byte)'1')
                    {
                        return;
                    }
        
        
                    if (BR.ReadInt32() != Format)
                    {
                        return;
                    }
        
        
                    int Spans = BR.ReadInt32();
                    if (Spans < 0 || Spans > 100000)
                    {
                        return;
                    }
        
        
                    for (int S = 0; S < Spans; S++)
                    {
                        int Count = BR.ReadInt32();
                        if (Count < 2 || Count > 100000)
                        {
                            return;
                        }
        
        
                        Vector2[] ArrayLine = new Vector2[Count];
                        for (int L = 0; L < Count; L++)
                        {
                            ArrayLine[L] = new Vector2(BR.ReadSingle(), BR.ReadSingle());
                        }
        
        
                        Lines.Add(ArrayLine);
                    }
                }
            }
        
        
            Cache = Lines.ToArray();
        }

        static void EnsureMesh(GraphicsDevice Device)
        {
            if (MeshReady || Device == null || !HorizonSheet.Ready)
            {
                return;
            }

            Release();
            List<HeightVertex> ListPoints = new List<HeightVertex>();
            List<int> ListTris = new List<int>();
            Vector4 Dirt = new Vector4(0f, 1f, 0f, 0f);
            for (int C = 0; C < Cache.Length; C++)
            {
                Vector2[] ArrayLine = Cache[C];
                if (ArrayLine == null)
                {
                    continue;
                }

                for (int L = 0; L < ArrayLine.Length - 1; L++)
                {
                    Vector2 A = ArrayLine[L];
                    Vector2 B = ArrayLine[L + 1];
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
                    int Base = ListPoints.Count;
                    ListPoints.Add(new HeightVertex(new Vector3(A.X + Side.X, HeightA + Lift, A.Y + Side.Y), Vector3.Up, Dirt));
                    ListPoints.Add(new HeightVertex(new Vector3(A.X - Side.X, HeightA + Lift, A.Y - Side.Y), Vector3.Up, Dirt));
                    ListPoints.Add(new HeightVertex(new Vector3(B.X + Side.X, HeightB + Lift, B.Y + Side.Y), Vector3.Up, Dirt));
                    ListPoints.Add(new HeightVertex(new Vector3(B.X - Side.X, HeightB + Lift, B.Y - Side.Y), Vector3.Up, Dirt));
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

            Vertices = new VertexBuffer(Device, HeightVertex.Declaration, ListPoints.Count, BufferUsage.WriteOnly);
            Vertices.SetData(ListPoints.ToArray());
            Indices = new IndexBuffer(Device, IndexElementSize.ThirtyTwoBits, ListTris.Count, BufferUsage.WriteOnly);
            Indices.SetData(ListTris.ToArray());
            Triangles = ListTris.Count / 3;
            MeshReady = true;
        }

        static long CellKey(Vector2 At, float Cell)
        {
            int X = (int)Math.Floor(At.X / Cell);
            int Z = (int)Math.Floor(At.Y / Cell);
            return ((long)X << 32) ^ (uint)Z;
        }

        static long EdgeKey(int A, int B)
        {
            if (A > B)
            {
                int Swap = A;
                A = B;
                B = Swap;
            }

            return ((long)A << 32) | (uint)B;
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
        }
    }
}
