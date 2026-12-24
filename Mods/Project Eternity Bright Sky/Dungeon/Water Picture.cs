using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// mgSetPkMoveImage: the copy of what is drawn so far, which the ripples of the water bend. The drawing goes on into its target, which keeps its picture
    /// and its depth.
    /// </summary>
    public class WaterPicture
    {
        private readonly SpriteBatch PictureBatch;
        public RenderTarget2D Picture;

        public WaterPicture(GraphicsDevice g)
        {
            PictureBatch = new SpriteBatch(g);
            Picture = null;
        }

        public void Copy(GraphicsDevice g, RenderTarget2D ScreenPicture)
        {
            if (Picture == null || Picture.Width != ScreenPicture.Width || Picture.Height != ScreenPicture.Height)
            {
                if (Picture != null)
                {
                    Picture.Dispose();
                }

                Picture = new RenderTarget2D(g, ScreenPicture.Width, ScreenPicture.Height, false, SurfaceFormat.Color, DepthFormat.None);
            }

            BlendState OldBlend = g.BlendState;
            DepthStencilState OldDepth = g.DepthStencilState;
            RasterizerState OldRasterizer = g.RasterizerState;
            SamplerState OldSampler = g.SamplerStates[0];
            g.SetRenderTarget(Picture);
            PictureBatch.Begin(SpriteSortMode.Immediate, BlendState.Opaque, SamplerState.PointClamp, DepthStencilState.None, RasterizerState.CullNone);
            PictureBatch.Draw(ScreenPicture, Vector2.Zero, Color.White);
            PictureBatch.End();
            g.SetRenderTarget(ScreenPicture);
            g.BlendState = OldBlend;
            g.DepthStencilState = OldDepth;
            g.RasterizerState = OldRasterizer;
            g.SamplerStates[0] = OldSampler;
        }

        public void Dispose()
        {
            PictureBatch.Dispose();
            if (Picture != null)
            {
                Picture.Dispose();
            }
        }
    }
}
