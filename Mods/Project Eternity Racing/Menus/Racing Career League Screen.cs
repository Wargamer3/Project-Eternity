using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The career's league menu, the original's 07_DifficultySelect_Cup: the heading CAREER MODE, the leagues, a closed league disabled, and the
    /// current league's picture, its Difficulty image, in a square box whose height is its width (UIASPECTRATIO_AdjustHeight). As the scene becomes
    /// active, the heading and the list fade in from 0, as RacingMenuScene's; the picture's material fades in again whenever the current league changes.
    /// Confirm opens the league's series and cancel goes back to the single player menu. Coming back to it, a league a series opened is enabled.
    /// The split screen series' leagues, the original's
    /// 07_DifficultySelect_Cup_Multiplayer, are the same without the career's stories and open the league's split screen series.
    /// </summary>
    public sealed class RacingCareerLeagueScreen : GameScreen
    {
        private const string MenuFolder = "Racing/Menus/";
        private const string Heading = "CAREER MODE";
        private const float HeadingTextScale = 0.75f;
        private const float BadgeLeft = 0.71562f * 1280f;
        private const float BadgeTop = 0.16545f * 720f;
        private const float BadgeRight = 0.93437f * 1280f;
        private const float BadgeBottom = BadgeTop + BadgeRight - BadgeLeft;

        private readonly RacingMenuSounds Sounds;
        private readonly RacingCareerCatalog Catalog;
        private readonly RacingCareerProgress Progress;
        private readonly bool IsSplitScreen;
        /// <summary>
        /// Only with IsSplitScreen.
        /// </summary>
        private readonly PlayerIndex SecondPlayerPadIndex;
        private readonly RacingMenuFadeIn SceneFadeIn;
        private readonly RacingMenuFadeIn BadgeFadeIn;
        private readonly List<Texture2D> ListBadge;
        private readonly RacingMenuArt Art;
        private RacingMenuFrame Frame;
        private RacingMenuList MenuList;
        private RacingMenuButtonBar ButtonBar;
        private bool IsChoiceOpen;

        public RacingCareerLeagueScreen(RacingMenuSounds Sounds, RacingMenuArt Art, RacingCareerCatalog Catalog, RacingCareerProgress Progress)
            : this(Sounds, Art, Catalog, Progress, false, PlayerIndex.Two)
        {
        }

        /// <summary>
        /// The split screen series' leagues, the second player having joined with the given pad.
        /// </summary>
        public RacingCareerLeagueScreen(RacingMenuSounds Sounds, RacingMenuArt Art, RacingCareerCatalog Catalog, RacingCareerProgress Progress, PlayerIndex SecondPlayerPadIndex)
            : this(Sounds, Art, Catalog, Progress, true, SecondPlayerPadIndex)
        {
        }

        private RacingCareerLeagueScreen(RacingMenuSounds Sounds, RacingMenuArt Art, RacingCareerCatalog Catalog, RacingCareerProgress Progress, bool IsSplitScreen, PlayerIndex SecondPlayerPadIndex)
            : base()
        {
            RequireDrawFocus = true;
            RequireFocus = true;
            this.Sounds = Sounds;
            this.Art = Art;
            this.Catalog = Catalog;
            this.Progress = Progress;
            this.IsSplitScreen = IsSplitScreen;
            this.SecondPlayerPadIndex = SecondPlayerPadIndex;
            SceneFadeIn = new RacingMenuFadeIn(0f, 0.48636f, 4.92616f);
            BadgeFadeIn = new RacingMenuFadeIn(0f, 0.48886f, 4.8234f);
            ListBadge = new List<Texture2D>();
            IsChoiceOpen = false;
        }

        public override void Load()
        {
            Frame = new RacingMenuFrame(Art);

            List<RacingMenuEntry> ListEntry = new List<RacingMenuEntry>();
            foreach (RacingCareerLeague ListedLeague in Catalog.ListLeague)
            {
                ListEntry.Add(new RacingMenuEntry(ListedLeague.Name, Progress.IsLeagueOpen(ListedLeague), null));
                ListBadge.Add(Content.Load<Texture2D>(MenuFolder + ListedLeague.PictureName));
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
                EnableOpenLeagues();
                SceneFadeIn.Restart();
                BadgeFadeIn.Restart();
            }

            Frame.Update(gameTime);
            SceneFadeIn.Update(DeltaTime);
            BadgeFadeIn.Update(DeltaTime);
            Sounds.Update(DeltaTime);

            int Direction = MenuList.UpdateSelection();
            if (Direction != 0)
            {
                Sounds.PlayListMove(Direction);
                BadgeFadeIn.Restart();
            }

            if (InputHelper.InputConfirmPressed())
            {
                InputHelper.ResetState();
                Sounds.PlaySceneOpened();
                OpenLeague(Catalog.ListLeague[MenuList.SelectedIndex]);
                IsChoiceOpen = true;
            }
            else if (InputHelper.InputCancelPressed())
            {
                Sounds.PlaySceneClosed();
                RemoveScreen(this);
            }
        }

        private void EnableOpenLeagues()
        {
            for (int L = 0; L < Catalog.ListLeague.Count; ++L)
            {
                MenuList.ListEntry[L].IsEnabled = Progress.IsLeagueOpen(Catalog.ListLeague[L]);
            }
        }

        private void OpenLeague(RacingCareerLeague SelectedLeague)
        {
            if (IsSplitScreen)
            {
                PushScreen(new RacingCareerSeriesScreen(Sounds, Art, Catalog, Progress, SelectedLeague, SecondPlayerPadIndex));
            }
            else
            {
                PushScreen(new RacingCareerSeriesScreen(Sounds, Art, Catalog, Progress, SelectedLeague));
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            g.End();
            Frame.Draw(g);
            float Opacity = SceneFadeIn.GetOpacity();

            Art.UseText(RacingMenuTextMaterial.Plain);
            Rectangle HeadingRegion = RacingMenuFrame.HeadingRegion;
            float HeadingHeight = HeadingTextScale * RaceHudLayout.GetCellHeight(Art.TitleFont);
            RaceHudLayout.DrawTopLeftText(g, Art.TitleFont, Heading, new Vector2(HeadingRegion.Left, HeadingRegion.Top), HeadingHeight, Color.White * Opacity);

            MenuList.Draw(g, Art, Opacity);

            Texture2D sprBadge = ListBadge[MenuList.SelectedIndex];
            Art.UsePicture();
            RacingMenuArt.DrawFaces(g, sprBadge, new Rectangle(0, 0, sprBadge.Width, sprBadge.Height), BadgeLeft, BadgeTop, BadgeRight, BadgeBottom, 0f, BadgeFadeIn.GetOpacity());

            ButtonBar.Draw(g, Art, 1f);
            g.End();
            g.Begin(SpriteSortMode.Deferred, null);
        }
    }
}
