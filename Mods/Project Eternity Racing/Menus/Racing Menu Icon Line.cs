using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A label of the original's scenes with an FIButtons markup in its text, such as Press A to continue or the combat champion's line: the text
    /// before the icon, the icon twice as high as the text, and the text after it, all centred in the label's box, or from its left for a label
    /// without centred alignment. The icon's picture and part are the button's, the controller buttons for A or the button icons for the combat point.
    /// </summary>
    public static class RacingMenuIconLine
    {
        public static void Draw(CustomSpriteBatch g, RacingMenuArt Art, Texture2D sprIcons, Vector4 IconCoordinates, string TextBefore, string TextAfter,
            Rectangle Box, float TextHeight, RacingMenuTextMaterial TextMaterial, float Opacity)
        {
            SpriteFont Font = Art.RegularFont;
            Rectangle IconSource = RacingMenuArt.GetSourceRectangle(sprIcons, IconCoordinates.X, IconCoordinates.Y, IconCoordinates.Z, IconCoordinates.W);
            float IconHeight = RacingMenuButtonHint.IconHeightPerTextHeight * TextHeight;
            float IconWidth = IconHeight * IconSource.Width / IconSource.Height;
            float BeforeWidth = RaceHudLayout.GetReferenceTextWidth(Font, TextBefore, TextHeight);
            float AfterWidth = RaceHudLayout.GetReferenceTextWidth(Font, TextAfter, TextHeight);
            float DrawX = (Box.Left + Box.Right - BeforeWidth - IconWidth - AfterWidth) / 2f;
            DrawFrom(g, Art, sprIcons, IconSource, TextBefore, TextAfter, DrawX, Box, TextHeight, TextMaterial, Opacity);
        }

        public static void DrawLeftAligned(CustomSpriteBatch g, RacingMenuArt Art, Texture2D sprIcons, Vector4 IconCoordinates, string TextBefore, string TextAfter,
            Rectangle Box, float TextHeight, RacingMenuTextMaterial TextMaterial, float Opacity)
        {
            Rectangle IconSource = RacingMenuArt.GetSourceRectangle(sprIcons, IconCoordinates.X, IconCoordinates.Y, IconCoordinates.Z, IconCoordinates.W);
            DrawFrom(g, Art, sprIcons, IconSource, TextBefore, TextAfter, Box.Left, Box, TextHeight, TextMaterial, Opacity);
        }

        /// <summary>
        /// The line from DrawX, vertically centred in the box.
        /// </summary>
        private static void DrawFrom(CustomSpriteBatch g, RacingMenuArt Art, Texture2D sprIcons, Rectangle IconSource, string TextBefore, string TextAfter, float DrawX,
            Rectangle Box, float TextHeight, RacingMenuTextMaterial TextMaterial, float Opacity)
        {
            SpriteFont Font = Art.RegularFont;
            float IconHeight = RacingMenuButtonHint.IconHeightPerTextHeight * TextHeight;
            float IconWidth = IconHeight * IconSource.Width / IconSource.Height;
            float BeforeWidth = RaceHudLayout.GetReferenceTextWidth(Font, TextBefore, TextHeight);
            float TextTop = (Box.Top + Box.Bottom - TextHeight) / 2f;
            float IconTop = (Box.Top + Box.Bottom - IconHeight) / 2f;

            Art.UseText(TextMaterial);
            RaceHudLayout.DrawTopLeftText(g, Font, TextBefore, new Vector2(DrawX, TextTop), TextHeight, Color.White * Opacity);
            DrawX += BeforeWidth;
            Art.UseButton(Vector3.Zero);
            RacingMenuArt.DrawFaces(g, sprIcons, IconSource, DrawX, IconTop, DrawX + IconWidth, IconTop + IconHeight, 0f, Opacity);
            DrawX += IconWidth;
            Art.UseText(TextMaterial);
            RaceHudLayout.DrawTopLeftText(g, Font, TextAfter, new Vector2(DrawX, TextTop), TextHeight, Color.White * Opacity);
        }
    }
}
