using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Many small squares of one picture facing the camera, added to what is behind them and drawn at once. The picture's colours are already multiplied by
    /// their alpha (BrightSky2Interface.LoadSheet).
    /// </summary>
    public class GlowSpriteMesh
    {
        private const int VertexesPerSprite = 6;

        private readonly BasicEffect SpriteEffect;
        private readonly BlendState AdditiveBlend;
        private readonly Texture2D Sheet;
        private VertexPositionColorTexture[] ArrayVertex;
        private int VertexCount;
        private Matrix View;
        private Vector3 Right;
        private Vector3 Up;

        public GlowSpriteMesh(GraphicsDevice g, Texture2D Sheet)
        {
            this.Sheet = Sheet;
            SpriteEffect = new BasicEffect(g);
            SpriteEffect.VertexColorEnabled = true;
            SpriteEffect.LightingEnabled = false;
            SpriteEffect.TextureEnabled = true;
            SpriteEffect.World = Matrix.Identity;
            AdditiveBlend = new BlendState();
            AdditiveBlend.ColorSourceBlend = Blend.One;
            AdditiveBlend.ColorDestinationBlend = Blend.One;
            AdditiveBlend.AlphaSourceBlend = Blend.One;
            AdditiveBlend.AlphaDestinationBlend = Blend.One;
            ArrayVertex = new VertexPositionColorTexture[VertexesPerSprite * 64];
            VertexCount = 0;
        }

        public void Begin(Matrix NewView)
        {
            VertexCount = 0;
            View = NewView;
            Matrix CameraWorld = Matrix.Invert(View);
            Right = CameraWorld.Right / 2f;
            Up = CameraWorld.Up / 2f;
        }

        /// <summary>
        /// How far a place is in front of the camera, below 0 behind it.
        /// </summary>
        public float GetDepth(Vector3 Position)
        {
            return -(Position.X * View.M13 + Position.Y * View.M23 + Position.Z * View.M33 + View.M43);
        }

        public void Add(Vector3 Position, float Size, Rectangle Source, float Brightness)
        {
            if (VertexCount + VertexesPerSprite > ArrayVertex.Length)
            {
                Array.Resize(ref ArrayVertex, ArrayVertex.Length * 2);
            }

            float Left = Source.Left / (float)Sheet.Width;
            float RightU = Source.Right / (float)Sheet.Width;
            float Top = Source.Top / (float)Sheet.Height;
            float Bottom = Source.Bottom / (float)Sheet.Height;
            Color SpriteColor = new Color(Brightness, Brightness, Brightness, Brightness);
            Vector3 SizedRight = Right * Size;
            Vector3 SizedUp = Up * Size;
            VertexPositionColorTexture TopLeft = new VertexPositionColorTexture(Position - SizedRight + SizedUp, SpriteColor, new Vector2(Left, Top));
            VertexPositionColorTexture TopRight = new VertexPositionColorTexture(Position + SizedRight + SizedUp, SpriteColor, new Vector2(RightU, Top));
            VertexPositionColorTexture BottomLeft = new VertexPositionColorTexture(Position - SizedRight - SizedUp, SpriteColor, new Vector2(Left, Bottom));
            VertexPositionColorTexture BottomRight = new VertexPositionColorTexture(Position + SizedRight - SizedUp, SpriteColor, new Vector2(RightU, Bottom));
            ArrayVertex[VertexCount] = TopLeft;
            ArrayVertex[VertexCount + 1] = TopRight;
            ArrayVertex[VertexCount + 2] = BottomLeft;
            ArrayVertex[VertexCount + 3] = BottomLeft;
            ArrayVertex[VertexCount + 4] = TopRight;
            ArrayVertex[VertexCount + 5] = BottomRight;
            VertexCount += VertexesPerSprite;
        }

        /// <summary>
        /// The squares are tested against the depth without writing it.
        /// </summary>
        public void End(GraphicsDevice g, Matrix Projection)
        {
            if (VertexCount == 0)
            {
                return;
            }

            BlendState OldBlend = g.BlendState;
            DepthStencilState OldDepth = g.DepthStencilState;
            g.BlendState = AdditiveBlend;
            g.DepthStencilState = DepthStencilState.DepthRead;
            SpriteEffect.View = View;
            SpriteEffect.Projection = Projection;
            SpriteEffect.Texture = Sheet;
            foreach (EffectPass ActivePass in SpriteEffect.CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                g.DrawUserPrimitives(PrimitiveType.TriangleList, ArrayVertex, 0, VertexCount / 3);
            }

            g.BlendState = OldBlend;
            g.DepthStencilState = OldDepth;
        }

        public void Dispose()
        {
            SpriteEffect.Dispose();
            AdditiveBlend.Dispose();
        }
    }
}
