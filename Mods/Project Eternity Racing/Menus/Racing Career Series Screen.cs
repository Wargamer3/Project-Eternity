using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A league's series menu, the original's 06_CupSelect_Standard, _Expert and _Master: the league's title as the heading, its series, a closed
    /// series disabled, and the current series' best results from the profile. Its Medal shows the gold, silver or bronze trophy of the best rank,
    /// or the silver one at a tenth of its alpha (Trophies.GreyedOut) when the series has no rank on the podium, in the rounded box (Box_Mat) of a
    /// square whose height is its width; the combat point icon sits in its lower right corner, lit when the player was the series' combat champion
    /// (CupCPComplete) and at a tenth of its alpha otherwise. Over the trophy the best rank is written with its suffix. Below, the most points, the
    /// most combat points and the rewards opened out of the series' prizes, labels and values faded (Text_Faded) until the series has a rank.
    /// As the scene becomes active, the heading and the list fade in from 0, and a series the last one opened is enabled. Confirm opens the series'
    /// details and cancel goes back to the leagues.
    /// The split screen series' menu, the original's 06_CupSelect_*_Multi, lists the league's split screen series, opened by the first player's
    /// results, and confirm starts a run of the series for both players with the first player's craft selection, as its list goes to 04_ShipSelect.
    /// </summary>
    public sealed class RacingCareerSeriesScreen : GameScreen
    {
        private const string MenuFolder = "Racing/Menus/";
        private const float HeadingTextScale = 0.75f;
        private const float MedalLeft = 0.71562f * 1280f;
        private const float MedalTop = 0.16545f * 720f;
        private const float MedalRight = 0.93437f * 1280f;
        private const float MedalSize = MedalRight - MedalLeft;
        private const float CombatIconLeftShare = 0.78571f;
        private const float CombatIconTopShare = 0.696f;
        private const float CombatIconSizeShare = 0.17857f;
        private const float FadedMaterialAlpha = 0.1f;
        private const float RankLeft = 0.76719f * 1280f;
        private const float RankTop = 0.27953f * 720f;
        private const float RankTextScale = 0.85f;
        private const float SuffixLeft = 0.83751f * 1280f;
        private const float SuffixTop = 0.30949f * 720f;
        private const float SuffixTextScale = 0.5f;
        private const float LabelLeft = 0.67061f * 1280f;
        private const float ValueRight = 0.9263f * 1280f;
        private const float PointsTop = 0.65867f * 720f;
        private const float CombatPointsTop = 0.70173f * 720f;
        private const float RewardsTop = 0.74895f * 720f;
        private const float LabelTextScale = 0.33f;

        /// <summary>
        /// Icon_CombatPoint, a Buttons_Mat instance on the HUD's button icons.
        /// </summary>
        private static readonly Vector4 CombatIconCoordinates = new Vector4(0.375f, 0.5f, 0.125f, 0.5f);

        private readonly RacingMenuSounds Sounds;
        private readonly RacingCareerCatalog Catalog;
        private readonly RacingCareerProgress Progress;
        private readonly RacingCareerLeague League;
        private readonly bool IsSplitScreen;
        /// <summary>
        /// Only with IsSplitScreen.
        /// </summary>
        private readonly PlayerIndex SecondPlayerPadIndex;
        private readonly List<string> ListSeriesKey;
        private readonly RacingMenuFadeIn SceneFadeIn;
        private readonly RacingMenuArt Art;
        private RacingMenuFrame Frame;
        private RacingMenuList MenuList;
        private RacingMenuButtonBar ButtonBar;
        private Texture2D sprGoldTrophy;
        private Texture2D sprSilverTrophy;
        private Texture2D sprBronzeTrophy;
        private bool IsChoiceOpen;

        public RacingCareerSeriesScreen(RacingMenuSounds Sounds, RacingMenuArt Art, RacingCareerCatalog Catalog, RacingCareerProgress Progress, RacingCareerLeague League)
            : this(Sounds, Art, Catalog, Progress, League, false, PlayerIndex.Two, League.ListSeriesKey)
        {
        }

        /// <summary>
        /// The split screen series' menu, the second player having joined with the given pad.
        /// </summary>
        public RacingCareerSeriesScreen(RacingMenuSounds Sounds, RacingMenuArt Art, RacingCareerCatalog Catalog, RacingCareerProgress Progress, RacingCareerLeague League, PlayerIndex SecondPlayerPadIndex)
            : this(Sounds, Art, Catalog, Progress, League, true, SecondPlayerPadIndex, League.ListSplitScreenSeriesKey)
        {
        }

        private RacingCareerSeriesScreen(RacingMenuSounds Sounds, RacingMenuArt Art, RacingCareerCatalog Catalog, RacingCareerProgress Progress, RacingCareerLeague League, bool IsSplitScreen,
            PlayerIndex SecondPlayerPadIndex, List<string> ListSeriesKey)
            : base()
        {
            RequireDrawFocus = true;
            RequireFocus = true;
            this.Sounds = Sounds;
            this.Art = Art;
            this.Catalog = Catalog;
            this.Progress = Progress;
            this.League = League;
            this.IsSplitScreen = IsSplitScreen;
            this.SecondPlayerPadIndex = SecondPlayerPadIndex;
            this.ListSeriesKey = ListSeriesKey;
            SceneFadeIn = new RacingMenuFadeIn(0f, 0.48636f, 4.92616f);
            IsChoiceOpen = false;
        }

        public override void Load()
        {
            Frame = new RacingMenuFrame(Art);
            sprGoldTrophy = Content.Load<Texture2D>(MenuFolder + "Gold Trophy");
            sprSilverTrophy = Content.Load<Texture2D>(MenuFolder + "Silver Trophy");
            sprBronzeTrophy = Content.Load<Texture2D>(MenuFolder + "Bronze Trophy");

            List<RacingMenuEntry> ListEntry = new List<RacingMenuEntry>();
            foreach (string SeriesKey in ListSeriesKey)
            {
                RacingCareerSeries ListedSeries = Catalog.DicSeriesByKey[SeriesKey];
                ListEntry.Add(new RacingMenuEntry(ListedSeries.Name, IsSeriesOpen(ListedSeries), null));
            }

            MenuList = new RacingMenuList(ListEntry, RacingMenuFrame.MenuRegion);

            List<RacingMenuButtonHint> ListButtonHint = new List<RacingMenuButtonHint>();
            ListButtonHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonACoordinates, "Select"));
            ListButtonHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonBCoordinates, "Back"));
            ButtonBar = new RacingMenuButtonBar(ListButtonHint);
        }

        public override void Update(GameTime gameTime)
        {
            float DeltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
            if (IsChoiceOpen)
            {
                IsChoiceOpen = false;
                EnableOpenSeries();
                SceneFadeIn.Restart();
            }

            Frame.Update(gameTime);
            SceneFadeIn.Update(DeltaTime);
            Sounds.Update(DeltaTime);

            int Direction = MenuList.UpdateSelection();
            if (Direction != 0)
            {
                Sounds.PlayListMove(Direction);
            }

            if (InputHelper.InputConfirmPressed())
            {
                InputHelper.ResetState();
                Sounds.PlaySceneOpened();
                OpenSeries();
                IsChoiceOpen = true;
            }
            else if (InputHelper.InputCancelPressed())
            {
                Sounds.PlaySceneClosed();
                RemoveScreen(this);
            }
        }

        private void EnableOpenSeries()
        {
            for (int S = 0; S < ListSeriesKey.Count; ++S)
            {
                MenuList.ListEntry[S].IsEnabled = IsSeriesOpen(Catalog.DicSeriesByKey[ListSeriesKey[S]]);
            }
        }

        private bool IsSeriesOpen(RacingCareerSeries ListedSeries)
        {
            if (IsSplitScreen)
            {
                return Progress.IsSplitScreenSeriesOpen(ListedSeries);
            }

            return Progress.IsSeriesOpen(ListedSeries);
        }

        private void OpenSeries()
        {
            if (!IsSplitScreen)
            {
                PushScreen(new RacingCareerSeriesDetailScreen(Sounds, Art, Catalog, Progress, League, GetSelectedSeries()));
                return;
            }

            List<RacingCareerSeriesPlayer> ListSplitScreenPlayer = RacingCareerSeriesPlayer.GetSplitScreenPlayers(SecondPlayerPadIndex);
            RacingCareerSeriesRun SeriesRun = new RacingCareerSeriesRun(Catalog, Progress, GetSelectedSeries(), League.Difficulty, ListSplitScreenPlayer);
            PushScreen(new RacingShipSelectScreen(Sounds, Art, SeriesRun));
        }

        private RacingCareerSeries GetSelectedSeries()
        {
            return Catalog.DicSeriesByKey[ListSeriesKey[MenuList.SelectedIndex]];
        }

        public override void Draw(CustomSpriteBatch g)
        {
            g.End();
            Frame.Draw(g);
            float Opacity = SceneFadeIn.GetOpacity();

            Art.UseText(RacingMenuTextMaterial.Plain);
            Rectangle HeadingRegion = RacingMenuFrame.HeadingRegion;
            float HeadingHeight = HeadingTextScale * RaceHudLayout.GetCellHeight(Art.TitleFont);
            RaceHudLayout.DrawTopLeftText(g, Art.TitleFont, League.Title, new Vector2(HeadingRegion.Left, HeadingRegion.Top), HeadingHeight, Color.White * Opacity);

            MenuList.Draw(g, Art, Opacity);

            RacingCareerSeries SelectedSeries = GetSelectedSeries();
            int BestRank = 0;
            int BestPoints = 0;
            int BestCombatPoints = 0;
            bool WasCombatChampion = false;
            if (Progress.HasSeriesRecord(SelectedSeries.Key))
            {
                RacingCareerSeriesRecord SeriesRecord = Progress.GetSeriesRecord(SelectedSeries.Key);
                BestRank = SeriesRecord.BestRank;
                BestPoints = SeriesRecord.BestPoints;
                BestCombatPoints = SeriesRecord.BestCombatPoints;
                WasCombatChampion = SeriesRecord.WasCombatChampion;
            }

            DrawMedal(g, BestRank, WasCombatChampion);
            DrawResults(g, SelectedSeries, BestRank, BestPoints, BestCombatPoints);

            ButtonBar.Draw(g, Art, 1f);
            g.End();
            g.Begin(SpriteSortMode.Deferred, null);
        }

        private void DrawMedal(CustomSpriteBatch g, int BestRank, bool WasCombatChampion)
        {
            Texture2D sprTrophy = sprSilverTrophy;
            float TrophyAlpha = FadedMaterialAlpha;
            if (BestRank == 1)
            {
                sprTrophy = sprGoldTrophy;
                TrophyAlpha = 1f;
            }
            else if (BestRank == 2)
            {
                TrophyAlpha = 1f;
            }
            else if (BestRank == 3)
            {
                sprTrophy = sprBronzeTrophy;
                TrophyAlpha = 1f;
            }

            Art.UsePictureBox();
            RacingMenuArt.DrawFaces(g, sprTrophy, new Rectangle(0, 0, sprTrophy.Width, sprTrophy.Height), MedalLeft, MedalTop, MedalRight, MedalTop + MedalSize, 0f, TrophyAlpha);

            float IconAlpha = FadedMaterialAlpha;
            if (WasCombatChampion)
            {
                IconAlpha = 1f;
            }

            float IconLeft = MedalLeft + CombatIconLeftShare * MedalSize;
            float IconTop = MedalTop + CombatIconTopShare * MedalSize;
            float IconSize = CombatIconSizeShare * MedalSize;
            Rectangle IconSource = RacingMenuArt.GetSourceRectangle(Art.sprButtonIcons, CombatIconCoordinates.X, CombatIconCoordinates.Y, CombatIconCoordinates.Z, CombatIconCoordinates.W);
            Art.UseButton(Vector3.Zero);
            RacingMenuArt.DrawFaces(g, Art.sprButtonIcons, IconSource, IconLeft, IconTop, IconLeft + IconSize, IconTop + IconSize, 0f, IconAlpha);

            if (BestRank == 0)
            {
                return;
            }

            float RankHeight = RankTextScale * RaceHudLayout.GetCellHeight(Art.NumbersFont);
            float SuffixHeight = SuffixTextScale * RaceHudLayout.GetCellHeight(Art.RegularFont);
            Art.UseText(RacingMenuTextMaterial.Plain);
            RaceHudLayout.DrawTopLeftText(g, Art.NumbersFont, BestRank.ToString(), new Vector2(RankLeft, RankTop), RankHeight, Color.White);
            RaceHudLayout.DrawTopLeftText(g, Art.RegularFont, GetRankSuffix(BestRank), new Vector2(SuffixLeft, SuffixTop), SuffixHeight, Color.White);
        }

        /// <summary>
        /// The suffix of a rank, as General.FirstSuffix, SecondSuffix, ThirdSuffix and NumSuffix write it.
        /// </summary>
        private static string GetRankSuffix(int Rank)
        {
            switch (Rank)
            {
                case 1:
                    return "ST";

                case 2:
                    return "ND";

                case 3:
                    return "RD";

                default:
                    return "TH";
            }
        }

        private void DrawResults(CustomSpriteBatch g, RacingCareerSeries SelectedSeries, int BestRank, int BestPoints, int BestCombatPoints)
        {
            RacingMenuTextMaterial ResultsMaterial = RacingMenuTextMaterial.Faded;
            if (BestRank != 0)
            {
                ResultsMaterial = RacingMenuTextMaterial.Plain;
            }

            int RewardCount = 0;
            foreach (RacingCareerPrize SeriesPrize in SelectedSeries.ListPrize)
            {
                if (Progress.IsUnlocked(SeriesPrize.Unlock.Category, SeriesPrize.Unlock.Index))
                {
                    ++RewardCount;
                }
            }

            Art.UseText(ResultsMaterial);
            DrawResultLine(g, "Most Points:", BestPoints.ToString(), PointsTop);
            DrawResultLine(g, "Combat Points:", BestCombatPoints.ToString(), CombatPointsTop);
            DrawResultLine(g, "Rewards:", RewardCount + "/" + SelectedSeries.ListPrize.Count, RewardsTop);
        }

        private void DrawResultLine(CustomSpriteBatch g, string Label, string Value, float LineTop)
        {
            SpriteFont Font = Art.RegularFont;
            float TextHeight = LabelTextScale * RaceHudLayout.GetCellHeight(Font);
            float ValueWidth = RaceHudLayout.GetReferenceTextWidth(Font, Value, TextHeight);
            RaceHudLayout.DrawTopLeftText(g, Font, Label, new Vector2(LabelLeft, LineTop), TextHeight, Color.White);
            RaceHudLayout.DrawTopLeftText(g, Font, Value, new Vector2(ValueRight - ValueWidth, LineTop), TextHeight, Color.White);
        }
    }
}
