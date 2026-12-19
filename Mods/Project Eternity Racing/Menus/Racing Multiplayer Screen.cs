using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The multiplayer menu, the original's 00_MultiPlayer: a split screen quick race and series, Xbox LIVE, System Link and the leaderboards,
    /// each shown with its logo. Only the split screen quick race and series are ported; the others stay disabled.
    /// The split screen quick race and series open Player2Join first, which waits for the second player's pad, as the original's NextScenes[0]
    /// and NextScenes[1]; the menu stays drawn under its pop-up, and only under it, not under the menus and the race the pop-up opens.
    /// Its choices are kept while this menu is open. Confirm opens the choice on top and cancel goes back to the main menu.
    /// </summary>
    public sealed class RacingMultiplayerScreen : GameScreen
    {
        private enum MenuChoices { SplitscreenQuickRace, SplitscreenSeries, XboxLive, SystemLink, Leaderboard }

        private readonly List<MenuChoices> ListChoice;
        private readonly RacingMenuSounds Sounds;
        private readonly RacingMenuArt Art;
        private readonly RacingQuickRaceSettings QuickRaceSettings;
        private RacingMenuScene Scene;
        /// <summary>
        /// The last Player2Join pop-up opened over the menu.
        /// </summary>
        private RacingSecondPlayerJoinScreen JoinPopup;
        private bool IsChoiceOpen;

        public RacingMultiplayerScreen(RacingMenuSounds Sounds, RacingMenuArt Art)
            : base()
        {
            RequireDrawFocus = true;
            RequireFocus = true;
            this.Sounds = Sounds;
            this.Art = Art;
            QuickRaceSettings = new RacingQuickRaceSettings();

            ListChoice = new List<MenuChoices>();
            ListChoice.Add(MenuChoices.SplitscreenQuickRace);
            ListChoice.Add(MenuChoices.SplitscreenSeries);
            ListChoice.Add(MenuChoices.XboxLive);
            ListChoice.Add(MenuChoices.SystemLink);
            ListChoice.Add(MenuChoices.Leaderboard);
            IsChoiceOpen = false;
        }

        public override void Load()
        {

            List<RacingMenuEntry> ListEntry = new List<RacingMenuEntry>();
            ListEntry.Add(new RacingMenuEntry("Splitscreen Quick Race", true, Art.sprSplitscreenQuickRaceLogo));
            ListEntry.Add(new RacingMenuEntry("Splitscreen Series", true, Art.sprSplitscreenSeriesLogo));
            ListEntry.Add(new RacingMenuEntry("Xbox LIVE", false, Art.sprXboxLiveLogo));
            ListEntry.Add(new RacingMenuEntry("System Link", false, Art.sprSystemLinkLogo));
            ListEntry.Add(new RacingMenuEntry("Leaderboard", false, Art.sprLeaderboardLogo));

            List<RacingMenuButtonHint> ListButtonHint = new List<RacingMenuButtonHint>();
            ListButtonHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonACoordinates, "Select"));
            ListButtonHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonBCoordinates, "Back"));

            Scene = new RacingMenuScene(Art, Sounds, "MULTIPLAYER", ListEntry, ListButtonHint);
            Scene.Activate();
        }

        public override void Update(GameTime gameTime)
        {
            if (IsChoiceOpen)
            {
                IsChoiceOpen = false;
                RequireDrawFocus = true;
                Scene.Activate();
            }

            Scene.Update(gameTime);
            if (InputHelper.InputConfirmPressed())
            {
                InputHelper.ResetState();
                Sounds.PlaySceneOpened();
                OpenChoice(ListChoice[Scene.MenuList.SelectedIndex]);
                IsChoiceOpen = true;
            }
            else if (InputHelper.InputCancelPressed())
            {
                Sounds.PlaySceneClosed();
                RemoveScreen(this);
            }
        }

        private void OpenChoice(MenuChoices Choice)
        {
            switch (Choice)
            {
                case MenuChoices.SplitscreenQuickRace:
                    RequireDrawFocus = false;
                    JoinPopup = new RacingSecondPlayerJoinScreen(Sounds, Art, QuickRaceSettings);
                    PushScreen(JoinPopup);
                    break;

                case MenuChoices.SplitscreenSeries:
                    RequireDrawFocus = false;
                    JoinPopup = new RacingSecondPlayerJoinScreen(Sounds, Art);
                    PushScreen(JoinPopup);
                    break;
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            if (!IsOnTop && ListGameScreen[0] != JoinPopup)
            {
                return;
            }

            g.End();
            Scene.Draw(g);
            g.End();
            g.Begin(SpriteSortMode.Deferred, null);
        }
    }
}
