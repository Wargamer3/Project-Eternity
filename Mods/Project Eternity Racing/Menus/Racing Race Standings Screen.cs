using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The race standings over the race, the original's Fatal_UI_RaceStandingsSingle: the race darkened by Background_Overlay_MAT under the menu frame
    /// without its metal background, RACE STANDINGS as the heading, the column headings Position/Name, Total Time and Combat Points in Text_Faded_Half
    /// at 0.4 of the regular font's cells, then one line per ship by rank at 0.5: the rank as FormatRank writes it, the pilot, the race time, Eliminated
    /// for a ship knocked out, or a vampire's conversions in the vampire column instead, and the combat points. Each line is 46 pixels under the last
    /// and 7 pixels further right, as the lines dock on each other. The first player's line is in Text_Glow_Blue, the second player's in
    /// Text_Glow_Red, and the most combat points in Text_Glow_Gold.
    /// The headings, the lines and the buttons fade in. Confirm leaves the standings to the race, for its series or its retry pop-up.
    /// </summary>
    public sealed class RacingRaceStandingsScreen : GameScreen
    {
        private const string HeadingText = "RACE STANDINGS";
        private const string KnockedOutText = "Eliminated";
        private const float HeadingTextScale = 0.75f;
        private const float ColumnHeadingTextScale = 0.4f;
        private const float LineTextScale = 0.5f;
        private const float ColumnHeadingTop = 0.21389f * RacingMenuArt.ReferenceHeight;
        private const float RankHeadingLeft = 0.12969f * RacingMenuArt.ReferenceWidth;
        private const float TimeHeadingLeft = 0.51875f * RacingMenuArt.ReferenceWidth;
        private const float CombatPointsHeadingLeft = 0.75391f * RacingMenuArt.ReferenceWidth;
        private const float FirstLineLeft = 0.1f * RacingMenuArt.ReferenceWidth;
        private const float FirstLineTop = 0.275f * RacingMenuArt.ReferenceHeight;
        private const float LineHeight = 46f;
        private const float LineOffset = 7f;
        private const float RankWidth = 34.5f;
        private const float NamePadding = 10f;
        private const float FirstTimeLeft = 0.52734f * RacingMenuArt.ReferenceWidth;
        private const float FirstVampirePointsLeft = 0.71563f * RacingMenuArt.ReferenceWidth;
        private const float FirstCombatPointsLeft = 0.7664f * RacingMenuArt.ReferenceWidth;
        private const int MaxLineCount = 8;

        private readonly RacingRaceResults Results;
        private readonly RacingMenuCurve FadeInCurve;
        private readonly RacingMenuArt Art;
        private RacingMenuFrame Frame;
        private RacingMenuButtonBar ButtonBar;
        private float MaterialTime;
        private int MostCombatPoints;

        public RacingRaceStandingsScreen(RacingRaceResults Results)
            : base()
        {
            RequireDrawFocus = true;
            RequireFocus = true;
            this.Results = Results;
            Art = Results.Race.MenuArt;
            FadeInCurve = new RacingMenuCurve().AddUserKey(0f, 0f, 4.92616f).AddKey(0.48636f, 1f);
            MaterialTime = 0f;
            MostCombatPoints = 0;
        }

        public override void Load()
        {
            Frame = new RacingMenuFrame(Art);

            List<RacingMenuButtonHint> ListButtonHint = new List<RacingMenuButtonHint>();
            ListButtonHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonACoordinates, "Continue"));
            ButtonBar = new RacingMenuButtonBar(ListButtonHint);

            foreach (RaceProgress RankedProgress in Results.Standings.ListRankedProgress)
            {
                MostCombatPoints = Math.Max(MostCombatPoints, RankedProgress.CombatPoints);
            }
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
            Results.Race.LeaveRaceStandings(Results);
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

            float Opacity = MathHelper.Clamp(FadeInCurve.GetValue(MaterialTime), 0f, 1f);
            Color FadedColor = Color.White * Opacity;
            float ColumnHeadingHeight = ColumnHeadingTextScale * RaceHudLayout.GetCellHeight(Art.RegularFont);
            Art.UseText(RacingMenuTextMaterial.FadedHalf);
            RaceHudLayout.DrawTopLeftText(g, Art.RegularFont, "Position/Name", new Vector2(RankHeadingLeft, ColumnHeadingTop), ColumnHeadingHeight, FadedColor);
            RaceHudLayout.DrawTopLeftText(g, Art.RegularFont, "Total Time", new Vector2(TimeHeadingLeft, ColumnHeadingTop), ColumnHeadingHeight, FadedColor);
            RaceHudLayout.DrawTopLeftText(g, Art.RegularFont, "Combat Points", new Vector2(CombatPointsHeadingLeft, ColumnHeadingTop), ColumnHeadingHeight, FadedColor);

            int LineCount = Math.Min(Results.Standings.ListRankedProgress.Count, MaxLineCount);
            for (int R = 0; R < LineCount; ++R)
            {
                DrawLine(g, R, Results.Standings.ListRankedProgress[R], FadedColor);
            }

            ButtonBar.Draw(g, Art, Opacity);
            g.End();
            g.Begin(SpriteSortMode.Deferred, null);
        }

        private void DrawLine(CustomSpriteBatch g, int LineIndex, RaceProgress RankedProgress, Color FadedColor)
        {
            SpriteFont Font = Art.RegularFont;
            float TextHeight = LineTextScale * RaceHudLayout.GetCellHeight(Font);
            float LineShift = LineIndex * LineOffset;
            float LineLeft = FirstLineLeft + LineShift;
            float LineTop = FirstLineTop + LineIndex * LineHeight;

            RacingMenuTextMaterial LineMaterial = RacingMenuTextMaterial.Plain;
            if (!RankedProgress.IsBot)
            {
                LineMaterial = RacingLocalPlayerHighlight.GetMaterial(Results.GetLocalPlayerIndex(RankedProgress));
            }

            Art.UseText(LineMaterial);
            RaceHudLayout.DrawTopLeftText(g, Font, RankedProgress.Rank + ".", new Vector2(LineLeft, LineTop), TextHeight, FadedColor);
            RaceHudLayout.DrawTopLeftText(g, Font, RankedProgress.PilotName, new Vector2(LineLeft + RankWidth + NamePadding, LineTop), TextHeight, FadedColor);
            if (RankedProgress.IsKnockedOut)
            {
                RaceHudLayout.DrawTopLeftText(g, Font, KnockedOutText, new Vector2(FirstTimeLeft + LineShift, LineTop), TextHeight, FadedColor);
            }
            else if (RankedProgress.Ship.IsVampire)
            {
                RaceHudLayout.DrawTopLeftText(g, Font, RankedProgress.ConversionCount.ToString(), new Vector2(FirstVampirePointsLeft + LineShift, LineTop), TextHeight, FadedColor);
            }
            else
            {
                RaceHudLayout.DrawTopLeftText(g, Font, RacingLapResultsScreen.FormatTime(RankedProgress.TotalRaceTime), new Vector2(FirstTimeLeft + LineShift, LineTop), TextHeight, FadedColor);
            }

            if (MostCombatPoints > 0 && RankedProgress.CombatPoints == MostCombatPoints)
            {
                Art.UseText(RacingMenuTextMaterial.GlowGold);
            }

            RaceHudLayout.DrawTopLeftText(g, Font, RankedProgress.CombatPoints.ToString(), new Vector2(FirstCombatPointsLeft + LineShift, LineTop), TextHeight, FadedColor);
        }
    }
}
