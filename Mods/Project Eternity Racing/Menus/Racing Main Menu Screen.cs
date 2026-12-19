using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The racing main menu, the original's 00_MainMenu: single player, multiplayer, the garage where the player builds crafts, and the options,
    /// each shown with its logo.
    /// Confirm opens the choice on top, so leaving it comes back here, and cancel goes back to the title screen, which the original's main menu cannot.
    /// </summary>
    public sealed class RacingMainMenuScreen : GameScreen
    {
        private enum MenuChoices { SinglePlayer, Multiplayer, Garage, Options }

        private readonly List<MenuChoices> ListChoice;
        /// <summary>
        /// The player's options, which the options menu changes.
        /// </summary>
        private readonly RacingOptions Options;
        private readonly RacingMenuSounds Sounds;
        private readonly RacingMenuArt Art;
        private RacingMenuScene Scene;
        private bool IsChoiceOpen;

        public RacingMainMenuScreen(RacingMenuSounds Sounds, RacingMenuArt Art)
            : base()
        {
            RequireDrawFocus = true;
            RequireFocus = true;
            this.Sounds = Sounds;
            this.Art = Art;

            ListChoice = new List<MenuChoices>();
            ListChoice.Add(MenuChoices.SinglePlayer);
            ListChoice.Add(MenuChoices.Multiplayer);
            ListChoice.Add(MenuChoices.Garage);
            ListChoice.Add(MenuChoices.Options);
            Options = new RacingOptions();
            IsChoiceOpen = false;
        }

        public override void Load()
        {
            Options.LoadOptions();

            List<RacingMenuEntry> ListEntry = new List<RacingMenuEntry>();
            ListEntry.Add(new RacingMenuEntry("Single Player", true, Art.sprSinglePlayerLogo));
            ListEntry.Add(new RacingMenuEntry("Multiplayer", true, Art.sprMultiplayerLogo));
            ListEntry.Add(new RacingMenuEntry("Garage", true, Art.sprGarageLogo));
            ListEntry.Add(new RacingMenuEntry("Options", true, Art.sprOptionsLogo));

            List<RacingMenuButtonHint> ListButtonHint = new List<RacingMenuButtonHint>();
            ListButtonHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonACoordinates, "Select"));

            Scene = new RacingMenuScene(Art, Sounds, "MAIN MENU", ListEntry, ListButtonHint);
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
                case MenuChoices.SinglePlayer:
                    PushScreen(new RacingSinglePlayerScreen(Sounds, Art));
                    break;

                case MenuChoices.Multiplayer:
                    PushScreen(new RacingMultiplayerScreen(Sounds, Art));
                    break;

                case MenuChoices.Garage:
                    PushScreen(new RacingGarageScreen(Sounds, Art));
                    break;

                case MenuChoices.Options:
                    PushScreen(new RacingOptionsScreen(Sounds, Art, Options));
                    break;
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
