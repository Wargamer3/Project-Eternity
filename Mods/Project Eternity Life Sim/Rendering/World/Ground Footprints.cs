using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using SharpGLTF.Runtime;
using NVector3 = System.Numerics.Vector3;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    [FirstUpdateMethods(nameof(RemoveCoveredSnow))]
    public static class GroundFootprints
    {
        public const int MaximumPrints = 256;
        public const int MaximumVisiblePrints = 12;
        public const float SandDepth = 0.384f;
        public static int Revision { get; private set; }
        public static int Count
        {
            get
            {
                return ListPrints.Count;
            }
        }
        static readonly List<Impression> ListPrints;
        static readonly ConditionalWeakTable<GroundContactMask, GroundContactMask> DicSnowMasks;
        static readonly ConditionalWeakTable<GltfModel, Feet> DicFeet;

        sealed class Feet
        {
            public FootprintSoles Soles;
            public readonly Foot Left;
            public readonly Foot Right;

            public Feet()
            {
                Left = new Foot();
                Right = new Foot();
            }

        }

        sealed class Foot
        {
            public bool Down;
            public Vector2 Last;
        }

        public sealed class Impression
        {
            public double WorldX;
            public double WorldY;
            public Vector2 Forward;
            public GroundContactMask Sole;
            public float Scale;
            public float Depth;
            public float Radius;
            public float GroundHeight;
            public float SnowDepth;
            public float Fallen;

            public Vector3 Surface(double X, double Y)
            {
                Vector2 Offset = new Vector2(Convert.ToSingle(X - WorldX), Convert.ToSingle(Y - WorldY));
                float Across = (-Offset.X * Forward.Y + Offset.Y * Forward.X) / Scale;
                float Along = Vector2.Dot(Offset, Forward) / Scale;
                NVector3 Sample = Sole.Surface(Across, Along);
                if (SnowDepth > 0f)
                {
                    float Fill = MathHelper.Clamp(1f - (SnowCover.Fallen - Fallen) / Math.Max(0.125f, Depth), 0f, 1f);
                    Sample *= Fill * MathHelper.Clamp(SnowCover.SurfaceDepth / SnowDepth, 0f, 1f);
                }
                float SlopeX = (-Sample.Y * Forward.Y + Sample.Z * Forward.X) * Depth / Scale;
                float SlopeY = (Sample.Y * Forward.X + Sample.Z * Forward.Y) * Depth / Scale;
                return new Vector3(Sample.X * Depth, SlopeX, SlopeY);
            }
        }

        static GroundFootprints()
        {
            ListPrints = new List<Impression>();
            DicSnowMasks = new ConditionalWeakTable<GroundContactMask, GroundContactMask>();
            DicFeet = new ConditionalWeakTable<GltfModel, Feet>();
        }


        public static void Clear()
        {
            ListPrints.Clear();
            Revision++;
        }

        public static void RemoveCoveredSnow()
        {
            for (int P = ListPrints.Count - 1; P >= 0; P--)
            {
                Impression Print = ListPrints[P];
                if (Print.SnowDepth > 0f && (SnowCover.Depth <= 0f || SnowCover.Fallen - Print.Fallen >= Print.Depth))
                {
                    ListPrints.RemoveAt(P);
                    Revision++;
                }
            }
        }

        internal static void Register(GltfModel Model, string Path)
        {
            Feet State = new Feet();
            State.Soles = FootprintSoles.Load(Path);
            DicFeet.Add(Model, State);
        }

        internal static FootprintSoles GetSoles(GltfModel Model)
        {
            if (DicFeet.TryGetValue(Model, out Feet State))
            {
                return State.Soles;
            }
            return null;
        }

        internal static void Contact(PlayerCharacter Owner, string BoneName, System.Numerics.Matrix4x4 FootMatrix, System.Numerics.Matrix4x4 World, float Weight, float AnimatedSole,
            float GroundHeight)
        {
            Feet State;
            if (Owner.SharedMapContex == null || Owner.SharedMapContex.CurrentMapInfo == null || !DicFeet.TryGetValue(Owner.Animation.BodyModel, out State))
            {
                return;
            }
            Foot StateFoot = State.Left;
            GroundContactMask Sole = State.Soles.Left;
            if (BoneName.IndexOf("Right", StringComparison.Ordinal) >= 0)
            {
                StateFoot = State.Right;
                Sole = State.Soles.Right;
            }
            if (Sole == null)
            {
                return;
            }
            NVector3 Center = NVector3.Transform(NVector3.Transform(Sole.Center, FootMatrix), World);
            Vector2 At = new Vector2(Center.X, Center.Z);
            Vector3 Near = ChunkOrigin.Near(Owner.SharedMapContex.CurrentMapInfo);
            Vector3 Absolute = ChunkOrigin.Shift(Owner.SharedMapContex.CurrentMapInfo);
            Vector2 Local = At - new Vector2(Near.X, Near.Z);
            bool Down = Weight >= 0.85f && AnimatedSole <= GroundHeight + 0.65f;
            if (!Down)
            {
                StateFoot.Down = false;
                return;
            }
            Vector2 Stable = Local + new Vector2(Absolute.X, Absolute.Z);
            float Scale = NVector3.TransformNormal(NVector3.UnitX, World).Length();
            float Travel = Sole.Span * Scale * 0.6f;
            if (StateFoot.Down && Vector2.DistanceSquared(StateFoot.Last, Stable) < Travel * Travel)
            {
                return;
            }
            StateFoot.Down = true;
            StateFoot.Last = Stable;
            MapInfo Map = Owner.SharedMapContex.CurrentMapInfo;
            if (ChunkCross.Outside(Map, Local.X, Local.Y))
            {
                Map = ChunkCross.At(Stable.X, Stable.Y);
                if (Map == null)
                {
                    return;
                }
                Absolute = ChunkOrigin.Shift(Map);
                Local = Stable - new Vector2(Absolute.X, Absolute.Z);
            }
            if (Map.Heights == null)
            {
                return;
            }
            float Height;
            float SlopeX;
            float SlopeY;
            if (!Map.Heights.Sample(Local.X, Local.Y, out Height, out SlopeX, out SlopeY))
            {
                return;
            }
            float NormalY = 1f / MathF.Sqrt(1f + SlopeX * SlopeX + SlopeY * SlopeY);
            float Snow = SnowCover.Height(Stable.X, Stable.Y, Height, NormalY);
            if (Math.Abs(Height + Snow - (GroundHeight - Near.Y)) > 1.5f)
            {
                return;
            }
            Vector4 Blend = Map.Heights.ReadBlend(Local.X, Local.Y);
            Vector4 Soil = TerrainMaterials.SoilMix(Height, 1f / MathF.Sqrt(1 + SlopeX * SlopeX + SlopeY * SlopeY), Climate.Now.WetGround, TerrainMaterials.GetShoreScale(Map.Heights));
            float Sand = Blend.Y * (Soil.Y + Soil.Z + Soil.W);
            if ((Sand < 0.5f && Snow < 0.125f) || Height <= Ocean.Level + 0.15f)
            {
                return;
            }
            NVector3 Direction = NVector3.TransformNormal(NVector3.TransformNormal(Sole.Forward, FootMatrix), World);
            Vector2 Forward = new Vector2(Direction.X, Direction.Z);
            if (Forward.LengthSquared() < 0.01f)
            {
                return;
            }
            float Depth = SandDepth * Sand;
            if (Snow >= 0.125f)
            {
                Depth = Math.Min(2f, Snow * 0.7f);
            }
            Add(Map, Local, Vector2.Normalize(Forward), Sole, Scale, Depth);
        }

        public static void Add(MapInfo Map, Vector2 Local, Vector2 Forward, GroundContactMask Sole, float Scale, float Depth)
        {
            Vector3 Origin = ChunkOrigin.Shift(Map);
            Impression Print = new Impression();
            Print.WorldX = Convert.ToDouble(Origin.X) + Local.X;
            Print.WorldY = Convert.ToDouble(Origin.Z) + Local.Y;
            Print.Forward = Forward;
            Print.Sole = Sole;
            Print.Scale = Scale;
            Print.Depth = Depth;
            Print.Radius = Sole.Span * Scale * 0.85f;
            float SlopeX;
            float SlopeY;
            Map.Heights.Sample(Local.X, Local.Y, out Print.GroundHeight, out SlopeX, out SlopeY);
            Print.SnowDepth = SnowCover.Height(Convert.ToSingle(Print.WorldX), Convert.ToSingle(Print.WorldY), Print.GroundHeight, 1f / MathF.Sqrt(1f + SlopeX * SlopeX + SlopeY * SlopeY));
            if (Print.SnowDepth > 0f)
            {
                Print.Depth = Math.Min(Print.Depth, Print.SnowDepth * 0.7f);
                GroundContactMask SnowMask;
                if (!DicSnowMasks.TryGetValue(Sole, out SnowMask))
                {
                    SnowMask = new GroundContactMask();
                    SnowMask.Span = Sole.Span;
                    Array.Copy(Sole.ArrayPressure, SnowMask.ArrayPressure, Sole.ArrayPressure.Length);
                    SnowMask.SoftenPressure(64);
                    SnowMask.PrepareSurface(0.12f);
                    DicSnowMasks.Add(Sole, SnowMask);
                }
                Print.Sole = SnowMask;
            }
            Print.GroundHeight += Print.SnowDepth;
            Print.Fallen = SnowCover.Fallen;
            if (ListPrints.Count == MaximumPrints)
            {
                ListPrints.RemoveAt(0);
            }
            ListPrints.Add(Print);
            Revision++;
        }

        // The newest prints that reach onto the ground spanning Width by Length from Origin, newest first. The choice does not depend on
        // the camera, so a trail stays put while the view turns.
        public static List<Impression> NewestOnGround(Vector2 Origin, float Width, float Length)
        {
            List<Impression> ListNewest = new List<Impression>();
            for (int P = ListPrints.Count - 1; P >= 0 && ListNewest.Count < MaximumVisiblePrints; P--)
            {
                Impression Print = ListPrints[P];
                double X = Print.WorldX - Origin.X;
                double Y = Print.WorldY - Origin.Y;
                if (X + Print.Radius >= 0d && X - Print.Radius <= Width && Y + Print.Radius >= 0d && Y - Print.Radius <= Length)
                {
                    ListNewest.Add(Print);
                }
            }

            return ListNewest;
        }

        static Vector3 Surface(List<Impression> ListNearby, double X, double Y, float GroundHeight)
        {
            Vector3 Depression = Vector3.Zero;
            Vector3 Rim = Vector3.Zero;
            foreach (Impression Print in ListNearby)
            {
                if (Math.Abs(Print.WorldX - X) > Print.Radius || Math.Abs(Print.WorldY - Y) > Print.Radius || Math.Abs(Print.GroundHeight - GroundHeight) > 3f + Print.SnowDepth)
                {
                    continue;
                }
                Vector3 Change = Print.Surface(X, Y);
                if (Change.X < Depression.X)
                {
                    Depression = Change;
                }
                if (Change.X > Rim.X)
                {
                    Rim = Change;
                }
            }
            if (Depression.X < 0f)
            {
                return Depression;
            }
            return Rim;
        }

        internal static GroundContact Surface(MapInfo Map, float LocalX, float LocalY, GroundContact Ground)
        {
            float Original;
            float OriginalSlopeX;
            float OriginalSlopeY;
            if (Map.Heights == null || !Map.Heights.Sample(LocalX, LocalY, out Original, out OriginalSlopeX, out OriginalSlopeY) || Math.Abs(Original - Ground.Height) > 1.5f)
            {
                return Ground;
            }
            Vector3 Origin = ChunkOrigin.Shift(Map);
            double X = Convert.ToDouble(Origin.X) + LocalX;
            double Y = Convert.ToDouble(Origin.Z) + LocalY;
            float Snow = SnowCover.Height(Convert.ToSingle(X), Convert.ToSingle(Y), Ground.Height, 1f / MathF.Sqrt(1f + Ground.SlopeX * Ground.SlopeX + Ground.SlopeY * Ground.SlopeY));
            Ground = new GroundContact(Ground.Height + Snow, Ground.SlopeX, Ground.SlopeY);
            Vector3 Change = Surface(ListPrints, X, Y, Ground.Height);
            return new GroundContact(Ground.Height + Change.X, Ground.SlopeX + Change.Y, Ground.SlopeY + Change.Z);
        }

        internal static void Refine(List<HeightVertex> ListPoints, List<int> ListFaces, Vector2 Origin, List<Impression> ListNearby)
        {
            if (ListNearby.Count == 0)
            {
                return;
            }
            List<int> ListOriginal = new List<int>(ListFaces);
            HashSet<int> SetDisplaced = new HashSet<int>();
            ListFaces.Clear();
            for (int O = 0; O < ListOriginal.Count; O += 3)
            {
                Subdivide(ListPoints, ListFaces, ListOriginal[O], ListOriginal[O + 1], ListOriginal[O + 2], Origin, ListNearby, SetDisplaced, 0);
            }
            foreach (int Index in SetDisplaced)
            {
                HeightVertex Point = ListPoints[Index];
                double X = Convert.ToDouble(Origin.X) + Point.Position.X;
                double Y = Convert.ToDouble(Origin.Y) + Point.Position.Z;
                Vector3 Change = Surface(ListNearby, X, Y, Point.Position.Y);
                Point.Position.Y += Change.X;
                Point.Normal = Vector3.Normalize(Point.Normal - new Vector3(Change.Y, 0, Change.Z));
                Point.Shade *= 1f + Math.Min(0f, Change.X) * 0.22f;
                ListPoints[Index] = Point;
            }
        }

        static void Subdivide(List<HeightVertex> ListPoints, List<int> ListFaces, int A, int B, int C, Vector2 Origin, List<Impression> ListNearby, HashSet<int> SetDisplaced, int Level)
        {
            HeightVertex First = ListPoints[A];
            HeightVertex Second = ListPoints[B];
            HeightVertex Third = ListPoints[C];
            Vector3 Minimum = Vector3.Min(First.Position, Vector3.Min(Second.Position, Third.Position));
            Vector3 Maximum = Vector3.Max(First.Position, Vector3.Max(Second.Position, Third.Position));
            bool Touches = false;
            float MinimumStep = float.MaxValue;
            for (int N = 0; N < ListNearby.Count; N++)
            {
                Impression Print = ListNearby[N];
                double X = Print.WorldX - Origin.X;
                double Y = Print.WorldY - Origin.Y;
                if (X + Print.Radius >= Minimum.X && X - Print.Radius <= Maximum.X && Y + Print.Radius >= Minimum.Z && Y - Print.Radius <= Maximum.Z && Print.GroundHeight >= Minimum.Y - 3f
                    && Print.GroundHeight <= Maximum.Y + 3f)
                {
                    Touches = true;
                    float Step = 0.4f;
                    float Samples = 32f;
                    if (N < 4)
                    {
                        Step = 0.2f;
                        Samples = 64f;
                    }
                    MinimumStep = Math.Min(MinimumStep, Math.Max(Step, Print.Sole.Span * Print.Scale / Samples));
                }
            }
            if (!Touches)
            {
                ListFaces.Add(A);
                ListFaces.Add(B);
                ListFaces.Add(C);
                return;
            }
            if (Math.Max(Maximum.X - Minimum.X, Maximum.Z - Minimum.Z) <= MinimumStep || Level >= 12)
            {
                ListFaces.Add(A);
                ListFaces.Add(B);
                ListFaces.Add(C);
                SetDisplaced.Add(A);
                SetDisplaced.Add(B);
                SetDisplaced.Add(C);
                return;
            }
            int AB = ListPoints.Count;
            ListPoints.Add(Midpoint(First, Second));
            int BC = ListPoints.Count;
            ListPoints.Add(Midpoint(Second, Third));
            int CA = ListPoints.Count;
            ListPoints.Add(Midpoint(Third, First));
            Subdivide(ListPoints, ListFaces, A, AB, CA, Origin, ListNearby, SetDisplaced, Level + 1);
            Subdivide(ListPoints, ListFaces, AB, B, BC, Origin, ListNearby, SetDisplaced, Level + 1);
            Subdivide(ListPoints, ListFaces, CA, BC, C, Origin, ListNearby, SetDisplaced, Level + 1);
            Subdivide(ListPoints, ListFaces, AB, BC, CA, Origin, ListNearby, SetDisplaced, Level + 1);
        }

        static HeightVertex Midpoint(HeightVertex First, HeightVertex Second)
        {
            HeightVertex Point = new HeightVertex((First.Position + Second.Position) * 0.5f, Vector3.Normalize(First.Normal + Second.Normal), (First.Blend + Second.Blend) * 0.5f);
            Point.Wet = (First.Wet + Second.Wet) * 0.5f;
            Point.WaterDepth = (First.WaterDepth + Second.WaterDepth) * 0.5f;
            Point.Gravel = (First.Gravel + Second.Gravel) * 0.5f;
            Point.WaterLook = First.WaterLook;
            Point.Shade = (First.Shade + Second.Shade) * 0.5f;
            Point.Open = (First.Open + Second.Open) * 0.5f;
            return Point;
        }

    }
}
