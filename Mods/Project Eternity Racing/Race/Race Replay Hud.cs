using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// What a replay shows over the race: the pilot of the ship it follows, its clock against the replay's length and speed with a bar of the time, the
    /// camera, the buttons that change them, and on request the standings of every pilot, which the player picks a pilot from.
    /// </summary>
    public static class RaceReplayHud
    {
        private const float TextScale = 0.34f;
        private const float HintTextScale = 0.3f;
        private const float StandingsTextScale = 0.3f;
        private const float StatusCentreTop = 0.05f;
        private const float HintFirstCentreTop = 0.92f;
        private const float HintSecondCentreTop = 0.96f;
        private const float BarLeft = 320f;
        private const float BarRight = 960f;
        private const float BarTop = 64f;
        private const float BarHeight = 6f;
        private const float StandingsLeft = 40f;
        private const float StandingsTop = 110f;
        private const float StandingsWidth = 430f;
        private const string HintText = "Left / Right: Seek     Up / Down: Speed     Confirm: Pause     Back: Leave";
        private const string StandingsHintText = "Up / Down: Choose Pilot     Confirm: Watch     Y / Back: Close";
        private const string FreeCameraHintText = "Free Camera: Stick / I K J L Move     T G F H Look     U O Down Up     Shift Fast";

        public static void Draw(CustomSpriteBatch g, RacingMenuArt Art, float MaterialTime, RaceReplayRun ReplayRun)
        {
            float CellHeight = RaceHudLayout.GetCellHeight(Art.RegularFont);
            float RowHeight = StandingsTextScale * CellHeight * 1.5f;

            g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
            DrawBars(g, ReplayRun, RowHeight);
            g.End();

            string StatusText = ReplayRun.GetWatchedPilotName() + "     " + RacingLapResultsScreen.FormatTime(ReplayRun.Time) + " / " +
                RacingLapResultsScreen.FormatTime(ReplayRun.Recording.Duration) + "     x" + ReplayRun.GetSpeed() + "     " + GetCameraName(ReplayRun.CameraMode);
            if (ReplayRun.IsEnded())
            {
                StatusText += "     End";
            }
            else if (ReplayRun.IsPaused)
            {
                StatusText += "     Paused";
            }

            Art.Begin(g, MaterialTime);
            Art.UseText(RacingMenuTextMaterial.Plain);
            DrawLine(g, Art, StatusText, StatusCentreTop, TextScale);
            if (ReplayRun.IsStandingsOpen)
            {
                DrawLine(g, Art, StandingsHintText, HintFirstCentreTop, HintTextScale);
                DrawStandings(g, Art, ReplayRun, StandingsTextScale * CellHeight, RowHeight);
            }
            else
            {
                DrawLine(g, Art, HintText, HintFirstCentreTop, HintTextScale);
                if (ReplayRun.CameraMode == RaceReplayRun.CameraModes.Free)
                {
                    DrawLine(g, Art, FreeCameraHintText, HintSecondCentreTop, HintTextScale);
                }
                else
                {
                    DrawLine(g, Art, "Change Ship: L / R     Camera: X     Standings: Y", HintSecondCentreTop, HintTextScale);
                }
            }

            g.End();
        }

        private static string GetCameraName(RaceReplayRun.CameraModes CameraMode)
        {
            switch (CameraMode)
            {
                case RaceReplayRun.CameraModes.FarChase:
                    return "Far Chase";

                case RaceReplayRun.CameraModes.Free:
                    return "Free";

                case RaceReplayRun.CameraModes.Track:
                    return "Track";

                default:
                    return "Chase";
            }
        }

        /// <summary>
        /// The bar of the replay's time, and behind the standings, a box with the chosen pilot's row lit.
        /// </summary>
        private static void DrawBars(CustomSpriteBatch g, RaceReplayRun ReplayRun, float RowHeight)
        {
            FillReferenceRectangle(g, BarLeft, BarTop, BarRight - BarLeft, BarHeight, Color.Black * 0.6f);
            float Share = 0f;
            if (ReplayRun.Recording.Duration > 0f)
            {
                Share = MathHelper.Clamp(ReplayRun.Time / ReplayRun.Recording.Duration, 0f, 1f);
            }

            FillReferenceRectangle(g, BarLeft, BarTop, (BarRight - BarLeft) * Share, BarHeight, Color.White * 0.9f);
            FillReferenceRectangle(g, BarLeft + (BarRight - BarLeft) * Share - 3f, BarTop - 5f, 6f, BarHeight + 10f, Color.White);

            if (!ReplayRun.IsStandingsOpen)
            {
                return;
            }

            float PanelHeight = RowHeight * (ReplayRun.ListStanding.Count + 1);
            FillReferenceRectangle(g, StandingsLeft, StandingsTop, StandingsWidth, PanelHeight, Color.Black * 0.6f);
            FillReferenceRectangle(g, StandingsLeft, StandingsTop + RowHeight * (ReplayRun.StandingsSelectedIndex + 1), StandingsWidth, RowHeight, Color.White * 0.3f);
        }

        private static void FillReferenceRectangle(CustomSpriteBatch g, float Left, float Top, float Width, float Height, Color FillColor)
        {
            Vector2 TopLeft = RaceHudLayout.GetScreenPosition(new Vector2(Left, Top));
            Vector2 BottomRight = RaceHudLayout.GetScreenPosition(new Vector2(Left + Width, Top + Height));
            g.Draw(GameScreen.sprPixel, new Rectangle((int)TopLeft.X, (int)TopLeft.Y, (int)(BottomRight.X - TopLeft.X), (int)(BottomRight.Y - TopLeft.Y)), FillColor);
        }

        private static void DrawStandings(CustomSpriteBatch g, RacingMenuArt Art, RaceReplayRun ReplayRun, float TextHeight, float RowHeight)
        {
            float TextOffset = (RowHeight - TextHeight) / 2f;
            RaceHudLayout.DrawTopLeftText(g, Art.RegularFont, "Standings", new Vector2(StandingsLeft + 16f, StandingsTop + TextOffset), TextHeight, Color.White);
            for (int S = 0; S < ReplayRun.ListStanding.Count; ++S)
            {
                RaceReplayStanding ShownStanding = ReplayRun.ListStanding[S];
                Color RowColor = Color.White;
                if (ShownStanding.ShipIndex == ReplayRun.WatchedShipIndex)
                {
                    RowColor = Color.Gold;
                }

                float RowTop = StandingsTop + RowHeight * (S + 1) + TextOffset;
                string ResultText = "Lap " + System.Math.Min(ShownStanding.LapsCompleted + 1, ReplayRun.Recording.LapCount) + "/" + ReplayRun.Recording.LapCount;
                if (ShownStanding.IsFinished)
                {
                    ResultText = RacingLapResultsScreen.FormatTime(ShownStanding.FinishTime);
                }

                RaceHudLayout.DrawTopLeftText(g, Art.RegularFont, (S + 1).ToString(), new Vector2(StandingsLeft + 16f, RowTop), TextHeight, RowColor);
                RaceHudLayout.DrawTopLeftText(g, Art.RegularFont, ShownStanding.PilotName, new Vector2(StandingsLeft + 64f, RowTop), TextHeight, RowColor);
                RaceHudLayout.DrawRightAlignedText(g, Art.RegularFont, ResultText, new Vector2(StandingsLeft + StandingsWidth - 16f, RowTop + TextHeight / 2f), TextHeight, RowColor);
            }
        }

        private static void DrawLine(CustomSpriteBatch g, RacingMenuArt Art, string LineText, float CentreShare, float LineTextScale)
        {
            Vector2 TextCentre = new Vector2(RacingMenuArt.ReferenceWidth / 2f, CentreShare * RacingMenuArt.ReferenceHeight);
            float TextHeight = LineTextScale * RaceHudLayout.GetCellHeight(Art.RegularFont);
            RaceHudLayout.DrawCenteredText(g, Art.RegularFont, LineText, TextCentre, TextHeight, Color.White);
        }
    }
}
