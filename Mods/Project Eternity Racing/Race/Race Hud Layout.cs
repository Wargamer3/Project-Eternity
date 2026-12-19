using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The original's race HUD scene is laid out on a 1280 by 720 screen. Its places and text heights are given in those pixels
    /// and scaled to the screen.
    /// </summary>
    public static class RaceHudLayout
    {
        public const float ReferenceWidth = 1280f;
        public const float ReferenceHeight = 720f;

        public static Vector2 GetScreenPosition(Vector2 ReferencePosition)
        {
            return new Vector2(ReferencePosition.X * Constants.Width / ReferenceWidth, ReferencePosition.Y * Constants.Height / ReferenceHeight);
        }

        public static float GetScreenScale()
        {
            return Constants.Height / ReferenceHeight;
        }

        /// <summary>
        /// Draws the text centered on the place, scaled to the text height. The text is as high as its font's cells.
        /// </summary>
        public static void DrawCenteredText(CustomSpriteBatch g, SpriteFont Font, string Text, Vector2 ReferenceCenter, float ReferenceTextHeight, Color TextColor)
        {
            float TextScale = GetTextScale(Font, ReferenceTextHeight);
            Vector2 TextOrigin = new Vector2(Font.MeasureString(Text).X / 2f, GetCellHeight(Font) / 2f);
            g.DrawString(Font, Text, GetScreenPosition(ReferenceCenter), TextColor, 0f, TextOrigin, TextScale, SpriteEffects.None, 0f);
        }

        /// <summary>
        /// Draws the text with its right side on the place's X and centered on its Y, scaled to the text height.
        /// </summary>
        public static void DrawRightAlignedText(CustomSpriteBatch g, SpriteFont Font, string Text, Vector2 ReferenceRightCenter, float ReferenceTextHeight, Color TextColor)
        {
            float TextScale = GetTextScale(Font, ReferenceTextHeight);
            Vector2 TextOrigin = new Vector2(Font.MeasureString(Text).X, GetCellHeight(Font) / 2f);
            g.DrawString(Font, Text, GetScreenPosition(ReferenceRightCenter), TextColor, 0f, TextOrigin, TextScale, SpriteEffects.None, 0f);
        }

        /// <summary>
        /// Draws the text with its top left corner on the place, scaled to the text height.
        /// </summary>
        public static void DrawTopLeftText(CustomSpriteBatch g, SpriteFont Font, string Text, Vector2 ReferenceTopLeft, float ReferenceTextHeight, Color TextColor)
        {
            float TextScale = GetTextScale(Font, ReferenceTextHeight);
            g.DrawString(Font, Text, GetScreenPosition(ReferenceTopLeft), TextColor, 0f, Vector2.Zero, TextScale, SpriteEffects.None, 0f);
        }

        /// <summary>
        /// The original scales a string to its height by its font's cells, the tallest glyph before cropping, as each glyph keeps its cell's height.
        /// </summary>
        public static float GetTextScale(SpriteFont Font, float ReferenceTextHeight)
        {
            return ReferenceTextHeight * GetScreenScale() / GetCellHeight(Font);
        }

        public static float GetCellHeight(SpriteFont Font)
        {
            int CellHeight = 1;
            foreach (SpriteFont.Glyph ActiveGlyph in Font.Glyphs)
            {
                if (ActiveGlyph.Cropping.Height > CellHeight)
                {
                    CellHeight = ActiveGlyph.Cropping.Height;
                }
            }

            return CellHeight;
        }

        /// <summary>
        /// The text's width in the original's pixels at the text height.
        /// </summary>
        public static float GetReferenceTextWidth(SpriteFont Font, string Text, float ReferenceTextHeight)
        {
            return Font.MeasureString(Text).X * ReferenceTextHeight / GetCellHeight(Font);
        }

        /// <summary>
        /// The text's words in lines no wider than the box in the original's pixels at the text height, as a label wraps its string.
        /// A word wider than the box stays alone on its line.
        /// </summary>
        public static List<string> GetListWrappedLine(SpriteFont Font, string Text, float ReferenceTextHeight, float ReferenceBoxWidth)
        {
            List<string> ListLine = new List<string>();
            string Line = string.Empty;
            foreach (string Word in Text.Split(' '))
            {
                if (Word.Length == 0)
                {
                    continue;
                }

                string LongerLine = Word;
                if (Line.Length > 0)
                {
                    LongerLine = Line + " " + Word;
                }

                if (Line.Length > 0 && GetReferenceTextWidth(Font, LongerLine, ReferenceTextHeight) > ReferenceBoxWidth)
                {
                    ListLine.Add(Line);
                    Line = Word;
                }
                else
                {
                    Line = LongerLine;
                }
            }

            ListLine.Add(Line);
            return ListLine;
        }
    }
}
