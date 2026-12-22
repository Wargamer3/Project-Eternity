using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The attract movie's title picture (DrawProcTitle): the logo in its two pieces over a background that turns slowly, then the copyright line,
    /// which comes up after a second.
    /// </summary>
    public class AttractTitle
    {
        private const float FirstAngle = 1.57f;
        private const float AngleStep = 0.0005f;
        private const int CopyrightWait = 60;
        private const int FullAlpha = 128;
        private const int BackgroundSize = 768;
        private const string BackgroundName = "bg01";
        private const string LogoName = "dc01";
        private static readonly Vector2 BackgroundCenter = new Vector2(320f, 224f);
        private static readonly Rectangle LogoSource = new Rectangle(0, 0, 288, 160);
        private static readonly Rectangle LogoTarget = new Rectangle(0, 80, 288, 160);
        private static readonly Rectangle LogoEndSource = new Rectangle(288, 49, 352, 160);
        private static readonly Rectangle LogoEndTarget = new Rectangle(288, 129, 352, 160);
        private static readonly Rectangle CopyrightSource = new Rectangle(0, 208, 640, 48);
        private static readonly Rectangle CopyrightTarget = new Rectangle(0, 366, 640, 48);

        private readonly OpeningStage Stage;
        private Texture2D BackgroundSheet;
        private Texture2D LogoSheet;
        private float Angle;
        private int Ticks;
        private int CopyrightAlpha;

        public AttractTitle(OpeningStage Stage)
        {
            this.Stage = Stage;
            BackgroundSheet = null;
            LogoSheet = null;
            Angle = FirstAngle;
            Ticks = 0;
            CopyrightAlpha = 0;
        }

        public void LoadContent()
        {
            BackgroundSheet = Stage.GetSheet(OpeningContent.AttractPicturePrefix, BackgroundName);
            LogoSheet = Stage.GetSheet(OpeningContent.AttractPicturePrefix, LogoName);
        }

        public void Step()
        {
            Angle -= AngleStep;
            ++Ticks;
            if (Ticks >= CopyrightWait && CopyrightAlpha < FullAlpha)
            {
                ++CopyrightAlpha;
            }
        }

        /// <summary>
        /// The batch is begun, on the game's 448 line frame.
        /// </summary>
        public void Draw(CustomSpriteBatch g)
        {
            if (BackgroundSheet == null || LogoSheet == null)
            {
                return;
            }

            // The game's four corners turn the picture upside down, a quarter turn less its angle.
            Vector2 Middle = new Vector2(BackgroundSize / 2f);
            g.Draw(BackgroundSheet, BackgroundCenter, new Rectangle(0, 0, BackgroundSize, BackgroundSize), Color.White, MathHelper.PiOver2 - Angle, Middle, 1f,
                SpriteEffects.FlipVertically, 0f);
            g.Draw(LogoSheet, LogoTarget, LogoSource, Color.White);
            g.Draw(LogoSheet, LogoEndTarget, LogoEndSource, Color.White);
            g.Draw(LogoSheet, CopyrightTarget, CopyrightSource, BrightSkyInterface.GetColor(FullAlpha, FullAlpha, FullAlpha, CopyrightAlpha));
        }
    }
}
