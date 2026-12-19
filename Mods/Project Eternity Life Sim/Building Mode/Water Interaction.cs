using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class WaterRing
    {
        public Vector2 Center;
        public float Born;
        public float Strength;
    }

    public class WaterPoint
    {
        public Vector2 At;
        public float Born;
    }

    public class WaterWake
    {
        public float Touch;
        public Vector2 Head;
        public float HeadBorn;
        public bool HasHead;
        public readonly List<WaterPoint> Points;

        public WaterWake()
        {
            Points = new List<WaterPoint>();
        }

    }

    [FirstUpdateMethods(nameof(Age))]
    public static class WaterTrails
    {
        public const int SlotCount = 48;
        public const float Spacing = 5f;
        public const float Life = 12f;

        static readonly List<WaterWake> Live;
        static readonly Dictionary<object, WaterWake> ByOwner;
        static readonly Dictionary<object, bool> Swimming;

        static WaterTrails()
        {
            Live = new List<WaterWake>();
            ByOwner = new Dictionary<object, WaterWake>();
            Swimming = new Dictionary<object, bool>();
        }


        public static bool IsSwimming(object Owner)
        {
            bool Value;
            return Owner != null && Swimming.TryGetValue(Owner, out Value) && Value;
        }

        public static void SetSwimming(object Owner, bool Value)
        {
            if (Owner == null)
            {
                return;
            }

            Swimming[Owner] = Value;
        }

        public static void Mark(object Owner, Vector2 WorldAt, float Now)
        {
            if (Owner == null)
            {
                return;
            }

            WaterWake Trail;
            if (!ByOwner.TryGetValue(Owner, out Trail) || Trail == null)
            {
                Trail = new WaterWake();
                ByOwner[Owner] = Trail;
                Live.Add(Trail);
            }

            Trail.Touch = Now;
            Trail.Head = WorldAt;
            Trail.HeadBorn = Now;
            Trail.HasHead = true;
            int Last = Trail.Points.Count - 1;
            if (Last < 0 || Vector2.Distance(Trail.Points[Last].At, WorldAt) >= Spacing)
            {
                AddPoint(Trail, WorldAt, Now);
            }
        }

        static void AddPoint(WaterWake Trail, Vector2 WorldAt, float Now)
        {
            WaterPoint Point = new WaterPoint();
            Point.At = WorldAt;
            Point.Born = Now;
            Trail.Points.Add(Point);
            if (Trail.Points.Count > SlotCount - 1)
            {
                Trail.Points.RemoveAt(0);
            }
        }

        public static void Age(float Now)
        {
            for (int L = Live.Count - 1; L >= 0; L--)
            {
                WaterWake Trail = Live[L];
                for (int P = Trail.Points.Count - 1; P >= 0; P--)
                {
                    if (Now - Trail.Points[P].Born >= Life)
                    {
                        Trail.Points.RemoveAt(P);
                    }
                }

                if (Trail.Points.Count == 0)
                {
                    Live.RemoveAt(L);
                    Drop(Trail);
                }
            }
        }

        static void Drop(WaterWake Trail)
        {
            List<object> ListGone = null;
            foreach (KeyValuePair<object, WaterWake> WakeEntry in ByOwner)
            {
                if (WakeEntry.Value != Trail)
                {
                    continue;
                }

                if (ListGone == null)
                {
                    ListGone = new List<object>();
                }

                ListGone.Add(WakeEntry.Key);
            }

            if (ListGone == null)
            {
                return;
            }

            for (int G = 0; G < ListGone.Count; G++)
            {
                ByOwner.Remove(ListGone[G]);
            }
        }

        public static int Pack(Vector2 Origin, Vector4[] Upload)
        {
            int Written = 0;
            for (int U = Live.Count - 1; U >= 0 && Written < Upload.Length; U--)
            {
                WaterWake Trail = Live[U];
                if (Trail.Points.Count == 0)
                {
                    continue;
                }

                int Room = Upload.Length - Written;
                int Start = Math.Max(0, Trail.Points.Count - Room);
                for (int P = Start; P < Trail.Points.Count && Written < Upload.Length; P++)
                {
                    float Link;
                    if (P == Start)
                    {
                        Link = 1f;
                    }
                    else
                    {
                        Link = 0f;
                    }
                    Vector2 At = Trail.Points[P].At - Origin;
                    Upload[Written] = new Vector4(At.X, At.Y, Trail.Points[P].Born, Link);
                    Written++;
                }

                if (Trail.HasHead && Written > 0 && Written < Upload.Length)
                {
                    Vector2 At = Trail.Head - Origin;
                    Vector2 Previous = new Vector2(Upload[Written - 1].X, Upload[Written - 1].Y);
                    if (Vector2.Distance(Previous, At) > 0.25f)
                    {
                        Upload[Written] = new Vector4(At.X, At.Y, Trail.HeadBorn, 0f);
                        Written++;
                    }
                }
            }

            for (int U = Written; U < Upload.Length; U++)
            {
                Upload[U] = Vector4.Zero;
            }

            return Written;
        }
    }

    [FirstUpdateMethods(nameof(DriftLooseProps), nameof(DriftPeople), nameof(StepPerson))]
    public static class WaterPlace
    {
        public const float PoolRadius = 48f;
        public const float RiverWidth = 32f;
        public const float Depth = 24f;
        public const float Speed = 36f;
        public const float Quad = 16f;
        public const float CharacterHeight = PhysicsManager.CharacterLength;
        public const float SwimBody = 20f;
        public const float CharacterDensity = 0.85f;
        public const float HeavyDensity = 1.4f;
        public const float LightDensity = 0.4f;
        public const float DrySeconds = 60f;
        public const float RingLife = 1.5f;
        public const int RingCap = 8;

        public static float DensityOf(FurnitureItem Box)
        {
            if (Box != null && Box.Kind == BoxKind.Long)
            {
                return HeavyDensity;
            }

            return LightDensity;
        }

        public static WaterVolume MakePool(Vector3 Ground, WaterLook Look)
        {
            WaterVolume Pool = new WaterVolume();
            Pool.Kind = WaterKind.Pool;
            Pool.Look = Look;
            Pool.Start = Ground;
            Pool.End = Ground;
            Pool.Radius = PoolRadius;
            Pool.Width = PoolRadius * 2f;
            Pool.Depth = Depth;
            Pool.Speed = 0f;
            return Pool;
        }

        public static WaterVolume MakeRiver(Vector3 Start, Vector3 End, WaterLook Look, bool AllowShort)
        {
            float DX = End.X - Start.X;
            float DY = End.Y - Start.Y;
            if (!AllowShort && DX * DX + DY * DY < 16f)
            {
                return null;
            }

            WaterVolume River = new WaterVolume();
            River.Kind = WaterKind.River;
            River.Look = Look;
            River.Start = Start;
            River.End = End;
            River.Radius = 0f;
            River.Width = RiverWidth;
            River.Depth = Depth;
            River.Speed = Speed;
            return River;
        }

        public static WaterVolume MakeWaterfall(Vector3 Start, Vector3 End, WaterLook Look)
        {
            Vector2 Width = new Vector2(End.X - Start.X, End.Y - Start.Y);
            if (Width.LengthSquared() < 16f || Math.Abs(Start.Z - End.Z) < 4f)
            {
                return null;
            }
            return new WaterVolume { Kind = WaterKind.Waterfall, Start = Start, End = End, Look = Look };
        }

        public static bool RemoveAt(IList<WaterVolume> Volumes, Vector3 Ground)
        {
            if (Volumes == null)
            {
                return false;
            }

            for (int V = Volumes.Count - 1; V >= 0; V--)
            {
                WaterVolume Volume = Volumes[V];
                float Surface;
                Vector2 Flow;
                if (Volume != null && Volume.Footprint(Ground.X, Ground.Y, out Surface, out Flow))
                {
                    Volumes.RemoveAt(V);
                    return true;
                }
                if (Volume != null && Volume.Kind == WaterKind.Waterfall && Volume.DistanceToCourse(Ground.X, Ground.Y) <= 3f
                    && Ground.Z >= Math.Min(Volume.Start.Z, Volume.End.Z) - 1f && Ground.Z <= Math.Max(Volume.Start.Z, Volume.End.Z) + 1f)
                {
                    Volumes.RemoveAt(V);
                    return true;
                }
            }

            return false;
        }

        public static WaterSample Sample(IList<WaterVolume> Volumes, Vector3 Feet, float BodyHeight, HeightField Ground)
        {
            WaterSample Found = new WaterSample();
            Found.Surface = float.MinValue;
            Found.Bed = float.MaxValue;
            if (Volumes == null || BodyHeight <= 0.01f)
            {
                return Found;
            }

            Vector2 Sum = Vector2.Zero;
            int Count = 0;
            for (int V = 0; V < Volumes.Count; V++)
            {
                WaterVolume Volume = Volumes[V];
                if (Volume == null)
                {
                    continue;
                }

                float Surface;
                Vector2 Flow;
                bool Inside = Volume.Footprint(Feet.X, Feet.Y, out Surface, out Flow);
                if (Ground != null && (Volume.Kind == WaterKind.Lake || Volume.Kind == WaterKind.River || Volume.Kind == WaterKind.Basin || Volume.Course != null))
                {
                    Inside = Volume.Covers(Ground, Feet.X, Feet.Y);
                    if (Inside)
                    {
                        Surface = Volume.SurfaceAt(Feet.X, Feet.Y);
                    }
                }

                if (!Inside || !Volume.Column(Feet.Z, BodyHeight, Surface))
                {
                    continue;
                }


                float Bed = Surface - Volume.Depth;
                if (Ground != null)
                {
                    float Terrain;
                    if (WaterVolume.BedAt(Ground, Feet.X, Feet.Y, Surface, out Terrain))
                    {
                        Bed = Terrain;
                    }
                }

                // A body wholly under the bed is in rock or a tunnel beneath the water.
                if (Feet.Z + BodyHeight < Bed)
                {
                    continue;
                }
                Sum += Flow;
                Count++;
                Found.Surface = Math.Max(Found.Surface, Surface);
                if (Bed < Found.Bed)
                {
                    Found.Bed = Bed;
                }
            }

            if (Count == 0)
            {
                return new WaterSample();
            }

            Found.Hit = true;
            Found.Flow = Sum / Count;
            return Found;
        }

        public static Vector2 FlowAt(IList<WaterVolume> Volumes, Vector3 Point)
        {
            return Sample(Volumes, Point, 1f, null).Flow;
        }

        public static WaterLookStyle LookAt(IList<WaterVolume> Volumes, Vector3 Point)
        {
            WaterLookStyle Mixed = new WaterLookStyle();
            int Count = 0;
            if (Volumes == null)
            {
                return WaterLookStyle.Of(WaterLook.Tropical);
            }

            for (int V = 0; V < Volumes.Count; V++)
            {
                WaterVolume Volume = Volumes[V];
                float Surface;
                Vector2 Flow;
                if (Volume == null || !Volume.Footprint(Point.X, Point.Y, out Surface, out Flow) || !Volume.Column(Point.Z, 1f, Surface))
                {
                    continue;
                }

                WaterLookStyle Style = WaterLookStyle.Of(Volume.Look);
                Count++;
                if (Count == 1)
                {
                    Mixed = Style;
                }
                else
                {
                    Mixed = WaterLookStyle.Average(Mixed, Style, Count - 1, Count);
                }
            }

            if (Count == 0)
            {
                return WaterLookStyle.Of(WaterLook.Tropical);
            }

            return Mixed;
        }

        public static void Soak(ref float Line, ref float Amount, bool InWater, float SurfaceAboveFeet, float Dt)
        {
            if (InWater)
            {
                if (SurfaceAboveFeet > Line)
                {
                    Line = SurfaceAboveFeet;
                }

                Amount = 1f;
                return;
            }

            if (Amount <= 0f)
            {
                return;
            }

            Amount -= Dt / DrySeconds;
            if (Amount <= 0f)
            {
                Amount = 0f;
                Line = 0f;
            }
        }

        public static WaterShift Move(IList<WaterVolume> Volumes, Vector3 Feet, float BodyHeight, float Density, bool WasInside, float Dt, HeightField Ground)
        {
            WaterShift Shift = new WaterShift();
            Shift.Position = Feet;
            WaterSample Here = Sample(Volumes, Feet, BodyHeight, Ground);
            if (!Here.Hit)
            {
                return Shift;
            }

            float Fraction;
            if (Density < 1f)
            {
                Fraction = Density;
            }
            else
            {
                Fraction = 1f;
            }
            float Bottom = Here.Bed;
            bool HasBottom = Ground != null;

            float Draft;
            if (Density < 1f)
            {
                Draft = Density * BodyHeight;
            }
            else
            {
                Draft = BodyHeight;
            }
            float Depth = Here.Surface - Bottom;
            float Target = Feet.Z;
            if (Density < 1f && Depth >= Draft)
            {
                Target = Here.Surface - Draft;
                if (HasBottom && Target < Bottom)
                {
                    Target = Bottom;
                }
            }
            else if (Density >= 1f)
            {
                if (HasBottom)
                {
                    Target = Math.Max(Here.Bed, Bottom);
                }
                else
                {
                    Target = Here.Bed;
                }
            }
            else if (Target < Bottom)
            {
                Target = Bottom;
            }

            Shift.Position.Z = Target;
            Shift.Position.X += Here.Flow.X * Fraction * Dt;
            Shift.Position.Y += Here.Flow.Y * Fraction * Dt;
            WaterSample After = Sample(Volumes, Shift.Position, BodyHeight, Ground);
            if (!After.Hit)
            {
                Shift.Position.Z = Feet.Z;
                return Shift;
            }

            Shift.InWater = true;
            Shift.Surface = After.Surface;
            Shift.Submerged = MathHelper.Clamp((After.Surface - Shift.Position.Z) / BodyHeight, 0f, 1f);
            return Shift;
        }

        // Whether water covers the place at Height, the ground or the feet there. Water in a cave below does not cover the ground above it.
        public static bool Over(MapInfo Map, float LocalX, float LocalY, float Height)
        {
            if (Map == null || Map.Water == null || Map.Heights == null)
            {
                return false;
            }

            for (int W = 0; W < Map.Water.Count; W++)
            {
                WaterVolume Volume = Map.Water[W];
                if (Volume != null && Volume.Covers(Map.Heights, LocalX, LocalY) && Volume.SurfaceAt(LocalX, LocalY) > Height - 1f)
                {
                    return true;
                }
            }

            return false;
        }

        public static void DriftLooseProps(MapInfo Map, float Dt)
        {
            if (Map == null || Map.LooseFurniture == null || Map.Tracks == null)
            {
                return;
            }
        
        
            for (int L = 0; L < Map.LooseFurniture.Count; L++)
            {
                FurnitureItem Box = Map.LooseFurniture[L];
                if (Box == null || Box.IsRope || Box.RoomProp)
                {
                    continue;
                }
        
        
                bool Was = Map.Tracks.Inside(Box);
                bool Sea = Ocean.Covers(Map.Heights, Box.Position.X, Box.Position.Y);
                if (!Was && !Sea && (Map.Water == null || Map.Water.Count == 0))
                {
                    continue;
                }
        
        
                Vector2 Before = new Vector2(Box.Position.X, Box.Position.Y);
                WaterShift Shift = Move(Map.Water, Box.Position, Box.Height, DensityOf(Box), Was, Dt, Map.Heights);
                if (!Shift.InWater && Sea)
                {
                    Shift = Ocean.Drift(Box.Position, ChunkOrigin.Shift(Map), Map.Heights, Dt, Box.Height, DensityOf(Box));
                }
        
                if (!Was && !Shift.InWater)
                {
                    continue;
                }
        
        
                Box.Position = Shift.Position;
                Vector2 After = new Vector2(Shift.Position.X, Shift.Position.Y);
                Map.Tracks.Note(Box, After, Shift.InWater, Vector2.Distance(Before, After) >= 4f, Dt, ChunkOrigin.Shift(Map));
            }
        }

        public static void DriftPeople(MapInfo Map, IList<PlayerCharacter> People, float Dt, PhysicsManager Physics)
        {
            if (Map == null || People == null || Map.Tracks == null)
            {
                return;
            }

            for (int P = 0; P < People.Count; P++)
            {
                PlayerCharacter Who = People[P];
                if (Who == null || (Physics != null && Physics.Drives(Who)))
                {
                    continue;
                }

                StepPerson(Map, Who, Dt);
            }
        }

        public static void StepPerson(MapInfo Map, PlayerCharacter Who, float Dt)
        {
            if (Map == null || Who == null || Map.Tracks == null)
            {
                return;
            }

            bool Was = Who.Movement.WasInWater;
            bool Sea = Ocean.Covers(Map.Heights, Who.Position.X, Who.Position.Y);
            if (!Was && !Sea && (Map.Water == null || Map.Water.Count == 0))
            {
                return;
            }

            Vector3 Feet = Who.Position;
            Vector2 Before = new Vector2(Feet.X, Feet.Y);
            WaterShift Shift = Move(Map.Water, Feet, SwimBody, CharacterDensity, Was, Dt, Map.Heights);
            bool OceanWater = false;
            if (!Shift.InWater && Sea)
            {
                Shift = Ocean.Drift(Feet, ChunkOrigin.Shift(Map), Map.Heights, Dt);
                OceanWater = true;
            }
            if (!Was && !Shift.InWater)
            {
                return;
            }

            if (Shift.InWater && !OceanWater)
            {
                Shift.Position.Z = MathHelper.Lerp(Feet.Z, Shift.Position.Z, 1f - (float)Math.Exp(-6f * Dt));
            }
            Who.Movement.Swimming.UpdateWater(Who, Map, Shift);
            Who.Position = Shift.Position;
            Who.Movement.WasInWater = Shift.InWater;
            float SelectedSurfaceAboveFeet;

            if (Shift.InWater)
            {
                SelectedSurfaceAboveFeet = Shift.Surface - Shift.Position.Z;
            }
            else
            {
                SelectedSurfaceAboveFeet = 0f;
            }

            Soak(ref Who.Movement.WetLine, ref Who.Movement.WetAmount, Shift.InWater, SelectedSurfaceAboveFeet, Dt);
            Vector2 After = new Vector2(Shift.Position.X, Shift.Position.Y);
            Map.Tracks.Note(Who, After, Shift.InWater, Vector2.Distance(Before, After) > 0.02f, Dt, ChunkOrigin.Shift(Map));
        }
    }

    public class WaterTool
    {
        public WaterLook Look;
        public bool HasStart;
        public Vector3 Start;

        public WaterVolume Confirm(IList<WaterVolume> Volumes, Vector3 Ground, bool River)
        {
            if (River)
            {
                return Confirm(Volumes, Ground, WaterKind.River);
            }
            return Confirm(Volumes, Ground, WaterKind.Pool);
        }

        public WaterVolume Confirm(IList<WaterVolume> Volumes, Vector3 Ground, WaterKind Kind)
        {
            if (Volumes == null)
            {
                return null;
            }

            if (Kind == WaterKind.Pool)
            {
                HasStart = false;
                WaterVolume Pool = WaterPlace.MakePool(Ground, Look);
                Volumes.Add(Pool);
                return Pool;
            }

            if (!HasStart)
            {
                HasStart = true;
                Start = Ground;
                return null;
            }

            WaterVolume Made;
            if (Kind == WaterKind.Waterfall)
            {
                Made = WaterPlace.MakeWaterfall(Start, Ground, Look);
            }
            else
            {
                Made = WaterPlace.MakeRiver(Start, Ground, Look, false);
            }
            if (Made == null)
            {
                return null;
            }

            HasStart = false;
            Volumes.Add(Made);
            return Made;
        }

        public void Cancel()
        {
            HasStart = false;
        }

        public WaterVolume Ghost(Vector3 Ground)
        {
            return Ghost(Ground, WaterKind.River);
        }

        public WaterVolume Ghost(Vector3 Ground, WaterKind Kind)
        {
            if (!HasStart)
            {
                return null;
            }

            if (Kind == WaterKind.Waterfall)
            {
                return WaterPlace.MakeWaterfall(Start, Ground, Look);
            }
            return WaterPlace.MakeRiver(Start, Ground, Look, true);
        }
    }

    [FirstUpdateMethods(nameof(Age))]
    public class WaterTracks
    {
        public readonly List<WaterRing> Rings;
        public readonly List<WaterWake> Wakes;
        readonly Dictionary<object, BodyTrack> Bodies;

        class BodyTrack
        {
            public bool Inside;
            public bool Has;
            public Vector2 Last;
        }

        public WaterTracks()
        {
            Rings = new List<WaterRing>();
            Wakes = new List<WaterWake>();
            Bodies = new Dictionary<object, BodyTrack>();
        }


        public bool Inside(object Owner)
        {
            BodyTrack Track;
            return Owner != null && Bodies.TryGetValue(Owner, out Track) && Track.Inside;
        }

        public void Tick(float Dt)
        {
            Age(Dt);
        }

        public void Note(object Owner, Vector2 At, bool InWater, bool Moving, float Dt, Vector3 Origin)
        {
            if (Owner == null)
            {
                return;
            }

            BodyTrack Track;
            if (!Bodies.TryGetValue(Owner, out Track))
            {
                Track = new BodyTrack();
                Bodies.Add(Owner, Track);
            }

            if (Track.Has)
            {
                Moving = Vector2.Distance(Track.Last, At) > 0.02f;
            }

            bool Entered = InWater && !WaterTrails.IsSwimming(Owner);
            WaterTrails.SetSwimming(Owner, InWater);
            Track.Last = At;
            Track.Has = true;
            Track.Inside = InWater;
            if (!InWater)
            {
                Track.Has = false;
                return;
            }

            if (Entered)
            {
                AddRing(At);
            }

            if (!Moving)
            {
                return;
            }

            WaterTrails.Mark(Owner, new Vector2(At.X + Origin.X, At.Y + Origin.Z), WaterDraw.Time);
        }

        void Age(float Dt)
        {
            float Now = WaterDraw.Time;
            for (int R = Rings.Count - 1; R >= 0; R--)
            {
                if (Now - Rings[R].Born >= WaterPlace.RingLife)
                {
                    Rings.RemoveAt(R);
                }
            }
        }

        void AddRing(Vector2 At)
        {
            while (Rings.Count >= WaterPlace.RingCap)
            {
                Rings.RemoveAt(0);
            }

            WaterRing Ring = new WaterRing();
            Ring.Center = At;
            Ring.Born = WaterDraw.Time;
            Ring.Strength = 1f;
            Rings.Add(Ring);
        }
    }

}
