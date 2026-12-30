using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Snow flakes, trails of rain and the drops on the lens drawn on the GPU from one buffer of seeded quads. The shader places each particle from
    // the time, its velocity and the eye, so nothing is simulated on the CPU.
    public static class PrecipitationParticles
    {
        public const int SnowCount = 32000;
        public const int RainCount = 48000;
        const int LensDropCount = 22;
        // The shader's clock wraps after this many seconds, which keeps the particle places precise.
        const float ClockPeriod = 4096f;

        static VertexBuffer Vertices;
        static IndexBuffer Indices;
        static Effect ParticleEffect;

        // Velocity only has a sideways part: each flake falls at its own pace.
        public static void DrawSnow(GraphicsDevice Device, Camera3D Camera, float Amount, Vector3 Velocity)
        {
            Draw(Device, Camera, "Snow", SnowCount, Amount, Velocity, DepthStencilState.DepthRead);
        }

        // Velocity is the fall in units per second.
        public static void DrawRain(GraphicsDevice Device, Camera3D Camera, float Amount, Vector3 Velocity)
        {
            Draw(Device, Camera, "Rain", RainCount, Amount, Velocity, DepthStencilState.DepthRead);
        }

        public static void DrawLensDrops(GraphicsDevice Device, Camera3D Camera, float Amount)
        {
            Draw(Device, Camera, "Lens", LensDropCount, Amount, Vector3.Down, DepthStencilState.None);
        }

        // The water that runs down the faces of the walls. Their texture coordinates are along the wall and down it, in units.
        public static void DrawWallWater(GraphicsDevice Device, Camera3D Camera, float Amount, VertexPositionColorTexture[] ArrayFaceVertex)
        {
            if (Amount <= 0f || !PrecipitationShelter.Ready)
            {
                return;
            }

            BindFrame(Device, Camera, "Wall", Amount, Vector3.Down);
            Device.BlendState = BlendState.AlphaBlend;
            foreach (EffectPass ActivePass in ParticleEffect.CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                Device.DrawUserPrimitives(PrimitiveType.TriangleList, ArrayFaceVertex, 0, ArrayFaceVertex.Length / 3);
            }
        }

        static void Draw(GraphicsDevice Device, Camera3D Camera, string Technique, int ParticleCount, float Amount, Vector3 Velocity, DepthStencilState Depth)
        {
            // The shelter is prepared before the scene; without it the particles would fall through every roof.
            if (Amount <= 0f || !PrecipitationShelter.Ready)
            {
                return;
            }

            BindFrame(Device, Camera, Technique, Amount, Velocity);
            BlendState PreviousBlend = Device.BlendState;
            DepthStencilState PreviousDepth = Device.DepthStencilState;
            RasterizerState PreviousRaster = Device.RasterizerState;
            Device.BlendState = BlendState.AlphaBlend;
            Device.DepthStencilState = Depth;
            Device.RasterizerState = RasterizerState.CullNone;
            Device.SetVertexBuffer(Vertices);
            Device.Indices = Indices;
            foreach (EffectPass ActivePass in ParticleEffect.CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                Device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, ParticleCount * 2);
            }

            Device.BlendState = PreviousBlend;
            Device.DepthStencilState = PreviousDepth;
            Device.RasterizerState = PreviousRaster;
        }

        static void BindFrame(GraphicsDevice Device, Camera3D Camera, string Technique, float Amount, Vector3 Velocity)
        {
            Ensure(Device);
            Viewport Pane = Device.Viewport;
            float Aspect = Pane.Width / (float)Math.Max(1, Pane.Height);
            Matrix Projection = Matrix.CreatePerspectiveFieldOfView(Camera.FieldOfView, Aspect, 1f, 10000f);
            Matrix CameraWorld = Matrix.Invert(Camera.View);
            Vector3 Eye = Camera.CameraPosition3D;
            ParticleEffect.CurrentTechnique = ParticleEffect.Techniques[Technique];
            ParticleEffect.Parameters["ViewProjection"].SetValue(Camera.View * Projection);
            ParticleEffect.Parameters["Eye"].SetValue(Eye);
            ParticleEffect.Parameters["Anchor"].SetValue(new Vector2(Convert.ToSingle(WorldAnchor.X), Convert.ToSingle(WorldAnchor.Z)));
            ParticleEffect.Parameters["CameraRight"].SetValue(CameraWorld.Right);
            ParticleEffect.Parameters["CameraUp"].SetValue(CameraWorld.Up);
            ParticleEffect.Parameters["CameraAhead"].SetValue(CameraWorld.Forward);
            ParticleEffect.Parameters["Aspect"].SetValue(Aspect);
            ParticleEffect.Parameters["Time"].SetValue(SkyDraw.CloudClock % ClockPeriod);
            ParticleEffect.Parameters["Velocity"].SetValue(Velocity);
            ParticleEffect.Parameters["Amount"].SetValue(MathHelper.Clamp(Amount, 0f, 1f));
            ParticleEffect.Parameters["PixelAngle"].SetValue(2f * MathF.Tan(Camera.FieldOfView * 0.5f) / Math.Max(1, Pane.Height));
            ParticleEffect.Parameters["FogStart"].SetValue(SkyDraw.FogStart);
            ParticleEffect.Parameters["FogSpan"].SetValue(SkyDraw.FogSpan);
            ParticleEffect.Parameters["FogColor"].SetValue(SkyDraw.FogColor);
            float Night = MathHelper.Lerp(0.3f, 1f, SkyDraw.Daylight);
            ParticleEffect.Parameters["SkyLight"].SetValue(ScreenLight.ToScreen(SkyDraw.SkyAmbient) * 1.1f * WeatherDraw.Light * Night);
            ParticleEffect.Parameters["SunLight"].SetValue(SkyDraw.KeyTint * 0.9f * Night);
            ParticleEffect.Parameters["SunDir"].SetValue(SkyDraw.SunDirection);
            ParticleEffect.Parameters["RoofMap"].SetValue(PrecipitationShelter.Roofs);
            ParticleEffect.Parameters["RoofTop"].SetValue(PrecipitationShelter.RoofMapTop);
            ParticleEffect.Parameters["RoofRange"].SetValue(PrecipitationShelter.RoofMapRange);
            ParticleEffect.Parameters["CrownMap"].SetValue(PrecipitationShelter.Crowns);
            ParticleEffect.Parameters["ShelterOrigin"].SetValue(PrecipitationShelter.Origin);
            ParticleEffect.Parameters["ShelterSpan"].SetValue(PrecipitationShelter.Span);
        }

        static void Ensure(GraphicsDevice Device)
        {
            if (ParticleEffect != null && ParticleEffect.GraphicsDevice == Device)
            {
                return;
            }

            if (ParticleEffect != null)
            {
                ParticleEffect.Dispose();
                Vertices.Dispose();
                Indices.Dispose();
            }

            string ShaderPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Content", "Life Sim", "Shaders", "Precipitation.mgfx");
            ParticleEffect = new Effect(Device, File.ReadAllBytes(ShaderPath));
            CreateQuads(Device, RainCount, out Vertices, out Indices);
        }

        // Makes the buffers of ParticleCount quads, whose corners all hold their particle's random seed.
        public static void CreateQuads(GraphicsDevice Device, int ParticleCount, out VertexBuffer QuadVertices, out IndexBuffer QuadIndices)
        {
            Random Seeds = new Random(7);
            PrecipitationVertex[] ArrayVertices = new PrecipitationVertex[ParticleCount * 4];
            int[] ArrayIndices = new int[ParticleCount * 6];
            for (int P = 0; P < ParticleCount; P++)
            {
                Vector4 Seed = new Vector4(Convert.ToSingle(Seeds.NextDouble()), Convert.ToSingle(Seeds.NextDouble()), Convert.ToSingle(Seeds.NextDouble()), Convert.ToSingle(Seeds.NextDouble()));
                ArrayVertices[P * 4].Seed = Seed;
                ArrayVertices[P * 4].Corner = new Vector2(-1f, -1f);
                ArrayVertices[P * 4 + 1].Seed = Seed;
                ArrayVertices[P * 4 + 1].Corner = new Vector2(1f, -1f);
                ArrayVertices[P * 4 + 2].Seed = Seed;
                ArrayVertices[P * 4 + 2].Corner = new Vector2(1f, 1f);
                ArrayVertices[P * 4 + 3].Seed = Seed;
                ArrayVertices[P * 4 + 3].Corner = new Vector2(-1f, 1f);
                ArrayIndices[P * 6] = P * 4;
                ArrayIndices[P * 6 + 1] = P * 4 + 1;
                ArrayIndices[P * 6 + 2] = P * 4 + 2;
                ArrayIndices[P * 6 + 3] = P * 4;
                ArrayIndices[P * 6 + 4] = P * 4 + 2;
                ArrayIndices[P * 6 + 5] = P * 4 + 3;
            }

            QuadVertices = new VertexBuffer(Device, PrecipitationVertex.Declaration, ArrayVertices.Length, BufferUsage.WriteOnly);
            QuadVertices.SetData(ArrayVertices);
            QuadIndices = new IndexBuffer(Device, IndexElementSize.ThirtyTwoBits, ArrayIndices.Length, BufferUsage.WriteOnly);
            QuadIndices.SetData(ArrayIndices);
        }
    }
}
