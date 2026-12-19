using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The shown tutorial tip, the original's TutorialTips scene: the black band TutorialTipsBackdrop across the middle of the screen in
    /// fade_black_Mat, and over it the tip's text, centred in its label and wrapped in its width, the regular font at 0.4 of its cells with
    /// its FIButtons markups as the player's buttons. Both take the tip's opacity. It draws with the menus' art the race was started with.
    /// </summary>
    public class RaceTutorialTipsHud
    {
        private const float BandLeft = 0.00625f * RacingMenuArt.ReferenceWidth;
        private const float BandTop = 0.28472f * RacingMenuArt.ReferenceHeight;
        private const float BandRight = 0.99531f * RacingMenuArt.ReferenceWidth;
        private const float BandBottom = 0.6875f * RacingMenuArt.ReferenceHeight;
        private const float TextScale = 0.4f;

        private static readonly Rectangle TextBox = new Rectangle(290, 215, 700, 280);

        private readonly RaceTutorialTips Tips;
        private readonly RacingMenuArt Art;
        private readonly Dictionary<string, string> DicButtonNameByCommand;

        public RaceTutorialTipsHud(RaceTutorialTips Tips, RacingMenuArt Art, RacingOptions Options)
        {
            this.Tips = Tips;
            this.Art = Art;
            DicButtonNameByCommand = new RacingControlSet(Options.ControlSetIndex).DicButtonNameByCommand;
        }

        /// <summary>
        /// Draws in a sprite batch of its own: call it between batches.
        /// </summary>
        public void Draw(CustomSpriteBatch g, float MaterialTime)
        {
            float Opacity = Tips.GetOpacity();
            if (Opacity <= 0f)
            {
                return;
            }

            Art.Begin(g, MaterialTime);
            Art.UsePopupBandBlack();
            Rectangle BandSource = new Rectangle(0, 0, Art.sprPopupBandEdgeMask.Width, Art.sprPopupBandEdgeMask.Height);
            RacingMenuArt.DrawFaces(g, Art.sprPopupBandEdgeMask, BandSource, BandLeft, BandTop, BandRight, BandBottom, 0f, Opacity);

            float TextHeight = TextScale * RaceHudLayout.GetCellHeight(Art.RegularFont);
            RacingMenuButtonText.Draw(g, Art, Tips.TipText, DicButtonNameByCommand, TextBox, TextHeight, RacingMenuTextMaterial.Plain, Opacity, RacingMenuButtonText.Alignments.Centred);
            g.End();
        }
    }
}
