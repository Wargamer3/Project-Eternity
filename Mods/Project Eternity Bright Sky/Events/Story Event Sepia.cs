using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The last picture of a scene kept still in the browns of an old photograph (CScreenEffect::CaptureSepiaScreen) while its words go on.
    /// </summary>
    public class StoryEventSepia
    {
        private const float RedPart = 0.229f;
        private const float GreenPart = 0.587f;
        private const float BluePart = 0.114f;

        /// <summary>
        /// The dark greys go up to this brown, and the light ones from it to nearly white.
        /// </summary>
        private const int MiddleGray = 64;
        private const int LightGrayCount = 191;
        private const int MiddleRed = 75;
        private const int MiddleGreen = 62;
        private const int MiddleBlue = 21;
        private const int LightRed = 180;
        private const int LightGreen = 193;
        private const int LightBlue = 234;

        private Texture2D Picture;
        public bool IsShown;

        public StoryEventSepia()
        {
            Picture = null;
            IsShown = false;
        }

        public void Capture(GraphicsDevice g, RenderTarget2D Screen)
        {
            Color[] ArrayPixel = new Color[Screen.Width * Screen.Height];
            Screen.GetData(ArrayPixel);
            for (int P = 0; P < ArrayPixel.Length; ++P)
            {
                ArrayPixel[P] = GetBrown(ArrayPixel[P]);
            }

            Dispose();
            Picture = new Texture2D(g, Screen.Width, Screen.Height);
            Picture.SetData(ArrayPixel);
            IsShown = true;
        }

        private static Color GetBrown(Color Pixel)
        {
            int Gray = (int)(RedPart * Pixel.R + GreenPart * Pixel.G + BluePart * Pixel.B);
            if (Gray > MiddleGray)
            {
                Gray -= MiddleGray;
                return new Color(Gray * LightRed / LightGrayCount + MiddleRed, Gray * LightGreen / LightGrayCount + MiddleGreen,
                    Gray * LightBlue / LightGrayCount + MiddleBlue);
            }

            return new Color(Gray * MiddleRed / MiddleGray, Gray * MiddleGreen / MiddleGray, Gray * MiddleBlue / MiddleGray);
        }

        public void Draw(CustomSpriteBatch g, int ScreenWidth, int ScreenHeight)
        {
            if (!IsShown || Picture == null)
            {
                return;
            }

            g.Begin(SpriteSortMode.Deferred, BlendState.Opaque);
            g.Draw(Picture, new Rectangle(0, 0, ScreenWidth, ScreenHeight), Color.White);
            g.End();
        }

        public void Dispose()
        {
            if (Picture != null)
            {
                Picture.Dispose();
                Picture = null;
            }

            IsShown = false;
        }
    }
}
