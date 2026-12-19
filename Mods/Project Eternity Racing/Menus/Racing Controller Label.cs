using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A label of 99_Options_Controls' controller, a button's icon and its command's name in FILabelRightJustifed, white at 0.4 of the regular font's
    /// cells, the icon twice the text's height. The labels left of the controller put the name first and end at their box's right; the others put
    /// the icon first from their box's left, Back's centred in its box. The line sits at the box's top, or in its middle for the labels whose
    /// scene centres them up and down.
    /// </summary>
    public class RacingControllerLabel
    {
        public enum Alignments { Left, Right, Center }

        private const float TextScale = 0.4f;

        public readonly string ButtonName;
        private readonly Rectangle Box;
        private readonly Alignments Alignment;
        private readonly bool IsVerticallyCentered;

        /// <summary>
        /// A box on the 1280 by 720 screen.
        /// </summary>
        public RacingControllerLabel(string ButtonName, Rectangle Box, Alignments Alignment, bool IsVerticallyCentered)
        {
            this.ButtonName = ButtonName;
            this.Box = Box;
            this.Alignment = Alignment;
            this.IsVerticallyCentered = IsVerticallyCentered;
        }

        public void Draw(CustomSpriteBatch g, RacingMenuArt Art, string CommandName, float Opacity)
        {
            SpriteFont Font = Art.RegularFont;
            float TextHeight = TextScale * RaceHudLayout.GetCellHeight(Font);
            float IconHeight = RacingMenuButtonHint.IconHeightPerTextHeight * TextHeight;
            Vector4 ButtonCoordinates = RacingMenuButtonHint.GetButtonCoordinates(ButtonName);
            Rectangle IconSource = RacingMenuArt.GetSourceRectangle(Art.sprControllerButtons, ButtonCoordinates.X, ButtonCoordinates.Y, ButtonCoordinates.Z, ButtonCoordinates.W);
            float IconWidth = IconHeight * IconSource.Width / IconSource.Height;
            float TextWidth = RaceHudLayout.GetReferenceTextWidth(Font, CommandName, TextHeight);

            float LineTop = Box.Top;
            if (IsVerticallyCentered)
            {
                LineTop = Box.Top + (Box.Height - IconHeight) / 2f;
            }

            float LineLeft = Box.Left;
            if (Alignment == Alignments.Right)
            {
                LineLeft = Box.Right - TextWidth - IconWidth;
            }
            else if (Alignment == Alignments.Center)
            {
                LineLeft = Box.Left + (Box.Width - TextWidth - IconWidth) / 2f;
            }

            float IconLeft = LineLeft;
            float TextLeft = LineLeft + IconWidth;
            if (Alignment == Alignments.Right)
            {
                TextLeft = LineLeft;
                IconLeft = LineLeft + TextWidth;
            }

            Art.UseButton(Vector3.Zero);
            RacingMenuArt.DrawFaces(g, Art.sprControllerButtons, IconSource, IconLeft, LineTop, IconLeft + IconWidth, LineTop + IconHeight, 0f, Opacity);
            Art.UseText(RacingMenuTextMaterial.Plain);
            RaceHudLayout.DrawTopLeftText(g, Font, CommandName, new Vector2(TextLeft, LineTop + (IconHeight - TextHeight) / 2f), TextHeight, Color.White * Opacity);
        }
    }
}
