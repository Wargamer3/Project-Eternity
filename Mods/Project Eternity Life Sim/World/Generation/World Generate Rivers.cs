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

        public WorldGenerator()
        {
            Structures = new StructureWorld();
            Lots = new LotWorld();
            ListRoadsideStructures = new List<Structure>();
            ListVillageHouseSite = new List<VillageHouseSite>();
            HouseCheck = new VillageHouseCheck();
            DicCrossingsFromBank = new Dictionary<Vector2, List<RoadCrossing>>();
            ListBuiltCrossings = new List<RoadCrossing>();
            ListStreet = new List<List<Vector2>>();
            ListLeveledLot = new List<LotRect>();
            ListGeneratedRoutes = new List<Vector2[]>();
        }

        bool UnderWater(Vector2 At)
        {
            if (WaterCells == null)
            {
                return false;
            }

            int X = FromWorld(At.X);
            int Z = FromWorld(At.Y);
            int Cell = Z * Global + X;
            return Cell >= 0 && Cell < WaterCells.Length && WaterCells[Cell];
        }

        void TraceRivers(int[] Down, float[] Accum, bool[] Lake, float[] LakeSurface)
        {
            int Count = Global * Global;
            bool[] ArrayUsed = new bool[Count];
            List<int> ListHeads = new List<int>();
            float Threshold = 28f;
            for (int I = 0; I < Count; I++)
            {
                if (Accum[I] < Threshold || Lake[I] || Down[I] == I || Heights[I % Global, I / Global] <= Ocean.Level)
                {
                    continue;
                }

                int X = I % Global;
                int Z = I / Global;
                bool Head = true;
                for (int D = -1; D <= 1 && Head; D++)
                {
                    for (int J = -1; J <= 1; J++)
                    {
                        if (J == 0 && D == 0)
                        {
                            continue;
                        }

                        int NX = X + J;
                        int NZ = Z + D;
                        if (NX < 0 || NZ < 0 || NX >= Global || NZ >= Global)
                        {
                            continue;
                        }

                        int Neighbor = NZ * Global + NX;
                        if (Down[Neighbor] == I && Accum[Neighbor] >= Threshold && !Lake[Neighbor])
                        {
                            Head = false;
                            break;
                        }
                    }
                }

                if (Head)
                {
                    ListHeads.Add(I);
                }
            }

            ListHeads.Sort(delegate (int A, int B)
            {
                return Accum[B].CompareTo(Accum[A]);
            });

            for (int H = 0; H < ListHeads.Count; H++)
            {
                if (ArrayUsed[ListHeads[H]])
                {
                    continue;
                }

                List<int> ListCourse = new List<int>();
                int At = ListHeads[H];
                int Guard = 0;
                while (At >= 0 && Guard++ < Count)
                {
                    if (ArrayUsed[At])
                    {
                        ListCourse.Add(At);
                        break;
                    }

                    ListCourse.Add(At);
                    MarkCorridor(At, ArrayUsed);
                    int Next = Down[At];
                    if (Next == At)
                    {
                        break;
                    }

                    if (Lake[Next])
                    {
                        ListCourse.Add(Next);
                        break;
                    }

                    if (Heights[Next % Global, Next / Global] < Ocean.Level)
                    {
                        ListCourse.Add(Next);
                        break;
                    }

                    At = Next;
                }

                if (ListCourse.Count >= 8)
                {
                    LayRiver(ListCourse, Accum, Lake, LakeSurface);
                }
            }
        }

        void MarkCorridor(int Cell, bool[] Used)
        {
            int X = Cell % Global;
            int Z = Cell / Global;
            for (int D = -1; D <= 1; D++)
            {
                for (int I = -1; I <= 1; I++)
                {
                    if (I != 0 && D != 0)
                    {
                        continue;
                    }

                    int NX = X + I;
                    int NZ = Z + D;
                    if (NX < 0 || NZ < 0 || NX >= Global || NZ >= Global)
                    {
                        continue;
                    }

                    Used[NZ * Global + NX] = true;
                }
            }
        }

        void LayRiver(List<int> Course, float[] Accum, bool[] Lake, float[] LakeSurface)
        {
            float Level = float.MaxValue;
            List<Vector3> ListPoints = new List<Vector3>();
            List<float> ListWidths = new List<float>();
            for (int C = 0; C < Course.Count; C++)
            {
                int Cell = Course[C];
                int X = Cell % Global;
                int Z = Cell / Global;
                float Surface;
                if (Lake[Cell] && LakeSurface[Cell] > -100000f)
                {
                    Surface = LakeSurface[Cell];
                    if (Surface > Level)
                    {
                        Surface = Level;
                    }
                }
                else
                {
                    Surface = Heights[X, Z] - 0.4f * Slot.ElevationScale;
                    if (Surface > Level - 0.12f * Slot.ElevationScale)
                    {
                        Surface = Level - 0.12f * Slot.ElevationScale;
                    }
        
                    Surface = Math.Max(Ocean.Level, Surface);
                }
        
        
                Level = Surface;
                float Width = 9f + (float)Math.Sqrt(Math.Max(1f, Accum[Cell])) * 0.42f;
                if (Width > 24f)
                {
                    Width = 24f;
                }
        
                Width = Math.Max(Width, Slot.Spacing * 2.5f);
        
                ListPoints.Add(new Vector3(ToWorld(X), ToWorld(Z), Surface));
                ListWidths.Add(Width);
                MarkWater(Cell, Surface);
        
            }
        
        
            // Choose the complete water profile before carving. A wide channel
            // otherwise lowers the next sample before its surface is chosen.
            for (int C = 0; C < Course.Count; C++)
            {
                if (!Lake[Course[C]])
                {
                    Channel(Course[C] % Global, Course[C] / Global, ListPoints[C].Z, ListWidths[C] * 0.62f);
                }
            }
        
        
            int Last = 0;
            for (int P = 1; P < ListPoints.Count; P++)
            {
                float DX = ListPoints[P].X - ListPoints[Last].X;
                float DY = ListPoints[P].Y - ListPoints[Last].Y;
                float Dist = (float)Math.Sqrt(DX * DX + DY * DY);
                bool End = P == ListPoints.Count - 1;
                if (!End && Dist < 32f)
                {
                    continue;
                }
        
        
                if (Dist < 16f)
                {
                    continue;
                }
        
        
                WaterVolume River = new WaterVolume();
                River.Kind = WaterKind.River;
                River.Look = Meltwater(FromWorld(ListPoints[P].X), FromWorld(ListPoints[P].Y), ListPoints[P].Z);
                River.Start = ListPoints[Last];
                River.End = ListPoints[P];
                River.Width = (ListWidths[Last] + ListWidths[P]) * 0.5f;
                River.Depth = Math.Max(5f, Slot.Spacing * 0.15f);
                River.Speed = 36f;
                GiveWater(River);
                Last = P;
            }
        }

        void Channel(int X, int Z, float Surface, float Radius)
        {
            int Reach = Math.Max(1, (int)Math.Ceiling(Radius / Slot.Spacing));
            float Bed = Surface - Math.Max(2.6f, Slot.Spacing * 0.12f);
            for (int D = -Reach; D <= Reach; D++)
            {
                for (int I = -Reach; I <= Reach; I++)
                {
                    int NX = X + I;
                    int NZ = Z + D;
                    if (NX < 0 || NZ < 0 || NX >= Global || NZ >= Global)
                    {
                        continue;
                    }

                    float Dist = (float)Math.Sqrt(I * I + D * D) * Slot.Spacing;
                    if (Dist > Radius)
                    {
                        continue;
                    }

                    MarkWater(NZ * Global + NX, Surface);

                    float Along = Dist / Math.Max(Radius, 0.01f);
                    float Want = Bed + (Heights[NX, NZ] - Bed) * Along * Along;
                    if (Heights[NX, NZ] > Want)
                    {
                        Heights[NX, NZ] = Want;
                    }
                }
            }
        }

        int LowestNeighbor(int X, int Z)
        {
            int Best = Z * Global + X;
            float Height = Heights[X, Z];
            float BestSlope = 0f;
            for (int D = -1; D <= 1; D++)
            {
                for (int I = -1; I <= 1; I++)
                {
                    if (I == 0 && D == 0)
                    {
                        continue;
                    }

                    int NX = X + I;
                    int NZ = Z + D;
                    if (NX < 0 || NZ < 0 || NX >= Global || NZ >= Global)
                    {
                        continue;
                    }

                    float SlopeAdjustment;

                    if (I != 0 && D != 0)
                    {
                        SlopeAdjustment = 1.41421356f;
                    }
                    else
                    {
                        SlopeAdjustment = 1f;
                    }

                    float Slope = (Height - Heights[NX, NZ]) / (SlopeAdjustment);
                    if (Slope > BestSlope)
                    {
                        BestSlope = Slope;
                        Best = NZ * Global + NX;
                    }
                }
            }

            return Best;
        }

        void MarkWater(int Index, float Surface)
        {
            if (WaterCells == null || Index < 0 || Index >= WaterCells.Length)
            {
                return;
            }

            WaterCells[Index] = true;
            if (WaterSurface != null && Surface > WaterSurface[Index])
            {
                WaterSurface[Index] = Surface;
            }
        }

        bool ClearOfWater(int X, int Z, float Radius)
        {
            if (WaterCells == null)
            {
                return true;
            }

            float Ground = Heights[X, Z];
            int Reach = Math.Max(1, (int)Math.Ceiling((Radius + 64f) / Slot.Spacing));
            float Limit = (Radius + 64f) * (Radius + 64f);
            float Pad = Radius * Radius;
            float Step = Slot.Spacing * Slot.Spacing;
            for (int D = -Reach; D <= Reach; D++)
            {
                for (int I = -Reach; I <= Reach; I++)
                {
                    float Dist = (I * I + D * D) * Step;
                    if (Dist > Limit)
                    {
                        continue;
                    }

                    int NX = X + I;
                    int NZ = Z + D;
                    if (NX < 0 || NZ < 0 || NX >= Global || NZ >= Global)
                    {
                        continue;
                    }

                    int At = NZ * Global + NX;
                    if (!WaterCells[At])
                    {
                        continue;
                    }

                    if (Dist <= Pad)
                    {
                        return false;
                    }

                    if (WaterSurface != null && WaterSurface[At] > Ground + 0.2f)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        bool HoldsBank(int X, int Z)
        {
            if (WaterCells == null)
            {
                return false;
            }

            for (int D = -2; D <= 2; D++)
            {
                for (int I = -2; I <= 2; I++)
                {
                    int NX = X + I;
                    int NZ = Z + D;
                    if (NX < 0 || NZ < 0 || NX >= Global || NZ >= Global)
                    {
                        continue;
                    }

                    if (WaterCells[NZ * Global + NX])
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        void Bowl(int X, int Z, float Radius, float Surface)
        {
            int Reach = Math.Max(1, (int)Math.Ceiling(Radius / Slot.Spacing));
            for (int D = -Reach; D <= Reach; D++)
            {
                for (int I = -Reach; I <= Reach; I++)
                {
                    int NX = X + I;
                    int NZ = Z + D;
                    if (NX < 0 || NZ < 0 || NX >= Global || NZ >= Global)
                    {
                        continue;
                    }

                    float Dist = (float)Math.Sqrt(I * I + D * D) * Slot.Spacing;
                    if (Dist > Radius)
                    {
                        continue;
                    }

                    float Along = Dist / Math.Max(Radius, 0.01f);
                    float Want = Surface - 2.5f + 4f * Along * Along;
                    if (Heights[NX, NZ] > Want)
                    {
                        Heights[NX, NZ] = Want;
                    }
                }
            }
        }

        void Carve(int X, int Z, float Radius, float Depth)
        {
            int Reach = Math.Max(1, (int)Math.Ceiling(Radius / Slot.Spacing));
            for (int D = -Reach; D <= Reach; D++)
            {
                for (int I = -Reach; I <= Reach; I++)
                {
                    int NX = X + I;
                    int NZ = Z + D;
                    if (NX < 0 || NZ < 0 || NX >= Global || NZ >= Global)
                    {
                        continue;
                    }

                    float Dist = (float)Math.Sqrt(I * I + D * D) * Slot.Spacing;
                    if (Dist > Radius)
                    {
                        continue;
                    }

                    float Weight = 1f - Dist / Radius;
                    Heights[NX, NZ] -= Depth * Weight * Weight;
                }
            }
        }

    }
}
