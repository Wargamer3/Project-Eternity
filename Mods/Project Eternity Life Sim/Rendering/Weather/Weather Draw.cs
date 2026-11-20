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
        const int SheetGrid = 14;
        const float RainMargin = 150f;

        static readonly List<Drop> Drops;
        static readonly List<Drop> Drips;
        static readonly List<Ring> Rings;
        static readonly List<Drop> Runoff;
        static int RoofRings;
        static readonly PlayerCharacter[] WetPeople;
        static readonly Random Rng;
        static BasicEffect ColorEffect;
        static BasicEffect Textured;
        static Effect RippleEffect;
        static Texture2D RippleTexture;
        static Texture2D RainLine;
        static Texture2D Droplets;
        static RenderTarget2D RippleTarget;
        const int MaskSize = 128;
        static Effect StencilEffect;
        static Texture2D PlaceMask;
        static Color[] MaskPixels;
        static BasicEffect MaskEffect;

        struct RainSheet
        {
            public Camera3D Camera;
            public RenderTarget2D Stencil;
            public VertexPositionTexture[] Ground;
            public VertexPositionTexture[] Roofs;
            public bool Ready;
        }

        static readonly RainSheet[] PaneSheets;
        static int SheetCount;
        static LightningBolt Bolt;
        static FMODSound[] Thunder;
        static bool AssetsTried;
        static bool RippleBroken;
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
            WetPeople = new PlayerCharacter[16];
            Rng = new Random(1);
            PaneSheets = new RainSheet[4];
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
            RoofRings = 0;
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
            if (ShellCover(Clock, Root, WorldX, WorldZ) <= 0f)
            {
                return false;
            }

            Outlook Sky = Forecast.Look(Clock, Root, WorldX, WorldZ);
            return Forecast.Storm(Sky.Period) || (Forecast.Storm(Sky.Dying) && Sky.Strength > 0f);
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

        public static void Step(bool Allowed, double Seconds)
        {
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
            Wait = 6d + Rng.NextDouble() * 6d;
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
            RoofRings = 0;
            bool Allowed = false;
            Vector3 Eye = Vector3.Zero;
            Vector3 Look = new Vector3(0f, 0f, 1f);
            bool HaveEye = false;
            float Pace = 0.45f;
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
                    if (Falling != null && Falling.WeatherType != TimePeriod.WeatherTypes.SmallRain)
                    {
                        Pace = 1.1f;
                    }

                    if (!Allowed && StrikeAllowed(World.Clock, World.RootMapContainer, At.X, At.Z))
                    {
                        Allowed = true;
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
                int Cap = WantedDrops();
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
                    float Roof;
                    if (!InBand(Eye, Look, Right, Drop.Position, Near, Far, Spread))
                    {
                        Drop.Live = false;
                    }
                    else if (RoofBetween(Drop.Position.X, Drop.Position.Z, Before, Drop.Position.Y, out Roof))
                    {
                        Splash(Drop.Position.X, Roof, Drop.Position.Z);
                        Drop.Live = false;
                    }
                    else if (CeilingAbove(Drop.Position.X, Drop.Position.Z, 0) && Drop.Position.Y < RoofHeight(Drop.Position.X, Drop.Position.Z))
                    {
                        Drop.Live = false;
                    }
                    else if (Drop.Position.Y < Ground)
                    {
                        if (!CeilingAbove(Drop.Position.X, Drop.Position.Z, 0))
                        {
                            Splash(Drop.Position.X, Ground, Drop.Position.Z);
                        }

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
                    PlayThunder(ThunderGain);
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
            Step(Allowed, Seconds);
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
                    if (Dry(Eye.X, Eye.Z))
                    {
                        ThunderGain *= 0.25f;
                    }

                    ThunderLeft = Math.Max(0.08d, Dist / 340d);
                }
            }
        }

    }
}
