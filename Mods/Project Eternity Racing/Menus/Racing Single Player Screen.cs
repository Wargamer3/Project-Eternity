using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The single player menu, the original's 00_SinglePlayer: a quick race, the career and the training, each shown with its logo, then a race
    /// of bots alone to watch and the saved replays, which show the quick race's logo. The quick race and the race of bots share the quick race's choices, kept while this menu is open.
    /// Confirm opens the choice on top and cancel goes back to the main menu.
    /// </summary>
    public sealed class RacingSinglePlayerScreen : GameScreen
    {
        private enum MenuChoices { QuickRace, Career, Training, WatchBots, Replays }

        private readonly List<MenuChoices> ListChoice;
        private readonly RacingMenuSounds Sounds;
        private readonly RacingMenuArt Art;
        private readonly RacingQuickRaceSettings QuickRaceSettings;
        private RacingMenuScene Scene;
        private bool IsChoiceOpen;

        public RacingSinglePlayerScreen(RacingMenuSounds Sounds, RacingMenuArt Art)
            : base()
        {
            RequireDrawFocus = true;
            RequireFocus = true;
            this.Sounds = Sounds;
            this.Art = Art;
            QuickRaceSettings = new RacingQuickRaceSettings();

            ListChoice = new List<MenuChoices>();
            ListChoice.Add(MenuChoices.QuickRace);
            ListChoice.Add(MenuChoices.Career);
            ListChoice.Add(MenuChoices.Training);
            ListChoice.Add(MenuChoices.WatchBots);
            ListChoice.Add(MenuChoices.Replays);
            IsChoiceOpen = false;
        }

        public override void Load()
        {

            List<RacingMenuEntry> ListEntry = new List<RacingMenuEntry>();
            ListEntry.Add(new RacingMenuEntry("Quick Race", true, Art.sprQuickRaceLogo));
            ListEntry.Add(new RacingMenuEntry("Career Mode", true, Art.sprCareerLogo));
            ListEntry.Add(new RacingMenuEntry("Training", true, Art.sprTrainingLogo));
            ListEntry.Add(new RacingMenuEntry("Watch Bots", true, Art.sprQuickRaceLogo));
            ListEntry.Add(new RacingMenuEntry("Replays", true, Art.sprQuickRaceLogo));

            List<RacingMenuButtonHint> ListButtonHint = new List<RacingMenuButtonHint>();
            ListButtonHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonACoordinates, "Select"));
            ListButtonHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonBCoordinates, "Back"));

            Scene = new RacingMenuScene(Art, Sounds, "SINGLE PLAYER", ListEntry, ListButtonHint);
            Scene.Activate();
        }

        public override void Update(GameTime gameTime)
        {
            if (IsChoiceOpen)
            {
                IsChoiceOpen = false;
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
                case MenuChoices.QuickRace:
                    PushScreen(new RacingQuickRaceScreen(Sounds, Art, QuickRaceSettings, RacingQuickRaceScreen.PlayerSetups.SinglePlayer));
                    break;

                case MenuChoices.Career:
                    OpenCareer();
                    break;

                case MenuChoices.Training:
                    PushScreen(new RacingTrainingSelectScreen(Sounds, Art));
                    break;

                case MenuChoices.WatchBots:
                    PushScreen(new RacingQuickRaceScreen(Sounds, Art, QuickRaceSettings, RacingQuickRaceScreen.PlayerSetups.NoPlayer));
                    break;

                case MenuChoices.Replays:
                    PushScreen(new RacingReplaysScreen(Sounds, Art));
                    break;
            }
        }

        /// <summary>
        /// The career opens on the prologue until it was seen, then on the invitational's story until the invitational is won, then on the leagues,
        /// as 07_DifficultySelect_Cup sends its player to StoryScreen_1 or StoryScreen_2 before it shows itself.
        /// </summary>
        private void OpenCareer()
        {
            RacingCareerCatalog Catalog = new RacingCareerCatalog();
            RacingCareerProgress Progress = new RacingCareerProgress();
            Progress.LoadProgress(Catalog);

            if (!Progress.HasSeenIntro)
            {
                RacingCareerStory IntroStory = Catalog.DicStoryByKey[Catalog.IntroStoryKey];
                PushScreen(new RacingCareerStoryScreen(Sounds, Art, Catalog, Progress, IntroStory, RacingCareerStoryScreen.Closings.OpenInvitationalStory));
            }
            else if (Progress.GetSeriesRank(Catalog.InvitationalSeriesKey) != 1)
            {
                RacingCareerStory InvitationalStory = Catalog.DicStoryByKey[Catalog.InvitationalStoryKey];
                PushScreen(new RacingCareerStoryScreen(Sounds, Art, Catalog, Progress, InvitationalStory, RacingCareerStoryScreen.Closings.StartInvitational));
            }
            else
            {
                PushScreen(new RacingCareerLeagueScreen(Sounds, Art, Catalog, Progress));
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            g.End();
            Scene.Draw(g);
            g.End();
            g.Begin(SpriteSortMode.Deferred, null);
        }
    }
}
