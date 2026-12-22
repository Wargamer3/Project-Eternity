using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The sparks that trail behind the Fairy King's light and around the Atlamillia (CSeireiKing, game/title/seireiking.cpp): nineteen places the
    /// light has been, each with a star and a glint around it, and the glow at its head.
    /// </summary>
    public class OpeningFairyLight
    {
        private const int SparkCount = 19;
        private const float FullAlpha = 128f;
        private const float AlphaStep = 6.4f;
        private const float HeadSize = 5f;
        private const float HeadReach = 25f;
        private const float LongestReach = 0.9f;
        private const int GlintSize = 32;
        private const int GlintColumns = 2;
        private const int GlintCount = 4;
        private const string GlintPictureName = "eef05";

        private static readonly string[] ArrayStarPictureName = { "eef01", "eef02", "eef04" };
        private static readonly Rectangle StarSource = new Rectangle(0, 0, 64, 64);

        private readonly OpeningStage Stage;
        private readonly Texture2D[] ArrayStarSheet;
        private readonly Texture2D GlintSheet;
        private readonly Vector3[] ArrayPosition;
        private readonly int[] ArrayAge;
        private float HeadAlpha;

        public OpeningFairyLight(OpeningStage Stage)
        {
            this.Stage = Stage;
            ArrayStarSheet = new Texture2D[ArrayStarPictureName.Length];
            for (int S = 0; S < ArrayStarSheet.Length; ++S)
            {
                ArrayStarSheet[S] = Stage.GetSheet(OpeningContent.FairyPicturePrefix, ArrayStarPictureName[S]);
            }

            GlintSheet = Stage.GetSheet(OpeningContent.FairyPicturePrefix, GlintPictureName);
            ArrayPosition = new Vector3[SparkCount];
            ArrayAge = new int[SparkCount];
            for (int S = 0; S < SparkCount; ++S)
            {
                ArrayAge[S] = -S;
            }

            HeadAlpha = FullAlpha;
        }

        /// <summary>
        /// Each spark takes the place of the one before it.
        /// </summary>
        public void Step()
        {
            for (int S = SparkCount - 1; S > 0; --S)
            {
                ArrayPosition[S] = ArrayPosition[S - 1];
                ++ArrayAge[S - 1];
            }
        }

        /// <summary>
        /// The first spark goes where the light is, up to Spread units off.
        /// </summary>
        public void Place(Vector3 Origin, int Spread)
        {
            ArrayPosition[0] = Origin + GetJitter(Spread);
        }

        public void StepHead()
        {
            if (HeadAlpha > 0f)
            {
                HeadAlpha -= 1f;
            }
        }

        public void Draw(float Size, int Spread)
        {
            for (int S = 0; S < SparkCount; ++S)
            {
                if (ArrayAge[S] < 0)
                {
                    continue;
                }

                float Brightness = (FullAlpha - S * AlphaStep) / FullAlpha;
                DrawSprite(ArrayStarSheet[Stage.Randomizer.Next(ArrayStarSheet.Length)], StarSource, ArrayPosition[S], Size, Brightness);
                int Glint = Stage.Randomizer.Next(GlintCount);
                Rectangle GlintSource = new Rectangle(Glint % GlintColumns * GlintSize, Glint / GlintColumns * GlintSize, GlintSize, GlintSize);
                DrawSprite(GlintSheet, GlintSource, ArrayPosition[S] + GetJitter(Spread), Size, Brightness);
            }
        }

        /// <summary>
        /// The glow on what carries the light. It takes the depth of a point 25 units nearer the camera, so that its bearer never hides it: here it
        /// is drawn there, smaller by as much.
        /// </summary>
        public void DrawHead(Vector3 Head)
        {
            if (HeadAlpha <= 0f)
            {
                return;
            }

            Vector3 Way = Stage.Camera.Eye - Head;
            float Distance = Way.Length();
            if (Distance <= 0f)
            {
                return;
            }

            float Share = Math.Min(HeadReach / Distance, LongestReach);
            DrawSprite(ArrayStarSheet[0], StarSource, Head + Way * Share, HeadSize * (1f - Share), HeadAlpha / FullAlpha);
        }

        private void DrawSprite(Texture2D Sheet, Rectangle Source, Vector3 Position, float Size, float Brightness)
        {
            if (Sheet != null)
            {
                Stage.Billboard.Draw(Stage.Device, Stage.View, Stage.Projection, Position, Size, Sheet, Source, true, Brightness);
            }
        }

        private Vector3 GetJitter(int Spread)
        {
            return new Vector3(GetOneJitter(Spread), GetOneJitter(Spread), GetOneJitter(Spread));
        }

        /// <summary>
        /// Hundredths from -Spread to Spread.
        /// </summary>
        private float GetOneJitter(int Spread)
        {
            return (Spread * 100 - Stage.Randomizer.Next(Spread * 200)) / 100f;
        }
    }
}
