using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Dark Cloud 2's message font (CFont, ClsMes) for the English game: FontTex_1_0, 32 glyphs a row in cells of 16 by 20, and fonttbl_1,
    /// the Shift-JIS code of each glyph in order. The first glyphs (94) are the half-width ones, a single byte padded with a space; the rest
    /// are full width. Text is laid out as ClsMes::MakeMesWinTbl_str lays one line: a space moves 7 (font_w / 2), any other half-width glyph
    /// 8 (font_w times 0.55) and a full-width one 15 (font_w). A half-width glyph is drawn from the left half of its cell.
    /// </summary>
    public class MessageFont
    {
        public const int CellWidth = 16;
        public const int CellHeight = 20;
        public const int GlyphsPerRow = 32;

        /// <summary>
        /// ClsMes::ClsMes: font_w and font_h, the advance of a full-width glyph and the height of a line.
        /// </summary>
        public const int FontWidth = 15;
        public const int LineHeight = 24;

        /// <summary>
        /// SetHalfFontWPercent(-1) keeps 0.55 for every language but Japanese.
        /// </summary>
        public const float UsualHalfWidthRate = 0.55f;

        /// <summary>
        /// set2DSprite_Fuchi's FUCHI_OUTLINE_THICK: the glyph in black under each of these offsets.
        /// </summary>
        private static readonly Point[] ArrayThickOutlineOffset =
        {
            new Point(0, -1), new Point(0, 1), new Point(1, 0), new Point(-1, 0), new Point(-1, -1), new Point(-1, 1), new Point(1, -1),
            new Point(1, 1), new Point(0, -2), new Point(0, 2), new Point(2, 0), new Point(-2, 0),
        };

        public readonly Texture2D Sheet;
        private readonly MessageGlyphTable Glyphs;

        /// <summary>
        /// The font the import wrote. Without its picture or its table, nothing is drawn and the missing file is added to ListLoadError.
        /// </summary>
        public MessageFont(GraphicsDevice Device, List<string> ListLoadError)
        {
            Sheet = BrightSky2Interface.LoadSheet(Device, BrightSky2Content.GetTexturePath(BrightSky2Content.InterfaceTextureFolder, BrightSky2Content.FontPicture),
                ListLoadError);
            Glyphs = new MessageGlyphTable(ListLoadError);
        }

        /// <summary>
        /// The character a glyph of a message (.mes) draws, or the empty text when the font has no such glyph.
        /// </summary>
        public string GetGlyphText(int Glyph)
        {
            return Glyphs.GetGlyphText(Glyph);
        }

        /// <summary>
        /// How far the pen moves past a character (MakeMesWinTbl_str). A character the font lacks moves a full width.
        /// </summary>
        private int GetAdvance(char Character, int Glyph, float HalfWidthRate)
        {
            if (!Glyphs.IsHalfWidth(Glyph))
            {
                return FontWidth;
            }

            if (Character == ' ')
            {
                return FontWidth / 2;
            }

            return (int)(FontWidth * HalfWidthRate);
        }

        /// <summary>
        /// The width of one line of text (NeedMesWinWH's line_w).
        /// </summary>
        public int GetTextWidth(string Text)
        {
            return GetTextWidth(Text, UsualHalfWidthRate);
        }

        public int GetTextWidth(string Text, float HalfWidthRate)
        {
            int Width = 0;
            for (int C = 0; C < Text.Length; ++C)
            {
                Width += GetAdvance(Text[C], Glyphs.GetGlyph(Text[C]), HalfWidthRate);
            }

            return Width;
        }

        /// <summary>
        /// One line of text from X, Y in the batch's space (begun by the caller), as ClsMes::DrawFont draws a window without a frame:
        /// each glyph (CFont::DrawChar, 16 by 20, 8 wide for a half-width one) first in black at the thick outline's offsets, then in
        /// TextColor. Colours and Alpha are on the PS2 scale.
        /// </summary>
        public void DrawText(CustomSpriteBatch g, string Text, int X, int Y, int Red, int Green, int Blue, int Alpha)
        {
            DrawGlyphs(g, Text, X, Y, Red, Green, Blue, Alpha, true, UsualHalfWidthRate);
        }

        /// <summary>
        /// One line of text without the outline (FUCHI_NONE, as the general and the Yes and No windows set it).
        /// </summary>
        public void DrawPlainText(CustomSpriteBatch g, string Text, int X, int Y, int Red, int Green, int Blue, int Alpha)
        {
            DrawGlyphs(g, Text, X, Y, Red, Green, Blue, Alpha, false, UsualHalfWidthRate);
        }

        /// <summary>
        /// One line of text whose half-width letters move the pen by their own part of a letter (SetHalfFontWPercent).
        /// </summary>
        public void DrawGlyphs(CustomSpriteBatch g, string Text, int X, int Y, int Red, int Green, int Blue, int Alpha, bool IsOutlined, float HalfWidthRate)
        {
            if (Sheet == null)
            {
                return;
            }

            Color OutlineColor = BrightSkyInterface.GetColor(0, 0, 0, Alpha);
            Color TextColor = BrightSkyInterface.GetColor(Red, Green, Blue, Alpha);
            int PenX = X;
            for (int C = 0; C < Text.Length; ++C)
            {
                int Glyph = Glyphs.GetGlyph(Text[C]);
                if (Glyph != MessageGlyphTable.NoGlyph)
                {
                    Rectangle Source = new Rectangle((Glyph % GlyphsPerRow) * CellWidth, (Glyph / GlyphsPerRow) * CellHeight, CellWidth, CellHeight);
                    if (Glyphs.IsHalfWidth(Glyph))
                    {
                        Source.Width = CellWidth / 2;
                    }

                    for (int O = 0; IsOutlined && O < ArrayThickOutlineOffset.Length; ++O)
                    {
                        Rectangle Outline = new Rectangle(PenX + ArrayThickOutlineOffset[O].X, Y + ArrayThickOutlineOffset[O].Y, Source.Width, Source.Height);
                        g.Draw(Sheet, Outline, Source, OutlineColor);
                    }

                    g.Draw(Sheet, new Rectangle(PenX, Y, Source.Width, Source.Height), Source, TextColor);
                }

                PenX += GetAdvance(Text[C], Glyph, HalfWidthRate);
            }
        }
    }
}
