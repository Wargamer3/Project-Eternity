using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Snow flakes and distant rain streaks drawn on the GPU from one buffer of seeded quads. The shader places each particle from
    // the time, its velocity and the eye, so nothing is simulated on the CPU.
    public static class PrecipitationParticles
    {
        public const int Count = 32000;
        // The shader's clock wraps after this many seconds, which keeps the particle places precise.
        const float ClockPeriod = 4096f;

        static VertexBuffer Vertices;
        static IndexBuffer Indices;
        static Effect ParticleEffect;

        // Draws the share Amount of the particles with the technique Snow or Rain. Velocity is the fall in units per second; snow
        // only reads its sideways part and falls at each flake's own pace.
        public static void Draw(GraphicsDevice Device, Camera3D Camera, string Technique, float Amount, Vector3 Velocity)
        {
            // The shelter is prepared before the scene; without it the particles would fall through every roof.
            if (Amount <= 0f || !PrecipitationShelter.Ready)
            {
                return;
            }

            Ensure(Device);
            Viewport Pane = Device.Viewport;
            float Aspect = Pane.Width / (float)Math.Max(1, Pane.Height);
            Matrix Projection = Matrix.CreatePerspectiveFieldOfView(MathHelper.PiOver4, Aspect, 1f, 10000f);
            Matrix CameraWorld = Matrix.Invert(Camera.View);
            Vector3 Eye = Camera.CameraPosition3D;
            ParticleEffect.CurrentTechnique = ParticleEffect.Techniques[Technique];
            ParticleEffect.Parameters["ViewProjection"].SetValue(Camera.View * Projection);
            ParticleEffect.Parameters["Eye"].SetValue(Eye);
            ParticleEffect.Parameters["Anchor"].SetValue(new Vector2(Convert.ToSingle(WorldAnchor.X), Convert.ToSingle(WorldAnchor.Z)));
            ParticleEffect.Parameters["CameraRight"].SetValue(CameraWorld.Right);
            ParticleEffect.Parameters["CameraUp"].SetValue(CameraWorld.Up);
            ParticleEffect.Parameters["Time"].SetValue(SkyDraw.CloudClock % ClockPeriod);
            ParticleEffect.Parameters["Velocity"].SetValue(Velocity);
            ParticleEffect.Parameters["Amount"].SetValue(MathHelper.Clamp(Amount, 0f, 1f));
            ParticleEffect.Parameters["PixelAngle"].SetValue(2f * MathF.Tan(MathHelper.PiOver4 * 0.5f) / Math.Max(1, Pane.Height));
            ParticleEffect.Parameters["FogStart"].SetValue(SkyDraw.FogStart);
            ParticleEffect.Parameters["FogSpan"].SetValue(SkyDraw.FogSpan);
            ParticleEffect.Parameters["FogColor"].SetValue(SkyDraw.FogColor);
            float Night = MathHelper.Lerp(0.3f, 1f, SkyDraw.Daylight);
            ParticleEffect.Parameters["SkyLight"].SetValue(SkyDraw.SkyAmbient * 1.6f * WeatherDraw.Light * Night);
            ParticleEffect.Parameters["SunLight"].SetValue(SkyDraw.KeyColor * 0.9f * Night);
            ParticleEffect.Parameters["SunDir"].SetValue(SkyDraw.SunDirection);
            ParticleEffect.Parameters["RoofMap"].SetValue(PrecipitationShelter.Roofs);
            ParticleEffect.Parameters["RoofTop"].SetValue(PrecipitationShelter.RoofMapTop);
            ParticleEffect.Parameters["RoofRange"].SetValue(PrecipitationShelter.RoofMapRange);
            ParticleEffect.Parameters["CrownMap"].SetValue(PrecipitationShelter.Crowns);
            ParticleEffect.Parameters["ShelterOrigin"].SetValue(PrecipitationShelter.Origin);
            ParticleEffect.Parameters["ShelterSpan"].SetValue(PrecipitationShelter.Span);
            BlendState PreviousBlend = Device.BlendState;
            DepthStencilState PreviousDepth = Device.DepthStencilState;
            RasterizerState PreviousRaster = Device.RasterizerState;
            Device.BlendState = BlendState.AlphaBlend;
            Device.DepthStencilState = DepthStencilState.DepthRead;
            Device.RasterizerState = RasterizerState.CullNone;
            Device.SetVertexBuffer(Vertices);
            Device.Indices = Indices;
            foreach (EffectPass ActivePass in ParticleEffect.CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                Device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, Count * 2);
            }

            Device.BlendState = PreviousBlend;
            Device.DepthStencilState = PreviousDepth;
            Device.RasterizerState = PreviousRaster;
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
            CreateQuads(Device, Count, out Vertices, out Indices);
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
