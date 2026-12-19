using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.AnimationScreen
{
    internal sealed class WorldSpriteBatch : IDisposable
    {
        private VertexPositionColorTexture[] ArrayVertex;
        private int VertexCount;
        private Matrix World;
        private Vector3 Right;
        private Vector3 Up;
        private float Opacity;
        private BasicEffect Effect;

        public WorldSpriteBatch()
        {
            ArrayVertex = new VertexPositionColorTexture[6];
        }

        public void Begin(Texture2D Sprite, Matrix World, Matrix View, Vector2 Scale, float Angle, int Alpha, float WorldOpacity)
        {
            VertexCount = 0;
            this.World = World;
            Matrix Camera = Matrix.Invert(View);
            float HalfWidth = Sprite.Width * Scale.X * World.Right.Length() / 2;
            float HalfHeight = Sprite.Height * Scale.Y * World.Up.Length() / 2;
            float Cosine = Convert.ToSingle(Math.Cos(Angle));
            float Sine = Convert.ToSingle(Math.Sin(Angle));
            Right = (Camera.Right * Cosine + Camera.Up * Sine) * HalfWidth;
            Up = (Camera.Up * Cosine - Camera.Right * Sine) * HalfHeight;
            Opacity = MathHelper.Clamp(Alpha / 255f, 0, 1) * WorldOpacity;
        }

        public void Add(Vector3 Position, float SpriteOpacity)
        {
            if (VertexCount + 6 > ArrayVertex.Length)
            {
                Array.Resize(ref ArrayVertex, ArrayVertex.Length * 2);
            }

            Vector3 Center = Vector3.Transform(Position, World);
            Color Tint = Color.White * (Opacity * SpriteOpacity);
            VertexPositionColorTexture TopLeft = new VertexPositionColorTexture(Center - Right + Up, Tint, Vector2.Zero);
            VertexPositionColorTexture TopRight = new VertexPositionColorTexture(Center + Right + Up, Tint, Vector2.UnitX);
            VertexPositionColorTexture BottomLeft = new VertexPositionColorTexture(Center - Right - Up, Tint, Vector2.UnitY);
            VertexPositionColorTexture BottomRight = new VertexPositionColorTexture(Center + Right - Up, Tint, Vector2.One);
            ArrayVertex[VertexCount++] = TopLeft;
            ArrayVertex[VertexCount++] = TopRight;
            ArrayVertex[VertexCount++] = BottomLeft;
            ArrayVertex[VertexCount++] = BottomLeft;
            ArrayVertex[VertexCount++] = TopRight;
            ArrayVertex[VertexCount++] = BottomRight;
        }

        public void Draw(GraphicsDevice Graphics, Texture2D Sprite, Matrix View, Matrix Projection)
        {
            if (VertexCount == 0)
            {
                return;
            }

            if (Effect == null)
            {
                Effect = new BasicEffect(Graphics);
                Effect.TextureEnabled = true;
                Effect.VertexColorEnabled = true;
            }

            Effect.Texture = Sprite;
            Effect.View = View;
            Effect.Projection = Projection;
            BlendState Blend = Graphics.BlendState;
            DepthStencilState Depth = Graphics.DepthStencilState;
            RasterizerState Rasterizer = Graphics.RasterizerState;
            SamplerState Sampler = Graphics.SamplerStates[0];
            Texture PreviousTexture = Graphics.Textures[0];
            try
            {
                Graphics.BlendState = BlendState.AlphaBlend;
                Graphics.DepthStencilState = DepthStencilState.DepthRead;
                Graphics.RasterizerState = RasterizerState.CullNone;
                Graphics.SamplerStates[0] = SamplerState.LinearClamp;
                foreach (EffectPass Pass in Effect.CurrentTechnique.Passes)
                {
                    Pass.Apply();
                    Graphics.DrawUserPrimitives(PrimitiveType.TriangleList, ArrayVertex, 0, VertexCount / 3);
                }
            }
            finally
            {
                Graphics.BlendState = Blend;
                Graphics.DepthStencilState = Depth;
                Graphics.RasterizerState = Rasterizer;
                Graphics.SamplerStates[0] = Sampler;
                Graphics.Textures[0] = PreviousTexture;
            }
        }

        public void Dispose()
        {
            if (Effect != null)
            {
                Effect.Dispose();
                Effect = null;
            }
        }
    }
}
