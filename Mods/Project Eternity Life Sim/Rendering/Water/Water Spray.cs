using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spray that fast hulls throw up. The shader places each particle from the hull's last places and the time, so nothing is
    // simulated on the CPU.
    public static class WaterSpray
    {
        const int ParticleCount = 4096;
        // As many as Water Spray.fx holds. A trail keeps at most ten points a second, so the oldest one's spray has fallen back.
        const int PlaceCount = 16;
        // Past this distance from the eye, the spray is too small to see.
        const float DrawReach = 2400f;

        static readonly Vector4[] ArrayPlace = new Vector4[PlaceCount];
        static readonly Vector4[] ArrayMotion = new Vector4[PlaceCount];

        static VertexBuffer Vertices;
        static IndexBuffer Indices;
        static Effect SprayEffect;

        public static void Draw(GraphicsDevice Device, Matrix View, Matrix Projection)
        {
            Matrix EyeWorld = Matrix.Invert(View);
            bool IsReady = false;
            foreach (WaterWake ActiveWake in WaterTrails.Live)
            {
                Vector3 Center = WorldAnchor.Render(new Vector3(ActiveWake.Head.At.X, ActiveWake.Head.Surface, ActiveWake.Head.At.Y));
                if (Vector3.Distance(Center, EyeWorld.Translation) > DrawReach || !GatherPlaces(ActiveWake))
                {
                    continue;
                }

                if (!IsReady)
                {
                    Ensure(Device);
                    BindScene(Device, View * Projection, EyeWorld);
                    IsReady = true;
                }

                SprayEffect.Parameters["Places"].SetValue(ArrayPlace);
                SprayEffect.Parameters["Motions"].SetValue(ArrayMotion);
                SprayEffect.Parameters["HullHalf"].SetValue(new Vector2(ActiveWake.HalfWidth, ActiveWake.HalfLength));
                foreach (EffectPass ActivePass in SprayEffect.CurrentTechnique.Passes)
                {
                    ActivePass.Apply();
                    Device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, ParticleCount * 2);
                }
            }
        }

        // Fills the shader's places with the last ones of a wake, and says whether the owner still throws water at any of them. Each point
        // keeps its slot for as long as it is one of the last, so its particles stay its own.
        static bool GatherPlaces(WaterWake Wake)
        {
            Array.Clear(ArrayPlace, 0, PlaceCount);
            Array.Clear(ArrayMotion, 0, PlaceCount);
            bool HasSpray = false;
            for (int P = Math.Max(1, Wake.Points.Count - PlaceCount); P < Wake.Points.Count; P++)
            {
                WaterPoint ActivePoint = Wake.Points[P];
                // The spray starts later than the waves, and grows until 12 m/s.
                float Strength = WaterTrails.GetHullShare(ActivePoint.Speed, Wake.HalfWidth) * MathHelper.Clamp((ActivePoint.Speed - 130f) / 250f, 0f, 1f);
                Vector2 Path = ActivePoint.At - Wake.Points[P - 1].At;
                if (Strength <= 0f || Path.LengthSquared() < 0.01f)
                {
                    continue;
                }

                Path.Normalize();
                Vector3 Place = WorldAnchor.Render(new Vector3(ActivePoint.At.X, ActivePoint.Surface, ActivePoint.At.Y));
                int Slot = ActivePoint.Order % PlaceCount;
                ArrayPlace[Slot] = new Vector4(Place.X, Place.Z, Place.Y, ActivePoint.Born);
                ArrayMotion[Slot] = new Vector4(Path.X, Path.Y, ActivePoint.Speed, Strength);
                HasSpray = true;
            }

            return HasSpray;
        }

        static void BindScene(GraphicsDevice Device, Matrix ViewProjection, Matrix EyeWorld)
        {
            SprayEffect.Parameters["ViewProjection"].SetValue(ViewProjection);
            SprayEffect.Parameters["Eye"].SetValue(EyeWorld.Translation);
            SprayEffect.Parameters["CameraRight"].SetValue(EyeWorld.Right);
            SprayEffect.Parameters["CameraUp"].SetValue(EyeWorld.Up);
            SprayEffect.Parameters["Time"].SetValue(WaterDraw.Time);
            SprayEffect.Parameters["FogStart"].SetValue(SkyDraw.FogStart);
            SprayEffect.Parameters["FogSpan"].SetValue(SkyDraw.FogSpan);
            SprayEffect.Parameters["FogColor"].SetValue(SkyDraw.FogColor);
            SprayEffect.Parameters["SkyLight"].SetValue(SkyDraw.SkyAmbient + SkyDraw.FillColor);
            SprayEffect.Parameters["SunLight"].SetValue(SkyDraw.KeyColor);
            SprayEffect.Parameters["SunDir"].SetValue(SkyDraw.SunDirection);
            SprayEffect.Parameters["CloudMap"].SetValue(LifeSimRenderResources.Get(Device).GetSurfaceTexture("Water/Spray Cloud", Color.Transparent));
            Device.BlendState = BlendState.AlphaBlend;
            Device.DepthStencilState = DepthStencilState.DepthRead;
            Device.RasterizerState = RasterizerState.CullNone;
            Device.SetVertexBuffer(Vertices);
            Device.Indices = Indices;
        }

        static void Ensure(GraphicsDevice Device)
        {
            if (SprayEffect != null && SprayEffect.GraphicsDevice == Device)
            {
                return;
            }

            if (SprayEffect != null)
            {
                SprayEffect.Dispose();
                Vertices.Dispose();
                Indices.Dispose();
            }

            SprayEffect = new Effect(Device, File.ReadAllBytes(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Content", "Life Sim", "Shaders", "WaterSpray.mgfx")));
            PrecipitationParticles.CreateQuads(Device, ParticleCount, out Vertices, out Indices);
        }
    }
}
