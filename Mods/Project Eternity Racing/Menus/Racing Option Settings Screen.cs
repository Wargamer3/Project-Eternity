using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A scene of the options menu with option rows, as 99_Options_Display and 99_Options_Sound: the shared frame,
    /// the heading, the rows and the button bar, the heading and the rows fading in as the scene opens. Up and down move between the rows with the
    /// list's sounds, left and right change the focused value with them, and a volume applies to the menus' sounds as it changes.
    /// Cancel saves the options and goes back.
    /// </summary>
    public sealed class RacingOptionSettingsScreen : GameScreen
    {
        private const float HeadingTextScale = 0.75f;

        private readonly RacingMenuSounds Sounds;
        private readonly RacingOptions Options;
        private readonly string Heading;
        private readonly RacingOptionRows Rows;
        private readonly RacingMenuFadeIn SceneFadeIn;
        private readonly RacingMenuArt Art;
        private RacingMenuFrame Frame;
        private RacingMenuButtonBar ButtonBar;

        public RacingOptionSettingsScreen(RacingMenuSounds Sounds, RacingMenuArt Art, RacingOptions Options, string Heading, RacingOptionRows Rows)
            : base()
        {
            RequireDrawFocus = true;
            RequireFocus = true;
            this.Sounds = Sounds;
            this.Art = Art;
            this.Options = Options;
            this.Heading = Heading;
            this.Rows = Rows;
            SceneFadeIn = new RacingMenuFadeIn(0f, 0.48636f, 4.92616f);
        }

        public override void Load()
        {
            Frame = new RacingMenuFrame(Art);

            List<RacingMenuButtonHint> ListButtonHint = new List<RacingMenuButtonHint>();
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

            int FocusDirection = Rows.UpdateFocus();
            if (FocusDirection != 0)
            {
                Sounds.PlayListMove(FocusDirection);
                return;
            }

            int ValueDirection = Rows.UpdateValue();
            if (ValueDirection == 0)
            {
                return;
            }

            Sounds.PlayListMove(ValueDirection);
            if (RacingOptionChoices.IsVolume(Rows.GetFocusedSetting()))
            {
                Sounds.ApplyVolumes(Options);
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

            Rows.Draw(g, Art, Opacity);
            ButtonBar.Draw(g, Art, 1f);

            g.End();
            g.Begin(SpriteSortMode.Deferred, null);
        }
    }
}
