using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A part of a texture drawn as a square facing the camera in the world (the game's set3DSprite after MGRotTransPers3DSprite). The game adds
    /// these sprites to what is behind them, as Cs x As + Cd, and tests them against the depth without writing it. A texture whose colours are
    /// already multiplied by their alpha (the interface sheets) is added as it is; any other is multiplied by its alpha first. Some take their
    /// colour away instead (DrawSubtracted).
    /// </summary>
    public class BillboardSprite
    {
        private readonly VertexPositionTexture[] ArrayVertex;
        private readonly BasicEffect SpriteEffect;
        private readonly BlendState PremultipliedAdditive;
        private readonly BlendState Subtractive;

        public BillboardSprite(GraphicsDevice g)
        {
            ArrayVertex = new VertexPositionTexture[6];
            SpriteEffect = new BasicEffect(g);
            SpriteEffect.VertexColorEnabled = false;
            SpriteEffect.LightingEnabled = false;
            SpriteEffect.TextureEnabled = true;
            SpriteEffect.World = Matrix.Identity;

            PremultipliedAdditive = new BlendState();
            PremultipliedAdditive.ColorSourceBlend = Blend.One;
            PremultipliedAdditive.ColorDestinationBlend = Blend.One;
            PremultipliedAdditive.AlphaSourceBlend = Blend.One;
            PremultipliedAdditive.AlphaDestinationBlend = Blend.One;

            Subtractive = new BlendState();
            Subtractive.ColorBlendFunction = BlendFunction.ReverseSubtract;
            Subtractive.ColorSourceBlend = Blend.SourceAlpha;
            Subtractive.ColorDestinationBlend = Blend.One;
            Subtractive.AlphaBlendFunction = BlendFunction.Add;
            Subtractive.AlphaSourceBlend = Blend.Zero;
            Subtractive.AlphaDestinationBlend = Blend.One;
        }

        public void Draw(GraphicsDevice g, Matrix View, Matrix Projection, Vector3 Position, float Size, Texture2D Sheet, Rectangle Source,
            bool IsPremultiplied)
        {
            Draw(g, View, Projection, Position, Size, Sheet, Source, IsPremultiplied, 1f);
        }

        /// <summary>
        /// The sprite with its colours scaled by Brightness: the game's alpha over 128 (set3DCellModel). The game passes it half as high as
        /// wide because it draws into fields half the height of the screen, so it shows square.
        /// </summary>
        public void Draw(GraphicsDevice g, Matrix View, Matrix Projection, Vector3 Position, float Size, Texture2D Sheet, Rectangle Source,
            bool IsPremultiplied, float Brightness)
        {
            Matrix CameraWorld = Matrix.Invert(View);
            DrawQuad(g, View, Projection, Position, CameraWorld.Right * (Size / 2f), CameraWorld.Up * (Size / 2f), Sheet, Source, GetBlend(IsPremultiplied),
                Brightness);
        }

        /// <summary>
        /// The same square taking its colour away from what is behind it, as Cd - Cs x As (DrawBee's alpha a=2, b=0, c=0, d=1); the sheet
        /// repeats past its edges.
        /// </summary>
        public void DrawSubtracted(GraphicsDevice g, Matrix View, Matrix Projection, Vector3 Position, float Size, Texture2D Sheet, Rectangle Source)
        {
            DrawSubtracted(g, View, Projection, Position, Size, Size, Sheet, Source, 1f);
        }

        /// <summary>
        /// The same Width wide and Height high, taking Brightness of its colour away.
        /// </summary>
        public void DrawSubtracted(GraphicsDevice g, Matrix View, Matrix Projection, Vector3 Position, float Width, float Height, Texture2D Sheet, Rectangle Source,
            float Brightness)
        {
            Matrix CameraWorld = Matrix.Invert(View);
            SamplerState OldSampler = g.SamplerStates[0];
            g.SamplerStates[0] = SamplerState.LinearWrap;
            DrawQuad(g, View, Projection, Position, CameraWorld.Right * (Width / 2f), CameraWorld.Up * (Height / 2f), Sheet, Source, Subtractive, Brightness);
            g.SamplerStates[0] = OldSampler;
        }

        /// <summary>
        /// The sprite Width wide and Height high, facing the camera.
        /// </summary>
        public void Draw(GraphicsDevice g, Matrix View, Matrix Projection, Vector3 Position, float Width, float Height, Texture2D Sheet, Rectangle Source,
            bool IsPremultiplied, float Brightness)
        {
            Matrix CameraWorld = Matrix.Invert(View);
            DrawQuad(g, View, Projection, Position, CameraWorld.Right * (Width / 2f), CameraWorld.Up * (Height / 2f), Sheet, Source, GetBlend(IsPremultiplied),
                Brightness);
        }

        /// <summary>
        /// The sprite Width wide and Height high, facing the camera, added in SpriteColor by the picture's own alpha.
        /// </summary>
        public void DrawColored(GraphicsDevice g, Matrix View, Matrix Projection, Vector3 Position, float Width, float Height, Texture2D Sheet, Rectangle Source,
            Vector3 SpriteColor)
        {
            Matrix CameraWorld = Matrix.Invert(View);
            DrawQuad(g, View, Projection, Position, CameraWorld.Right * (Width / 2f), CameraWorld.Up * (Height / 2f), Sheet, Source, BlendState.Additive,
                SpriteColor);
        }

        /// <summary>
        /// The same square lying level, from Center - Size / 2 to Center + Size / 2 on X and Z (DrawWaterLing's corners).
        /// </summary>
        public void DrawLevel(GraphicsDevice g, Matrix View, Matrix Projection, Vector3 Center, float Size, Texture2D Sheet, Rectangle Source,
            bool IsPremultiplied, float Brightness)
        {
            DrawQuad(g, View, Projection, Center, Vector3.UnitX * (Size / 2f), -Vector3.UnitZ * (Size / 2f), Sheet, Source, GetBlend(IsPremultiplied),
                Brightness);
        }

        private BlendState GetBlend(bool IsPremultiplied)
        {
            if (IsPremultiplied)
            {
                return PremultipliedAdditive;
            }

            return BlendState.Additive;
        }

        private void DrawQuad(GraphicsDevice g, Matrix View, Matrix Projection, Vector3 Position, Vector3 Right, Vector3 Up, Texture2D Sheet, Rectangle Source,
            BlendState Blend, float Brightness)
        {
            DrawQuad(g, View, Projection, Position, Right, Up, Sheet, Source, Blend, new Vector3(Brightness, Brightness, Brightness));
        }

        private void DrawQuad(GraphicsDevice g, Matrix View, Matrix Projection, Vector3 Position, Vector3 Right, Vector3 Up, Texture2D Sheet, Rectangle Source,
            BlendState Blend, Vector3 SpriteColor)
        {
            float Left = Source.Left / (float)Sheet.Width;
            float RightU = Source.Right / (float)Sheet.Width;
            float Top = Source.Top / (float)Sheet.Height;
            float Bottom = Source.Bottom / (float)Sheet.Height;

            VertexPositionTexture TopLeft = new VertexPositionTexture(Position - Right + Up, new Vector2(Left, Top));
            VertexPositionTexture TopRight = new VertexPositionTexture(Position + Right + Up, new Vector2(RightU, Top));
            VertexPositionTexture BottomLeft = new VertexPositionTexture(Position - Right - Up, new Vector2(Left, Bottom));
            VertexPositionTexture BottomRight = new VertexPositionTexture(Position + Right - Up, new Vector2(RightU, Bottom));
            ArrayVertex[0] = TopLeft;
            ArrayVertex[1] = TopRight;
            ArrayVertex[2] = BottomLeft;
            ArrayVertex[3] = BottomLeft;
            ArrayVertex[4] = TopRight;
            ArrayVertex[5] = BottomRight;

            SpriteEffect.View = View;
            SpriteEffect.Projection = Projection;
            SpriteEffect.Texture = Sheet;
            SpriteEffect.DiffuseColor = SpriteColor;

            BlendState OldBlend = g.BlendState;
            DepthStencilState OldDepth = g.DepthStencilState;
            g.BlendState = Blend;

            g.DepthStencilState = DepthStencilState.DepthRead;

            foreach (EffectPass ActivePass in SpriteEffect.CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                g.DrawUserPrimitives(PrimitiveType.TriangleList, ArrayVertex, 0, 2);
            }

            g.BlendState = OldBlend;
            g.DepthStencilState = OldDepth;
        }
    }
}
