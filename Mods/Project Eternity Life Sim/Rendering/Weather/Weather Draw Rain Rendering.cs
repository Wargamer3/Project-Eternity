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

        static RasterizerState SheetRaster;
        public static void PrepareFrame(CustomSpriteBatch Batch, NavMapGameManager World)
        {
            if (Batch == null || World == null)
            {
                return;
            }

            GraphicsDevice Device = Batch.GraphicsDevice;
            Viewport Full = Device.Viewport;
            try
            {
                Ensure(World);
            }
            finally
            {
                Device.SetRenderTarget(null);
                Device.Viewport = Full;
            }
        }

        public static void All(CustomSpriteBatch Batch, Camera3D Camera, NavMapGameManager World)
        {
            if (Batch == null || Camera == null || World == null)
            {
                return;
            }

            GraphicsDevice Device = Batch.GraphicsDevice;
            Viewport Pane = Device.Viewport;
            Batch.End();
            try
            {
                Device.Viewport = Pane;
                DrawRainCurtains(Device, Camera, World);
                DrawVolumes(Device, Camera, World);
                SnowDraw.Draw(Device, Camera, World);
                DrawBolt(Device, Camera, Pane);
            }
            finally
            {
                Device.Viewport = Pane;
                Batch.Begin();
            }
        }

        // Rain past the simulated drops, drawn on the GPU so it keeps falling into the distance.
        static void DrawRainCurtains(GraphicsDevice Device, Camera3D Camera, NavMapGameManager World)
        {
            float Rain = CameraRain(World, Camera);
            if (Rain <= 0.05f)
            {
                return;
            }

            Vector2 Drift = DriftOf(CurtainSpeed);
            PrecipitationParticles.Draw(Device, Camera, "Rain", Rain, new Vector3(Drift.X, -CurtainSpeed, Drift.Y));
        }

        static void DrawVolumes(GraphicsDevice Device, Camera3D Camera, NavMapGameManager World)
        {
            int StreakCount = Streaks(Camera);
            bool Pouring = Droplets != null && CameraRain(World, Camera) > 0.05f;
            if (StreakCount < 3 && !RingReady() && !Pouring && !RunoffLive())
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
                Aspect = 1f;
            }
            Matrix Projection = Matrix.CreatePerspectiveFieldOfView(Camera.FieldOfView, Aspect, 1f, 10000f);
            BlendState PreviousBlend = Device.BlendState;
            DepthStencilState PreviousDepth = Device.DepthStencilState;
            RasterizerState PreviousRaster = Device.RasterizerState;
            SamplerState PreviousSampler = Device.SamplerStates[0];
            Device.DepthStencilState = DepthStencilState.DepthRead;
            Device.RasterizerState = RasterizerState.CullNone;
            Device.SamplerStates[0] = SamplerState.LinearWrap;
            BasicEffect Effect = TextureEffect(Device);
            Effect.View = Camera.View;
            Effect.Projection = Projection;
            Effect.World = Matrix.Identity;
            DrawRings(Device, Camera, Projection);

            if (StreakCount >= 3 && RainLine != null)
            {
                Device.BlendState = BlendState.Additive;
                Device.SamplerStates[0] = SamplerState.LinearClamp;
                Effect.Texture = RainLine;
                foreach (EffectPass Pass in Effect.CurrentTechnique.Passes)
                {
                    Pass.Apply();
                    Device.DrawUserPrimitives(PrimitiveType.TriangleList, StreakVerts, 0, StreakCount / 3);
                }
            }

            if (Pouring || RunoffLive())
            {
                DrawPour(Device, Camera, Projection, World, Effect);
            }

            Device.BlendState = PreviousBlend;
            Device.DepthStencilState = PreviousDepth;
            Device.RasterizerState = PreviousRaster;
            Device.SamplerStates[0] = PreviousSampler;
        }

        static int Streaks(Camera3D Camera)
        {
            if (RainLine == null)
            {
                return 0;
            }

            if (StreakVerts == null || StreakVerts.Length < (DropCap + DripCap) * 6)
            {
                StreakVerts = new VertexPositionColorTexture[(DropCap + DripCap) * 6];
            }

            Vector3 Eye = Camera.CameraPosition3D;
            int Count = 0;
            float WideRatio = RainLine.Height / (float)Math.Max(RainLine.Width, 1);
            // The streaks take the light of the sky, and the sun's where they lie toward it.
            Vector3 SkyLight = (SkyDraw.SkyAmbient * 1.6f * Bright + SkyDraw.KeyColor * 0.3f) * MathHelper.Lerp(0.3f, 1f, SkyDraw.Daylight);
            for (int D = 0; D < Drops.Count; D++)
            {
                Count = WriteStreak(Drops[D], Eye, Count, WideRatio, SkyLight);
            }

            for (int D = 0; D < Drips.Count; D++)
            {
                Count = WriteStreak(Drips[D], Eye, Count, WideRatio, SkyLight);
            }

            return Count;
        }

        static int WriteStreak(Drop Drop, Vector3 Eye, int Count, float WideRatio, Vector3 SkyLight)
        {
            if (!Drop.Live || Count + 6 > StreakVerts.Length)
            {
                return Count;
            }

            Vector3 Center = WorldAnchor.Render(Drop.Position);
            Eye = WorldAnchor.Render(Eye);
            float Dist = (Center - Eye).Length();
            float HalfLong;
            float Thin;
            int Alpha;
            if (Drop.Drip)
            {
                HalfLong = MathHelper.Lerp(1.4f, 3.1f, MathHelper.Clamp((Dist - 8f) / 40f, 0f, 1f));
                Thin = 0.55f;
                Alpha = 128;
            }
            else
            {
                HalfLong = MathHelper.Lerp(0.7f, 2.4f, MathHelper.Clamp((Dist - 6f) / 36f, 0f, 1f));
                if (Dist < 28f)
                {
                    Thin = 0.4f;
                }
                else
                {
                    Thin = 1f;
                }
                if (Dist < 18f)
                {
                    Alpha = 50;
                }
                else
                {
                    Alpha = 86;
                }
                if (Show > 0.05d)
                {
                    Alpha += 28;
                }
            }

            Vector3 TowardDrop = Center - Eye;
            float Glint = 0f;
            if (TowardDrop.LengthSquared() > 0.0001f)
            {
                Glint = MathF.Pow(MathHelper.Clamp(Vector3.Dot(Vector3.Normalize(TowardDrop), Vector3.Normalize(SkyDraw.SunDirection)), 0f, 1f), 6f);
            }

            Vector3 Lit = Vector3.Clamp(SkyLight + SkyDraw.KeyColor * Glint * 2.5f, Vector3.Zero, Vector3.One);
            // Premultiplied, as Color.FromNonPremultiplied gave it before.
            float Opacity = MathHelper.Clamp(Alpha * (1f + Glint) / 255f, 0f, 1f);
            Color Rain = new Color(new Vector4(Lit * Opacity, Opacity));
            Vector3 Motion = new Vector3(Drop.Drift.X, -Drop.Speed, Drop.Drift.Y);
            if (Motion.LengthSquared() < 1f)
            {
                Motion = new Vector3(0f, -1f, 0f);
            }

            Motion.Normalize();
            Vector3 Along = Motion * HalfLong;
            Vector3 Side = Vector3.Cross(Along, Center - Eye);
            if (Side.LengthSquared() < 0.0001f)
            {
                Side = new Vector3(HalfLong * WideRatio * Thin, 0f, 0f);
            }
            else
            {
                Side.Normalize();
                Side *= HalfLong * WideRatio * Thin;
            }

            Vector3 Top = Center - Along;
            Vector3 Bottom = Center + Along;
            StreakVerts[Count++] = new VertexPositionColorTexture(Top - Side, Rain, new Vector2(0f, 0f));
            StreakVerts[Count++] = new VertexPositionColorTexture(Top + Side, Rain, new Vector2(0f, 1f));
            StreakVerts[Count++] = new VertexPositionColorTexture(Bottom + Side, Rain, new Vector2(1f, 1f));
            StreakVerts[Count++] = new VertexPositionColorTexture(Top - Side, Rain, new Vector2(0f, 0f));
            StreakVerts[Count++] = new VertexPositionColorTexture(Bottom + Side, Rain, new Vector2(1f, 1f));
            StreakVerts[Count++] = new VertexPositionColorTexture(Bottom - Side, Rain, new Vector2(1f, 0f));
            return Count;
        }

        static void DrawBolt(GraphicsDevice Device, Camera3D Camera, Viewport Pane)
        {
            if (Show <= 0d || Bolt == null || Camera == null)
            {
                return;
            }

            if (FreshBolt)
            {
                Bolt.CreateNewLightningBolt(BoltStart, BoltEnd);
                FreshBolt = false;
            }

            float Aspect;
            if (Pane.Height > 0)
            {
                Aspect = Pane.Width / (float)Pane.Height;
            }
            else
            {
                Aspect = 1f;
            }
            Matrix Projection = Matrix.CreatePerspectiveFieldOfView(Camera.FieldOfView, Aspect, 1f, 10000f);
            Bolt.SetWorldViewProjectionMatrix(Matrix.CreateTranslation(-(float)WorldAnchor.X, 0f, -(float)WorldAnchor.Z), Camera.View, Projection);
            Bolt.DrawInPlace(Device);
        }

        static RasterizerState DecalRaster()
        {
            if (SheetRaster == null)
            {
                SheetRaster = new RasterizerState();
                SheetRaster.CullMode = CullMode.None;
                SheetRaster.DepthBias = -0.001f;
                SheetRaster.SlopeScaleDepthBias = -1f;
            }

            return SheetRaster;
        }

        public static void Warm(NavMapGameManager World)
        {
            Ensure(World);
        }

        static void Ensure(NavMapGameManager World)
        {
            if (AssetsTried || World == null || World.Content == null)
            {
                return;
            }

            AssetsTried = true;
            try
            {
                RainLine = World.Content.Load<Texture2D>("Rain Line");
            }
            catch (Exception)
            {
                try
                {
                    RainLine = GameScreen.ContentFallback.Load<Texture2D>("Rain Line");
                }
                catch (Exception)
                {
                    RainLine = null;
                }
            }

            try
            {
                Droplets = World.Content.Load<Texture2D>("3D/Textures/Glass Droplets");
            }
            catch (Exception)
            {
                Droplets = null;
            }

            if (GameScreen.GraphicsDevice == null)
            {
                return;
            }

            try
            {
                Bolt = new LightningBolt();
                Bolt.Init(World.Content, GameScreen.GraphicsDevice, LightningDescriptor.LightningTree(Bolt));
                Bolt.Descriptor.BaseWidth = 0.55f;
                Bolt.Descriptor.JitterForwardDeviation = new ProjectEternity.Core.LightningSystem.Range(-3.5f, 3.5f);
                Bolt.Descriptor.JitterLeftDeviation = new ProjectEternity.Core.LightningSystem.Range(-3.5f, 3.5f);
                Bolt.Descriptor.JitterDeviationRadius = 2f;
                Bolt.Descriptor.IsGlowEnabled = false;
            }
            catch (Exception)
            {
                Bolt = null;
            }

            if (GameScreen.FMODSystem == null)
            {
                return;
            }

            try
            {
                Thunder = new FMODSound[3];
                Thunder[0] = new FMODSound(GameScreen.FMODSystem, "Content/SFX/Weather/Rain/Thunder 1.wav");
                Thunder[1] = new FMODSound(GameScreen.FMODSystem, "Content/SFX/Weather/Rain/Thunder 2.wav");
                Thunder[2] = new FMODSound(GameScreen.FMODSystem, "Content/SFX/Weather/Rain/Thunder 3.wav");
            }
            catch (Exception)
            {
                Thunder = null;
            }
        }

    }
}
