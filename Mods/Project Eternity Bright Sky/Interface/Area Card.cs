using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The card with a place's name that the game shows on black while the place loads (nowload.cpp, img/mt01.tm2 and on). The files are read in one go here, so the
    /// card comes up at once and stays until the first picture of the place.
    /// </summary>
    public static class AreaCard
    {
        /// <summary>
        /// The map numbers of the dungeons follow this one.
        /// </summary>
        public const int FirstDungeonMap = 200;
        private const int TownCount = 5;
        private const int FirstLongNumber = 100;
        private const int LongNumberShift = 99;
        private const float CardWidth = 384f;
        private const float CardHeight = 128f;
        private const float CardTop = 160f;
        private const float ScreenHeight = 448f;
        private const int FadeFrameCount = 10;

        /// <summary>
        /// init_now_loading's file name for a map.
        /// </summary>
        public static string GetPictureName(int MapIndex)
        {
            if (MapIndex < TownCount)
            {
                return "mt0" + (MapIndex + 1);
            }

            if (MapIndex < FirstLongNumber)
            {
                return "mt" + MapIndex;
            }

            return "mt" + (MapIndex - LongNumberShift);
        }

        /// <summary>
        /// Brings the card up on the screen itself, outside the frame being made.
        /// </summary>
        public static void Show(GraphicsDevice g, Texture2D Card)
        {
            if (Card == null)
            {
                return;
            }

            RenderTargetBinding[] ArrayOldTarget = g.GetRenderTargets();
            g.SetRenderTarget(null);
            float Scale = g.Viewport.Height / ScreenHeight;
            Rectangle Place = new Rectangle((int)((g.Viewport.Width - CardWidth * Scale) / 2f), (int)(CardTop * Scale), (int)(CardWidth * Scale), (int)(CardHeight * Scale));
            using (SpriteBatch CardBatch = new SpriteBatch(g))
            {
                for (int F = 1; F <= FadeFrameCount; ++F)
                {
                    g.Clear(Color.Black);
                    CardBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp);
                    CardBatch.Draw(Card, Place, Color.White * (F / (float)FadeFrameCount));
                    CardBatch.End();
                    g.Present();
                }
            }

            g.SetRenderTargets(ArrayOldTarget);
        }
    }
}
