using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The daytime sky's colors, one choice per world.
    public enum SkyLooks { Temperate, Tropical, Northern }

    public static class SkyDraw
    {
        public static Vector3 FogColor;
        public static Vector3 SunDirection;
        // Whether the sun of the hour is up, wherever a scene puts its own.
        public static bool IsSunUp;

        static Effect Effect;
        static VertexPosition[] Vertices;
        static short[] Indices;
        static DepthStencilState Depth;
        static bool Failed;
        static float Time;
        public static float FarFogSpan = 24000f;
        // How far around the eye the air is weighed, and the weight of the eye's own sample against each of the four around it.
        const float BlendReach = 24f * PracticeMath.UnitsPerMeter;
        const float CenterWeight = .4f;
        const float EdgeWeight = .15f;
        const float IndoorFog = .2f;
        static readonly SkyAir Air;

        public static Vector3 ZenithColor;
        public static Vector3 SunTint;
        public static Vector3 KeyDirection;
        public static Vector3 KeyColor;
        public static Vector3 SkyAmbient;
        // How much daylight there is, from 0 at night to 1 once the sun is up: rain and snow catch less light at night.
        public static float Daylight = 1f;
        // MoonFullness is the lit part of the moon's face, from 0 when new to 1 when full.
        public static Vector3 MoonDirection = new Vector3(-0.35f, 0.86f, -0.25f);
        public static float MoonFullness;
        // Where the night's light comes from once the sun is down: the moon while it is up, else straight above. The shaders that
        // turn the key toward the sky at dusk turn it toward this.
        public static Vector3 NightKeyDirection = new Vector3(0.2f, 1f, 0.15f);
        // The moon's light where water mirrors it: none by day, under clouds or with a new moon.
        public static Vector3 MoonShine;
        public static Vector3 FillDirection;
        public static Vector3 FillColor;
        static float CloudCover = 0.22f;
        // How far the cloud layer has drifted with the wind, and its height in world units: the sky and the cloud shadows read both.
        public static Vector2 CloudDrift;
        public static float CloudBase = 38400f;
        // World units in a metre, for the periods' cloud heights in metres.
        const float UnitsPerMetre = 32f;
        // How fast the cloud layer drifts for each unit of the ground wind's strength.
        const float CloudDriftPerWind = 46f;
        public static float FogDensity { get; private set; }
        public static float FogStart => MathHelper.Lerp(520f, 114f, FogDensity);
        public static float FogSpan => MathHelper.Lerp(FarFogSpan, 1400f, FogDensity);

        public static float Cover
        {
            get
            {
                return CloudCover;
            }
        }

        public static float CloudClock
        {
            get
            {
                return Time;
            }
        }

        static SkyDraw()
        {
            FogColor = new Vector3(0.76f, 0.81f, 0.84f);
            SunDirection = new Vector3(0.35f, 0.86f, 0.25f);
            ZenithColor = new Vector3(0.34f, 0.50f, 0.72f);
            SunTint = new Vector3(1f, 0.92f, 0.78f);
            KeyDirection = new Vector3(0.35f, 0.86f, 0.25f);
            KeyColor = new Vector3(0.62f, 0.58f, 0.50f);
            SkyAmbient = new Vector3(0.32f, 0.34f, 0.38f);
            FillDirection = new Vector3(-0.2f, 0.92f, -0.15f);
            FillColor = new Vector3(0.14f, 0.15f, 0.17f);
            Air = new SkyAir();
        }


        public static void Advance(double Seconds)
        {
            if (Seconds > 0d)
            {
                Time += (float)Seconds;
                CloudDrift += Climate.Now.Wind * (CloudDriftPerWind * (float)Seconds);
            }
        }

        public static void Light(WorldClock Clock, NavMapGameManager World, Vector3 Eye)
        {
            Paint(Clock, World, Eye);
            if (UndergroundView.IsInDungeon)
            {
                PutOut();
                SceneWorldLight.Apply();
            }
        }

        // No sun, moon or haze reaches a dungeon. A faint glow is left, so the parts far from its torches can still be made out.
        static void PutOut()
        {
            FogDensity = 0f;
            FogColor = Vector3.Zero;
            ZenithColor = Vector3.Zero;
            SunTint = Vector3.Zero;
            MoonShine = Vector3.Zero;
            KeyColor = Vector3.Zero;
            FillColor = Vector3.Zero;
            SkyAmbient = new Vector3(0.055f, 0.048f, 0.04f);
        }

        public static void Draw(GraphicsDevice Device, Camera3D Camera, WorldClock Clock, NavMapGameManager World)
        {
            Draw(Device, Camera, Clock, World, 1f, 10000f, 1f);
        }

        public static void Draw(GraphicsDevice Device, Camera3D Camera, WorldClock Clock, NavMapGameManager World, float Near, float Far, float Scale)
        {
            if (Device == null || Camera == null)
            {
                return;
            }

            Ensure(Device);
            if (Failed || Effect == null || Vertices == null)
            {
                return;
            }

            Viewport Pane = Device.Viewport;
            float Aspect;
            if (Pane.Height > 0)
            {
                Aspect = Pane.Width / (float)Pane.Height;
            }
            else
            {
                Aspect = 1.6f;
            }
            Matrix View = Camera.View;
            Vector3 Eye = Matrix.Invert(View).Translation;
            float SafeNear;
            if (Near > 1f)
            {
                SafeNear = Near;
            }
            else
            {
                SafeNear = 1f;
            }
            float SafeFar;
            if (Far > SafeNear + 1f)
            {
                SafeFar = Far;
            }
            else
            {
                SafeFar = SafeNear + 1f;
            }
            float SafeScale;
            if (Scale > 0.01f)
            {
                SafeScale = Scale;
            }
            else
            {
                SafeScale = 1f;
            }
            Matrix Projection = Matrix.CreatePerspectiveFieldOfView(Camera.FieldOfView, Aspect, SafeNear, SafeFar);
            Paint(Clock, World, Eye);

            Effect.Parameters["WorldViewProj"].SetValue(Matrix.CreateScale(SafeScale) * Matrix.CreateTranslation(Eye) * View * Projection);
            Effect.Parameters["Zenith"].SetValue(ZenithColor);
            Effect.Parameters["Horizon"].SetValue(FogColor);
            Effect.Parameters["SunDir"].SetValue(SunDirection);
            Effect.Parameters["SunColor"].SetValue(SunTint);
            Effect.Parameters["MoonDir"].SetValue(MoonDirection);
            Effect.Parameters["MoonFullness"].SetValue(MoonFullness);
            Effect.Parameters["Cloud"].SetValue(CloudCover);
            Effect.Parameters["CloudDrift"].SetValue(CloudDrift);
            Effect.Parameters["CloudBase"].SetValue(CloudBase);
            Effect.Parameters["CloudEye"].SetValue(new Vector3(Eye.X + Convert.ToSingle(WorldAnchor.X), Eye.Y, Eye.Z + Convert.ToSingle(WorldAnchor.Z)));
            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = Depth;
            Device.RasterizerState = RasterizerState.CullNone;
            foreach (EffectPass Pass in Effect.CurrentTechnique.Passes)
            {
                Pass.Apply();
                Device.DrawUserIndexedPrimitives(PrimitiveType.TriangleList, Vertices, 0, Vertices.Length, Indices, 0, Indices.Length / 3);
            }
        }

        static void Paint(WorldClock Clock, NavMapGameManager World, Vector3 Eye)
        {
            double Hour;
            int DayIndex;
            if (Clock == null)
            {
                Hour = 12d;
                DayIndex = 0;
            }
            else
            {
                Hour = Clock.Hour;
                DayIndex = Clock.Day;
            }
            // The air is weighed around the eye so walking out of a weather zone fades its fog and cover over a few dozen metres.
            float EyeX = Eye.X + Convert.ToSingle(WorldAnchor.X);
            float EyeY = Eye.Z + Convert.ToSingle(WorldAnchor.Z);
            Air.Clear();
            AddAir(Forecast.Look(World, EyeX, EyeY), CenterWeight);
            AddAir(Forecast.Look(World, EyeX + BlendReach, EyeY), EdgeWeight);
            AddAir(Forecast.Look(World, EyeX - BlendReach, EyeY), EdgeWeight);
            AddAir(Forecast.Look(World, EyeX, EyeY + BlendReach), EdgeWeight);
            AddAir(Forecast.Look(World, EyeX, EyeY - BlendReach), EdgeWeight);
            float Falling = Air.Falling;
            FogDensity = Math.Max(Air.FogDensity, Falling);
            // Under a roof the room holds little of the outside haze and no falling rain or snow.
            if (WeatherDraw.IsCoveredAbove(EyeX, EyeY, Eye.Y))
            {
                FogDensity *= IndoorFog;
            }
            float Cover = Air.Cover;
            float Warm = Air.Warm;
            SunDirection = CelestialBodies.GetSunDirection(Hour);
            IsSunUp = SunDirection.Y >= 0f;
            PlaceMoon(DayIndex, Hour);
            float Day = MathHelper.Clamp(SunDirection.Y * 2.4f + 0.05f, 0f, 1f);
            float Golden = MathHelper.Clamp(1f - Math.Abs(SunDirection.Y) * 4.5f, 0f, 1f);
            Golden *= MathHelper.Clamp(SunDirection.Y + 0.25f, 0f, 1f) * (1f - Cover);

            Vector3 ZenithDay;
            Vector3 HorizonDay;
            GetDayColors(WorldStream.Slot.SkyLook, out ZenithDay, out HorizonDay);
            if (Warm < 0f)
            {
                float Arctic = -Warm;
                ZenithDay = Vector3.Lerp(ZenithDay, new Vector3(0.48f, 0.60f, 0.70f), Arctic);
                HorizonDay = Vector3.Lerp(HorizonDay, new Vector3(0.86f, 0.88f, 0.90f), Arctic);
            }
            else if (Warm > 0f)
            {
                ZenithDay = Vector3.Lerp(ZenithDay, new Vector3(0.40f, 0.60f, 0.90f), Warm);
                HorizonDay = Vector3.Lerp(HorizonDay, new Vector3(0.88f, 0.76f, 0.62f), Warm);
            }

            ZenithColor = Vector3.Lerp(new Vector3(0.012f, 0.018f, 0.045f), ZenithDay, Day);
            FogColor = Vector3.Lerp(new Vector3(0.05f, 0.06f, 0.09f), HorizonDay, Day);
            FogColor = Vector3.Lerp(FogColor, new Vector3(0.90f, 0.50f, 0.32f), Golden * 0.75f);
            Vector3 Grey = new Vector3(0.62f, 0.66f, 0.70f);
            // Clouds at night are dark: the overcast greys the horizon by day and only dims it at night.
            Vector3 Overcast = Vector3.Lerp(new Vector3(0.05f, 0.06f, 0.08f), Grey, Day);
            ZenithColor = Vector3.Lerp(ZenithColor, Grey * 0.72f, Cover * Day);
            FogColor = Vector3.Lerp(FogColor, Overcast, Cover * 0.85f);
            FogColor = Vector3.Lerp(FogColor, FogColor * new Vector3(0.93f, 0.97f, 1.04f), Falling);
            float Storm = Air.Storm;
            ZenithColor = Vector3.Lerp(ZenithColor, Grey * 0.42f, Storm * Day * 0.7f);
            FogColor = Vector3.Lerp(FogColor, Overcast * 0.5f, Storm * 0.45f);
            Daylight = Day;
            SunTint = Vector3.Lerp(new Vector3(1f, 0.93f, 0.80f), new Vector3(1f, 0.55f, 0.28f), Golden);
            SunTint *= 1f - GetOvercast(Cover) * 0.9f;
            SunTint *= 1f - Storm * 0.35f;
            CloudCover = Cover;
            CloudBase = Air.Height * UnitsPerMetre;
            RememberLight(Cover, Storm);
            float Bolt = WeatherDraw.Light;
            if (Bolt > 1.001f)
            {
                ZenithColor *= Bolt;
                FogColor = Vector3.Lerp(FogColor, new Vector3(0.85f, 0.88f, 0.95f), (Bolt - 1f) * 0.8f);
            }

            SceneWorldLight.Apply();
        }

        // The clear daytime sky of the world's sky look, overhead and at the horizon, before weather, night and sunset tint it.
        public static void GetDayColors(SkyLooks SkyLook, out Vector3 ZenithDay, out Vector3 HorizonDay)
        {
            switch (SkyLook)
            {
                case SkyLooks.Tropical:
                    ZenithDay = new Vector3(0.18f, 0.42f, 0.82f);
                    HorizonDay = new Vector3(0.70f, 0.84f, 0.92f);
                    return;

                case SkyLooks.Northern:
                    ZenithDay = new Vector3(0.40f, 0.52f, 0.66f);
                    HorizonDay = new Vector3(0.80f, 0.84f, 0.86f);
                    return;

                default:
                    ZenithDay = new Vector3(0.34f, 0.50f, 0.72f);
                    HorizonDay = new Vector3(0.76f, 0.81f, 0.84f);
                    return;
            }
        }

        // Same sun the ground shader uses. KeyDirection points toward the sun. BasicEffect wants the opposite.
        static void RememberLight(float Cover, float Storm)
        {
            float Lift = MathHelper.Clamp(SunDirection.Y * 1.6f + 0.05f, 0f, 1f);
            Vector3 Overhead = new Vector3(0.2f, 1f, 0.15f);
            Overhead.Normalize();
            float MoonUp = MathHelper.Clamp(MoonDirection.Y * 4f, 0f, 1f);
            NightKeyDirection = Vector3.Normalize(Vector3.Lerp(Overhead, MoonDirection, MoonUp));
            Vector3 Key = Vector3.Lerp(NightKeyDirection, SunDirection, Lift);
            if (Key.LengthSquared() > 0.0001f)
            {
                Key.Normalize();
            }
            else
            {
                Key = Vector3.Up;
            }

            KeyDirection = Key;
            Vector3 HueSource = Vector3.Lerp(ZenithColor, FogColor, 0.35f);
            if (HueSource.LengthSquared() < 0.0001f)
            {
                HueSource = Vector3.One;
            }

            Vector3 Hue = Vector3.Lerp(Vector3.One, Vector3.Normalize(HueSource), 0.55f);
            // A cloud layer thick enough to hide the sun spreads its light over the sky, which grows brighter as the sun fades.
            float Spread = (1f + GetOvercast(Cover) * 0.5f) * (1f - Storm * 0.4f);
            float Bolt = WeatherDraw.Light;
            // The sun is three to four times the sky on open ground, so the ground in shadow reads as shade and not as a dimmer sun.
            SkyAmbient = Hue * (MathHelper.Lerp(0.24f, 0.40f, Lift) * Spread) * Bolt;
            // At night the key is the moon's cold light, strong under a high full moon and faint starlight without one.
            float Clear = (1f - GetOvercast(Cover) * 0.9f) * (1f - Storm * 0.35f);
            float MoonLit = MoonUp * MoonFullness;
            Vector3 NightColor = new Vector3(0.78f, 0.86f, 1f) * (MathHelper.Lerp(0.12f, 0.42f, MoonLit) * Clear);
            KeyColor = Vector3.Lerp(NightColor, SunTint, Lift) * Bolt;
            float Night = MathHelper.Clamp(-SunDirection.Y * 4f, 0f, 1f);
            MoonShine = new Vector3(0.85f, 0.9f, 1f) * (MoonLit * Night * (1f - GetOvercast(Cover) * 0.95f) * (1f - Storm * 0.5f));
            Vector3 Flat = new Vector3(SunDirection.X, 0f, SunDirection.Z);
            if (Flat.LengthSquared() < 0.0001f)
            {
                Flat = Vector3.Forward;
            }
            else
            {
                Flat.Normalize();
            }

            Vector3 Fill = Vector3.Up * 0.85f - Flat * 0.45f;
            if (Fill.LengthSquared() > 0.0001f)
            {
                Fill.Normalize();
            }
            else
            {
                Fill = Vector3.Up;
            }

            FillDirection = Fill;
            FillColor = Hue * (MathHelper.Lerp(0.06f, 0.12f, Lift) * (1f - Cover * 0.2f) * (1f - Storm * 0.35f)) * Bolt;
        }

        // How much of the sun a cloud cover hides: none under scattered clouds, whose shadows pass over the ground, and nearly all of it
        // under a closed sky.
        static float GetOvercast(float Cover)
        {
            float Closed = MathHelper.Clamp((Cover - 0.3f) / 0.65f, 0f, 1f);
            return Closed * Closed * (3f - 2f * Closed);
        }

        // The character lamp reads the normal before the world rotation, and its W keeps the texture from blowing out.
        public static ModelLight CharacterLight(Matrix World)
        {
            if (DungeonGlow.Indoor)
            {
                Vector3 Ambient = new Vector3(0.3f);
                Vector3 Color = new Vector3(0.75f);
                if (DungeonGlow.Dark)
                {
                    Ambient = new Vector3(0.055f, 0.048f, 0.04f);
                    Color = Vector3.Zero;
                }
                return new ModelLight
                {
                    Ambient = Ambient,
                    Direction = new Vector4(0, 1, 0, 1),
                    Color = Color,
                };
            }
        
            Vector3 Toward = KeyDirection;
            if (World.Determinant() != 0f)
            {
                Toward = Vector3.TransformNormal(KeyDirection, Matrix.Invert(World));
            }
        
        
            if (Toward.LengthSquared() > 0.0001f)
            {
                Toward.Normalize();
            }
            else
            {
                Toward = Vector3.Up;
            }
        
        
            return new ModelLight
            {
                Ambient = SkyAmbient,
                Direction = new Vector4(Toward, 1f),
                Color = KeyColor * 1.41421356f,
            };
        }

        // Adds one sample of the air, weighed, to Air.
        static void AddAir(Outlook Outlook, float Weight)
        {
            float Fog = Mix(FogOf(Outlook.Period), FogOf(Outlook.Dying), Outlook.Strength);
            // Falling rain and snow thicken the air, snow more than rain.
            float Snowfall = Mix(Climate.Snowfall(Outlook.Period), Climate.Snowfall(Outlook.Dying), Outlook.Strength);
            float Falling = Math.Max(Climate.RainOf(Outlook) * 0.45f, Snowfall * 0.65f);
            float Storm = Mix(DarknessOf(Outlook.Period), DarknessOf(Outlook.Dying), MathHelper.Clamp(Outlook.Strength, 0f, 1f));
            Air.FogDensity += Fog * Weight;
            Air.Falling += Falling * Weight;
            Air.Cover += Mix(CoverOf(Outlook.Period), CoverOf(Outlook.Dying), Outlook.Strength) * Weight;
            Air.Warm += Mix(Warmth(Outlook.Period), Warmth(Outlook.Dying), Outlook.Strength) * Weight;
            Air.Storm += Storm * Weight;
            Air.Height += Mix(CloudHeightOf(Outlook.Period), CloudHeightOf(Outlook.Dying), Outlook.Strength) * Weight;
        }

        static float Mix(float Now, float Was, float Strength)
        {
            if (Strength <= 0f)
            {
                return Now;
            }

            return MathHelper.Lerp(Now, Was, Strength);
        }

        static float CoverOf(TimePeriod Period)
        {
            if (Period == null)
            {
                return 0.22f;
            }

            return Period.CloudCover;
        }

        static float FogOf(TimePeriod Period)
        {
            if (Period == null)
            {
                return 0f;
            }

            return Period.FogDensity;
        }

        static float DarknessOf(TimePeriod Period)
        {
            if (Period == null)
            {
                return 0f;
            }

            return Period.CloudDarkness;
        }

        static float CloudHeightOf(TimePeriod Period)
        {
            if (Period == null)
            {
                return 1200f;
            }

            return Period.CloudHeight;
        }

        static float Warmth(TimePeriod Period)
        {
            if (Period == null)
            {
                return 0f;
            }

            if (Period.SkyType == TimePeriod.SkyTypes.Warm)
            {
                return 1f;
            }

            if (Period.SkyType == TimePeriod.SkyTypes.Arctic)
            {
                return -1f;
            }

            return 0f;
        }

        static void PlaceMoon(int DayIndex, double Hour)
        {
            MoonDirection = CelestialBodies.GetMoonDirection(DayIndex, Hour);
            MoonFullness = CelestialBodies.GetMoonFullness(DayIndex, Hour);
        }

        public static void Warm(GraphicsDevice Device)
        {
            Ensure(Device);
        }

        static void Ensure(GraphicsDevice Device)
        {
            if (Effect != null || Failed)
            {
                return;
            }

            try
            {
                string PathName = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Content", "Life Sim", "Shaders", "SkySphere.mgfx");
                if (!File.Exists(PathName))
                {
                    PathName = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Mods", "SkySphere.mgfx");
                }

                if (!File.Exists(PathName))
                {
                    Failed = true;
                    return;
                }

                Effect = new Effect(Device, File.ReadAllBytes(PathName));
                BuildSphere();
                Depth = new DepthStencilState();
                Depth.DepthBufferEnable = true;
                Depth.DepthBufferWriteEnable = true;
                Depth.DepthBufferFunction = CompareFunction.LessEqual;
            }
            catch (Exception)
            {
                Failed = true;
            }
        }

        static void BuildSphere()
        {
            const int Stacks = 16;
            const int Slices = 32;
            const float Radius = 8000f;
            Vertices = new VertexPosition[(Stacks + 1) * (Slices + 1)];
            int v = 0;
            for (int Y = 0; Y <= Stacks; Y++)
            {
                float Phi = Y / (float)Stacks * MathHelper.Pi;
                for (int X = 0; X <= Slices; X++)
                {
                    float Theta = X / (float)Slices * MathHelper.TwoPi;
                    float SinPhi = (float)Math.Sin(Phi);
                    Vertices[v++] = new VertexPosition(new Vector3(SinPhi * (float)Math.Cos(Theta), (float)Math.Cos(Phi), SinPhi * (float)Math.Sin(Theta)) * Radius);
                }
            }

            Indices = new short[Stacks * Slices * 6];
            int i = 0;
            for (int Y = 0; Y < Stacks; Y++)
            {
                for (int X = 0; X < Slices; X++)
                {
                    int Row = Y * (Slices + 1);
                    int Next = Row + Slices + 1;
                    Indices[i++] = (short)(Row + X);
                    Indices[i++] = (short)(Next + X);
                    Indices[i++] = (short)(Row + X + 1);
                    Indices[i++] = (short)(Row + X + 1);
                    Indices[i++] = (short)(Next + X);
                    Indices[i++] = (short)(Next + X + 1);
                }
            }
        }
    }
}
