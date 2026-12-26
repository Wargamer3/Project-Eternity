using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BattleMapScreen
{
    public class CubeBackgroundSmall
    {
        private Texture2D sprTitleHighlight;
        private Texture2D sprBarLeft;
        private Texture2D sprBarMiddle;

        //Every screen draws its cube again before showing it, so they all share one picture.
        private static RenderTarget2D CubeRenderTarget;
        private BlendState CubeTargetBlend;
        private Model Cube;

        private float RotationX;

        public CubeBackgroundSmall()
        {
            CubeTargetBlend = new BlendState();
            CubeTargetBlend.AlphaSourceBlend = Blend.One;
            CubeTargetBlend.AlphaDestinationBlend = Blend.One;
            CubeTargetBlend.ColorSourceBlend = Blend.One;
            CubeTargetBlend.ColorDestinationBlend = Blend.One;
            CubeTargetBlend.AlphaBlendFunction = BlendFunction.Min;
        }

        public void Load(ContentManager Content)
        {
            sprTitleHighlight = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Shop/Title Highlight");
            sprBarLeft = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Shop/Bar Left");
            sprBarMiddle = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Shop/Bar Middle");

            Cube = Content.Load<Model>("Deathmatch/Lobby Menu/Cube thing");
        }

        public void Unload()
        {
            ReleasePicture();
            CubeTargetBlend.Dispose();
        }

        /// <summary>
        /// Gives back the memory of the picture. The next screen that shows a cube creates it again.
        /// </summary>
        public static void ReleasePicture()
        {
            if (CubeRenderTarget != null)
            {
                CubeRenderTarget.Dispose();
                CubeRenderTarget = null;
            }
        }

        public void Update(GameTime gameTime)
        {
        }

        public void BeginDraw(CustomSpriteBatch g)
        {
            if (CubeRenderTarget == null)
            {
                int CubeTargetHeight = 900;
                CubeRenderTarget = new RenderTarget2D(GameScreen.GraphicsDevice, (int)(CubeTargetHeight * 1.777777f), CubeTargetHeight, false,
                    GameScreen.GraphicsDevice.PresentationParameters.BackBufferFormat, DepthFormat.Depth24, 16, RenderTargetUsage.DiscardContents);
            }

            g.GraphicsDevice.SetRenderTarget(CubeRenderTarget);
            g.GraphicsDevice.Clear(Color.Transparent);
            float aspectRatio = 1f;

            Vector3 position = new Vector3(0, 0, 6);

            Vector3 target = new Vector3(0, 0, 3);

            Vector3 up = Vector3.Up;
            Matrix View = Matrix.CreateLookAt(position, target, up);
            Matrix Projection = Matrix.CreatePerspectiveFieldOfView(0.40f,
                                                                    aspectRatio,
                                                                    1000f, 18000);

            ((BasicEffect)Cube.Meshes[0].Effects[0]).DiffuseColor = new Vector3(248f / 255f);
            Cube.Draw(Matrix.CreateTranslation(0, 0, 0) * Matrix.CreateRotationX(1) * Matrix.CreateRotationY(1)
                * Matrix.CreateRotationX(0) * Matrix.CreateRotationY(RotationX)
                * Matrix.CreateScale(0.4f) * Matrix.CreateTranslation(0, 0, -4200), View, Projection);
            g.GraphicsDevice.SetRenderTarget(null);

            RotationX += 0.00625f;
        }

        public void Draw(CustomSpriteBatch g, bool DrawBottomBar)
        {
            g.GraphicsDevice.Clear(Color.FromNonPremultiplied(243, 243, 243, 255));
            float Ratio = Constants.Height / 2160f;

            g.DrawLine(GameScreen.sprPixel, new Vector2(-1000 * Ratio, 364 * Ratio), new Vector2(3000 * Ratio, -1346 * Ratio), Color.FromNonPremultiplied(233, 233, 233, 255), 240);

            g.End();
            g.Begin(SpriteSortMode.Deferred, CubeTargetBlend);

            g.Draw(CubeRenderTarget, new Vector2(400, 180), null, Color.FromNonPremultiplied(5, 5, 5, 255), 0f, Vector2.Zero, 1f, SpriteEffects.None, 1f);
            g.End();
            g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);

            g.DrawLine(GameScreen.sprPixel, new Vector2(-1000 * Ratio, 2544 * Ratio), new Vector2(3000 * Ratio, 658 * Ratio), Color.FromNonPremultiplied(233, 233, 233, 255), 600);
            g.DrawLine(GameScreen.sprPixel, new Vector2(1800 * Ratio, 2238 * Ratio), new Vector2(3560 * Ratio, 1344 * Ratio), Color.FromNonPremultiplied(233, 233, 233, 255), 200);
            g.End();

            g.Begin(SpriteSortMode.Deferred, CubeTargetBlend, SamplerState.AnisotropicWrap, DepthStencilState.Default, RasterizerState.CullNone);

            g.Draw(CubeRenderTarget, new Vector2(1022, 392), null, Color.FromNonPremultiplied(23, 23, 23, 255), 0f, Vector2.Zero, 0.51f, SpriteEffects.None, 0.9f);
            g.End();
            g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
            int LineX = 89;
            int LineY = 222;
            g.Draw(sprBarLeft, new Rectangle((int)(LineX * Ratio), (int)(LineY * Ratio), (int)Math.Ceiling(sprBarLeft.Width * Ratio), (int)Math.Ceiling(sprBarLeft.Height * Ratio)), Color.White);
            g.Draw(sprBarMiddle, new Rectangle((int)(LineX * Ratio + sprBarLeft.Width * Ratio), (int)(LineY * Ratio), (int)Math.Ceiling(2518 * Ratio), (int)Math.Ceiling(sprBarMiddle.Height * Ratio)), Color.White);

            if (DrawBottomBar)
            {
                LineX = 110;
                LineY = 1907;
                g.Draw(sprBarLeft, new Rectangle((int)(LineX * Ratio), (int)(LineY * Ratio), (int)Math.Ceiling(sprBarLeft.Width * Ratio), (int)Math.Ceiling(sprBarLeft.Height * Ratio)), Color.White);
                g.Draw(sprBarMiddle, new Rectangle((int)(LineX * Ratio + sprBarLeft.Width * Ratio), (int)(LineY * Ratio), (int)Math.Ceiling(3592 * Ratio), (int)Math.Ceiling(sprBarMiddle.Height * Ratio)), Color.White);
            }

            g.Draw(sprTitleHighlight, new Vector2((int)(160 * Ratio), (int)(46 * Ratio)), null, Color.White, 0f, Vector2.Zero, Ratio, SpriteEffects.None, 0f);
        }
    }
}
