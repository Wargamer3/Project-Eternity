using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class WaterMesh
    {

        public static List<WaterSheet> Build(IList<WaterVolume> Volumes, HeightField Ground, MapInfo Chunk = null)
        {
            List<WaterSheet> ListSheets = new List<WaterSheet>();
            if (Volumes == null || Volumes.Count == 0)
            {
                return ListSheets;
            }

            for (int V = 0; V < Volumes.Count; V++)
            {
                WaterVolume Volume = Volumes[V];
                if (Volume == null)
                {
                    continue;
                }

                if (Volume.Kind == WaterKind.Pool)
                {
                    ListSheets.Add(Disc(Volume, Volumes));
                }
                else if (Volume.Kind == WaterKind.River)
                {
                    WaterSheet Bank = Contour(Volume, Ground, Volumes);
                    WaterSheet Selecteditem;

                    if (Bank != null && Bank.Vertices.Length > 0)
                    {
                        Selecteditem = Bank;
                    }
                    else
                    {
                        Selecteditem = Ribbon(Volume, Volumes);
                    }

                    ListSheets.Add(Selecteditem);
                }
                else
                {
                    WaterSheet Shore = Lake(Volume, Ground, Volumes);
                    if (Shore != null && Shore.Vertices.Length > 0)
                    {
                        ListSheets.Add(Shore);
                    }
                }
            }

            return ListSheets;
        }

        static WaterSheet Lake(WaterVolume Volume, HeightField Ground, IList<WaterVolume> Volumes)
        {
            bool[] ArrayWet;
            float[] ArrayDepths;
            int W;
            int H;
            float Step;
            if (Volume == null || !Volume.PrepareBasin(Ground, out ArrayWet, out ArrayDepths, out W, out H, out Step))
            {
                return null;
            }

            ShoreNode[] ArrayNodes = new ShoreNode[W * H];
            for (int Y = 0; Y < H; Y++)
            {
                for (int X = 0; X < W; X++)
                {
                    int At = Y * W + X;
                    ArrayNodes[At].X = X * Step;
                    ArrayNodes[At].Y = Y * Step;
                    ArrayNodes[At].Depth = ArrayDepths[At];
                    ArrayNodes[At].Wet = ArrayWet[At];
                }
            }

            List<WaterVertex> ListVertices = new List<WaterVertex>();
            List<int> ListIndices = new List<int>();
            for (int Y = 0; Y < H - 1; Y++)
            {
                for (int X = 0; X < W - 1; X++)
                {
                    ShoreNode A = ArrayNodes[Y * W + X];
                    ShoreNode B = ArrayNodes[Y * W + X + 1];
                    ShoreNode C = ArrayNodes[(Y + 1) * W + X + 1];
                    ShoreNode D = ArrayNodes[(Y + 1) * W + X];
                    int MaskAdjustment;

                    if (B.Wet)
                    {
                        MaskAdjustment = 2;
                    }
                    else
                    {
                        MaskAdjustment = 0;
                    }

                    int MaskAdjustment2;

                    if (C.Wet)
                    {
                        MaskAdjustment2 = 4;
                    }
                    else
                    {
                        MaskAdjustment2 = 0;
                    }

                    int MaskAdjustment3;

                    if (D.Wet)
                    {
                        MaskAdjustment3 = 8;
                    }
                    else
                    {
                        MaskAdjustment3 = 0;
                    }

                    int Mask = (Convert.ToInt32(A.Wet)) | (MaskAdjustment) | (MaskAdjustment2) | (MaskAdjustment3);
                    if (Mask == 0)
                    {
                        continue;
                    }

                    EmitCell(ListVertices, ListIndices, Volumes, Volume, A, B, C, D, Mask);
                }
            }

            if (ListVertices.Count < 3 || ListIndices.Count < 3)
            {
                return null;
            }

            return Pack(ListVertices, ListIndices);
        }


        static WaterSheet Disc(WaterVolume Pool, IList<WaterVolume> Volumes)
        {
            int Rings = Math.Max(1, (int)Math.Ceiling(Pool.Radius / WaterPlace.Quad));
            int Segments = Math.Max(8, (int)Math.Ceiling(Math.PI * 2f * Pool.Radius / WaterPlace.Quad));
            List<WaterVertex> ListVertices = new List<WaterVertex>();
            List<int> ListIndices = new List<int>();
            ListVertices.Add(Fill(Volumes, Pool.Start.X, Pool.Start.Y, Pool.Start.Z, 0.85f));
            for (int R = 1; R <= Rings; R++)
            {
                float Reach = Pool.Radius * R / Rings;
                float Alpha;
                if (R == Rings)
                {
                    Alpha = 0.15f;
                }
                else
                {
                    Alpha = 0.85f;
                }
                for (int S = 0; S < Segments; S++)
                {
                    float Angle = MathHelper.TwoPi * S / Segments;
                    float X = Pool.Start.X + (float)Math.Cos(Angle) * Reach;
                    float Y = Pool.Start.Y + (float)Math.Sin(Angle) * Reach;
                    ListVertices.Add(Fill(Volumes, X, Y, Pool.Start.Z, Alpha));
                }
            }

            for (int R = 1; R <= Rings; R++)
            {
                for (int S = 0; S < Segments; S++)
                {
                    int Next = (S + 1) % Segments;
                    int Outer = 1 + (R - 1) * Segments + S;
                    int OuterNext = 1 + (R - 1) * Segments + Next;
                    if (R == 1)
                    {
                        ListIndices.Add(0);
                        ListIndices.Add(Outer);
                        ListIndices.Add(OuterNext);
                    }
                    else
                    {
                        int Inner = 1 + (R - 2) * Segments + S;
                        int InnerNext = 1 + (R - 2) * Segments + Next;
                        ListIndices.Add(Inner);
                        ListIndices.Add(Outer);
                        ListIndices.Add(OuterNext);
                        ListIndices.Add(Inner);
                        ListIndices.Add(OuterNext);
                        ListIndices.Add(InnerNext);
                    }
                }
            }

            return Pack(ListVertices, ListIndices);
        }

        static WaterSheet Ribbon(WaterVolume River, IList<WaterVolume> Volumes)
        {
            Vector2 Along = new Vector2(River.End.X - River.Start.X, River.End.Y - River.Start.Y);
            float Length = Along.Length();
            if (Length < 0.001f)
            {
                return new WaterSheet();
            }

            Along /= Length;
            Vector2 Side = new Vector2(-Along.Y, Along.X);
            int Steps = Math.Max(1, (int)Math.Ceiling(Length / WaterPlace.Quad));
            List<WaterVertex> ListVertices = new List<WaterVertex>();
            List<int> ListIndices = new List<int>();
            for (int S = 0; S <= Steps; S++)
            {
                float T = S / (float)Steps;
                Vector2 Center = new Vector2(MathHelper.Lerp(River.Start.X, River.End.X, T), MathHelper.Lerp(River.Start.Y, River.End.Y, T));
                float Height = MathHelper.Lerp(River.Start.Z, River.End.Z, T);
                for (int A = 0; A < 3; A++)
                {
                    float Offset = (A - 1) * River.Width * 0.5f;
                    float Alpha;
                    if (A == 1)
                    {
                        Alpha = 0.85f;
                    }
                    else
                    {
                        Alpha = 0.15f;
                    }
                    ListVertices.Add(Fill(Volumes, Center.X + Side.X * Offset, Center.Y + Side.Y * Offset, Height, Alpha));
                }
            }

            for (int S = 0; S < Steps; S++)
            {
                int Row = S * 3;
                ListIndices.Add(Row);
                ListIndices.Add(Row + 3);
                ListIndices.Add(Row + 4);
                ListIndices.Add(Row);
                ListIndices.Add(Row + 4);
                ListIndices.Add(Row + 1);
                ListIndices.Add(Row + 1);
                ListIndices.Add(Row + 4);
                ListIndices.Add(Row + 5);
                ListIndices.Add(Row + 1);
                ListIndices.Add(Row + 5);
                ListIndices.Add(Row + 2);
            }

            return Pack(ListVertices, ListIndices);
        }

        struct ShoreNode
        {
            public float X;
            public float Y;
            public float Depth;
            public bool Wet;
        }


        static WaterSheet Contour(WaterVolume Volume, HeightField Ground, IList<WaterVolume> Volumes)
        {
            if (Volume == null || Ground == null)
            {
                return null;
            }

            float MinX;
            float MinY;
            float MaxX;
            float MaxY;
            if (!ShoreBounds(Volume, Ground, out MinX, out MinY, out MaxX, out MaxY))
            {
                return null;
            }

            float Step = 4f;
            float SpanX = MaxX - MinX;
            float SpanY = MaxY - MinY;
            if (SpanX < Step || SpanY < Step)
            {
                return null;
            }

            while (SpanX / Step * (SpanY / Step) > 4096f)
            {
                Step *= 2f;
            }

            int X0 = (int)Math.Floor(MinX / Step);
            int Y0 = (int)Math.Floor(MinY / Step);
            int X1 = (int)Math.Ceiling(MaxX / Step);
            int Y1 = (int)Math.Ceiling(MaxY / Step);
            int W = X1 - X0 + 1;
            int H = Y1 - Y0 + 1;
            if (W < 2 || H < 2 || W > 96 || H > 96)
            {
                return null;
            }

            ShoreNode[] ArrayNodes = new ShoreNode[W * H];
            bool[] ArraySeed = new bool[ArrayNodes.Length];
            float OriginX = X0 * Step;
            float OriginY = Y0 * Step;
            for (int Y = 0; Y < H; Y++)
            {
                for (int X = 0; X < W; X++)
                {
                    int At = Y * W + X;
                    float WorldX = OriginX + X * Step;
                    float WorldY = OriginY + Y * Step;
                    ArrayNodes[At].X = WorldX;
                    ArrayNodes[At].Y = WorldY;
                    float Height;
                    float SlopeX;
                    float SlopeY;
                    if (!Ground.Sample(WorldX, WorldY, out Height, out SlopeX, out SlopeY))
                    {
                        ArrayNodes[At].Depth = -1f;
                        continue;
                    }

                    ArrayNodes[At].Depth = Volume.SurfaceAt(WorldX, WorldY) - Height;
                    if (ArrayNodes[At].Depth > 0.05f && ShoreSeed(Volume, WorldX, WorldY))
                    {
                        ArraySeed[At] = true;
                    }
                }
            }

            bool Limit = Volume.Kind == WaterKind.River;
            float Reach = Math.Max(Volume.Width, 4f) * 0.55f;
            int ShoreHops = Math.Max(1, (int)Math.Ceiling(32f / Step));
            int[] ArrayHops = new int[ArrayNodes.Length];
            for (int I = 0; I < ArrayHops.Length; I++)
            {
                ArrayHops[I] = -1;
            }

            Queue<int> Open = new Queue<int>();
            for (int S = 0; S < ArraySeed.Length; S++)
            {
                if (!ArraySeed[S])
                {
                    continue;
                }

                ArrayNodes[S].Wet = true;
                ArrayHops[S] = 0;
                Open.Enqueue(S);
            }

            if (Open.Count == 0)
            {
                return null;
            }

            while (Open.Count > 0)
            {
                int At = Open.Dequeue();
                if (!Limit && ArrayHops[At] >= ShoreHops)
                {
                    continue;
                }

                int X = At % W;
                int Y = At / W;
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
                    int NYAdjustment;

                    if (S == 2)
                    {
                        NYAdjustment = 1;
                    }
                    else
                    {
                        int NYAdjustment2;
                        if (S == 3)
                        {
                            NYAdjustment2 = -1;
                        }
                        else
                        {
                            NYAdjustment2 = 0;
                        }
                    
                        NYAdjustment = NYAdjustment2;
                    }

                    int NY = Y + (NYAdjustment);
                    if (NX < 0 || NY < 0 || NX >= W || NY >= H)
                    {
                        continue;
                    }

                    int Next = NY * W + NX;
                    if (ArrayNodes[Next].Wet || ArrayNodes[Next].Depth <= 0.05f)
                    {
                        continue;
                    }

                    if (Limit && Volume.DistanceToCourse(ArrayNodes[Next].X, ArrayNodes[Next].Y) > Reach)
                    {
                        continue;
                    }

                    ArrayNodes[Next].Wet = true;
                    ArrayHops[Next] = ArrayHops[At] + 1;
                    Open.Enqueue(Next);
                }
            }

            List<WaterVertex> ListVertices = new List<WaterVertex>();
            List<int> ListIndices = new List<int>();
            for (int Y = 0; Y < H - 1; Y++)
            {
                for (int X = 0; X < W - 1; X++)
                {
                    ShoreNode A = ArrayNodes[Y * W + X];
                    ShoreNode B = ArrayNodes[Y * W + X + 1];
                    ShoreNode C = ArrayNodes[(Y + 1) * W + X + 1];
                    ShoreNode D = ArrayNodes[(Y + 1) * W + X];
                    int MaskAdjustment4;

                    if (B.Wet)
                    {
                        MaskAdjustment4 = 2;
                    }
                    else
                    {
                        MaskAdjustment4 = 0;
                    }

                    int MaskAdjustment5;

                    if (C.Wet)
                    {
                        MaskAdjustment5 = 4;
                    }
                    else
                    {
                        MaskAdjustment5 = 0;
                    }

                    int MaskAdjustment6;

                    if (D.Wet)
                    {
                        MaskAdjustment6 = 8;
                    }
                    else
                    {
                        MaskAdjustment6 = 0;
                    }

                    int Mask = (Convert.ToInt32(A.Wet)) | (MaskAdjustment4) | (MaskAdjustment5) | (MaskAdjustment6);
                    if (Mask == 0)
                    {
                        continue;
                    }

                    EmitCell(ListVertices, ListIndices, Volumes, Volume, A, B, C, D, Mask);
                }
            }

            if (ListVertices.Count < 3 || ListIndices.Count < 3)
            {
                return null;
            }

            return Pack(ListVertices, ListIndices);
        }


        static bool ShoreBounds(WaterVolume Volume, HeightField Ground, out float MinX, out float MinY, out float MaxX, out float MaxY)
        {
            MinX = float.MaxValue;
            MinY = float.MaxValue;
            MaxX = float.MinValue;
            MaxY = float.MinValue;
            if (Volume.Kind == WaterKind.Lake && Ground != null && Ground.SamplesX >= 2 && Ground.SamplesZ >= 2 && Ground.Spacing > 0.01f)
            {
                MinX = 0f;
                MinY = 0f;
                MaxX = (Ground.SamplesX - 1) * Ground.Spacing;
                MaxY = (Ground.SamplesZ - 1) * Ground.Spacing;
                return MaxX > MinX && MaxY > MinY;
            }

            if (Volume.Kind == WaterKind.Lake && Volume.LakeCells != null && Volume.Cell > 0.01f)
            {
                for (int L = 0; L < Volume.LakeCells.Length; L++)
                {
                    float X = (Volume.LakeCells[L] & 65535) * Volume.Cell;
                    float Y = (Volume.LakeCells[L] >> 16) * Volume.Cell;
                    MinX = Math.Min(MinX, X);
                    MinY = Math.Min(MinY, Y);
                    MaxX = Math.Max(MaxX, X);
                    MaxY = Math.Max(MaxY, Y);
                }

                float Pad = Volume.Cell * 2f;
                MinX -= Pad;
                MinY -= Pad;
                MaxX += Pad;
                MaxY += Pad;
                return MaxX > MinX && MaxY > MinY;
            }

            float Reach;
            if (Volume.Kind == WaterKind.River)
            {
                Reach = Volume.Width;
            }
            else
            {
                Reach = Math.Max(Volume.Radius, Volume.Width);
            }
            MinX = Math.Min(Volume.Start.X, Volume.End.X) - Reach;
            MinY = Math.Min(Volume.Start.Y, Volume.End.Y) - Reach;
            MaxX = Math.Max(Volume.Start.X, Volume.End.X) + Reach;
            MaxY = Math.Max(Volume.Start.Y, Volume.End.Y) + Reach;
            return Reach > 1f;
        }

        static bool ShoreSeed(WaterVolume Volume, float X, float Y)
        {
            if (Volume.Kind == WaterKind.River)
            {
                return Volume.DistanceToCourse(X, Y) <= Math.Max(4f, Volume.Width * 0.25f);
            }

            if (Volume.LakeCells == null || Volume.Cell <= 0.01f)
            {
                float DX = X - Volume.Start.X;
                float DY = Y - Volume.Start.Y;
                return DX * DX + DY * DY <= Volume.Radius * Volume.Radius;
            }

            float Reach = Volume.Cell * 0.55f;
            float ReachSq = Reach * Reach;
            for (int L = 0; L < Volume.LakeCells.Length; L++)
            {
                float CX = (Volume.LakeCells[L] & 65535) * Volume.Cell;
                float CY = (Volume.LakeCells[L] >> 16) * Volume.Cell;
                float DX = X - CX;
                float DY = Y - CY;
                if (DX * DX + DY * DY <= ReachSq)
                {
                    return true;
                }
            }

            return false;
        }

        static void EmitCell(List<WaterVertex> Vertices, List<int> Indices, IList<WaterVolume> Volumes, WaterVolume Volume, ShoreNode A, ShoreNode B, ShoreNode C, ShoreNode D, int Mask)
        {
            Vector2 P0 = new Vector2(A.X, A.Y);
            Vector2 P1 = new Vector2(B.X, B.Y);
            Vector2 P2 = new Vector2(C.X, C.Y);
            Vector2 P3 = new Vector2(D.X, D.Y);
            Vector2 Bottom = Cross(P0, P1, A.Depth, B.Depth);
            Vector2 Right = Cross(P1, P2, B.Depth, C.Depth);
            Vector2 Top = Cross(P3, P2, D.Depth, C.Depth);
            Vector2 Left = Cross(P0, P3, A.Depth, D.Depth);
            switch (Mask)
            {
                case 1:
                    Tri(Vertices, Indices, Volumes, Volume, P0, Bottom, Left, false, true, true);
                    break;

                case 2:
                    Tri(Vertices, Indices, Volumes, Volume, Bottom, P1, Right, true, false, true);
                    break;

                case 4:
                    Tri(Vertices, Indices, Volumes, Volume, Right, P2, Top, true, false, true);
                    break;

                case 8:
                    Tri(Vertices, Indices, Volumes, Volume, Left, Top, P3, true, true, false);
                    break;

                case 3:
                    Tri(Vertices, Indices, Volumes, Volume, P0, P1, Right, false, false, true);
                    Tri(Vertices, Indices, Volumes, Volume, P0, Right, Left, false, true, true);
                    break;

                case 5:
                    Tri(Vertices, Indices, Volumes, Volume, P0, Bottom, Left, false, true, true);
                    Tri(Vertices, Indices, Volumes, Volume, Right, P2, Top, true, false, true);
                    break;

                case 6:
                    Tri(Vertices, Indices, Volumes, Volume, Bottom, P1, P2, true, false, false);
                    Tri(Vertices, Indices, Volumes, Volume, Bottom, P2, Top, true, false, true);
                    break;

                case 7:
                    Tri(Vertices, Indices, Volumes, Volume, P0, P1, P2, false, false, false);
                    Tri(Vertices, Indices, Volumes, Volume, P0, P2, Top, false, false, true);
                    Tri(Vertices, Indices, Volumes, Volume, P0, Top, Left, false, true, true);
                    break;

                case 9:
                    Tri(Vertices, Indices, Volumes, Volume, P0, Bottom, P3, false, true, false);
                    Tri(Vertices, Indices, Volumes, Volume, Bottom, Top, P3, true, true, false);
                    break;

                case 10:
                    Tri(Vertices, Indices, Volumes, Volume, Bottom, P1, Right, true, false, true);
                    Tri(Vertices, Indices, Volumes, Volume, Left, Top, P3, true, true, false);
                    break;

                case 11:
                    Tri(Vertices, Indices, Volumes, Volume, P0, P1, Right, false, false, true);
                    Tri(Vertices, Indices, Volumes, Volume, P0, Right, Top, false, true, true);
                    Tri(Vertices, Indices, Volumes, Volume, P0, Top, P3, false, true, false);
                    break;

                case 12:
                    Tri(Vertices, Indices, Volumes, Volume, Left, Right, P2, true, true, false);
                    Tri(Vertices, Indices, Volumes, Volume, Left, P2, P3, true, false, false);
                    break;

                case 13:
                    Tri(Vertices, Indices, Volumes, Volume, P0, Bottom, Right, false, true, true);
                    Tri(Vertices, Indices, Volumes, Volume, P0, Right, P2, false, true, false);
                    Tri(Vertices, Indices, Volumes, Volume, P0, P2, P3, false, false, false);
                    break;

                case 14:
                    Tri(Vertices, Indices, Volumes, Volume, Bottom, P1, P2, true, false, false);
                    Tri(Vertices, Indices, Volumes, Volume, Bottom, P2, P3, true, false, false);
                    Tri(Vertices, Indices, Volumes, Volume, Bottom, P3, Left, true, false, true);
                    break;

                case 15:
                    Tri(Vertices, Indices, Volumes, Volume, P0, P1, P2, false, false, false);
                    Tri(Vertices, Indices, Volumes, Volume, P0, P2, P3, false, false, false);
                    break;
            }
        }

        static Vector2 Cross(Vector2 A, Vector2 B, float DepthA, float DepthB)
        {
            float Den = DepthA - DepthB;
            float T;
            if (Math.Abs(Den) < 0.0001f)
            {
                T = 0.5f;
            }
            else
            {
                T = DepthA / Den;
            }
            return Vector2.Lerp(A, B, MathHelper.Clamp(T, 0f, 1f));
        }

        static void Tri(List<WaterVertex> Vertices, List<int> Indices, IList<WaterVolume> Volumes, WaterVolume Volume, Vector2 A, Vector2 B, Vector2 C, bool EdgeA, bool EdgeB, bool EdgeC)
        {
            int Base = Vertices.Count;
            float SelectedAlpha;

            if (EdgeA)
            {
                SelectedAlpha = 0.15f;
            }
            else
            {
                SelectedAlpha = 0.85f;
            }

            Vertices.Add(Fill(Volumes, A.X, A.Y, Volume.SurfaceAt(A.X, A.Y), SelectedAlpha));
            float SelectedAlpha2;

            if (EdgeB)
            {
                SelectedAlpha2 = 0.15f;
            }
            else
            {
                SelectedAlpha2 = 0.85f;
            }

            Vertices.Add(Fill(Volumes, B.X, B.Y, Volume.SurfaceAt(B.X, B.Y), SelectedAlpha2));
            float SelectedAlpha3;

            if (EdgeC)
            {
                SelectedAlpha3 = 0.15f;
            }
            else
            {
                SelectedAlpha3 = 0.85f;
            }

            Vertices.Add(Fill(Volumes, C.X, C.Y, Volume.SurfaceAt(C.X, C.Y), SelectedAlpha3));
            Indices.Add(Base);
            Indices.Add(Base + 1);
            Indices.Add(Base + 2);
        }


        static WaterVertex Fill(IList<WaterVolume> Volumes, float X, float Y, float Height, float Alpha)
        {
            Vector3 Point = new Vector3(X, Y, Height);
            WaterLookStyle Style = WaterPlace.LookAt(Volumes, Point);
            WaterVertex Vertex = new WaterVertex();
            Vertex.Position = new Vector3(X, Height, Y);
            Vertex.WorldXZ = new Vector2(X, Y);
            Vertex.Flow = WaterPlace.FlowAt(Volumes, Point);
            Vertex.Shallow = Style.Shallow;
            Vertex.Shallow.W = Alpha;
            Vertex.Deep = Style.Deep;
            Vertex.Deep.W = Style.Specular;
            Vertex.Strengths = Style.Strengths;
            return Vertex;
        }


        static WaterSheet Pack(List<WaterVertex> Vertices, List<int> Indices)
        {
            WaterSheet Sheet = new WaterSheet();
            Sheet.Vertices = Vertices.ToArray();
            Sheet.Indices = Indices.ToArray();
            return Sheet;
        }
    }
}
