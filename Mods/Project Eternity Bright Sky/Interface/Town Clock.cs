using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// EdDrawClock: the towns' round clock at the top right, its face and the hand that makes one turn a day.
    /// </summary>
    public static class TownClock
    {
        public const string PictureName = "dayclock";
        private const int FaceX = 520;
        private const int FaceY = 14;
        private const int FaceWidth = 88;
        private const int FaceHeight = 80;
        private const int HandX = 564;
        private const int HandY = 54;
        private const int HandWidth = 22;
        private const int HandHeight = 40;
        private const int HandPivotX = 12;
        private const int HandPivotY = 40;
        private const float ClockLoop = 12f;

        /// <summary>
        /// Where the hand points, turned clockwise from the top: 60 degrees when the clock starts, at 10:00.
        /// </summary>
        public static float GetHandAngle(float Clock)
        {
            return MathHelper.Pi / 3f + MathHelper.TwoPi * Clock / ClockLoop;
        }

        public static void Draw(CustomSpriteBatch g, BrightSkyInterface Interface, Texture2D Sheet, float Clock)
        {
            if (Sheet == null)
            {
                return;
            }

            Color SheetColor = BrightSkyInterface.GetAlpha(BrightSkyInterface.FullIntensity);
            Interface.DrawSprite(g, Sheet, FaceX, FaceY, 0, 0, FaceWidth, FaceHeight, SheetColor);

            // set2DSpriteRot turns its corners the other way round, which also mirrors the hand.
            Rectangle HandSource = new Rectangle(FaceWidth, 0, HandWidth, HandHeight);
            Vector2 Pivot = new Vector2(HandWidth - HandPivotX, HandPivotY);
            g.Draw(Sheet, new Vector2(HandX, HandY), HandSource, SheetColor, GetHandAngle(Clock), Pivot, 1f, SpriteEffects.FlipHorizontally, 0f);
        }
    }
}
