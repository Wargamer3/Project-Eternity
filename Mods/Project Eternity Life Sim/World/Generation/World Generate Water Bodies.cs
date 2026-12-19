using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public partial class WorldGenerator
    {
        void BuildWater()
        {
            ArrayWetSampleCounts = new int[Global + 1, Global + 1];
            EaseSeams();
            int[] ArrayDown = new int[Global * Global];
            float[] ArrayAccum = new float[Global * Global];
            for (int D = 0; D < ArrayDown.Length; D++)
            {
                int X = D % Global;
                int Z = D / Global;
                ArrayDown[D] = LowestNeighbor(X, Z);
            }

            AccumulateDrainage(ArrayDown, ArrayAccum);

            bool[] ArraySeen = new bool[Global * Global];
            bool[] ArrayLake = new bool[Global * Global];
            WaterCells = new bool[Global * Global];
            WaterSurface = new float[Global * Global];
            for (int W = 0; W < WaterSurface.Length; W++)
            {
                WaterSurface[W] = float.NegativeInfinity;
            }
            float[] ArrayLakeSurface = new float[Global * Global];
            for (int L = 0; L < ArrayLakeSurface.Length; L++)
            {
                ArrayLakeSurface[L] = float.NegativeInfinity;
            }

            for (int D = 0; D < ArrayDown.Length; D++)
            {
                if (ArrayDown[D] == D)
                {
                    FloodSink(D, ArraySeen, ArrayLake, ArrayLakeSurface);
                }
            }

            TraceRivers(ArrayDown, ArrayAccum, ArrayLake, ArrayLakeSurface);
            Relax();
            Recolor();
        }

        // LowestNeighbor only selects strictly lower ground. Process each sample
        // after its upstream neighbors instead of sorting the entire heightmap.
        static void AccumulateDrainage(int[] ArrayDownstream, float[] ArrayAccumulation)
        {
            byte[] ArrayPending = new byte[ArrayDownstream.Length];
            int[] ArrayReady = new int[ArrayDownstream.Length];
            for (int D = 0; D < ArrayDownstream.Length; D++)
            {
                ArrayAccumulation[D] = 1f;
                int Downstream = ArrayDownstream[D];
                if (Downstream != D)
                {
                    ArrayPending[Downstream]++;
                }
            }

            int ReadyCount = 0;
            for (int P = 0; P < ArrayPending.Length; P++)
            {
                if (ArrayPending[P] == 0)
                {
                    ArrayReady[ReadyCount++] = P;
                }
            }

            for (int R = 0; R < ReadyCount; R++)
            {
                int Cell = ArrayReady[R];
                int Downstream = ArrayDownstream[Cell];
                if (Downstream != Cell)
                {
                    ArrayAccumulation[Downstream] += ArrayAccumulation[Cell];
                    ArrayPending[Downstream]--;
                    if (ArrayPending[Downstream] == 0)
                    {
                        ArrayReady[ReadyCount++] = Downstream;
                    }
                }
            }
        }

        void FloodSink(int Index, bool[] Seen, bool[] Lake, float[] LakeSurface)
        {
            if (Seen[Index])
            {
                return;
            }

            int X = Index % Global;
            int Z = Index / Global;
            float Floor = Heights[X, Z];
            if (Floor < Ocean.Level)
            {
                return;
            }

            float MaxDepth = 8f * Slot.ElevationScale;
            const int MaxCells = 140;
            List<int> ListCells = new List<int>();
            Queue<int> Open = new Queue<int>();
            Open.Enqueue(Index);
            Seen[Index] = true;
            bool Spilled = false;
            while (Open.Count > 0 && ListCells.Count < MaxCells)
            {
                int At = Open.Dequeue();
                ListCells.Add(At);
                int AX = At % Global;
                int AZ = At / Global;
                for (int D = -1; D <= 1; D++)
                {
                    for (int I = -1; I <= 1; I++)
                    {
                        if (I == 0 && D == 0)
                        {
                            continue;
                        }

                        int NX = AX + I;
                        int NZ = AZ + D;
                        if (NX < 0 || NZ < 0 || NX >= Global || NZ >= Global)
                        {
                            Spilled = true;
                            continue;
                        }

                        if (Heights[NX, NZ] < Floor - 0.2f * Slot.ElevationScale)
                        {
                            Spilled = true;
                        }

                        int Next = NZ * Global + NX;
                        if (Seen[Next] || Heights[NX, NZ] > Floor + MaxDepth)
                        {
                            continue;
                        }

                        Seen[Next] = true;
                        Open.Enqueue(Next);
                    }
                }
            }

            if (Spilled || ListCells.Count < 8 || ListCells.Count >= MaxCells)
            {
                return;
            }

            HashSet<int> Basin = new HashSet<int>(ListCells);
            float Rim = float.MaxValue;
            for (int C = 0; C < ListCells.Count; C++)
            {
                int AX = ListCells[C] % Global;
                int AZ = ListCells[C] / Global;
                for (int D = -1; D <= 1; D++)
                {
                    for (int I = -1; I <= 1; I++)
                    {
                        if (I == 0 && D == 0)
                        {
                            continue;
                        }

                        int NX = AX + I;
                        int NZ = AZ + D;
                        if (NX < 0 || NZ < 0 || NX >= Global || NZ >= Global)
                        {
                            continue;
                        }

                        int Next = NZ * Global + NX;
                        if (Basin.Contains(Next))
                        {
                            continue;
                        }

                        if (Heights[NX, NZ] < Rim)
                        {
                            Rim = Heights[NX, NZ];
                        }
                    }
                }
            }

            if (Rim > 100000f || Rim < Floor + 1.4f * Slot.ElevationScale)
            {
                return;
            }

            float Surface = Rim - 0.6f * Slot.ElevationScale;
            List<int> ListPool = new List<int>();
            for (int C = 0; C < ListCells.Count; C++)
            {
                int CX = ListCells[C] % Global;
                int CZ = ListCells[C] / Global;
                if (Heights[CX, CZ] <= Surface)
                {
                    ListPool.Add(ListCells[C]);
                }
            }

            if (ListPool.Count < 6)
            {
                return;
            }

            CutRidges(ListPool, Surface);
            SinkBowl(ListPool, Surface);
            WaterVolume Volume = new WaterVolume();
            Volume.Kind = WaterKind.Lake;
            Volume.Look = Meltwater(X, Z, Surface);
            Volume.Cell = Slot.Spacing;
            Volume.Depth = 6f * Slot.ElevationScale;
            Volume.Start.Z = Surface;
            float MinX = float.MaxValue;
            float MinY = float.MaxValue;
            float MaxX = float.MinValue;
            float MaxY = float.MinValue;
            for (int P = 0; P < ListPool.Count; P++)
            {
                int CX = ListPool[P] % Global;
                int CZ = ListPool[P] / Global;
                Vector3 At = WorldAt(CX, CZ);
                MinX = Math.Min(MinX, At.X);
                MinY = Math.Min(MinY, At.Y);
                MaxX = Math.Max(MaxX, At.X);
                MaxY = Math.Max(MaxY, At.Y);
                Lake[ListPool[P]] = true;
                LakeSurface[ListPool[P]] = Surface;
                MarkWater(ListPool[P], Surface);
            }

            Volume.Start = new Vector3((MinX + MaxX) * 0.5f, (MinY + MaxY) * 0.5f, Surface);
            Volume.End = Volume.Start;
            Volume.Radius = Math.Max(MaxX - MinX, MaxY - MinY) * 0.5f + Slot.Spacing;
            Volume.Width = Volume.Radius * 2f;
            Volume.LakeCells = PackLake(ListPool);
            GiveWater(Volume);
        }

        void CutRidges(List<int> Pool, float Surface)
        {
            HashSet<int> Wet = new HashSet<int>();
            int MinX = Global;
            int MinZ = Global;
            int MaxX = 0;
            int MaxZ = 0;
            for (int P = 0; P < Pool.Count; P++)
            {
                int At = Pool[P];
                Wet.Add(At);
                int X = At % Global;
                int Z = At / Global;
                if (X < MinX)
                {
                    MinX = X;
                }

                if (Z < MinZ)
                {
                    MinZ = Z;
                }

                if (X > MaxX)
                {
                    MaxX = X;
                }

                if (Z > MaxZ)
                {
                    MaxZ = Z;
                }
            }

            const int Reach = 4;
            float Lip = 8f * Slot.ElevationScale;
            for (int P = 0; P < 8; P++)
            {
                List<int> ListAdd = new List<int>();
                int X0 = Math.Max(0, MinX - Reach);
                int X1 = Math.Min(Global - 1, MaxX + Reach);
                int Z0 = Math.Max(0, MinZ - Reach);
                int Z1 = Math.Min(Global - 1, MaxZ + Reach);
                for (int Z = Z0; Z <= Z1; Z++)
                {
                    for (int X = X0; X <= X1; X++)
                    {
                        int At = Z * Global + X;
                        if (Wet.Contains(At) || Heights[X, Z] > Surface + Lip)
                        {
                            continue;
                        }

                        bool Across = Bridges(Wet, X, Z, 1, 0, Reach) || Bridges(Wet, X, Z, 0, 1, Reach);
                        if (!Across)
                        {
                            Across = Bridges(Wet, X, Z, 1, 1, Reach) || Bridges(Wet, X, Z, 1, -1, Reach);
                        }

                        if (Across)
                        {
                            ListAdd.Add(At);
                        }
                    }
                }

                if (ListAdd.Count == 0)
                {
                    return;
                }

                for (int A = 0; A < ListAdd.Count; A++)
                {
                    int At = ListAdd[A];
                    Wet.Add(At);
                    int X = At % Global;
                    int Z = At / Global;
                    if (Heights[X, Z] > Surface - 1f)
                    {
                        Heights[X, Z] = Surface - 1f;
                    }

                    if (X < MinX)
                    {
                        MinX = X;
                    }

                    if (Z < MinZ)
                    {
                        MinZ = Z;
                    }

                    if (X > MaxX)
                    {
                        MaxX = X;
                    }

                    if (Z > MaxZ)
                    {
                        MaxZ = Z;
                    }

                    Pool.Add(At);
                }
            }
        }

        bool Bridges(HashSet<int> Wet, int X, int Z, int DX, int DZ, int Reach)
        {
            bool LowA = false;
            bool LowB = false;
            for (int S = 1; S <= Reach; S++)
            {
                if (WetAt(Wet, X - DX * S, Z - DZ * S))
                {
                    LowA = true;
                }

                if (WetAt(Wet, X + DX * S, Z + DZ * S))
                {
                    LowB = true;
                }
            }

            return LowA && LowB;
        }

        bool WetAt(HashSet<int> Wet, int X, int Z)
        {
            if (X < 0 || Z < 0 || X >= Global || Z >= Global)
            {
                return false;
            }

            return Wet.Contains(Z * Global + X);
        }

        void SinkBowl(List<int> Pool, float Surface)
        {
            HashSet<int> In = new HashSet<int>(Pool);
            Dictionary<int, int> DicDist = new Dictionary<int, int>();
            int[] ArrayQueue = new int[Pool.Count];
            int Head = 0;
            int Tail = 0;

            for (int P = 0; P < Pool.Count; P++)
            {
                int At = Pool[P];
                int X = At % Global;
                int Z = At / Global;
                bool Edge = false;
                for (int S = 0; S < 4; S++)
                {
                    int NXAdjustment;

                    if (S == 0)
                    {
                        NXAdjustment = 1;
                    }
                    else
                    {
                        int NXAdjustment2;
                        if (S == 1)
                        {
                            NXAdjustment2 = -1;
                        }
                        else
                        {
                            NXAdjustment2 = 0;
                        }
                    
                        NXAdjustment = NXAdjustment2;
                    }

                    int NX = X + (NXAdjustment);
                    int NZAdjustment;

                    if (S == 2)
                    {
                        NZAdjustment = 1;
                    }
                    else
                    {
                        int NZAdjustment2;
                        if (S == 3)
                        {
                            NZAdjustment2 = -1;
                        }
                        else
                        {
                            NZAdjustment2 = 0;
                        }
                    
                        NZAdjustment = NZAdjustment2;
                    }

                    int NZ = Z + (NZAdjustment);
                    if (NX < 0 || NZ < 0 || NX >= Global || NZ >= Global || !In.Contains(NZ * Global + NX))
                    {
                        Edge = true;
                        break;
                    }
                }

                if (Edge)
                {
                    DicDist[At] = 0;
                    ArrayQueue[Tail++] = At;
                }
            }

            while (Head < Tail)
            {
                int At = ArrayQueue[Head++];
                int X = At % Global;
                int Z = At / Global;
                for (int S = 0; S < 4; S++)
                {
                    int NXAdjustment3;

                    if (S == 0)
                    {
                        NXAdjustment3 = 1;
                    }
                    else
                    {
                        int NXAdjustment4;
                        if (S == 1)
                        {
                            NXAdjustment4 = -1;
                        }
                        else
                        {
                            NXAdjustment4 = 0;
                        }
                    
                        NXAdjustment3 = NXAdjustment4;
                    }

                    int NX = X + (NXAdjustment3);
                    int NZAdjustment3;

                    if (S == 2)
                    {
                        NZAdjustment3 = 1;
                    }
                    else
                    {
                        int NZAdjustment4;
                        if (S == 3)
                        {
                            NZAdjustment4 = -1;
                        }
                        else
                        {
                            NZAdjustment4 = 0;
                        }
                    
                        NZAdjustment3 = NZAdjustment4;
                    }

                    int NZ = Z + (NZAdjustment3);
                    if (NX < 0 || NZ < 0 || NX >= Global || NZ >= Global)
                    {
                        continue;
                    }

                    int Next = NZ * Global + NX;
                    if (!In.Contains(Next) || DicDist.ContainsKey(Next))
                    {
                        continue;
                    }

                    DicDist[Next] = DicDist[At] + 1;
                    ArrayQueue[Tail++] = Next;
                }
            }

            float Bed = Surface - 6f * Slot.ElevationScale;
            const int Ramp = 3;
            for (int P = 0; P < Pool.Count; P++)
            {
                int At = Pool[P];
                int X = At % Global;
                int Z = At / Global;
                int Steps;
                if (DicDist.TryGetValue(At, out int Distance))
                {
                    Steps = Distance;
                }
                else
                {
                    Steps = Ramp;
                }
                float Target = Bed;
                if (Steps < Ramp)
                {
                    float Shore = Heights[X, Z];
                    Target = Shore + (Bed - Shore) * ((Steps + 1) / (float)(Ramp + 1));
                }

                if (Heights[X, Z] > Target)
                {
                    Heights[X, Z] = Target;
                }
            }
        }

        int[] PackLake(List<int> Cells)
        {
            int[] ArrayPacked = new int[Cells.Count];
            for (int C = 0; C < Cells.Count; C++)
            {
                int X = Cells[C] % Global;
                int Z = Cells[C] / Global;
                ArrayPacked[C] = X | (Z << 16);
            }

            return ArrayPacked;
        }

        void GiveWater(WaterVolume Volume)
        {
            float Margin = Math.Max(Volume.Radius, Volume.Width);
            int Lo = MinChunk;
            int Hi = MinChunk + Chunks - 1;
            int MinX = Math.Max(Lo, ChunkOf(Math.Min(Volume.Start.X, Volume.End.X) - Margin));
            int MaxX = Math.Min(Hi, ChunkOf(Math.Max(Volume.Start.X, Volume.End.X) + Margin));
            int MinZ = Math.Max(Lo, ChunkOf(Math.Min(Volume.Start.Y, Volume.End.Y) - Margin));
            int MaxZ = Math.Min(Hi, ChunkOf(Math.Max(Volume.Start.Y, Volume.End.Y) + Margin));
            for (int Z = MinZ; Z <= MaxZ; Z++)
            {
                for (int X = MinX; X <= MaxX; X++)
                {
                    WaterVolume Local = CopyWater(Volume, X, Z);
                    if (Local != null)
                    {
                        ChunkWater[Pack(X, Z)].Add(Local);
                    }
                }
            }
        }

        WaterVolume CopyWater(WaterVolume Source, int ChunkX, int ChunkZ)
        {
            Vector3 Origin = new Vector3(ChunkX * Slot.ChunkSize, ChunkZ * Slot.ChunkSize, 0f);
            WaterVolume Copy = new WaterVolume();
            Copy.Kind = Source.Kind;
            Copy.Look = Source.Look;
            Copy.Start = Source.Start - Origin;
            Copy.End = Source.End - Origin;
            Copy.Radius = Source.Radius;
            Copy.Width = Source.Width;
            Copy.Depth = Source.Depth;
            Copy.Speed = Source.Speed;
            Copy.Cell = Source.Cell;
            if (Source.Kind == WaterKind.Lake && Source.LakeCells != null)
            {
                List<int> ListLocal = new List<int>();
                int Step = Samples - 1;
                int BaseX = (ChunkX - MinChunk) * Step;
                int BaseZ = (ChunkZ - MinChunk) * Step;
                for (int L = 0; L < Source.LakeCells.Length; L++)
                {
                    int GX = Source.LakeCells[L] & 65535;
                    int GZ = Source.LakeCells[L] >> 16;
                    int LocalX = GX - BaseX;
                    int LocalZ = GZ - BaseZ;
                    if (LocalX >= 0 && LocalZ >= 0 && LocalX < Samples && LocalZ < Samples)
                    {
                        ListLocal.Add(LocalX | (LocalZ << 16));
                    }
                }

                if (ListLocal.Count == 0)
                {
                    return null;
                }

                Copy.LakeCells = ListLocal.ToArray();
            }

            return Copy;
        }

        void PaintWater(int Index)
        {
            List<WaterVolume> ListVolumes = ChunkWater[Index];
            int ChunkX = ChunkXOf(Index);
            int ChunkZ = ChunkZOf(Index);
            for (int V = 0; V < ListVolumes.Count; V++)
            {
                WaterVolume Volume = ListVolumes[V];
                for (int Z = 0; Z < Samples; Z++)
                {
                    for (int X = 0; X < Samples; X++)
                    {
                        float LocalX = X * Slot.Spacing;
                        float LocalY = Z * Slot.Spacing;
                        float Surface;
                        Vector2 Flow;
                        if (!Volume.Footprint(LocalX, LocalY, out Surface, out Flow))
                        {
                            continue;
                        }

                        int GX = Cell(ChunkX, X);
                        int GZ = Cell(ChunkZ, Z);
                        if (GX >= 0 && GZ >= 0 && GX < Global && GZ < Global)
                        {
                                ArrayWetSampleCounts[GX + 1, GZ + 1] = 1;
                            Picture[GZ * Global + GX] = new Color(40, 90, 170);
                        }
                    }
                }
            }
        }

        WaterLook Meltwater(int X, int Z, float Surface)
        {
            int Reach = Math.Max(1, (int)Math.Ceiling(480f / Slot.Spacing));
            float High = Surface;
            for (int D = -Reach; D <= Reach; D++)
            {
                for (int I = -Reach; I <= Reach; I++)
                {
                    if (I * I + D * D > Reach * Reach)
                    {
                        continue;
                    }

                    int NX = X + I;
                    int NZ = Z + D;
                    if (NX < 0 || NZ < 0 || NX >= Global || NZ >= Global)
                    {
                        continue;
                    }

                    if (Heights[NX, NZ] > High)
                    {
                        High = Heights[NX, NZ];
                    }
                }
            }

            if (High >= Ocean.Level + (26f - Ocean.Level) * Slot.ElevationScale || High >= Surface + 8f * Slot.ElevationScale)
            {
                return WaterLook.Northern;
            }

            return WaterLook.Tropical;
        }

    }
}
