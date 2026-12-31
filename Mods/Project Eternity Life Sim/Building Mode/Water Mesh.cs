using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class WaterMesh
    {
        // How far up the river a fall still whitens the water, and the fall over that length that whitens it whole.
        const float FallReach = 150f;
        const float WhiteFall = 28f;
        // How far from its widest line a river's froth starts, and over how much it thickens.
        const float BankReach = 95f;
        const float BankFade = 60f;
        // How far past the side of a river its bank is looked for, and how deep another water stands there for the river to open onto it.
        const float BankMargin = 48f;
        // How far past its side the sheet of a river can go.
        const float SideMargin = 8f;
        const float OpenDepth = 8f;
        // How close the levels of two waters lie where they make a single sheet, in units, and how many cells that sheet has at the most.
        const float JoinedLevel = 0.5f;
        const float MostJoinedCells = 100000f;
        // How far from its middle the current of a river still shows, and over what length it dies out at its two ends, in widths of the river.
        const float CurrentReach = 1.5f;
        const float CurrentFade = 6f;
        // The vertex opacity of water at a dry shore and over the depth that hides its bed; the shader reads it as the depth.
        const float ShoreShare = 0.15f;
        const float DeepShare = 0.85f;
        // How deep the water must stand, in units, to hide its bed.
        const float OpaqueDepth = 24f;
        // Where two brushed bodies are equally deep, the earlier one keeps the water by this much.
        const float OwnerMargin = 0.01f;

        public static List<WaterSheet> Build(IList<WaterVolume> Volumes, HeightField Ground, MapInfo Chunk = null)
        {
            List<WaterSheet> ListSheets = new List<WaterSheet>();
            if (Volumes == null || Volumes.Count == 0)
            {
                return ListSheets;
            }

            HashSet<WaterVolume> SetJoined = new HashSet<WaterVolume>();
            for (int V = 0; V < Volumes.Count; V++)
            {
                WaterVolume Volume = Volumes[V];
                if (Volume == null || SetJoined.Contains(Volume))
                {
                    continue;
                }

                if (Volume.Kind == WaterKind.Basin || Volume.Course != null)
                {
                    if (Ground != null)
                    {
                        List<WaterVolume> ListJoined = GetJoined(Volume, Volumes);
                        SetJoined.UnionWith(ListJoined);
                        ListSheets.Add(BrushSurface(ListJoined, Ground, Volumes));
                    }
                }
                else if (Volume.Kind == WaterKind.Pool)
                {
                    ListSheets.Add(Disc(Volume, Volumes));
                }
                else if (Volume.Kind == WaterKind.Waterfall)
                {
                    ListSheets.Add(Waterfall(Volume, Volumes));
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

            foreach (WaterSheet BuiltSheet in ListSheets)
            {
                ShadeUnderRock(BuiltSheet, Ground);
            }

            return ListSheets;
        }

        // Each vertex under the ground's surface near the cuts keeps the share of the sky the rock hides from it, traced as the dug
        // ground's vertices are.
        static void ShadeUnderRock(WaterSheet Sheet, HeightField Ground)
        {
            if (Ground == null || Ground.Excavation == null || Ground.Excavation.ListCuts.Count == 0)
            {
                return;
            }

            for (int V = 0; V < Sheet.Vertices.Length; V++)
            {
                Vector3 Point = Sheet.Vertices[V].Position;
                float Surface;
                if (Ground.Excavation.Affects(Point.X, Point.Z, Point.X, Point.Z) && Ground.Sample(Point.X, Point.Z, out Surface, out _, out _) && Point.Y < Surface)
                {
                    Sheet.Vertices[V].UnderRock = RockCover.TraceHiddenSky(Ground, Point);
                }
            }
        }

        private static WaterSheet Waterfall(WaterVolume Volume, IList<WaterVolume> Volumes)
        {
            float Top = Math.Max(Volume.Start.Z, Volume.End.Z);
            float Bottom = Math.Min(Volume.Start.Z, Volume.End.Z);
            WaterSheet Sheet = new WaterSheet();
            Sheet.Vertices = new WaterVertex[]
            {
                Fill(Volumes, Volume.Start.X, Volume.Start.Y, Top, .9f),
                Fill(Volumes, Volume.End.X, Volume.End.Y, Top, .9f),
                Fill(Volumes, Volume.End.X, Volume.End.Y, Bottom, .9f),
                Fill(Volumes, Volume.Start.X, Volume.Start.Y, Bottom, .9f),
            };
            WaterLookStyle Style = WorldWater.GetStyle(Volume.Look);
            for (int V = 0; V < Sheet.Vertices.Length; V++)
            {
                Sheet.Vertices[V].Shallow = Style.Shallow;
                Sheet.Vertices[V].Shallow.W = .9f;
                Sheet.Vertices[V].Deep = Style.Deep;
                Sheet.Vertices[V].Deep.W = Style.Specular;
                Sheet.Vertices[V].Strengths = new Vector4(0f, Style.Strengths.Y, Style.Strengths.Z, 1f);
            }
            Sheet.Indices = new int[] { 0, 1, 2, 0, 2, 3, 2, 1, 0, 3, 2, 0 };
            return Sheet;
        }

        // The brushed waters that make a single sheet with one of them: those at its level where they overlap.
        static List<WaterVolume> GetJoined(WaterVolume Volume, IList<WaterVolume> Volumes)
        {
            List<WaterVolume> ListJoined = new List<WaterVolume> { Volume };
            for (int J = 0; J < ListJoined.Count; J++)
            {
                foreach (WaterVolume OtherVolume in Volumes)
                {
                    if (OtherVolume != null && IsBrushed(OtherVolume) && !ListJoined.Contains(OtherVolume) && IsJoined(ListJoined[J], OtherVolume))
                    {
                        ListJoined.Add(OtherVolume);
                    }
                }
            }

            return ListJoined;
        }

        static bool IsJoined(WaterVolume First, WaterVolume Second)
        {
            if (First.Course != null && Second.Course != null)
            {
                return false;
            }

            if (Second.Course != null)
            {
                return IsJoined(Second, First);
            }

            // Second is a lake.
            Vector2 Middle = new Vector2(Second.Start.X, Second.Start.Y);
            if (First.Course == null)
            {
                return MathF.Abs(First.Start.Z - Second.Start.Z) < JoinedLevel && Vector2.Distance(new Vector2(First.Start.X, First.Start.Y), Middle) < First.Radius + Second.Radius;
            }

            foreach (Vector3 Sample in First.Course.ListSamples)
            {
                if (MathF.Abs(Sample.Z - Second.Start.Z) < JoinedLevel && Vector2.Distance(new Vector2(Sample.X, Sample.Y), Middle) < Second.Radius)
                {
                    return true;
                }
            }

            return false;
        }

        // The joined water that stands the deepest at a place.
        static WaterVolume GetDeepest(List<WaterVolume> ListJoined, HeightField Ground, float X, float Y)
        {
            WaterVolume Deepest = ListJoined[0];
            if (ListJoined.Count == 1)
            {
                return Deepest;
            }

            float Depth = Deepest.WetDepth(Ground, X, Y);
            for (int J = 1; J < ListJoined.Count; J++)
            {
                float OtherDepth = ListJoined[J].WetDepth(Ground, X, Y);
                if (OtherDepth > Depth)
                {
                    Depth = OtherDepth;
                    Deepest = ListJoined[J];
                }
            }

            return Deepest;
        }

        // A wide water takes larger cells: the small ones would make millions of them over a whole chunk.
        static float GetStep(WaterVolume Volume)
        {
            float Step = 4f;
            while (Step < Volume.Width / 32f)
            {
                Step *= 2f;
            }

            return Step;
        }

        static WaterSheet BrushSurface(List<WaterVolume> ListJoined, HeightField Ground, IList<WaterVolume> Volumes)
        {
            Vector2 Low = new Vector2(float.MaxValue);
            Vector2 High = new Vector2(float.MinValue);
            float Step = Ground.Spacing;
            foreach (WaterVolume Volume in ListJoined)
            {
                Vector2 VolumeLow = new Vector2(Volume.Start.X - Volume.Radius, Volume.Start.Y - Volume.Radius);
                Vector2 VolumeHigh = new Vector2(Volume.Start.X + Volume.Radius, Volume.Start.Y + Volume.Radius);
                if (Volume.Course != null)
                {
                    VolumeLow = Volume.Course.Minimum;
                    VolumeHigh = Volume.Course.Maximum;
                }

                Low = Vector2.Min(Low, VolumeLow);
                High = Vector2.Max(High, VolumeHigh);
                Step = Math.Min(Step, GetStep(Volume));
            }

            float SizeX = (Ground.SamplesX - 1) * Ground.Spacing;
            float SizeY = (Ground.SamplesZ - 1) * Ground.Spacing;
            Low = Vector2.Clamp(Low, Vector2.Zero, new Vector2(SizeX, SizeY));
            High = Vector2.Clamp(High, Vector2.Zero, new Vector2(SizeX, SizeY));
            // A pond that joins a wide river takes larger cells too.
            while (ListJoined.Count > 1 && Step < Ground.Spacing && (High.X - Low.X) / Step * ((High.Y - Low.Y) / Step) > MostJoinedCells)
            {
                Step *= 2f;
            }

            int X0 = Convert.ToInt32(MathF.Floor(Low.X / Step));
            int Y0 = Convert.ToInt32(MathF.Floor(Low.Y / Step));
            int W = Convert.ToInt32(MathF.Ceiling(High.X / Step)) - X0 + 1;
            int H = Convert.ToInt32(MathF.Ceiling(High.Y / Step)) - Y0 + 1;
            WaterShoreSheet Sheet = new WaterShoreSheet(Volumes, ListJoined, Ground);
            if (W < 2 || H < 2)
            {
                return Pack(Sheet.ListVertices, Sheet.ListIndices);
            }
            ShoreNode[] ArrayNodes = new ShoreNode[W * H];
            for (int Y = 0; Y < H; Y++)
            {
                for (int X = 0; X < W; X++)
                {
                    float East = Math.Min(SizeX, (X0 + X) * Step);
                    float North = Math.Min(SizeY, (Y0 + Y) * Step);
                    bool Wet = false;
                    foreach (WaterVolume Volume in ListJoined)
                    {
                        Wet |= Volume.IsWet(Ground, East, North);
                    }

                    ArrayNodes[Y * W + X] = new ShoreNode { X = East, Y = North, Wet = Wet };
                }
            }

            WriteDepths(ArrayNodes, W, ListJoined, Volumes, Ground);
            for (int Y = 1; Y < H; Y++)
            {
                for (int X = 1; X < W; X++)
                {
                    int Index = Y * W + X;
                    ShoreNode A = ArrayNodes[Index - W - 1];
                    ShoreNode B = ArrayNodes[Index - W];
                    ShoreNode C = ArrayNodes[Index];
                    ShoreNode D = ArrayNodes[Index - 1];
                    int Mask = Convert.ToInt32(A.Wet) + 2 * Convert.ToInt32(B.Wet) + 4 * Convert.ToInt32(C.Wet) + 8 * Convert.ToInt32(D.Wet);
                    if (Mask != 0)
                    {
                        EmitCell(Sheet, A, B, C, D, Mask);
                    }
                }
            }

            WaterSheet Surface = Pack(Sheet.ListVertices, Sheet.ListIndices);
            foreach (WaterVolume Volume in ListJoined)
            {
                if (Volume.Course != null)
                {
                    MarkFroth(Surface, Volume, Volumes, Ground);
                    MarkCurrent(Surface, Volume);
                }
            }

            return Surface;
        }

        // The depth of the wet nodes and of the dry ones beside them, where the shore passes. No surface reads the others.
        static void WriteDepths(ShoreNode[] ArrayNodes, int Width, List<WaterVolume> ListJoined, IList<WaterVolume> Volumes, HeightField Ground)
        {
            int Height = ArrayNodes.Length / Width;
            bool[] ArrayRead = new bool[ArrayNodes.Length];
            for (int N = 0; N < ArrayNodes.Length; N++)
            {
                if (!ArrayNodes[N].Wet)
                {
                    continue;
                }

                for (int Y = Math.Max(0, N / Width - 1); Y <= Math.Min(Height - 1, N / Width + 1); Y++)
                {
                    for (int X = Math.Max(0, N % Width - 1); X <= Math.Min(Width - 1, N % Width + 1); X++)
                    {
                        ArrayRead[Y * Width + X] = true;
                    }
                }
            }

            for (int N = 0; N < ArrayNodes.Length; N++)
            {
                if (!ArrayRead[N])
                {
                    continue;
                }

                WaterVolume Deepest = GetDeepest(ListJoined, Ground, ArrayNodes[N].X, ArrayNodes[N].Y);
                float Depth = Deepest.WetDepth(Ground, ArrayNodes[N].X, ArrayNodes[N].Y);
                if (Depth > 0f)
                {
                    Depth = GetOwnedDepth(Volumes, ListJoined, Volumes.IndexOf(Deepest), Ground, ArrayNodes[N].X, ArrayNodes[N].Y, Depth);
                }

                ArrayNodes[N].Depth = Depth;
                ArrayNodes[N].Wet = Depth > 0f;
            }
        }

        // Each vertex of a river keeps how much the river falls just before it, for the froth of the fall and of its foot, and how close it lies to
        // the banks. A steep bank leaves no shallows for the froth to show in.
        static void MarkFroth(WaterSheet Sheet, WaterVolume River, IList<WaterVolume> Volumes, HeightField Ground)
        {
            float BankFroth = WorldWater.GetStyle(River.Look).Strengths.X;
            for (int V = 0; V < Sheet.Vertices.Length; V++)
            {
                Vector2 Place = Sheet.Vertices[V].WorldXZ;
                float Level;
                Vector2 Direction;
                float Away = River.Course.Distance(Place, out Level, out Direction);
                if (Away > River.Width * 0.5f + SideMargin)
                {
                    // A vertex of the lake the river joins.
                    continue;
                }

                float UpperLevel;
                River.Course.Distance(Place - Direction * FallReach, out UpperLevel, out _);
                float BankShare = MathHelper.Clamp((Away - River.Width * 0.5f + BankReach) / BankFade, 0f, 1f);
                if (BankShare > 0f && Volumes.Count > 1)
                {
                    BankShare *= GetBankShare(River, Volumes, Ground, Place, Direction, Away);
                }

                Sheet.Vertices[V].Strengths.X = Math.Max(Sheet.Vertices[V].Strengths.X, BankFroth * BankShare);
                Sheet.Vertices[V].Strengths.W = MathHelper.Clamp((UpperLevel - Level) / WhiteFall, 0f, 1f);
            }
        }

        // Each vertex of a river keeps where it lies along it, so the ripples follow its bends. The current dies out where the river opens onto another water.
        static void MarkCurrent(WaterSheet Sheet, WaterVolume River)
        {
            if (WorldWater.GetCurrent().ListLook[River.Look].CurrentShare <= 0f)
            {
                return;
            }

            float Length = River.Course.GetLength();
            for (int V = 0; V < Sheet.Vertices.Length; V++)
            {
                Vector2 Place = Sheet.Vertices[V].WorldXZ;
                float Away = River.Course.Distance(Place, out _, out _);
                if (Away > River.Width * CurrentReach)
                {
                    continue;
                }

                Vector2 PlaceAlong = River.Course.GetPlaceAlong(Place);
                float Beside = MathHelper.Clamp((River.Width * CurrentReach - Away) / (River.Width * (CurrentReach - 0.5f)), 0f, 1f);
                float FromEnds = MathHelper.Clamp(Math.Min(PlaceAlong.X, Length - PlaceAlong.X) / (River.Width * CurrentFade), 0f, 1f);
                Sheet.Vertices[V].Current = new Vector4(PlaceAlong.X, PlaceAlong.Y / (River.Width * 0.5f), Beside * FromEnds, Sheet.Vertices[V].Current.W);
                Sheet.Vertices[V].Look = River.Look;
            }
        }

        // 1 where the closest side of a river is a bank, and 0 where it opens onto another water. Away is how far the place is from the middle of the river.
        static float GetBankShare(WaterVolume River, IList<WaterVolume> Volumes, HeightField Ground, Vector2 Place, Vector2 Direction, float Away)
        {
            Vector2 Outward = new Vector2(-Direction.Y, Direction.X);
            if (River.Course.Distance(Place + Outward, out _, out _) < Away)
            {
                Outward = -Outward;
            }

            Vector2 Bank = Place + Outward * (River.Width * 0.5f - Away + BankMargin);
            float Depth = 0f;
            foreach (WaterVolume OtherVolume in Volumes)
            {
                if (OtherVolume != null && OtherVolume != River && IsBrushed(OtherVolume))
                {
                    Depth = Math.Max(Depth, OtherVolume.WetDepth(Ground, Bank.X, Bank.Y));
                }
            }

            return 1f - MathHelper.Clamp(Depth / OpenDepth, 0f, 1f);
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

            WaterShoreSheet Sheet = new WaterShoreSheet(Volumes, new List<WaterVolume> { Volume }, Ground);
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

                    EmitCell(Sheet, A, B, C, D, Mask);
                }
            }

            if (Sheet.ListVertices.Count < 3 || Sheet.ListIndices.Count < 3)
            {
                return null;
            }

            return Pack(Sheet.ListVertices, Sheet.ListIndices);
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

            WaterShoreSheet Sheet = new WaterShoreSheet(Volumes, new List<WaterVolume> { Volume }, Ground);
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

                    EmitCell(Sheet, A, B, C, D, Mask);
                }
            }

            if (Sheet.ListVertices.Count < 3 || Sheet.ListIndices.Count < 3)
            {
                return null;
            }

            return Pack(Sheet.ListVertices, Sheet.ListIndices);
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

        static void EmitCell(WaterShoreSheet Sheet, ShoreNode A, ShoreNode B, ShoreNode C, ShoreNode D, int Mask)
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
                    Sheet.AddTriangle(P0, Bottom, Left);
                    break;

                case 2:
                    Sheet.AddTriangle(Bottom, P1, Right);
                    break;

                case 4:
                    Sheet.AddTriangle(Right, P2, Top);
                    break;

                case 8:
                    Sheet.AddTriangle(Left, Top, P3);
                    break;

                case 3:
                    Sheet.AddTriangle(P0, P1, Right);
                    Sheet.AddTriangle(P0, Right, Left);
                    break;

                case 5:
                    Sheet.AddTriangle(P0, Bottom, Left);
                    Sheet.AddTriangle(Right, P2, Top);
                    break;

                case 6:
                    Sheet.AddTriangle(Bottom, P1, P2);
                    Sheet.AddTriangle(Bottom, P2, Top);
                    break;

                case 7:
                    Sheet.AddTriangle(P0, P1, P2);
                    Sheet.AddTriangle(P0, P2, Top);
                    Sheet.AddTriangle(P0, Top, Left);
                    break;

                case 9:
                    Sheet.AddTriangle(P0, Bottom, P3);
                    Sheet.AddTriangle(Bottom, Top, P3);
                    break;

                case 10:
                    Sheet.AddTriangle(Bottom, P1, Right);
                    Sheet.AddTriangle(Left, Top, P3);
                    break;

                case 11:
                    Sheet.AddTriangle(P0, P1, Right);
                    Sheet.AddTriangle(P0, Right, Top);
                    Sheet.AddTriangle(P0, Top, P3);
                    break;

                case 12:
                    Sheet.AddTriangle(Left, Right, P2);
                    Sheet.AddTriangle(Left, P2, P3);
                    break;

                case 13:
                    Sheet.AddTriangle(P0, Bottom, Right);
                    Sheet.AddTriangle(P0, Right, P2);
                    Sheet.AddTriangle(P0, P2, P3);
                    break;

                case 14:
                    Sheet.AddTriangle(Bottom, P1, P2);
                    Sheet.AddTriangle(Bottom, P2, P3);
                    Sheet.AddTriangle(Bottom, P3, Left);
                    break;

                case 15:
                    Sheet.AddTriangle(P0, P1, P2);
                    Sheet.AddTriangle(P0, P2, P3);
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

        // Each corner's opacity follows the water standing over it, so the bed shows through the shallows and fades as the water deepens.
        // A corner of a sheet that follows its body's wet ground, at the body's surface.
        internal static WaterVertex CreateShoreVertex(IList<WaterVolume> Volumes, List<WaterVolume> ListJoined, HeightField Ground, Vector2 Position)
        {
            WaterVolume Volume = GetDeepest(ListJoined, Ground, Position.X, Position.Y);
            return Fill(Volumes, Position.X, Position.Y, Volume.SurfaceAt(Position.X, Position.Y), GetDepthShare(Volumes, Volume, Ground, Position.X, Position.Y));
        }

        // How much of a wave stands over Depth units of water, as ShoreFade in Water Surface.fx.
        public static float GetShoreFade(float Depth)
        {
            float DepthShare = MathHelper.Lerp(ShoreShare, DeepShare, MathHelper.Clamp(Depth / OpaqueDepth, 0f, 1f));
            return MathHelper.Clamp((DepthShare - 0.15f) / 0.7f, 0f, 1f);
        }

        // The opacity a vertex keeps for the water standing over it: its own body's, or deeper brushed water overlapping it,
        // so where two bodies meet neither edge reads as a shore.
        static float GetDepthShare(IList<WaterVolume> Volumes, WaterVolume Volume, HeightField Ground, float X, float Y)
        {
            float Depth = 0f;
            if (IsBrushed(Volume))
            {
                Depth = Volume.WetDepth(Ground, X, Y);
            }
            else
            {
                float Height;
                float SlopeX;
                float SlopeY;
                if (Ground.Sample(X, Y, out Height, out SlopeX, out SlopeY))
                {
                    Depth = Volume.SurfaceAt(X, Y) - Height;
                }
            }

            foreach (WaterVolume OtherVolume in Volumes)
            {
                if (OtherVolume != null && OtherVolume != Volume && IsBrushed(OtherVolume))
                {
                    Depth = Math.Max(Depth, OtherVolume.WetDepth(Ground, X, Y));
                }
            }

            return MathHelper.Lerp(ShoreShare, DeepShare, MathHelper.Clamp(Depth / OpaqueDepth, 0f, 1f));
        }

        // The depth a brushed body keeps at a point other brushed water overlaps: the point belongs to the deepest water, the earlier body on a tie,
        // so each overlap is drawn once and the two sheets meet where their depths cross.
        static float GetOwnedDepth(IList<WaterVolume> Volumes, List<WaterVolume> ListJoined, int VolumeIndex, HeightField Ground, float X, float Y, float Depth)
        {
            float OwnedDepth = Depth;
            for (int V = 0; V < Volumes.Count; V++)
            {
                WaterVolume OtherVolume = Volumes[V];
                if (V == VolumeIndex || OtherVolume == null || !IsBrushed(OtherVolume) || ListJoined.Contains(OtherVolume))
                {
                    continue;
                }

                float OtherDepth = OtherVolume.WetDepth(Ground, X, Y);
                if (OtherDepth <= 0f)
                {
                    continue;
                }

                float Lead = Depth - OtherDepth;
                if (V < VolumeIndex)
                {
                    Lead -= OwnerMargin;
                }
                else
                {
                    Lead += OwnerMargin;
                }

                OwnedDepth = Math.Min(OwnedDepth, Lead);
            }

            return OwnedDepth;
        }

        // A basin, or a river drawn along a course: its water follows the dug ground rather than a level of its own.
        static bool IsBrushed(WaterVolume Volume)
        {
            return Volume.Kind == WaterKind.Basin || Volume.Course != null;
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
            // The froth of the banks thickens over the last shallows.
            Vertex.Strengths = Style.Strengths;
            Vertex.Strengths.X *= MathHelper.Clamp((0.55f - Alpha) / 0.25f, 0f, 1f);
            Vertex.Current.W = Style.StreamShare;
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
