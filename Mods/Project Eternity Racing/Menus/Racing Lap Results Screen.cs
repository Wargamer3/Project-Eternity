using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The player's lap times over the race, the original's Fatal_UI_05aLapTimeResult2: the race darkened by Background_Overlay_MAT under the menu frame
    /// without its metal background, RACE RESULTS as the heading, the player's place with its suffix in the Rank panel, one line per completed lap,
    /// up to seven, Lap N at 0.4 of the regular font's cells with its time aligned right, then Total at 0.5 with the race time. Times are written
    /// minutes, then seconds and thousandths with their leading zeros, as the scene concatenates them. The screen opens from black, its Black fading
    /// out in half a second under the buttons, and confirm opens the race standings.
    /// </summary>
    public sealed class RacingLapResultsScreen : GameScreen
    {
        private const string HeadingText = "RACE RESULTS";
        private const string TotalText = "Total";
        private const float HeadingTextScale = 0.75f;
        private const float LapTextScale = 0.4f;
        private const float TotalTextScale = 0.5f;
        private const int MaxLapCount = 7;
        private const float LineLeft = 0.35625f * RacingMenuArt.ReferenceWidth;
        private const float LineWidth = (0.6375f - 0.35625f) * RacingMenuArt.ReferenceWidth;
        private const float FirstLapTop = 0.41111f * RacingMenuArt.ReferenceHeight;
        private const float LapLineHeight = 0.04444f * RacingMenuArt.ReferenceHeight;
        private const float LapHeight = (0.44444f - 0.41111f) * RacingMenuArt.ReferenceHeight;
        private const float TotalTop = 0.75556f * RacingMenuArt.ReferenceHeight;
        private const float TotalHeight = (0.8f - 0.75556f) * RacingMenuArt.ReferenceHeight;
        /// <summary>
        /// The labels' Label and Time, in shares of their line's width and height.
        /// </summary>
        private const float LabelLeftShare = 0.01041f;
        private const float LapLabelTopShare = -0.00007f;
        private const float TotalLabelTopShare = -0.0938f;
        private const float TimeLeftShare = 0.60764f;
        private const float TimeWidthShare = 0.40278f;
        /// <summary>
        /// The Rank panel, 168 pixels wide from its faces; its height is taken as the series result's 144 pixels, as its bottom is a share of the scene.
        /// RaceRank and NumberSuffix are placed in shares of their owners, NumberSuffix of RaceRank.
        /// </summary>
        private const float RankPanelLeft = 0.42813f * RacingMenuArt.ReferenceWidth;
        private const float RankPanelTop = 0.2f * RacingMenuArt.ReferenceHeight;
        private const float RankPanelWidth = (0.55938f - 0.42813f) * RacingMenuArt.ReferenceWidth;
        private const float RankPanelHeight = 144f;
        private const float RaceRankLeft = RankPanelLeft + 0.03036f * RankPanelWidth;
        private const float RaceRankTop = RankPanelTop + 0.10854f * RankPanelHeight;
        private const float RaceRankWidth = 0.59702f * RankPanelWidth;
        private const float RaceRankHeight = 0.71347f * RankPanelHeight;
        private const float SuffixLeft = RaceRankLeft + 0.92029f * RaceRankWidth;
        private const float SuffixTop = RaceRankTop + 0.2052f * RaceRankHeight;
        private const float SuffixWidth = 0.62309f * RaceRankWidth;
        private const float SuffixHeight = 0.35514f * RaceRankHeight;

        private readonly RacingRaceResults Results;
        private readonly RacingMenuCurve BlackOpacityCurve;
        private readonly RacingMenuArt Art;
        private RacingMenuFrame Frame;
        private RacingMenuButtonBar ButtonBar;
        private float MaterialTime;

        public RacingLapResultsScreen(RacingRaceResults Results)
            : base()
        {
            RequireDrawFocus = true;
            RequireFocus = true;
            this.Results = Results;
            Art = Results.Race.MenuArt;
            BlackOpacityCurve = new RacingMenuCurve().AddKey(0f, 1f).AddKey(0.49851f, 0f);
            MaterialTime = 0f;
        }

        public override void Load()
        {
            Frame = new RacingMenuFrame(Art);

            List<RacingMenuButtonHint> ListButtonHint = new List<RacingMenuButtonHint>();
            ListButtonHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonACoordinates, "Race Standings"));
            ButtonBar = new RacingMenuButtonBar(ListButtonHint);
        }

        public override void Update(GameTime gameTime)
        {
            float DeltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
            MaterialTime += DeltaTime;
            Frame.Update(gameTime);
            Results.Sounds.Update(DeltaTime);
            if (!InputHelper.InputConfirmPressed())
            {
                return;
            }

            InputHelper.ResetState();
            Results.Sounds.PlaySceneOpened();
            RemoveScreen(this);
            PushScreen(new RacingRaceStandingsScreen(Results));
        }

        public override void Draw(CustomSpriteBatch g)
        {
            g.End();
            Art.DrawBackgroundOverlay(g, MaterialTime, 1f);
            Frame.DrawOverScene(g);

            Art.UseText(RacingMenuTextMaterial.Plain);
            Rectangle HeadingRegion = RacingMenuFrame.HeadingRegion;
            float HeadingHeight = HeadingTextScale * RaceHudLayout.GetCellHeight(Art.TitleFont);
            RaceHudLayout.DrawTopLeftText(g, Art.TitleFont, HeadingText, new Vector2(HeadingRegion.Left, HeadingRegion.Top), HeadingHeight, Color.White);

            RaceProgress PlayerProgress = Results.PlayerProgress;
            int LapCount = Math.Min(PlayerProgress.ListLapTime.Count, MaxLapCount);
            for (int L = 0; L < LapCount; ++L)
            {
                float LapTop = FirstLapTop + L * LapLineHeight + LapLabelTopShare * LapHeight;
                DrawLine(g, "Lap " + (L + 1), FormatTime(PlayerProgress.ListLapTime[L]), LapTop, LapTextScale);
            }

            DrawLine(g, TotalText, FormatTime(PlayerProgress.TotalRaceTime), TotalTop + TotalLabelTopShare * TotalHeight, TotalTextScale);

            Vector2 RankCentre = new Vector2(RaceRankLeft + RaceRankWidth / 2f, RaceRankTop + RaceRankHeight / 2f);
            Vector2 SuffixCentre = new Vector2(SuffixLeft + SuffixWidth / 2f, SuffixTop + SuffixHeight / 2f);
            RacingRankBadge.DrawRankAt(g, Art, RankCentre, SuffixCentre, PlayerProgress.Rank, 1f);
            g.End();

            RacingMenuBlack.Draw(g, BlackOpacityCurve.GetValue(MaterialTime));
            Art.Begin(g, MaterialTime);
            ButtonBar.Draw(g, Art, 1f);
            g.End();
            g.Begin(SpriteSortMode.Deferred, null);
        }

        /// <summary>
        /// A line's label at its top left and its time aligned right in Time, both at the top of their labels.
        /// </summary>
        private void DrawLine(CustomSpriteBatch g, string LabelText, string TimeText, float LabelTop, float TextScale)
        {
            SpriteFont Font = Art.RegularFont;
            float TextHeight = TextScale * RaceHudLayout.GetCellHeight(Font);
            float TimeRight = LineLeft + (TimeLeftShare + TimeWidthShare) * LineWidth;
            float TimeWidth = RaceHudLayout.GetReferenceTextWidth(Font, TimeText, TextHeight);

            Art.UseText(RacingMenuTextMaterial.Plain);
            RaceHudLayout.DrawTopLeftText(g, Font, LabelText, new Vector2(LineLeft + LabelLeftShare * LineWidth, LabelTop), TextHeight, Color.White);
            RaceHudLayout.DrawTopLeftText(g, Font, TimeText, new Vector2(TimeRight - TimeWidth, LabelTop), TextHeight, Color.White);
        }

        /// <summary>
        /// Minutes, then the seconds on two digits after a colon and the thousandths on three after a point, as the scenes join the player's
        /// minutes, seconds and milliseconds with FISeqAct_LeadingZeros.
        /// </summary>
        public static string FormatTime(float Seconds)
        {
            int Milliseconds = (int)(Seconds * 1000f);
            return (Milliseconds / 60000) + ":" + (Milliseconds / 1000 % 60).ToString("00") + "." + (Milliseconds % 1000).ToString("000");
        }
    }
}
