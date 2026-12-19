using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A split screen player's end of the race in that player's view, the original's Fatal_UI_EndMessage and Fatal_UI_LapTimes_Splitscreen as they
    /// open for their owner. Their widgets are placed in shares of the player's view and their text keeps its size. With two players the end
    /// message hides its band and its black: after MessageDelay seconds, Interp_5 fades in the player's place in Numbers_wide with its suffix, in
    /// Text_Glow_Gold, Silver or Bronze for the first three, or Forfeited or Eliminated! for a player who gave up or was knocked out.
    /// When Interp_5 ends, a finished race fades the place out with Interp_0, waits Interp_6, whose black stays hidden, and opens the lap times;
    /// a race given up or lost opens them at once, its message staying under them as the original leaves its scene open.
    /// The lap times show, over the race, the player's place with its suffix in the Rank panel and one line per completed lap, up to seven, Lap N
    /// at 0.4 of the regular font's cells with its time after it, then Total at 0.5 with the race time; Interp_1 fades them in between 1.042 and
    /// 2.020 seconds. Once the race is over, the owner's confirm opens the race standings, which the race does.
    /// </summary>
    public class RacingSplitScreenResults
    {
        private enum Steps { Message, Leave, Wait, LapTimes }

        /// <summary>
        /// The end message's Delay before Interp_5.
        /// </summary>
        private const float MessageDelay = 1.2f;
        /// <summary>
        /// Interp_5's Unhide_fade event, which shows the place or the message.
        /// </summary>
        private const float UnhideTime = 0.3f;
        private const float MessageInterpLength = 3.49133f;
        private const float LeaveInterpLength = 0.77447f;
        private const float WaitInterpLength = 0.51953f;
        private const float MessageTextScale = 0.6f;
        private const float MessageColour = 0.9658f;
        private const string ForfeitedText = "Forfeited";
        private const string EliminatedText = "Eliminated!";
        private const string TotalText = "Total";
        private const float LapTextScale = 0.4f;
        private const float TotalTextScale = 0.5f;
        private const int MaxLapCount = 7;
        private const float LapLabelLeft = 0.41897f;
        private const float LapTimeLeft = 0.68772f;
        private const float TotalLabelLeft = 0.43772f;
        private const float TotalTimeLeft = 0.61897f;
        private const float TotalTop = 0.80483f;

        /// <summary>
        /// The end message's RaceRank, NumberSuffix and message, and the lap times' RaceRank and NumberSuffix: their centres in shares of the view.
        /// </summary>
        private static readonly Vector2 MessageRankCentre = new Vector2((0.43836f + 0.51672f) / 2f, (0.41151f + 0.5479f) / 2f);
        private static readonly Vector2 MessageSuffixCentre = new Vector2((0.51047f + 0.5593f) / 2f, (0.44099f + 0.4887f) / 2f);
        private static readonly Vector2 MessageCentre = new Vector2((0.00196f + 0.99803f) / 2f, (0.46867f + 0.53133f) / 2f);
        private static readonly Vector2 LapTimesRankCentre = new Vector2((0.18211f + 0.26047f) / 2f, (0.28786f + 0.4288f) / 2f);
        private static readonly Vector2 LapTimesSuffixCentre = new Vector2((0.25422f + 0.30305f) / 2f, (0.34076f + 0.39888f) / 2f);
        /// <summary>
        /// The tops of the lap lines' labels in shares of the view.
        /// </summary>
        private static readonly float[] ArrayLapTop = new float[] { 0.19789f, 0.27567f, 0.36456f, 0.44233f, 0.52011f, 0.59789f, 0.67566f };

        private readonly RaceProgress PlayerProgress;
        private readonly RacingMenuCurve MessageTitleAlphaCurve;
        private readonly RacingMenuCurve MessageTitleOpacityCurve;
        private readonly RacingMenuCurve LeaveTitleAlphaCurve;
        private readonly RacingMenuCurve LeaveTitleOpacityCurve;
        private readonly RacingMenuCurve TimesOpacityCurve;
        private Steps Step;
        private float StepTime;

        public RacingSplitScreenResults(RaceProgress PlayerProgress)
        {
            this.PlayerProgress = PlayerProgress;
            MessageTitleAlphaCurve = new RacingMenuCurve().AddKey(0.48589f, 0f).AddConstantKey(0.67678f, 1f, 0.5f);
            MessageTitleOpacityCurve = new RacingMenuCurve().AddKey(0.48806f, -0.00399f).AddConstantKey(0.68161f, 1f, 0.502f);
            LeaveTitleAlphaCurve = new RacingMenuCurve().AddKey(-0.00161f, 1f).AddKey(0.51899f, 0f);
            LeaveTitleOpacityCurve = new RacingMenuCurve().AddKey(0.0154f, 1f).AddKey(0.51865f, 0f);
            TimesOpacityCurve = new RacingMenuCurve().AddKey(1.04199f, 0f).AddKey(2.01972f, 1f);
            Step = Steps.Message;
            StepTime = -MessageDelay;
        }

        public void Update(float DeltaTime)
        {
            StepTime += DeltaTime;
            switch (Step)
            {
                case Steps.Message:
                    if (StepTime >= MessageInterpLength)
                    {
                        if (HasFinishedRace())
                        {
                            Step = Steps.Leave;
                        }
                        else
                        {
                            Step = Steps.LapTimes;
                        }

                        StepTime = 0f;
                    }
                    break;

                case Steps.Leave:
                    if (StepTime >= LeaveInterpLength)
                    {
                        Step = Steps.Wait;
                        StepTime = 0f;
                    }
                    break;

                case Steps.Wait:
                    if (StepTime >= WaitInterpLength)
                    {
                        Step = Steps.LapTimes;
                        StepTime = 0f;
                    }
                    break;
            }
        }

        public bool IsShowingLapTimes()
        {
            return Step == Steps.LapTimes;
        }

        /// <summary>
        /// The player crossed the finish line, neither giving up the race nor knocked out of it.
        /// </summary>
        private bool HasFinishedRace()
        {
            return !PlayerProgress.IsKnockedOut && !PlayerProgress.HasForfeited;
        }

        /// <summary>
        /// Draws in a sprite batch of its own over the view's part of the screen: call it between batches.
        /// </summary>
        public void Draw(CustomSpriteBatch g, RacingMenuArt Art, float MaterialTime, Rectangle ViewBounds)
        {
            Art.Begin(g, MaterialTime);
            float TitleAlpha = 0f;
            if (Step == Steps.Message && StepTime >= UnhideTime)
            {
                TitleAlpha = MessageTitleAlphaCurve.GetValue(StepTime) * MessageTitleOpacityCurve.GetValue(StepTime);
            }
            else if (Step == Steps.Leave)
            {
                TitleAlpha = LeaveTitleAlphaCurve.GetValue(StepTime) * LeaveTitleOpacityCurve.GetValue(StepTime);
            }
            else if (Step == Steps.LapTimes && !HasFinishedRace())
            {
                TitleAlpha = 1f;
            }

            TitleAlpha = MathHelper.Clamp(TitleAlpha, 0f, 1f);
            if (TitleAlpha > 0f)
            {
                DrawTitle(g, Art, ViewBounds, TitleAlpha);
            }

            if (Step == Steps.LapTimes)
            {
                DrawLapTimes(g, Art, ViewBounds, MathHelper.Clamp(TimesOpacityCurve.GetValue(StepTime), 0f, 1f));
            }

            g.End();
        }

        private static Vector2 GetViewPosition(Rectangle ViewBounds, Vector2 ViewShare)
        {
            return new Vector2(ViewBounds.X + ViewShare.X * ViewBounds.Width, ViewBounds.Y + ViewShare.Y * ViewBounds.Height);
        }

        /// <summary>
        /// The player's place with its suffix, or the message of a race given up or lost.
        /// </summary>
        private void DrawTitle(CustomSpriteBatch g, RacingMenuArt Art, Rectangle ViewBounds, float TitleAlpha)
        {
            if (HasFinishedRace())
            {
                Vector2 RankCentre = GetViewPosition(ViewBounds, MessageRankCentre);
                Vector2 SuffixCentre = GetViewPosition(ViewBounds, MessageSuffixCentre);
                RacingRankBadge.DrawRankAt(g, Art, RankCentre, SuffixCentre, PlayerProgress.Rank, TitleAlpha);
                return;
            }

            string MessageText = EliminatedText;
            if (PlayerProgress.HasForfeited)
            {
                MessageText = ForfeitedText;
            }

            Art.UseText(RacingMenuTextMaterial.Plain);
            float MessageTextHeight = MessageTextScale * RaceHudLayout.GetCellHeight(Art.RegularFont);
            Color MessageTextColor = new Color(MessageColour, MessageColour, MessageColour) * TitleAlpha;
            RaceHudLayout.DrawCenteredText(g, Art.RegularFont, MessageText, GetViewPosition(ViewBounds, MessageCentre), MessageTextHeight, MessageTextColor);
        }

        private void DrawLapTimes(CustomSpriteBatch g, RacingMenuArt Art, Rectangle ViewBounds, float Opacity)
        {
            if (Opacity <= 0f)
            {
                return;
            }

            Vector2 RankCentre = GetViewPosition(ViewBounds, LapTimesRankCentre);
            Vector2 SuffixCentre = GetViewPosition(ViewBounds, LapTimesSuffixCentre);
            RacingRankBadge.DrawRankAt(g, Art, RankCentre, SuffixCentre, PlayerProgress.Rank, Opacity);

            SpriteFont Font = Art.RegularFont;
            float LapTextHeight = LapTextScale * RaceHudLayout.GetCellHeight(Font);
            int LapCount = Math.Min(PlayerProgress.ListLapTime.Count, MaxLapCount);
            Art.UseText(RacingMenuTextMaterial.Plain);
            for (int L = 0; L < LapCount; ++L)
            {
                string LapTimeText = RacingLapResultsScreen.FormatTime(PlayerProgress.ListLapTime[L]);
                RaceHudLayout.DrawTopLeftText(g, Font, "Lap " + (L + 1), GetViewPosition(ViewBounds, new Vector2(LapLabelLeft, ArrayLapTop[L])), LapTextHeight, Color.White * Opacity);
                RaceHudLayout.DrawTopLeftText(g, Font, LapTimeText, GetViewPosition(ViewBounds, new Vector2(LapTimeLeft, ArrayLapTop[L])), LapTextHeight, Color.White * Opacity);
            }

            float TotalTextHeight = TotalTextScale * RaceHudLayout.GetCellHeight(Font);
            string TotalTimeText = RacingLapResultsScreen.FormatTime(PlayerProgress.TotalRaceTime);
            RaceHudLayout.DrawTopLeftText(g, Font, TotalText, GetViewPosition(ViewBounds, new Vector2(TotalLabelLeft, TotalTop)), TotalTextHeight, Color.White * Opacity);
            RaceHudLayout.DrawTopLeftText(g, Font, TotalTimeText, GetViewPosition(ViewBounds, new Vector2(TotalTimeLeft, TotalTop)), TotalTextHeight, Color.White * Opacity);
        }
    }
}
