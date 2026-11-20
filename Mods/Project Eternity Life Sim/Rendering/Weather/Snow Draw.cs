using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class SnowDraw
    {
        public const int MaximumFlakes = 640;
        static readonly VertexPositionColorTexture[] ArrayVertices;
        static readonly Dictionary<Point, bool> DicShelter;
        static BasicEffect Effect;
        static Texture2D Texture;

        static SnowDraw()
        {
            ArrayVertices = new VertexPositionColorTexture[MaximumFlakes * 6];
            DicShelter = new Dictionary<Point, bool>();
        }


        public static int Fill(Vector3 Eye, Vector3 Right, Vector3 Up, float Snow, double Seconds)
        {
            int Count = Convert.ToInt32(MaximumFlakes * MathHelper.Clamp(Snow, 0f, 1f));
            int Written = 0;
            DicShelter.Clear();
            float Time = Convert.ToSingle(Seconds % 10000d);
            for (int F = 0; F < Count; F++)
            {
                float X = F * 61.731f + Climate.Now.Wind.X * Time * 0.4f;
                float Z = F * 37.319f + Climate.Now.Wind.Y * Time * 0.4f;
                float Y = F * 17.713f - Time * (7f + F % 5);
                Vector3 At = new Vector3(Wrap(X, Eye.X, 180f), Wrap(Y, Eye.Y, 110f), Wrap(Z, Eye.Z, 180f));
                Vector3 Stable = At + new Vector3(Convert.ToSingle(WorldAnchor.X), 0f, Convert.ToSingle(WorldAnchor.Z));
                Point Cell = new Point(Convert.ToInt32(Math.Floor(Stable.X / 32f)), Convert.ToInt32(Math.Floor(Stable.Z / 32f)));
                bool Sheltered;
                if (!DicShelter.TryGetValue(Cell, out Sheltered))
                {
                    Sheltered = WeatherDraw.CeilingAbove(Cell.X * 32f + 16f, Cell.Y * 32f + 16f, 0);
                    DicShelter.Add(Cell, Sheltered);
                }
                if (Sheltered)
                {
                    continue;
                }
                float Distance = Vector3.Distance(Eye, At);
                float Alpha = MathHelper.Clamp((90f - Distance) / 25f, 0f, 0.85f);
                float Size = 0.15f + (F % 4) * 0.06f;
                Vector3 Across = Right * Size;
                Vector3 Tall = Up * Size;
                Color Tint = new Color(0.91f, 0.95f, 1f, Alpha);
                ArrayVertices[Written++] = new VertexPositionColorTexture(At - Across + Tall, Tint, Vector2.Zero);
                ArrayVertices[Written++] = new VertexPositionColorTexture(At + Across + Tall, Tint, Vector2.UnitX);
                ArrayVertices[Written++] = new VertexPositionColorTexture(At + Across - Tall, Tint, Vector2.One);
                ArrayVertices[Written++] = new VertexPositionColorTexture(At - Across + Tall, Tint, Vector2.Zero);
                ArrayVertices[Written++] = new VertexPositionColorTexture(At + Across - Tall, Tint, Vector2.One);
                ArrayVertices[Written++] = new VertexPositionColorTexture(At - Across - Tall, Tint, Vector2.UnitY);
            }
            return Written;
        }

        static float Wrap(float Value, float Center, float Span)
        {
            return Value - MathF.Floor((Value - Center + Span * 0.5f) / Span) * Span;
        }

        public static void Draw(GraphicsDevice Device, Camera3D Camera, NavMapGameManager World)
        {
            Vector3 Eye = Camera.CameraPosition3D;
            Vector3 Stable = Eye + new Vector3(Convert.ToSingle(WorldAnchor.X), 0f, Convert.ToSingle(WorldAnchor.Z));
            Outlook Sky = Forecast.Look(World, Stable.X, Stable.Z);
            float Snow = MathHelper.Lerp(Climate.Snowfall(Sky.Period), Climate.Snowfall(Sky.Dying), Sky.Strength);
            if (Snow <= 0f)
            {
                return;
            }
            Matrix CameraWorld = Matrix.Invert(Camera.View);
            int Count = Fill(Eye, CameraWorld.Right, CameraWorld.Up, Snow, SnowCover.Seconds);
            if (Count == 0)
            {
                return;
            }
            if (Effect == null || Effect.GraphicsDevice != Device)
            {
                if (Effect != null)
                {
                    Effect.Dispose();
                    Texture.Dispose();
                }
                Effect = new BasicEffect(Device);
                Texture = new Texture2D(Device, 16, 16);
                Color[] ArrayPixels = new Color[256];
                for (int R = 0; R < 16; R++)
                {
                    for (int C = 0; C < 16; C++)
                    {
                        float Radius = new Vector2((C - 7.5f) / 7.5f, (R - 7.5f) / 7.5f).Length();
                        ArrayPixels[R * 16 + C] = new Color(1f, 1f, 1f, MathHelper.Clamp((1f - Radius) * 2f, 0f, 1f));
                    }
                }
                Texture.SetData(ArrayPixels);
            }
            BlendState OldBlend = Device.BlendState;
            DepthStencilState OldDepth = Device.DepthStencilState;
            RasterizerState OldRasterizer = Device.RasterizerState;
            Effect.World = Matrix.Identity;
            Effect.View = Camera.View;
            Effect.Projection = Matrix.CreatePerspectiveFieldOfView(MathHelper.PiOver4, Device.Viewport.AspectRatio, 0.1f, 10000f);
            Effect.TextureEnabled = true;
            Effect.VertexColorEnabled = true;
            Effect.Texture = Texture;
            Device.BlendState = BlendState.NonPremultiplied;
            Device.DepthStencilState = DepthStencilState.DepthRead;
            Device.RasterizerState = RasterizerState.CullNone;
            foreach (EffectPass Pass in Effect.CurrentTechnique.Passes)
            {
                Pass.Apply();
                Device.DrawUserPrimitives(PrimitiveType.TriangleList, ArrayVertices, 0, Count / 3);
            }
            Device.BlendState = OldBlend;
            Device.DepthStencilState = OldDepth;
            Device.RasterizerState = OldRasterizer;
        }
    }
}
