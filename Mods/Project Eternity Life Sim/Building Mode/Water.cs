using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public enum WaterLook { Tropical, Northern, Cave, Clear, Stream }

    // The presets the sea colors start from in the Environment tab.
    public enum SeaLooks { Northern, Tropical }

    public enum WaterKind { Pool, River, Lake, Waterfall, Basin, RiverPath }

    public struct WaterLookStyle
    {
        public Vector4 Shallow;
        public Vector4 Deep;
        // The froth along the banks, how much the light breaks over the surface, and the froth where the water falls. A vertex keeps its share of the fall in W.
        public Vector4 Strengths;
        public float Specular;
        // How much of the water is the thin layers of a clear stream, from 0 to 1.
        public float StreamShare;

        public static WaterLookStyle Of(WaterLook Look)
        {
            WaterLookStyle Style = new WaterLookStyle();
            Style.Shallow.W = 1f;
            Style.Deep.W = 1f;
            if (Look == WaterLook.Northern)
            {
                Style.Shallow = new Vector4(0.62f, 0.74f, 0.82f, 1f);
                Style.Deep = new Vector4(0.02f, 0.08f, 0.22f, 1f);
                Style.Specular = 0.7f;
                return Style;
            }

            if (Look == WaterLook.Cave)
            {
                Style.Shallow = new Vector4(0.05f, 0.08f, 0.06f, 1f);
                Style.Deep = new Vector4(0.01f, 0.02f, 0.02f, 1f);
                Style.Specular = 0.15f;
                return Style;
            }

            if (Look == WaterLook.Clear)
            {
                Style.Shallow = new Vector4(0.45f, 0.82f, 0.88f, 1f);
                Style.Deep = new Vector4(0.03f, 0.3f, 0.4f, 1f);
                Style.Strengths = new Vector4(0.6f, 0.2f, 0.55f, 0f);
                Style.Specular = 0.8f;
                return Style;
            }

            if (Look == WaterLook.Stream)
            {
                Style.Shallow = new Vector4(0.36f, 0.55f, 0.45f, 1f);
                Style.Deep = new Vector4(0.17f, 0.33f, 0.29f, 1f);
                Style.Strengths = new Vector4(0f, 0.06f, 0.05f, 0f);
                Style.Specular = 0.85f;
                Style.StreamShare = 1f;
                return Style;
            }

            Style.Shallow = new Vector4(0.18f, 0.72f, 0.48f, 1f);
            Style.Deep = new Vector4(0.02f, 0.35f, 0.38f, 1f);
            Style.Specular = 0.85f;
            return Style;
        }

        public static WaterLookStyle Average(WaterLookStyle A, WaterLookStyle B, int Count, int Next)
        {
            float Weight = Count / (float)Next;
            float Added = 1f / Next;
            WaterLookStyle Mixed = new WaterLookStyle();
            Mixed.Shallow = A.Shallow * Weight + B.Shallow * Added;
            Mixed.Deep = A.Deep * Weight + B.Deep * Added;
            Mixed.Strengths = A.Strengths * Weight + B.Strengths * Added;
            Mixed.Specular = A.Specular * Weight + B.Specular * Added;
            Mixed.StreamShare = A.StreamShare * Weight + B.StreamShare * Added;
            return Mixed;
        }
    }

    public class WaterVolume
    {
        public WaterKind Kind;
        public WaterLook Look;
        internal RiverCourse Course;
        public Vector3 Start;
        public Vector3 End;
        public float Radius;
        public float Width;
        public float Depth;
        public float Speed;
        public float Cell;
        public int[] LakeCells;
        HashSet<int> LakeLookup;
        HeightField BasinGround;
        int BasinSig;
        bool[] BasinWet;
        float[] BasinDepth;
        int BasinW;
        int BasinH;
        float BasinStep;

        public bool Footprint(float X, float Y, out float Surface, out Vector2 Flow)
        {
            Surface = Start.Z;
            Flow = Vector2.Zero;
            if (Kind == WaterKind.Waterfall)
            {
                return false;
            }
            if (Kind == WaterKind.Lake)
            {
                if (LakeCells != null && Cell > 0.01f)
                {
                    int CellX = (int)Math.Floor(X / Cell + 0.5f);
                    int CellY = (int)Math.Floor(Y / Cell + 0.5f);
                    for (int D = -2; D <= 2; D++)
                    {
                        for (int I = -2; I <= 2; I++)
                        {
                            if (Holds(CellX + I, CellY + D))
                            {
                                return true;
                            }
                        }
                    }

                    return false;
                }

                float LakeX = X - Start.X;
                float LakeY = Y - Start.Y;
                return LakeX * LakeX + LakeY * LakeY <= Radius * Radius;
            }

            if (Course != null)
            {
                float Distance;
                Vector2 Direction;
                if (Width * .5f <= Course.Radius)
                {
                    // Most of the ground is dry: only the stretches near the place can cover it.
                    Distance = Course.DistanceWithinRadius(new Vector2(X, Y), out Surface, out Direction);
                }
                else
                {
                    Distance = Course.Distance(new Vector2(X, Y), out Surface, out Direction);
                }

                Flow = Direction * Speed;
                return Distance <= Width * .5f;
            }
            if (Kind == WaterKind.Pool || Kind == WaterKind.Basin)
            {
                float DX = X - Start.X;
                float DY = Y - Start.Y;
                return DX * DX + DY * DY <= Radius * Radius;
            }

            Vector2 A = new Vector2(Start.X, Start.Y);
            Vector2 B = new Vector2(End.X, End.Y);
            Vector2 AB = B - A;
            float LengthSquared = AB.LengthSquared();
            float T = 0f;
            if (LengthSquared > 0.0001f)
            {
                T = MathHelper.Clamp(Vector2.Dot(new Vector2(X, Y) - A, AB) / LengthSquared, 0f, 1f);
            }

            Vector2 Closest = A + AB * T;
            float OffX = X - Closest.X;
            float OffY = Y - Closest.Y;
            float Half = Width * 0.5f;
            if (OffX * OffX + OffY * OffY > Half * Half)
            {
                return false;
            }

            Surface = MathHelper.Lerp(Start.Z, End.Z, T);
            if (LengthSquared > 0.0001f)
            {
                Flow = AB / (float)Math.Sqrt(LengthSquared) * Speed;
            }

            return true;
        }

        public bool Column(float FeetZ, float BodyHeight, float Surface)
        {
            return FeetZ <= Surface + 1f && FeetZ + BodyHeight >= Surface - Depth;
        }

        internal bool GetWaterfallHit(Ray LocalRay, float Reach, out float Distance, out Vector3 Normal)
        {
            Distance = 0f;
            Normal = Vector3.Zero;
            if (Kind != WaterKind.Waterfall)
            {
                return false;
            }
            Vector2 Span = new Vector2(End.X - Start.X, End.Y - Start.Y);
            float WidthSquared = Span.LengthSquared();
            if (WidthSquared <= .01f)
            {
                return false;
            }
            Normal = Vector3.Normalize(new Vector3(-Span.Y, 0f, Span.X));
            float Facing = Vector3.Dot(LocalRay.Direction, Normal);
            if (Math.Abs(Facing) < .001f)
            {
                return false;
            }
            Vector3 Top = new Vector3(Start.X, Start.Z, Start.Y);
            Distance = Vector3.Dot(Top - LocalRay.Position, Normal) / Facing;
            Vector3 Contact = LocalRay.Position + LocalRay.Direction * Distance;
            float Across = Vector2.Dot(new Vector2(Contact.X - Start.X, Contact.Z - Start.Y), Span) / WidthSquared;
            if (Facing > 0f)
            {
                Normal = -Normal;
            }
            return Distance >= 0f && Distance <= Reach && Across >= 0f && Across <= 1f && Contact.Y <= Math.Max(Start.Z, End.Z) && Contact.Y >= Math.Min(Start.Z, End.Z);
        }

        public float SurfaceAt(float X, float Y)
        {
            if (Course != null)
            {
                Course.Distance(new Vector2(X, Y), out float Level, out _);
                return Level;
            }
            if (Kind != WaterKind.River)
            {
                return Start.Z;
            }

            Vector2 A = new Vector2(Start.X, Start.Y);
            Vector2 B = new Vector2(End.X, End.Y);
            Vector2 AB = B - A;
            float LengthSquared = AB.LengthSquared();
            float T = 0f;
            if (LengthSquared > 0.0001f)
            {
                T = MathHelper.Clamp(Vector2.Dot(new Vector2(X, Y) - A, AB) / LengthSquared, 0f, 1f);
            }

            return MathHelper.Lerp(Start.Z, End.Z, T);
        }

        internal WaterVolume Copy()
        {
            WaterVolume Copy = new WaterVolume();
            Copy.Kind = Kind;
            Copy.Look = Look;
            Copy.Course = Course;
            Copy.Start = Start;
            Copy.End = End;
            Copy.Radius = Radius;
            Copy.Width = Width;
            Copy.Depth = Depth;
            Copy.Speed = Speed;
            Copy.Cell = Cell;
            Copy.LakeCells = LakeCells;
            return Copy;
        }

        public void SetLakeCells(int[] Cells)
        {
            LakeCells = Cells;
            LakeLookup = null;
        }

        public float DistanceToCourse(float X, float Y)
        {
            if (Course != null)
            {
                return Course.Distance(new Vector2(X, Y), out _, out _);
            }
            Vector2 A = new Vector2(Start.X, Start.Y);
            Vector2 B = new Vector2(End.X, End.Y);
            Vector2 AB = B - A;
            float LengthSquared = AB.LengthSquared();
            float T = 0f;
            if (LengthSquared > 0.0001f)
            {
                T = MathHelper.Clamp(Vector2.Dot(new Vector2(X, Y) - A, AB) / LengthSquared, 0f, 1f);
            }

            Vector2 Closest = A + AB * T;
            float OffX = X - Closest.X;
            float OffY = Y - Closest.Y;
            return (float)Math.Sqrt(OffX * OffX + OffY * OffY);
        }

        // Whether Height lies under the ground the water rests on, as in a tunnel dug beneath a lake or river. The water does not reach it.
        internal static bool UnderBed(HeightField Ground, float X, float Y, float Surface, float Height)
        {
            float Bed;
            return Ground != null && BedAt(Ground, X, Y, Surface, out Bed) && Height < Bed - 1f;
        }

        internal static bool BedAt(HeightField Ground, float X, float Y, float Surface, out float Bed)
        {
            if (Ground.Excavation != null && Ground.Excavation.Affects(X, Y, X, Y))
            {
                float Air = Ground.Excavation.GetDensity(Ground, new Vector3(X, Surface, Y));
                if (Air <= 0f)
                {
                    Bed = Surface - Air;
                    return true;
                }
                return Ground.SampleGround(X, Y, Surface + .05f, out Bed, out _, out _);
            }
            return Ground.Sample(X, Y, out Bed, out _, out _);
        }

        internal float WetDepth(HeightField Ground, float X, float Y)
        {
            float Surface = Start.Z;
            Vector2 At = new Vector2(X, Y);
            float Inside = Radius - Vector2.Distance(At, new Vector2(Start.X, Start.Y));
            if (Course != null)
            {
                Inside = Width * .5f - Course.Distance(At, out Surface, out _);
            }
            if (Inside < 0f)
            {
                return Inside;
            }
            if (BedAt(Ground, X, Y, Surface, out float Bed))
            {
                return Math.Min(Inside, Surface - Bed);
            }
            return -1f;
        }

        // Whether WetDepth is over 0 there. Most of a large area is away from a river, and only the stretches near the place can wet it.
        internal bool IsWet(HeightField Ground, float X, float Y)
        {
            if (Course != null && Width * .5f <= Course.Radius && Course.DistanceWithinRadius(new Vector2(X, Y), out _) >= Width * .5f)
            {
                return false;
            }

            return WetDepth(Ground, X, Y) > 0f;
        }

        public bool Covers(HeightField Ground, float X, float Y)
        {
            return Covers(Ground, X, Y, -0.05f);
        }

        public bool Covers(HeightField Ground, float X, float Y, float DryAbove)
        {
            if (Ground == null)
            {
                return false;
            }

            if (Course != null && DryAbove <= 0f && Width * .5f <= Course.Radius)
            {
                // Ground over the highest water around is dry, wherever it is.
                if (Ground.Excavation == null && Ground.Sample(X, Y, out float DryHeight, out _, out _) && DryHeight >= Course.LocalHighLevel + DryAbove)
                {
                    return false;
                }

                // The ground asks this for every one of its vertices. Only the stretches near the place can cover it.
                float Inside = Width * .5f - Course.DistanceWithinRadius(new Vector2(X, Y), out float Level);
                return Inside > -DryAbove && BedAt(Ground, X, Y, Level, out float Bed) && Level - Bed > -DryAbove;
            }

            if (Kind == WaterKind.Basin || Course != null)
            {
                return WetDepth(Ground, X, Y) > -DryAbove;
            }
            float Surface = SurfaceAt(X, Y);
            float Height;
            float SlopeX;
            float SlopeY;
            if (!Ground.Sample(X, Y, out Height, out SlopeX, out SlopeY) || Height >= Surface + DryAbove)
            {
                return false;
            }

            if (Kind == WaterKind.River)
            {
                return DistanceToCourse(X, Y) <= Math.Max(Width, 4f) * 0.55f;
            }

            if (Kind != WaterKind.Lake || LakeCells == null || Cell <= 0.01f)
            {
                return false;
            }

            bool[] ArrayWet;
            float[] ArrayDepths;
            int WidthN;
            int HeightN;
            float Step;
            if (!PrepareBasin(Ground, out ArrayWet, out ArrayDepths, out WidthN, out HeightN, out Step))
            {
                return false;
            }

            int X0 = (int)Math.Floor(X / Step);
            int Y0 = (int)Math.Floor(Y / Step);
            for (int D = 0; D <= 1; D++)
            {
                for (int I = 0; I <= 1; I++)
                {
                    int NX = X0 + I;
                    int NY = Y0 + D;
                    if (NX >= 0 && NY >= 0 && NX < WidthN && NY < HeightN && ArrayWet[NY * WidthN + NX])
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public bool PrepareBasin(HeightField Ground, out bool[] Wet, out float[] Depths, out int WidthN, out int HeightN, out float Step)
        {
            Wet = null;
            Depths = null;
            WidthN = 0;
            HeightN = 0;
            Step = 4f;
            if (Ground == null || Kind != WaterKind.Lake || LakeCells == null || LakeCells.Length == 0 || Cell <= 0.01f || Ground.SamplesX < 2 || Ground.SamplesZ < 2 || Ground.Spacing <= 0.01f)
            {
                return false;
            }

            int Sig = LakeCells.Length;
            for (int L = 0; L < LakeCells.Length; L++)
            {
                Sig = Sig * 31 + LakeCells[L];
            }

            Sig = Sig * 31 + Ground.SurfaceRevision;
            Sig = Sig * 31 + Start.Z.GetHashCode();
            Sig = Sig * 31 + Cell.GetHashCode();
            if (BasinGround == Ground && BasinSig == Sig && BasinWet != null && BasinDepth != null)
            {
                Wet = BasinWet;
                Depths = BasinDepth;
                WidthN = BasinW;
                HeightN = BasinH;
                Step = BasinStep;
                return BasinW >= 2 && BasinH >= 2;
            }

            float LimitX = (Ground.SamplesX - 1) * Ground.Spacing;
            float LimitY = (Ground.SamplesZ - 1) * Ground.Spacing;
            Step = 4f;
            while (Step < LimitX && Step < LimitY && (LimitX / Step + 1f) * (LimitY / Step + 1f) > 128f * 128f)
            {
                Step *= 2f;
            }

            WidthN = (int)Math.Floor(LimitX / Step + 0.001f) + 1;
            HeightN = (int)Math.Floor(LimitY / Step + 0.001f) + 1;
            if (WidthN < 2 || HeightN < 2)
            {
                return false;
            }

            int Count = WidthN * HeightN;
            Wet = new bool[Count];
            Depths = new float[Count];
            bool[] ArrayOpen = new bool[Count];
            int[] ArrayQueue = new int[Count];
            int Head = 0;
            int Tail = 0;
            float Surface = Start.Z;
            for (int Y = 0; Y < HeightN; Y++)
            {
                for (int X = 0; X < WidthN; X++)
                {
                    int At = Y * WidthN + X;
                    float WorldX = X * Step;
                    float WorldY = Y * Step;
                    float Height;
                    float SlopeX;
                    float SlopeY;
                    if (!Ground.Sample(WorldX, WorldY, out Height, out SlopeX, out SlopeY))
                    {
                        Depths[At] = -1f;
                        continue;
                    }

                    Depths[At] = Surface - Height;
                    if (Depths[At] <= 0.05f || !BesideSaved(WorldX, WorldY))
                    {
                        continue;
                    }

                    ArrayOpen[At] = true;
                    if (OnSaved(WorldX, WorldY))
                    {
                        Wet[At] = true;
                        ArrayQueue[Tail++] = At;
                    }
                }
            }

            while (Head < Tail)
            {
                int At = ArrayQueue[Head++];
                int X = At % WidthN;
                int Y = At / WidthN;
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
                    if (NX < 0 || NY < 0 || NX >= WidthN || NY >= HeightN)
                    {
                        continue;
                    }

                    int Next = NY * WidthN + NX;
                    if (Wet[Next] || !ArrayOpen[Next])
                    {
                        continue;
                    }

                    Wet[Next] = true;
                    ArrayQueue[Tail++] = Next;
                }
            }

            BasinGround = Ground;
            BasinSig = Sig;
            BasinWet = Wet;
            BasinDepth = Depths;
            BasinW = WidthN;
            BasinH = HeightN;
            BasinStep = Step;
            return true;
        }

        bool OnSaved(float X, float Y)
        {
            int CellX = (int)Math.Floor(X / Cell + 0.5f);
            int CellY = (int)Math.Floor(Y / Cell + 0.5f);
            return Holds(CellX, CellY);
        }

        bool BesideSaved(float X, float Y)
        {
            int CellX = (int)Math.Floor(X / Cell + 0.5f);
            int CellY = (int)Math.Floor(Y / Cell + 0.5f);
            for (int D = -1; D <= 1; D++)
            {
                for (int I = -1; I <= 1; I++)
                {
                    if (Holds(CellX + I, CellY + D))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        bool Holds(int X, int Z)
        {
            if (X < 0 || Z < 0 || LakeCells == null)
            {
                return false;
            }

            if (LakeLookup == null || LakeLookup.Count != LakeCells.Length)
            {
                LakeLookup = new HashSet<int>(LakeCells);
            }

            return LakeLookup.Contains(X | (Z << 16));
        }
    }

}
