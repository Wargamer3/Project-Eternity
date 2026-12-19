using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The start countdown of the native race HUD scene. When the countdown starts, the scene plays its countdown sequence on the countdown label at half speed.
    /// The sequence's events set the label to 3, 2, 1 and then START a step apart; START also starts the race. In each step the label shows fully,
    /// then fades out with a smooth curve and stays hidden until the next step. The sequence hides the label when it ends.
    /// Times are in the sequence's own seconds, as the scene stores them. The label is white; START uses the red glow material.
    /// </summary>
    public class StartCountdownHud
    {
        private const float SequencePlayRate = 0.5f;
        private const float FirstStepTime = 0.2528732f;
        private const float StepInterval = 0.5f;
        private const int StepCount = 4;
        private const float FirstFadeTime = 0.2551927f;
        private const float FadeLength = 0.4f;
        private const float SequenceLength = 2.2824125f;
        private const float LabelTextHeight = 40f;
        /// <summary>
        /// The height of the label's center in the original's scene, which a split view places at the same share of its height.
        /// </summary>
        public const float LabelCenterY = 360f;

        private static readonly Vector2 LabelCenter = new Vector2(640f, LabelCenterY);
        /// <summary>
        /// The Text_Glow_Red material's color.
        /// </summary>
        private static readonly Vector3 StartGlowColor = new Vector3(0.673f, 0.001f, 0.001f);

        private readonly RaceCountdown Countdown;

        public StartCountdownHud(RaceCountdown Countdown)
        {
            this.Countdown = Countdown;
        }

        /// <summary>
        /// How many of the sequence's steps have started CountdownTime seconds into the countdown, from 0 to StepCount; the last is START.
        /// </summary>
        public static int GetStartedStepCount(float CountdownTime)
        {
            float SequenceTime = CountdownTime * SequencePlayRate;
            int StartedStepCount = 0;
            while (StartedStepCount < StepCount && SequenceTime >= FirstStepTime + StartedStepCount * StepInterval)
            {
                ++StartedStepCount;
            }

            return StartedStepCount;
        }

        public static bool IsStartStep(int StepIndex)
        {
            return StepIndex == StepCount - 1;
        }

        public void Draw(CustomSpriteBatch g, RaceHudArt HudArt)
        {
            float SequenceTime = Countdown.CountdownTime * SequencePlayRate;
            if (SequenceTime < FirstStepTime || SequenceTime >= SequenceLength)
            {
                return;
            }

            int StepIndex = 0;
            while (StepIndex < StepCount - 1 && SequenceTime >= FirstStepTime + (StepIndex + 1) * StepInterval)
            {
                ++StepIndex;
            }

            float LabelOpacity = GetLabelOpacity(SequenceTime - (FirstFadeTime + StepIndex * StepInterval));
            if (LabelOpacity <= 0f)
            {
                return;
            }

            string StepText = GetStepText(StepIndex);
            if (StepIndex == StepCount - 1)
            {
                HudArt.UseTextGlow(StartGlowColor);
            }
            else
            {
                HudArt.UsePlain();
            }

            RaceHudLayout.DrawCenteredText(g, HudArt.RegularFont, StepText, LabelCenter, LabelTextHeight, Color.White * LabelOpacity);
            HudArt.UsePlain();
        }

        /// <summary>
        /// The sequence's opacity curve in a step: full until the fade starts, then down to nothing over FadeLength with flat ends.
        /// </summary>
        private static float GetLabelOpacity(float TimeSinceFadeStart)
        {
            if (TimeSinceFadeStart <= 0f)
            {
                return 1f;
            }

            if (TimeSinceFadeStart >= FadeLength)
            {
                return 0f;
            }

            float FadeRatio = TimeSinceFadeStart / FadeLength;
            return 1f - FadeRatio * FadeRatio * (3f - 2f * FadeRatio);
        }

        private static string GetStepText(int StepIndex)
        {
            switch (StepIndex)
            {
                case 0:
                    return "3";

                case 1:
                    return "2";

                case 2:
                    return "1";

                default:
                    return "START";
            }
        }
    }
}
