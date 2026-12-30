using System;
using System.Collections.Generic;
using FMOD;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.LightningSystem;
using ProjectEternity.GameScreens;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    [FirstUpdateMethods(nameof(Simulate), nameof(Pour), nameof(Shed), nameof(WetOutOfRain), nameof(Step), nameof(AgeRings))]
    public static partial class WeatherDraw
    {
        const double StrikeHold = 1.2d;
        const double StrikeWait = 3d;

        struct Drop
        {
            public Vector3 Position;
            public float Speed;
            public Vector2 Drift;
            public bool Live;
            public bool Drip;
            // Where a tree crown catches the drop, or ForestScatter.NoCrown when it falls through.
            public float Caught;
        }

        struct Ring
        {
            public Vector3 At;
            public float Age;
            public bool Live;
        }

        const int DropCap = 1100;
        const int DripCap = 48;
        const int RingCap = 96;
        const int RunoffCap = 64;
        const float RingLife = 0.9f;
        const float RainMargin = 150f;
        // The fall speed of the rain drawn past the simulated drops, close to theirs.
        const float RainSpeed = 270f;
        // Lighter, the rain leaves no drop on the lens.
        const float LensRain = 0.2f;
        // How far from what the camera follows water runs down the walls, and over what distance it fades there.
        const float WallWaterReach = 240f;
        const float WallWaterFade = 80f;
        const int WallWaterFaces = 60;
        // The cover height reported where nothing covers the place.
        public const float NoCover = -100000f;

        static readonly List<Drop> Drops;
        static readonly List<Drop> Drips;
        static readonly List<Ring> Rings;
        static readonly List<Drop> Runoff;
        static readonly List<Structure> ListCoverStructures;
        static readonly List<PieceGroup> ListCoverGroups;
        static readonly PlayerCharacter[] WetPeople;
        static readonly Random Rng;
        static BasicEffect ColorEffect;
        static BasicEffect Textured;
        static Texture2D RainLine;
        static Texture2D Droplets;

        static LightningBolt Bolt;
        static FMODSound[] Thunder;
        static bool AssetsTried;
        static double RippleTime;
        static double Show;
        static double Wait = StrikeWait;
        static bool FreshBolt;
        static bool StrikeBegan;
        static float FlashReach = 0.22f;
        static double ThunderLeft;
        static float ThunderGain;
        static Vector3 BoltStart;
        static Vector3 BoltEnd;
        static float Bright = 1f;
        static VertexPositionColorTexture[] StreakVerts;

        public static float Light
        {
            get
            {
                return Bright;
            }
        }

        static WeatherDraw()
        {
            Drops = new List<Drop>();
            Drips = new List<Drop>();
            Rings = new List<Ring>();
            Runoff = new List<Drop>();
            ListCoverStructures = new List<Structure>();
            ListCoverGroups = new List<PieceGroup>();
            WetPeople = new PlayerCharacter[16];
            Rng = new Random(1);
        }


        public static void Reset()
        {
            RippleTime = 0d;
            Show = 0d;
            Wait = StrikeWait;
            FreshBolt = false;
            StrikeBegan = false;
            FlashReach = 0.22f;
            ThunderLeft = 0d;
            ThunderGain = 0f;
            Bright = 1f;
            Drips.Clear();
            Rings.Clear();
            Runoff.Clear();
        }

        static float CameraRain(NavMapGameManager World, Camera3D Camera)
        {
            Vector3 At = Camera.LookAtTarget;
            Vector3 Eye = Camera.CameraPosition3D;
            return Math.Max(Climate.RainOf(Forecast.Look(World, At.X, At.Z)), Climate.RainOf(Forecast.Look(World, Eye.X, Eye.Z)));
        }

        // Whether rain or snow falls anywhere on the ground the camera shows in Area.
        public static bool IsFallingInView(NavMapGameManager World, Camera3D Camera, Rectangle Area)
        {
            return VisibleRain(World, Camera, Area) > 0f || SnowDraw.Snowfall(Camera, World) > 0f;
        }

        static float VisibleRain(NavMapGameManager World, Camera3D Camera, Rectangle Area)
        {
            float Rain = CameraRain(World, Camera);
            if (World.Clock == null || World.Clock.Weather == null || World.Clock.Weather.ListZones.Count == 0)
            {
                return Rain;
            }

            Vector3 A;
            Vector3 B;
            Vector3 C;
            Vector3 D;
            ViewGround(Camera, Area, Camera.CameraPosition3D, Camera.LookAtTarget.Y, out A, out B, out C, out D);
            Vector3 Low = Vector3.Min(Vector3.Min(A, B), Vector3.Min(C, D));
            Vector3 High = Vector3.Max(Vector3.Max(A, B), Vector3.Max(C, D));
            foreach (MapZone Zone in World.Clock.Weather.ListZones)
            {
                ZoneShape Shape = Zone.Shape;
                Vector2 Min = Shape.Position;
                Vector2 Max = Min + Shape.Size;
                if (Shape.ZoneShapeType == ZoneShape.ZoneShapeTypes.Oval)
                {
                    Min = Shape.Position - new Vector2(Shape.Radius);
                    Max = Shape.Position + new Vector2(Shape.Radius);
                }
                if (Min.X <= High.X && Max.X >= Low.X && Min.Y <= High.Z && Max.Y >= Low.Z)
                {
                    Outlook Sky = new Outlook();
                    Sky.Period = Forecast.Pick(Zone.ListTimePeriod, World.Clock.Hour, World.Clock.Day);
                    Rain = Math.Max(Rain, Climate.RainOf(Sky));
                }
            }
            return Rain;
        }

        public static float RainAt(WorldClock Clock, MapInfo Root, float WorldX, float WorldZ)
        {
            if (Clock == null)
            {
                return 0f;
            }

            Outlook Sky = Forecast.Look(Clock, Root, WorldX, WorldZ);
            if (Forecast.Falls(Sky.Period, false))
            {
                return 1f;
            }

            if (Forecast.Falls(Sky.Dying, false) && Sky.Strength > 0f)
            {
                return Sky.Strength;
            }

            return 0f;
        }

        public static float ShellCover(WorldClock Clock, MapInfo Root, float WorldX, float WorldZ)
        {
            if (Dry(WorldX, WorldZ))
            {
                return 0f;
            }

            return RainAt(Clock, Root, WorldX, WorldZ);
        }

        public static float ShellCover(NavMapGameManager World, float WorldX, float WorldZ)
        {
            if (World == null)
            {
                return 0f;
            }

            return ShellCover(World.Clock, World.RootMapContainer, WorldX, WorldZ);
        }

        public static bool RoofInRain(WorldClock Clock, MapInfo Root, MapInfo Chunk, BuildingItem Box)
        {
            if (Clock == null || Chunk == null || Chunk.MapMapContainer == null || Box == null || Box.Kind != BuildingKind.Floor)
            {
                return false;
            }

            double WorldX;
            if (Box.Structure == null)
            {
                WorldX = Chunk.MapMapContainer.OffsetX + Box.Position.X;
            }
            else
            {
                WorldX = Box.Structure.OriginX + Box.Position.X;
            }
            double WorldY;
            if (Box.Structure == null)
            {
                WorldY = Chunk.MapMapContainer.OffsetY + Box.Position.Y;
            }
            else
            {
                WorldY = Box.Structure.OriginY + Box.Position.Y;
            }
            float LocalX = (float)(WorldX - Chunk.MapMapContainer.OffsetX);
            float LocalY = (float)(WorldY - Chunk.MapMapContainer.OffsetY);
            if (Motives.Sheltered(Chunk, LocalX, LocalY, Box.Floor))
            {
                return false;
            }

            return RainAt(Clock, Root, (float)WorldX, (float)WorldY) > 0f;
        }

        public static bool StrikeAllowed(WorldClock Clock, MapInfo Root, float WorldX, float WorldZ)
        {
            return GetLightningRate(Clock, Root, WorldX, WorldZ) > 0f;
        }

        // Lightning strikes a minute over a place: its period's, or the fading period's while it still shows. None in the open air.
        public static float GetLightningRate(WorldClock Clock, MapInfo Root, float WorldX, float WorldZ)
        {
            if (ShellCover(Clock, Root, WorldX, WorldZ) <= 0f)
            {
                return 0f;
            }

            Outlook Sky = Forecast.Look(Clock, Root, WorldX, WorldZ);
            float Rate = 0f;
            if (Sky.Period != null)
            {
                Rate = Sky.Period.LightningRate;
            }

            if (Sky.Dying != null && Sky.Strength > 0f)
            {
                Rate = Math.Max(Rate, Sky.Dying.LightningRate);
            }

            return Rate;
        }

        public static float Brightness(double Visible, double Length)
        {
            if (Visible <= 0d || Length <= 0d)
            {
                return 1f;
            }

            double Age = Length - Visible;
            float Spike = 0f;
            if (Age < 0.07d)
            {
                Spike = 1f;
            }
            else if (Age < 0.13d)
            {
                Spike = 0.08f;
            }
            else if (Age < 0.32d)
            {
                Spike = 0.42f * (1f - (float)((Age - 0.13d) / 0.19d));
            }

            return 1f + Spike * FlashReach;
        }

        // Rate is the lightning strikes a minute; none when it is 0.
        public static void Step(float Rate, double Seconds)
        {
            bool Allowed = Rate > 0f;
            if (Seconds < 0d)
            {
                Seconds = 0d;
            }

            if (Show > 0d)
            {
                if (!Allowed)
                {
                    Show = 0d;
                    Bright = 1f;
                    FreshBolt = false;
                    StrikeBegan = false;
                    return;
                }

                Show -= Seconds;
                if (Show < 0d)
                {
                    Show = 0d;
                }

                Bright = Brightness(Show, StrikeHold);
                return;
            }

            Bright = 1f;
            if (!Allowed)
            {
                return;
            }

            Wait -= Seconds;
            if (Wait > 0d)
            {
                return;
            }

            Show = StrikeHold;
            Wait = 60d / Rate * (0.67d + Rng.NextDouble() * 0.66d);
            FreshBolt = true;
            StrikeBegan = true;
            Bright = Brightness(Show, StrikeHold);
        }

        public static int OpenSectors(WorldClock Clock, MapInfo Root, Vector3 Eye, float Radius, int Sectors)
        {
            if (Sectors < 1)
            {
                return 0;
            }

            int Open = 0;
            for (int S = 0; S < Sectors; S++)
            {
                float Angle = MathHelper.TwoPi * (S + 0.5f) / Sectors;
                float X = Eye.X + (float)Math.Cos(Angle) * Radius;
                float Z = Eye.Z + (float)Math.Sin(Angle) * Radius;
                if (ShellCover(Clock, Root, X, Z) > 0f)
                {
                    Open++;
                }
            }

            return Open;
        }

        public static void Simulate(NavMapGameManager World, IList<PlayerOverseer> Players, double Seconds)
        {
            if (World == null || Seconds <= 0d)
            {
                return;
            }

            Ensure(World);
            float Rate = 0f;
            Vector3 Eye = Vector3.Zero;
            Vector3 Look = new Vector3(0f, 0f, 1f);
            bool HaveEye = false;
            float Pace = 0.45f;
            float Rain = 0f;
            Camera3D ViewCamera = null;
            if (Players != null)
            {
                for (int P = 0; P < Players.Count; P++)
                {
                    PlayerOverseer Player = Players[P];
                    if (Player == null || Player.Camera == null)
                    {
                        continue;
                    }

                    Vector3 At = Player.Camera.CameraPosition3D;
                    if (!HaveEye)
                    {
                        Eye = At;
                        Look = FlatLook(Player.Camera);
                        ViewCamera = Player.Camera;
                        HaveEye = true;
                    }

                    float LocalRain = VisibleRain(World, Player.Camera, Player.Pane);
                    if (LocalRain > Rain)
                    {
                        Rain = LocalRain;
                        Eye = At;
                        Look = FlatLook(Player.Camera);
                        ViewCamera = Player.Camera;
                    }
                    Outlook Sky = Forecast.Look(World, At.X, At.Z);
                    TimePeriod Falling;
                    if (Forecast.Falls(Sky.Period, false))
                    {
                        Falling = Sky.Period;
                    }
                    else
                    {
                        Falling = Sky.Dying;
                    }
                    // Light rain keeps the slow pace; heavier rain quickens toward the downpour's.
                    if (Falling != null)
                    {
                        Pace = Math.Max(Pace, MathHelper.Lerp(0.45f, 1.1f, MathHelper.Clamp((Falling.Rain - 0.45f) / 0.35f, 0f, 1f)));
                    }

                    float PlayerRate = GetLightningRate(World.Clock, World.RootMapContainer, At.X, At.Z);
                    if (PlayerRate > Rate)
                    {
                        Rate = PlayerRate;
                        Eye = At;
                        Look = FlatLook(Player.Camera);
                        ViewCamera = Player.Camera;
                    }
                }
            }

            if (HaveEye && ViewCamera != null)
            {
                float Near;
                float Far;
                float Spread;
                ViewBand(ViewCamera, out Near, out Far, out Spread);
                Vector3 Right = new Vector3(Look.Z, 0f, -Look.X);
                float StepTime = (float)Seconds;
                int Cap = WantedDrops(Rain);
                if (Drops.Count > Cap)
                {
                    Drops.RemoveRange(Cap, Drops.Count - Cap);
                }

                for (int D = 0; D < Drops.Count; D++)
                {
                    Drop Drop = Drops[D];
                    if (!Drop.Live)
                    {
                        continue;
                    }

                    if (Drop.Speed < 100f)
                    {
                        Drop.Speed *= 3.2f;
                    }

                    Drop.Drift = DriftOf(Drop.Speed);
                    float Before = Drop.Position.Y;
                    Drop.Position.X += Drop.Drift.X * StepTime;
                    Drop.Position.Y -= Drop.Speed * StepTime;
                    Drop.Position.Z += Drop.Drift.Y * StepTime;
                    float Ground = GroundAt(Drop.Position.X, Drop.Position.Z);
                    float Cover;
                    bool Splashes;
                    bool Covered = GetLanding(Drop.Position.X, Drop.Position.Z, out Cover, out Splashes);
                    if (!InBand(Eye, Look, Right, Drop.Position, Near, Far, Spread) || RainAt(World.Clock, World.RootMapContainer, Drop.Position.X, Drop.Position.Z) <= 0f)
                    {
                        Drop.Live = false;
                    }
                    else if (Drop.Position.Y < Drop.Caught)
                    {
                        Drop.Live = false;
                    }
                    else if (Covered && Drop.Position.Y < Cover)
                    {
                        // A drop that came down through the cover this step lands on it. One that drifted in under it met a wall.
                        if (Before >= Cover && Splashes)
                        {
                            Splash(Drop.Position.X, Cover, Drop.Position.Z);
                        }

                        Drop.Live = false;
                    }
                    else if (Drop.Position.Y < Ground)
                    {
                        Splash(Drop.Position.X, Ground, Drop.Position.Z);
                        Drop.Live = false;
                    }

                    Drops[D] = Drop;
                }

                int Misses = 0;
                for (int D = 0; D < Drops.Count && Misses <= 48; D++)
                {
                    if (Drops[D].Live)
                    {
                        continue;
                    }

                    Drop Made;
                    if (!Place(World, Eye, Look, Right, Near, Far, Spread, out Made))
                    {
                        Misses++;
                        continue;
                    }

                    Drops[D] = Made;
                }

                while (Drops.Count < Cap && Misses <= 48)
                {
                    Drop Made;
                    if (!Place(World, Eye, Look, Right, Near, Far, Spread, out Made))
                    {
                        Misses++;
                        continue;
                    }

                    Drops.Add(Made);
                }
            }

            Shed(World, (float)Seconds);
            Pour(World, ViewCamera, (float)Seconds);
            AgeRings((float)Seconds);
            if (ThunderLeft > 0d)
            {
                ThunderLeft -= Seconds;
                if (ThunderLeft <= 0d)
                {
                    ThunderLeft = 0d;
                    // The roof that muffles the rain at the listener muffles the thunder the same way.
                    PlayThunder(ThunderGain * World.Ambience.Shelter.GetOpenness());
                }
            }

            double RippleTimeAdjustment;

            if (Pace > 0.6f)
            {
                RippleTimeAdjustment = 1d;
            }
            else
            {
                RippleTimeAdjustment = 0.45d;
            }

            RippleTime += Seconds * (RippleTimeAdjustment);
            bool WasQuiet = Show <= 0d;
            Step(Rate, Seconds);
            if (WasQuiet && Show > 0d && StrikeBegan)
            {
                StrikeBegan = false;
                float Dist;
                Vector3 End;
                if (!PickStrike(World, Eye, out End, out Dist))
                {
                    Show = 0d;
                    Bright = 1f;
                    FreshBolt = false;
                    Wait = 2d;
                }
                else
                {
                    Vector2 Gust = Climate.Now.Wind;
                    BoltEnd = End;
                    BoltStart = End + new Vector3(Gust.X * 2f, 240f, Gust.Y * 2f);
                    FlashReach = MathHelper.Clamp(1.05f - Dist / 560f, 0.1f, 0.85f);
                    Bright = Brightness(Show, StrikeHold);
                    if (Bolt != null && Bolt.Descriptor != null)
                    {
                        if (Dist < 240f)
                        {
                            Bolt.Descriptor.BaseWidth = 1.7f;
                        }
                        else
                        {
                            Bolt.Descriptor.BaseWidth = 0.35f;
                        }
                    }

                    ThunderGain = MathHelper.Clamp(1.2f - Dist / 700f, 0.15f, 1f);
                    ThunderLeft = Math.Max(0.08d, Dist / 340d);
                }
            }
        }

    }
}
