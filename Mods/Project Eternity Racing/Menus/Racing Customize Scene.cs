using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A list scene of the customization over the menu's 3D world, as 11_Customize, 11_Customize_Parts and its categories' scenes: the frame without
    /// its metal background, the heading, the menu list in the frame's menu region, the stats panel, and the A Select and B Back buttons. As the scene
    /// becomes active, the heading, list and stats fade in from 0. The stats compare a tried craft with the craft, as the Plus and Minus bars do.
    /// </summary>
    public class RacingCustomizeScene
    {
        private readonly RacingCraftShowroom Showroom;
        private readonly string Heading;
        public readonly RacingMenuList MenuList;
        private readonly RacingMenuButtonBar ButtonBar;
        private readonly RacingMenuFadeIn SceneFadeIn;

        public RacingCustomizeScene(RacingCraftShowroom Showroom, string Heading, List<string> ListLabel)
        {
            this.Showroom = Showroom;
            this.Heading = Heading;

            List<RacingMenuEntry> ListEntry = new List<RacingMenuEntry>();
            foreach (string EntryLabel in ListLabel)
            {
                ListEntry.Add(new RacingMenuEntry(EntryLabel, true, null));
            }

            MenuList = new RacingMenuList(ListEntry, RacingMenuFrame.MenuRegion);

            List<RacingMenuButtonHint> ListHint = new List<RacingMenuButtonHint>();
            ListHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonACoordinates, "Select"));
            ListHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonBCoordinates, "Back"));
            ButtonBar = new RacingMenuButtonBar(ListHint);
            SceneFadeIn = new RacingMenuFadeIn(0f, 0.48636f, 4.92616f);
        }

        /// <summary>
        /// Fades the scene in again, when it opens and when the scene above it closes.
        /// </summary>
        public void Activate()
        {
            SceneFadeIn.Restart();
        }

        /// <summary>
        /// Advances the showroom and the fade, and moves the list's current entry by the player's input. Returns the move, as the list does.
        /// </summary>
        public int Update(GameTime gameTime)
        {
            Showroom.Update(gameTime);
            SceneFadeIn.Update((float)gameTime.ElapsedGameTime.TotalSeconds);

            int Direction = MenuList.UpdateSelection();
            if (Direction != 0)
            {
                Showroom.Sounds.PlayListMove(Direction);
            }

            return Direction;
        }

        public void Draw(CustomSpriteBatch g, RacingCraftStats CraftStats, RacingCraftStats TriedStats)
        {
            Showroom.BeginDraw(g);
            float Opacity = SceneFadeIn.GetOpacity();
            Showroom.DrawHeading(g, Heading, Opacity);
            MenuList.Draw(g, Showroom.Art, Opacity);
            Showroom.StatsPanel.DrawComparison(g, Showroom.Art, CraftStats, TriedStats, Opacity);
            ButtonBar.Draw(g, Showroom.Art, 1f);
            Showroom.EndDraw(g);
        }
    }
}
