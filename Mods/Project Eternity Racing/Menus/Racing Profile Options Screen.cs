using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The options menu's 99_Options_Profile, PROFILE: the shared frame, the heading, the scene's three buttons and the button bar, the heading and
    /// the buttons fading in as the scene opens. The buttons are in FIMenuButtonStyle, white at half the regular font's cells, the focused one glowing
    /// purple and blinking. Reset FI Save File opens the ResetProfile pop-up. Change Save Location and Load Game Data pick and read the Xbox 360's
    /// storage device, which a computer does not have: they stay disabled, faded as Text_Faded, and the focus stays on Reset FI Save File.
    /// Cancel goes back. The scene stays drawn under its pop-up.
    /// </summary>
    public sealed class RacingProfileOptionsScreen : GameScreen
    {
        private const float HeadingTextScale = 0.75f;
        private const float ButtonTextScale = 0.5f;
        private const string HeadingText = "PROFILE";
        private const string ResetText = "Reset FI Save File";
        private const string ChangeText = "Change Save Location";
        private const string EnableText = "Load Game Data";

        private readonly RacingOptionsScreen OptionsScreen;
        private readonly RacingMenuSounds Sounds;
        private readonly RacingOptions Options;
        private readonly RacingMenuFadeIn SceneFadeIn;
        private readonly RacingMenuArt Art;
        private RacingMenuFrame Frame;
        private RacingMenuButtonBar ButtonBar;

        public RacingProfileOptionsScreen(RacingOptionsScreen OptionsScreen, RacingMenuSounds Sounds, RacingMenuArt Art, RacingOptions Options)
            : base()
        {
            RequireDrawFocus = false;
            RequireFocus = true;
            this.OptionsScreen = OptionsScreen;
            this.Sounds = Sounds;
            this.Art = Art;
            this.Options = Options;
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
                Sounds.PlaySceneClosed();
                RemoveScreen(this);
            }
            else if (InputHelper.InputConfirmPressed())
            {
                InputHelper.ResetState();
                PushScreen(new RacingResetProfilePopupScreen(OptionsScreen, this, Art, Sounds, Options));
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

            DrawButton(g, ResetText, new Vector2(143.0016f, 157.9968f), RacingMenuTextMaterial.GlowPurpleFlash, Opacity);
            DrawButton(g, ChangeText, new Vector2(153f, 206.00003f), RacingMenuTextMaterial.Faded, Opacity);
            DrawButton(g, EnableText, new Vector2(163f, 254.00027f), RacingMenuTextMaterial.Faded, Opacity);

            ButtonBar.Draw(g, Art, 1f);

            g.End();
            g.Begin(SpriteSortMode.Deferred, null);
        }

        private void DrawButton(CustomSpriteBatch g, string Text, Vector2 TopLeft, RacingMenuTextMaterial TextMaterial, float Opacity)
        {
            Art.UseText(TextMaterial);
            float ButtonHeight = ButtonTextScale * RaceHudLayout.GetCellHeight(Art.RegularFont);
            RaceHudLayout.DrawTopLeftText(g, Art.RegularFont, Text, TopLeft, ButtonHeight, Color.White * Opacity);
        }
    }
}
