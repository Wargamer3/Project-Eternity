using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The native clock widget for the watched player. The clock shows the race time while the ship races. For LapFlashTime seconds after each lap,
    /// it shows that lap's time with the gold glow instead. Below it, the lap being raced out of the race's laps, hidden once the ship has finished,
    /// and the last split time gap for as long as the split times show it, with the red glow when behind and the blue one when ahead.
    /// Each completed lap but the last also shows the laps left on the laps gradient in the middle of the screen, the final one as the final lap.
    /// </summary>
    public class RaceClockHud
    {
        /// <summary>
        /// The native clock widget's flash time, also how long a split shows.
        /// </summary>
        private const float LapFlashTime = 2f;
        /// <summary>
        /// About the length of the scene's laps to go animation.
        /// </summary>
        private const float LapsToGoTime = 2.28f;
        private const float ClockTextHeight = 32f;
        private const float LapsToGoTextHeight = 48f;
        private const string LapLabel = "Lap";
        private const string LapsToGoMessage = "{0} Laps to Go";
        private const string FinalLapMessage = "FINAL LAP!";
        /// <summary>
        /// The height of the laps to go label's center in the original's scene, which a split view places at the same share of its height.
        /// </summary>
        public const float LapsToGoCenterY = 227.5f;

        /// <summary>
        /// Places in the original's scene, in its pixels. The clock and the split time are right aligned.
        /// </summary>
        private static readonly Vector2 ClockRightCenter = new Vector2(1123.5f, 90.6f);
        private static readonly Vector2 LapsCenter = new Vector2(1070.1f, 115.2f);
        private static readonly Vector2 SplitTimeRightCenter = new Vector2(1124.1f, 143.4f);
        private static readonly Vector2 LapsToGoCenter = new Vector2(640f, LapsToGoCenterY);
        private static readonly Vector2 LapsToGoSize = new Vector2(490f, 74f);
        /// <summary>
        /// The colors of the Text_Glow_Gold, Text_Glow_Red and Text_Glow_Blue materials.
        /// </summary>
        private static readonly Vector3 GoldGlowColor = new Vector3(1.2f, 0.639f, 0.051f);
        private static readonly Vector3 RedGlowColor = new Vector3(0.673f, 0.001f, 0.001f);
        private static readonly Vector3 BlueGlowColor = new Vector3(0.2f, 0.4f, 1f);

        private readonly RaceStandings Standings;
        /// <summary>
        /// The progress whose laps were last counted, so that a change of watched ship does not flash a lap.
        /// </summary>
        private RaceProgress CountedProgress;
        private int CountedLapCount;
        private float LapFlashTimeLeft;
        private string LapTimeText;
        private float LapsToGoTimeLeft;
        private string LapsToGoText;

        public RaceClockHud(RaceStandings Standings)
        {
            this.Standings = Standings;

            CountedProgress = null;
            CountedLapCount = 0;
            LapFlashTimeLeft = 0f;
            LapTimeText = string.Empty;
            LapsToGoTimeLeft = 0f;
            LapsToGoText = string.Empty;
        }

        /// <summary>
        /// Call after the laps' update.
        /// </summary>
        public void Update(float DeltaTime, RaceProgress WatchedProgress)
        {
            LapFlashTimeLeft -= DeltaTime;
            LapsToGoTimeLeft -= DeltaTime;

            if (WatchedProgress != CountedProgress)
            {
                CountedProgress = WatchedProgress;
                CountedLapCount = WatchedProgress.ListLapTime.Count;
                LapFlashTimeLeft = 0f;
                LapsToGoTimeLeft = 0f;
                return;
            }

            if (WatchedProgress.ListLapTime.Count > CountedLapCount)
            {
                CountedLapCount = WatchedProgress.ListLapTime.Count;
                ShowCompletedLap(WatchedProgress);
            }
        }

        private void ShowCompletedLap(RaceProgress WatchedProgress)
        {
            LapTimeText = FormatLapTime(WatchedProgress.ListLapTime[WatchedProgress.ListLapTime.Count - 1]);
            LapFlashTimeLeft = LapFlashTime;

            int LapsLeft = Standings.NumberOfLaps - WatchedProgress.ListLapTime.Count;
            if (LapsLeft <= 0)
            {
                return;
            }

            if (LapsLeft == 1)
            {
                LapsToGoText = FinalLapMessage;
            }
            else
            {
                LapsToGoText = string.Format(LapsToGoMessage, LapsLeft);
            }

            LapsToGoTimeLeft = LapsToGoTime;
        }

        public void Draw(CustomSpriteBatch g, RaceHudArt HudArt, RaceProgress WatchedProgress)
        {
            if (WatchedProgress.IsBot || WatchedProgress.Ship.IsVampire)
            {
                return;
            }

            SpriteFont Font = HudArt.RegularFont;
            HudArt.UsePlain();
            if (LapFlashTimeLeft > 0f)
            {
                HudArt.UseTextGlow(GoldGlowColor);
                RaceHudLayout.DrawRightAlignedText(g, Font, LapTimeText, ClockRightCenter, ClockTextHeight, Color.White);
                HudArt.UsePlain();
            }
            else if (Standings.Countdown.IsRacing() && !WatchedProgress.IsFinished)
            {
                RaceHudLayout.DrawRightAlignedText(g, Font, FormatRaceTime(WatchedProgress.TotalRaceTime), ClockRightCenter, ClockTextHeight, Color.White);
            }

            int RacedLap = WatchedProgress.ListLapTime.Count + 1;
            if (RacedLap <= Standings.NumberOfLaps)
            {
                string LapsText = LapLabel + " " + RacedLap + "/" + Standings.NumberOfLaps;
                RaceHudLayout.DrawCenteredText(g, Font, LapsText, LapsCenter, ClockTextHeight, Color.White);
            }

            if (WatchedProgress.SplitTimeShowTimeLeft > 0f)
            {
                DrawSplitTime(g, HudArt, WatchedProgress.SplitTimeGap);
            }
        }

        /// <summary>
        /// The laps to go label is the race scene's, not the clock widget's: it is drawn apart, as a split view places it.
        /// </summary>
        public void DrawLapsToGo(CustomSpriteBatch g, RaceHudArt HudArt, RaceProgress WatchedProgress)
        {
            if (WatchedProgress.IsBot || WatchedProgress.Ship.IsVampire)
            {
                return;
            }

            if (LapsToGoTimeLeft > 0f)
            {
                HudArt.UsePlain();
                RaceHudArt.DrawCentered(g, HudArt.sprLapsGradient, LapsToGoCenter, LapsToGoSize, Color.White);
                RaceHudLayout.DrawCenteredText(g, HudArt.RegularFont, LapsToGoText, LapsToGoCenter, LapsToGoTextHeight, Color.White);
            }
        }

        private static void DrawSplitTime(CustomSpriteBatch g, RaceHudArt HudArt, float SplitTimeGap)
        {
            string Sign = "- ";
            Vector3 SplitTimeGlowColor = BlueGlowColor;
            if (SplitTimeGap > 0f)
            {
                Sign = "+ ";
                SplitTimeGlowColor = RedGlowColor;
            }

            int Hundredths = (int)(MathF.Abs(SplitTimeGap) * 100f);
            string SplitTimeText = Sign + (Hundredths / 100) + "." + (Hundredths % 100).ToString("00");
            HudArt.UseTextGlow(SplitTimeGlowColor);
            RaceHudLayout.DrawRightAlignedText(g, HudArt.RegularFont, SplitTimeText, SplitTimeRightCenter, ClockTextHeight, Color.White);
            HudArt.UsePlain();
        }

        /// <summary>
        /// Minutes, seconds and thousandths, as the native race clock.
        /// </summary>
        private static string FormatRaceTime(float Seconds)
        {
            int Milliseconds = (int)(Seconds * 1000f);

            return (Milliseconds / 60000) + ":" + (Milliseconds / 1000 % 60).ToString("00") + "." + (Milliseconds % 1000).ToString("000");
        }

        /// <summary>
        /// Minutes, seconds and thousandths, as the native lap time.
        /// </summary>
        private static string FormatLapTime(float Seconds)
        {
            int Milliseconds = (int)(Seconds * 1000f);

            return (Milliseconds / 60000) + "'" + (Milliseconds / 1000 % 60).ToString("00") + "\"" + (Milliseconds % 1000).ToString("000");
        }
    }
}
