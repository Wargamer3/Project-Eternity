using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The scenes' Black image, FI_UI_Materials.Menus.Black over the whole screen at the opacity their interpolations give it, as the fades to
    /// and from black between scenes and the podium director's fade. It draws in a sprite batch of its own, between the scene's other batches.
    /// </summary>
    public static class RacingMenuBlack
    {
        public static void Draw(CustomSpriteBatch g, float Opacity)
        {
            float ClampedOpacity = MathHelper.Clamp(Opacity, 0f, 1f);
            if (ClampedOpacity <= 0f)
            {
                return;
            }

            g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
            g.Draw(GameScreen.sprPixel, GameScreen.GraphicsDevice.Viewport.Bounds, Color.Black * ClampedOpacity);
            g.End();
        }
    }
}
