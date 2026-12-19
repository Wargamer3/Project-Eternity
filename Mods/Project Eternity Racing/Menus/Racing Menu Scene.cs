using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A menu scene of the original with a list, as 00_MainMenu and 00_SinglePlayer: the shared frame, the heading, the list, the current entry's
    /// logo and the button bar. The heading is the skin's FILabelButtonHeading, title_wide at three quarters of its cells' height, at the top left
    /// of the frame's heading region. As the scene becomes active, its global sequence fades the heading, the list and the logo in from 0, and the
    /// logo fades in again whenever the current entry changes. The frame and the button bar are not faded.
    /// </summary>
    public class RacingMenuScene
    {
        private const float HeadingTextScale = 0.75f;

        private readonly RacingMenuArt Art;
        private readonly RacingMenuSounds Sounds;
        private readonly RacingMenuFrame Frame;
        private readonly string Heading;
        public readonly RacingMenuList MenuList;
        private readonly RacingMenuPicture Picture;
        private readonly RacingMenuButtonBar ButtonBar;
        private readonly RacingMenuFadeIn SceneFadeIn;

        public RacingMenuScene(RacingMenuArt Art, RacingMenuSounds Sounds, string Heading, List<RacingMenuEntry> ListEntry, List<RacingMenuButtonHint> ListButtonHint)
            : this(Art, Sounds, Heading, ListEntry, ListButtonHint, new RacingMenuPicture(RacingMenuPicture.LogoLeft, RacingMenuPicture.LogoTop, RacingMenuPicture.LogoRight,
                RacingMenuPicture.LogoBottom, false))
        {
        }

        /// <summary>
        /// A scene that shows its entries' logos in the picture given, as the training menus show theirs in Trainingpic.
        /// </summary>
        public RacingMenuScene(RacingMenuArt Art, RacingMenuSounds Sounds, string Heading, List<RacingMenuEntry> ListEntry, List<RacingMenuButtonHint> ListButtonHint,
            RacingMenuPicture Picture)
        {
            this.Art = Art;
            this.Sounds = Sounds;
            this.Heading = Heading;
            this.Picture = Picture;
            Frame = new RacingMenuFrame(Art);
            MenuList = new RacingMenuList(ListEntry, RacingMenuFrame.MenuRegion);
            ButtonBar = new RacingMenuButtonBar(ListButtonHint);
            SceneFadeIn = new RacingMenuFadeIn(0f, 0.48636f, 4.92616f);
        }

        /// <summary>
        /// Fades the scene in again, as the original does each time the scene becomes active, when it opens and when the menu above it closes.
        /// </summary>
        public void Activate()
        {
            SceneFadeIn.Restart();
            Picture.ShowLogo(MenuList.SelectedEntry.sprLogo);
        }

        /// <summary>
        /// Advances the materials and fades, and moves the list's current entry by the player's input.
        /// </summary>
        public void Update(GameTime gameTime)
        {
            float DeltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
            Frame.Update(gameTime);
            SceneFadeIn.Update(DeltaTime);
            Picture.Update(DeltaTime);
            Sounds.Update(DeltaTime);

            int Direction = MenuList.UpdateSelection();
            if (Direction != 0)
            {
                Sounds.PlayListMove(Direction);
                Picture.ShowLogo(MenuList.SelectedEntry.sprLogo);
            }
        }

        public void Draw(CustomSpriteBatch g)
        {
            Frame.Draw(g);
            float Opacity = SceneFadeIn.GetOpacity();

            Art.UseText(RacingMenuTextMaterial.Plain);
            Rectangle HeadingRegion = RacingMenuFrame.HeadingRegion;
            float HeadingHeight = HeadingTextScale * RaceHudLayout.GetCellHeight(Art.TitleFont);
            RaceHudLayout.DrawTopLeftText(g, Art.TitleFont, Heading, new Vector2(HeadingRegion.Left, HeadingRegion.Top), HeadingHeight, Color.White * Opacity);

            MenuList.Draw(g, Art, Opacity);
            Picture.Draw(g, Art);
            ButtonBar.Draw(g, Art, 1f);
        }
    }
}
