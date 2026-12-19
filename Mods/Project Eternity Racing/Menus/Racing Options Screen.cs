using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The options menu, the original's 99_Options: Display, Control, Sound, Profile, Achievements and Credits, without logos.
    /// Display and Sound open their scenes, 99_Options_Display and 99_Options_Sound, each with its rows at the original's places; Control opens
    /// 99_Options_Gameplay, Profile 99_Options_Profile and Credits the credits. Achievements stays disabled: the original leaves it out of its scenes.
    /// Confirm opens the choice on top and cancel goes back to the main menu.
    /// </summary>
    public sealed class RacingOptionsScreen : GameScreen
    {
        private enum MenuChoices { Display, Control, Sound, Profile, Achievements, Credits }

        private readonly List<MenuChoices> ListChoice;
        private readonly RacingMenuSounds Sounds;
        private readonly RacingMenuArt Art;
        private readonly RacingOptions Options;
        private RacingMenuScene Scene;
        private bool IsChoiceOpen;

        public RacingOptionsScreen(RacingMenuSounds Sounds, RacingMenuArt Art, RacingOptions Options)
            : base()
        {
            RequireDrawFocus = true;
            RequireFocus = true;
            this.Sounds = Sounds;
            this.Art = Art;
            this.Options = Options;

            ListChoice = new List<MenuChoices>();
            ListChoice.Add(MenuChoices.Display);
            ListChoice.Add(MenuChoices.Control);
            ListChoice.Add(MenuChoices.Sound);
            ListChoice.Add(MenuChoices.Profile);
            ListChoice.Add(MenuChoices.Achievements);
            ListChoice.Add(MenuChoices.Credits);
            IsChoiceOpen = false;
        }

        public override void Load()
        {

            List<RacingMenuEntry> ListEntry = new List<RacingMenuEntry>();
            ListEntry.Add(new RacingMenuEntry("Display", true, null));
            ListEntry.Add(new RacingMenuEntry("Control", true, null));
            ListEntry.Add(new RacingMenuEntry("Sound", true, null));
            ListEntry.Add(new RacingMenuEntry("Profile", true, null));
            ListEntry.Add(new RacingMenuEntry("Achievements", false, null));
            ListEntry.Add(new RacingMenuEntry("Credits", true, null));

            List<RacingMenuButtonHint> ListButtonHint = new List<RacingMenuButtonHint>();
            ListButtonHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonACoordinates, "Select"));
            ListButtonHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonBCoordinates, "Back"));

            Scene = new RacingMenuScene(Art, Sounds, "OPTIONS", ListEntry, ListButtonHint);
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
                case MenuChoices.Display:
                    PushScreen(new RacingOptionSettingsScreen(Sounds, Art, Options, "DISPLAY", CreateDisplayRows()));
                    break;

                case MenuChoices.Control:
                    PushScreen(new RacingControlOptionsScreen(Sounds, Art, Options));
                    break;

                case MenuChoices.Sound:
                    PushScreen(new RacingOptionSettingsScreen(Sounds, Art, Options, "SOUND", CreateSoundRows()));
                    break;

                case MenuChoices.Profile:
                    PushScreen(new RacingProfileOptionsScreen(this, Sounds, Art, Options));
                    break;

                case MenuChoices.Credits:
                    PushScreen(new RacingCreditsScreen(Sounds, Art, false));
                    break;
            }
        }

        /// <summary>
        /// 99_Options_Display: each label and box a step right of the one above, as the scene docks them.
        /// </summary>
        private RacingOptionRows CreateDisplayRows()
        {
            RacingOptionRows DisplayRows = new RacingOptionRows(Options);
            DisplayRows.AddRow(RacingOptionChoices.Settings.MiniMap, "Minimap:", 143f, 157f, 781.5f, 1132f, 197f);
            DisplayRows.AddRow(RacingOptionChoices.Settings.Alerts, "Alerts:", 151f, 205f, 785.5f, 1136f, 245f);
            DisplayRows.AddRow(RacingOptionChoices.Settings.Speedometer, "Speedometer:", 159f, 253f, 789.5f, 1140f, 293f);
            DisplayRows.AddRow(RacingOptionChoices.Settings.Camera, "Default Camera:", 167f, 301f, 793.5f, 1144f, 341f);
            DisplayRows.AddRow(RacingOptionChoices.Settings.OpponentLabels, "Opponent Labels:", 175f, 349f, 797.5f, 1148f, 389f);
            return DisplayRows;
        }

        /// <summary>
        /// 99_Options_Sound: the effects label is docked ten pixels right of and below the music label.
        /// </summary>
        private RacingOptionRows CreateSoundRows()
        {
            RacingOptionRows SoundRows = new RacingOptionRows(Options);
            SoundRows.AddRow(RacingOptionChoices.Settings.MusicVolume, "Music Volume:", 143f, 157f, 793.5f, 1144f, 197f);
            SoundRows.AddRow(RacingOptionChoices.Settings.EffectsVolume, "Effects Volume:", 153f, 207f, 797.5f, 1148f, 247f);
            return SoundRows;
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
