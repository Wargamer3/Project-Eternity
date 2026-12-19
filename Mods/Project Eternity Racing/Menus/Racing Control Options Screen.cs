using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The options menu's 99_Options_Gameplay, CONTROLS: the Controller Settings button above the pitch control and vibration rows, the shared frame,
    /// the heading and the button bar, the heading, the button and the rows fading in as the scene opens. The button has the focus as the scene opens,
    /// in FIMenuButtonStyle: white at half the regular font's cells, glowing purple and blinking while focused. Down from the button focuses the
    /// first row and up from the first row focuses the button again; confirming the button opens 99_Options_Controls.
    /// Cancel saves the options and goes back.
    /// </summary>
    public sealed class RacingControlOptionsScreen : GameScreen
    {
        private const float HeadingTextScale = 0.75f;
        private const float ButtonTextScale = 0.5f;
        private const string HeadingText = "CONTROLS";
        private const string ControllerSettingsText = "Controller Settings";
        private const float ButtonLeft = 144f;
        private const float ButtonTop = 157f;

        private readonly RacingMenuSounds Sounds;
        private readonly RacingOptions Options;
        private readonly RacingOptionRows Rows;
        private readonly RacingMenuFadeIn SceneFadeIn;
        private readonly RacingMenuArt Art;
        private RacingMenuFrame Frame;
        private RacingMenuButtonBar ButtonBar;

        /// <summary>
        /// The rows sit below the place of the button.
        /// </summary>
        public RacingControlOptionsScreen(RacingMenuSounds Sounds, RacingMenuArt Art, RacingOptions Options)
            : base()
        {
            RequireDrawFocus = true;
            RequireFocus = true;
            this.Sounds = Sounds;
            this.Art = Art;
            this.Options = Options;

            Rows = new RacingOptionRows(Options);
            Rows.AddRow(RacingOptionChoices.Settings.PitchControl, "Pitch Control:", 151f, 205f, 793.5f, 1144f, 245f);
            Rows.AddRow(RacingOptionChoices.Settings.Vibration, "Vibration:", 159f, 253f, 797.5f, 1148f, 293f);
            Rows.ClearFocus();
            SceneFadeIn = new RacingMenuFadeIn(0f, 0.48636f, 4.92616f);
        }

        public override void Load()
        {
            Frame = new RacingMenuFrame(Art);

            List<RacingMenuButtonHint> ListButtonHint = new List<RacingMenuButtonHint>();
            ListButtonHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonACoordinates, "Select"));
            ListButtonHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonBCoordinates, "Back"));
            ButtonBar = new RacingMenuButtonBar(ListButtonHint);
        }

        public override void Update(GameTime gameTime)
        {
            float DeltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
            Frame.Update(gameTime);
            SceneFadeIn.Update(DeltaTime);
            Sounds.Update(DeltaTime);

            if (InputHelper.InputCancelPressed())
            {
                Options.SaveOptions();
                Sounds.PlaySceneClosed();
                RemoveScreen(this);
                return;
            }

            if (!Rows.HasFocusedRow())
            {
                UpdateButton();
                return;
            }

            if (Rows.IsFirstRowFocused() && InputHelper.InputUpPressed())
            {
                Rows.ClearFocus();
                Sounds.PlayListMove(-1);
                return;
            }

            int FocusDirection = Rows.UpdateFocus();
            if (FocusDirection != 0)
            {
                Sounds.PlayListMove(FocusDirection);
                return;
            }

            int ValueDirection = Rows.UpdateValue();
            if (ValueDirection != 0)
            {
                Sounds.PlayListMove(ValueDirection);
            }
        }

        private void UpdateButton()
        {
            if (InputHelper.InputDownPressed())
            {
                Rows.FocusFirstRow();
                Sounds.PlayListMove(1);
            }
            else if (InputHelper.InputConfirmPressed())
            {
                InputHelper.ResetState();
                Sounds.PlaySceneOpened();
                PushScreen(new RacingControllerSettingsScreen(Sounds, Art, Options));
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
            RaceHudLayout.DrawTopLeftText(g, Art.TitleFont, HeadingText, new Vector2(HeadingRegion.Left, HeadingRegion.Top), HeadingHeight, Color.White * Opacity);

            RacingMenuTextMaterial ButtonMaterial = RacingMenuTextMaterial.Plain;
            if (!Rows.HasFocusedRow())
            {
                ButtonMaterial = RacingMenuTextMaterial.GlowPurpleFlash;
            }

            Art.UseText(ButtonMaterial);
            float ButtonHeight = ButtonTextScale * RaceHudLayout.GetCellHeight(Art.RegularFont);
            RaceHudLayout.DrawTopLeftText(g, Art.RegularFont, ControllerSettingsText, new Vector2(ButtonLeft, ButtonTop), ButtonHeight, Color.White * Opacity);

            Rows.Draw(g, Art, Opacity);
            ButtonBar.Draw(g, Art, 1f);

            g.End();
            g.Begin(SpriteSortMode.Deferred, null);
        }
    }
}
