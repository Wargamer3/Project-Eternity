using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The series standings after an event, the original's Fatal_UI_CupStandings, in the menu frame: SERIES STANDINGS as the heading, the column
    /// headings Position/Name, Total Points and Total Combat Points in Text_Faded_Half at 0.4 of the regular font's cells, then one line per pilot
    /// by series rank at 0.5: the rank as FormatRank writes it, the name, the series points aligned right in their 60 pixels, the event's points
    /// as FormatCupEventPoints writes them, and the series combat points. Each line is 46 pixels under the last and 7 pixels further right, as the
    /// lines dock on each other. The first player's line is in Text_Glow_Blue, the second player's in Text_Glow_Red, and the
    /// most combat points in Text_Glow_Gold.
    /// Each line's series points count up from the points before the event, one point every 0.125 seconds, all lines at once.
    /// Confirm before the counts end ends them; after, the series' last event opens the series results, and any other event the next event pop-up.
    /// </summary>
    public sealed class RacingCareerStandingsScreen : GameScreen
    {
        private const string HeadingText = "SERIES STANDINGS";
        private const float HeadingTextScale = 0.75f;
        private const float ColumnHeadingTextScale = 0.4f;
        private const float LineTextScale = 0.5f;
        private const float ColumnHeadingTop = 0.21667f * 720f;
        private const float RankHeadingLeft = 0.13203f * 1280f;
        private const float PointsHeadingLeft = 0.49507f * 1280f;
        private const float CombatPointsHeadingLeft = 0.69065f * 1280f;
        private const float FirstLineLeft = 0.1f * 1280f;
        private const float FirstLineTop = 0.27778f * 720f;
        private const float LineHeight = 46f;
        private const float LineOffset = 7f;
        private const float RankWidth = 46f;
        private const float NamePadding = 10f;
        private const float FirstPointsLeft = 0.49401f * 1280f;
        private const float PointsWidth = 60f;
        private const float FirstCombatPointsLeft = 0.77188f * 1280f;
        private const float CountStepTime = 0.125f;
        private const int MaxLineCount = 8;

        private readonly RacingMenuSounds Sounds;
        private readonly RacingCareerSeriesRun SeriesRun;
        private readonly RacingMenuArt Art;
        private RacingMenuFrame Frame;
        private RacingMenuButtonBar ButtonBar;
        private float CountTime;
        private bool IsChoiceOpen;

        public RacingCareerStandingsScreen(RacingMenuSounds Sounds, RacingMenuArt Art, RacingCareerSeriesRun SeriesRun)
            : base()
        {
            RequireDrawFocus = false;
            RequireFocus = true;
            this.Sounds = Sounds;
            this.Art = Art;
            this.SeriesRun = SeriesRun;
            CountTime = 0f;
            IsChoiceOpen = false;
        }

        public override void Load()
        {
            Frame = new RacingMenuFrame(Art);

            List<RacingMenuButtonHint> ListButtonHint = new List<RacingMenuButtonHint>();
            ListButtonHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonACoordinates, "Continue"));
            ButtonBar = new RacingMenuButtonBar(ListButtonHint);
        }

        public override void Update(GameTime gameTime)
        {
            float DeltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
            Frame.Update(gameTime);
            Sounds.Update(DeltaTime);
            if (IsChoiceOpen)
            {
                return;
            }

            CountTime += DeltaTime;
            if (!InputHelper.InputConfirmPressed())
            {
                return;
            }

            InputHelper.ResetState();
            if (CountTime < GetCountLength())
            {
                CountTime = GetCountLength();
                return;
            }

            Sounds.PlaySceneOpened();
            if (SeriesRun.IsSeriesOver)
            {
                RemoveScreen(this);
                OpenSeriesResult();
            }
            else
            {
                PushScreen(new RacingCareerNextEventPopupScreen(Sounds, Art, SeriesRun, this));
                IsChoiceOpen = true;
            }
        }

        /// <summary>
        /// The podium's loading screen, 16_SeriesResult, or 16_SeriesResult_2p for a split screen series.
        /// </summary>
        private void OpenSeriesResult()
        {
            if (SeriesRun.IsSplitScreen())
            {
                PushScreen(new RacingCareerSplitScreenSeriesResultScreen(Sounds, Art, SeriesRun));
            }
            else
            {
                PushScreen(new RacingCareerSeriesResultScreen(Sounds, Art, SeriesRun));
            }
        }

        /// <summary>
        /// The time the longest count takes, one step per point of the event.
        /// </summary>
        private float GetCountLength()
        {
            int MostEventPoints = 0;
            foreach (RacingCareerSeriesPilot RankedPilot in SeriesRun.ListPilot)
            {
                MostEventPoints = Math.Max(MostEventPoints, RankedPilot.EventPoints);
            }

            return MostEventPoints * CountStepTime;
        }

        public override void Draw(CustomSpriteBatch g)
        {
            g.End();
            Frame.Draw(g);

            Art.UseText(RacingMenuTextMaterial.Plain);
            Rectangle HeadingRegion = RacingMenuFrame.HeadingRegion;
            float HeadingHeight = HeadingTextScale * RaceHudLayout.GetCellHeight(Art.TitleFont);
            RaceHudLayout.DrawTopLeftText(g, Art.TitleFont, HeadingText, new Vector2(HeadingRegion.Left, HeadingRegion.Top), HeadingHeight, Color.White);

            float ColumnHeadingHeight = ColumnHeadingTextScale * RaceHudLayout.GetCellHeight(Art.RegularFont);
            Art.UseText(RacingMenuTextMaterial.FadedHalf);
            RaceHudLayout.DrawTopLeftText(g, Art.RegularFont, "Position/Name", new Vector2(RankHeadingLeft, ColumnHeadingTop), ColumnHeadingHeight, Color.White);
            RaceHudLayout.DrawTopLeftText(g, Art.RegularFont, "Total Points", new Vector2(PointsHeadingLeft, ColumnHeadingTop), ColumnHeadingHeight, Color.White);
            RaceHudLayout.DrawTopLeftText(g, Art.RegularFont, "Total Combat Points", new Vector2(CombatPointsHeadingLeft, ColumnHeadingTop), ColumnHeadingHeight, Color.White);

            int LineCount = Math.Min(SeriesRun.ListPilot.Count, MaxLineCount);
            for (int P = 0; P < LineCount; ++P)
            {
                DrawLine(g, P, SeriesRun.ListPilot[P]);
            }

            ButtonBar.Draw(g, Art, 1f);
            g.End();
            g.Begin(SpriteSortMode.Deferred, null);
        }

        private void DrawLine(CustomSpriteBatch g, int LineIndex, RacingCareerSeriesPilot RankedPilot)
        {
            SpriteFont Font = Art.RegularFont;
            float TextHeight = LineTextScale * RaceHudLayout.GetCellHeight(Font);
            float LineLeft = FirstLineLeft + LineIndex * LineOffset;
            float LineTop = FirstLineTop + LineIndex * LineHeight;
            float PointsLeft = FirstPointsLeft + LineIndex * LineOffset;
            float CombatPointsLeft = FirstCombatPointsLeft + LineIndex * LineOffset;

            RacingMenuTextMaterial LineMaterial = RacingMenuTextMaterial.Plain;
            if (!RankedPilot.IsBot)
            {
                LineMaterial = RacingLocalPlayerHighlight.GetMaterial(SeriesRun.GetLocalPlayerIndex(RankedPilot));
            }

            int CountedSteps = (int)(CountTime / CountStepTime);
            int ShownPoints = Math.Min(RankedPilot.GetPreviousSeriesPoints() + CountedSteps, RankedPilot.SeriesPoints);
            string PointsText = ShownPoints.ToString();
            float PointsWidthShown = RaceHudLayout.GetReferenceTextWidth(Font, PointsText, TextHeight);

            Art.UseText(LineMaterial);
            RaceHudLayout.DrawTopLeftText(g, Font, (LineIndex + 1) + ".", new Vector2(LineLeft, LineTop), TextHeight, Color.White);
            RaceHudLayout.DrawTopLeftText(g, Font, RankedPilot.Name, new Vector2(LineLeft + RankWidth + NamePadding, LineTop), TextHeight, Color.White);
            RaceHudLayout.DrawTopLeftText(g, Font, PointsText, new Vector2(PointsLeft + PointsWidth - PointsWidthShown, LineTop), TextHeight, Color.White);
            RaceHudLayout.DrawTopLeftText(g, Font, "(+" + RankedPilot.EventPoints + ")", new Vector2(PointsLeft + PointsWidth, LineTop), TextHeight, Color.White);

            if (SeriesRun.HasMostCombatPoints(RankedPilot))
            {
                Art.UseText(RacingMenuTextMaterial.GlowGold);
            }

            RaceHudLayout.DrawTopLeftText(g, Font, RankedPilot.SeriesCombatPoints.ToString(), new Vector2(CombatPointsLeft, LineTop), TextHeight, Color.White);
        }
    }
}
