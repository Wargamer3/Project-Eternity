using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The game's message font: the glyphs of GaijiDataTbl, drawn from the gaiji sheet as ClsMes::DrawMesWin draws them. Each character takes
    /// its cells (char_width each), is centred in them and drawn 3 pixels higher; letters get the window's outline first, then their colour.
    /// A tilde followed by a hex digit sets the colour of the text after it, the way the messages' codes -0x400 to -0x3F1 do: ~0 goes back to the
    /// window's default colour, ~1 to ~E pick that entry of FontColorTbl (~3 yellow, ~4 cyan, ~7 gold). ~F is the red of the important words (code
    /// -0x301), which goes from bright to dark and back.
    /// The icons (the pad's buttons and the like, codes -0x300 to -0x2E0) have no letter: a text writes one as a private-use character,
    /// U+E000 plus its code's distance from -0x300 (GetIconLetter), and it is drawn in its own colours. A shift of 0 to 255 to the right, which draws
    /// nothing, is U+E100 plus its width (GetShiftLetter).
    /// </summary>
    public class GaijiFont
    {
        public const string FileExtension = ".bsf";
        public const string FontPath = BrightSkyContent.InterfacePath + "gaiji" + FileExtension;
        public const char ColorMark = '~';
        public const int DefaultColor = 0;
        public const int Brown = 1;
        public const int White = 2;
        public const int Yellow = 3;
        public const int Cyan = 4;
        public const int Green = 5;
        public const int Gold = 7;
        public const int Grey = 8;
        public const int Red = 15;
        public const int ScreenLift = 3;

        public const int FirstIconCode = -0x300;
        public const int FirstLetterCode = -0x2DF;

        private const char IconLetterBase = '\uE000';
        private const char ShiftLetterBase = '\uE100';
        private const int ShiftLetterCount = 0x100;
        private const string ColorDigits = "0123456789ABCDEF";
        private const int NarrowSetShift = 0x80;
        private const int NarrowCellWidth = 11;
        private const int NarrowLetterWidth = 5;
        private const int NarrowLetterShift = 3;
        private const int NarrowCodeI = -0x2BD;
        private const int NarrowCodeL = -0x2BA;
        private const int NarrowCodeApostrophe = -0x2AB;
        private const int ShortCellHeight = 0x14;
        private const int SingleEdgeAlpha = 0x40;
        private const int TableEdgeDistance = 2;
        private const float EdgeDepth = 0.05f;
        private const int DoubleEdgeGrey = 0x40;
        private const int WideScale = 2;

        /// <summary>
        /// DrawGaijiFont's red for the code -0x301, dark for 28 pictures of every 56 (DrawMesWin's blink).
        /// </summary>
        private const int DarkRed = 0x40;
        private const int DarkRedRest = 0x11;
        private const double RedBlinkSeconds = 28d / 60d;

        /// <summary>
        /// The empty texels around each letter of the spread picture, and its letters to a row.
        /// </summary>
        private const int LetterMargin = 2;
        private const int SpreadLettersPerRow = 16;

        /// <summary>
        /// DrawGaijiFont's colour of each FontColorTbl entry on the PS2 scale: 0 has none and falls to the dark default. The last is the bright red, which
        /// the table does not hold.
        /// </summary>
        private static readonly int[] ArrayColorRed;
        private static readonly int[] ArrayColorGreen;
        private static readonly int[] ArrayColorBlue;

        /// <summary>
        /// The dungeon menu's help window and leave question (CommonMenuMes1 to 3 after Preset(MES_PRESET_SYSTEM)): 11 by 20 cells, the narrow
        /// set, a black outline, white.
        /// </summary>
        public static readonly GaijiTextStyle MenuStyle;

        /// <summary>
        /// The item and weapon pages' names and descriptions (AtoraNameMes, Btl_InitWeaponSelect): 11 by 20 cells, the narrow set with narrow
        /// i, l and apostrophe, no outline, white.
        /// </summary>
        public static readonly GaijiTextStyle ItemStyle;

        /// <summary>
        /// The names over a page (AtoraNameMes after Preset(MES_PRESET_NAME)): 11 by 20 cells, the narrow set, the four-way
        /// black outline, gold.
        /// </summary>
        public static readonly GaijiTextStyle MenuNameStyle;

        /// <summary>
        /// The towns' help lines, building and fishing (EditSystemMes): 11 by 20 cells, the four-way black outline, white.
        /// </summary>
        public static readonly GaijiTextStyle TownHelpStyle;

        /// <summary>
        /// The name of the part under the building mode's cursor (EditNameMes): 11 by 20 cells, the four-way black outline, gold.
        /// </summary>
        public static readonly GaijiTextStyle PartNameStyle;

        /// <summary>
        /// The character's name on the tab of its panel on the item page (CommonMenuMes3 after InitItemMode): 12 by 20 cells, the narrow set,
        /// the four-way black outline, gold.
        /// </summary>
        public static readonly GaijiTextStyle TabNameStyle;

        /// <summary>
        /// The weapons' names on the weapon page (AtoraNameMes after Btl_InitWeaponSelect's Preset(MES_PRESET_NAME)): 11 by 20 cells, the narrow set with
        /// narrow i, l and apostrophe, the four-way black outline, gold.
        /// </summary>
        public static readonly GaijiTextStyle WeaponNameStyle;

        /// <summary>
        /// The line under the dungeon entrance's boards (CommonMenuMes2 of MENU_MES_SET_DUNGEON_ENTER): 12 by 20 cells, the narrow set, a black
        /// outline, white.
        /// </summary>
        public static readonly GaijiTextStyle EntranceStyle;

        /// <summary>
        /// The prizes' names on the fishing point exchange (AtoraNameMes after ReadyFishingExchange): 11 by 20 cells, the narrow set with narrow i, l
        /// and apostrophe, the double shadow, white.
        /// </summary>
        public static readonly GaijiTextStyle PrizeNameStyle;

        /// <summary>
        /// The dungeon's message window (DngMes1): 11 by 22 cells, no outline, white.
        /// </summary>
        public static readonly GaijiTextStyle MessageStyle;

        /// <summary>
        /// The monster name over a monster (CharaNameMes, Preset(MES_PRESET_NAME)): 11 by 22 cells, the four-way black outline, gold.
        /// </summary>
        public static readonly GaijiTextStyle NameStyle;

        /// <summary>
        /// The event script's message window (window 1, BtEventMes0): 12 by 20 cells, no outline. The game writes it brown in a light speech
        /// bubble; Bright Sky draws the dark stay frame instead, so its text is white.
        /// </summary>
        public static readonly GaijiTextStyle EventStyle;

        /// <summary>
        /// A talk balloon's letters (EditMes1: 11 by 20, no edge, clut 1).
        /// </summary>
        public static readonly GaijiTextStyle BalloonStyle;

        /// <summary>
        /// A shopkeeper's balloon's letters (CommonMenuMes3, English: 12 by 20, clut 1).
        /// </summary>
        public static readonly GaijiTextStyle ShopBalloonStyle;

        /// <summary>
        /// The East King's memories (EastKingMsgCls, English): 14 by 22 cells, the four-way black outline, white.
        /// </summary>
        public static readonly GaijiTextStyle MemoryStyle;

        /// <summary>
        /// The Manuals page (SetManualMsgBuffer, Preset(MES_PRESET_NAME)): 11 by 22 cells, the narrow set, the four-way black outline, gold.
        /// </summary>
        public static readonly GaijiTextStyle ManualStyle;

        public readonly List<GaijiGlyph> ListGlyph;
        private readonly Dictionary<char, GaijiGlyph> DicGlyphByLetter;

        /// <summary>
        /// Where each rectangle of the game's picture stands in the spread one.
        /// </summary>
        private readonly Dictionary<Rectangle, Rectangle> DicSpreadRectangle;
        private Texture2D SourceSheet;
        private Texture2D SpreadSheet;

        static GaijiFont()
        {
            ArrayColorRed = new int[] { 0x28, 0x22, 0x5F, 0x5E, 0x20, 0x20, 0x22, 0x73, 0x47, 0x47, 0x47, 0x47, 0x47, 0x47, 0x47, 0x7F };
            ArrayColorGreen = new int[] { 0x28, 0x20, 0x5F, 0x5E, 0x5E, 0x5E, 0x20, 0x67, 0x47, 0x47, 0x47, 0x47, 0x47, 0x47, 0x47, 0x22 };
            ArrayColorBlue = new int[] { 0x20, 0x18, 0x5F, 0x20, 0x5E, 0x20, 0x18, 0x33, 0x47, 0x47, 0x47, 0x47, 0x47, 0x47, 0x47, 0x22 };

            MenuStyle = new GaijiTextStyle(11, 20, true, false, GaijiTextStyle.Edges.Black, White);
            ItemStyle = new GaijiTextStyle(11, 20, true, true, GaijiTextStyle.Edges.None, White);
            MenuNameStyle = new GaijiTextStyle(11, 20, true, false, GaijiTextStyle.Edges.Table, Gold);
            TownHelpStyle = new GaijiTextStyle(11, 20, false, false, GaijiTextStyle.Edges.Table, White);
            PartNameStyle = new GaijiTextStyle(11, 20, false, false, GaijiTextStyle.Edges.Table, Gold);
            TabNameStyle = new GaijiTextStyle(12, 20, true, false, GaijiTextStyle.Edges.Table, Gold);
            WeaponNameStyle = new GaijiTextStyle(11, 20, true, true, GaijiTextStyle.Edges.Table, Gold);
            EntranceStyle = new GaijiTextStyle(12, 20, true, false, GaijiTextStyle.Edges.Black, White);
            PrizeNameStyle = new GaijiTextStyle(11, 20, true, true, GaijiTextStyle.Edges.Double, White);
            MessageStyle = new GaijiTextStyle(11, 22, false, false, GaijiTextStyle.Edges.None, White);
            NameStyle = new GaijiTextStyle(11, 22, false, false, GaijiTextStyle.Edges.Table, Gold);
            EventStyle = new GaijiTextStyle(12, 20, false, false, GaijiTextStyle.Edges.None, White);
            BalloonStyle = new GaijiTextStyle(MessageBubble.CharWidth, MessageBubble.CharHeight, false, false, GaijiTextStyle.Edges.None, Brown);
            ShopBalloonStyle = new GaijiTextStyle(ShopKeeper.LetterWidth, MessageBubble.CharHeight, false, false, GaijiTextStyle.Edges.None, Brown);
            MemoryStyle = new GaijiTextStyle(14, 22, false, false, GaijiTextStyle.Edges.Table, White);
            ManualStyle = new GaijiTextStyle(11, 22, true, false, GaijiTextStyle.Edges.Table, Gold);
        }

        /// <summary>
        /// An empty font, for the import to fill and save.
        /// </summary>
        public GaijiFont()
        {
            ListGlyph = new List<GaijiGlyph>();
            DicGlyphByLetter = new Dictionary<char, GaijiGlyph>();
            DicSpreadRectangle = new Dictionary<Rectangle, Rectangle>();
            SourceSheet = null;
            SpreadSheet = null;
        }

        /// <summary>
        /// The glyphs the import wrote to FontPath.
        /// </summary>
        public GaijiFont(string FontPath)
        {
            ListGlyph = new List<GaijiGlyph>();
            DicGlyphByLetter = new Dictionary<char, GaijiGlyph>();
            DicSpreadRectangle = new Dictionary<Rectangle, Rectangle>();
            SourceSheet = null;
            SpreadSheet = null;

            FileStream FS = new FileStream(FontPath, FileMode.Open, FileAccess.Read);
            BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);
            int ListGlyphCount = BR.ReadInt32();
            for (int G = 0; G < ListGlyphCount; ++G)
            {
                ListGlyph.Add(new GaijiGlyph(BR));
            }

            BR.Close();
            FS.Close();

            foreach (GaijiGlyph ActiveGlyph in ListGlyph)
            {
                char Letter = ActiveGlyph.Letter;
                if (Letter == GaijiGlyph.NoLetter && IsIconCode(ActiveGlyph.Code))
                {
                    Letter = GetIconLetter(ActiveGlyph.Code);
                }

                if (Letter != GaijiGlyph.NoLetter && !DicGlyphByLetter.ContainsKey(Letter))
                {
                    DicGlyphByLetter.Add(Letter, ActiveGlyph);
                }
            }
        }

        public static bool IsIconCode(int Code)
        {
            return Code >= FirstIconCode && Code < FirstLetterCode;
        }

        /// <summary>
        /// The character a text writes an icon with.
        /// </summary>
        public static char GetIconLetter(int Code)
        {
            return (char)(IconLetterBase + Code - FirstIconCode);
        }

        /// <summary>
        /// The character a text moves what follows to the right with, by Width.
        /// </summary>
        public static char GetShiftLetter(int Width)
        {
            return (char)(ShiftLetterBase + Width);
        }

        /// <summary>
        /// The mark that sets the colour of the text after it to an entry of FontColorTbl.
        /// </summary>
        public static string GetColorMark(int ColorIndex)
        {
            return ColorMark.ToString() + ColorDigits[ColorIndex];
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(ListGlyph.Count);
            foreach (GaijiGlyph ActiveGlyph in ListGlyph)
            {
                ActiveGlyph.Save(BW);
            }
        }

        /// <summary>
        /// The glyph a message draws for Letter, or null for a space or a character the font does not have.
        /// </summary>
        public GaijiGlyph GetGlyph(char Letter)
        {
            GaijiGlyph Glyph;
            if (DicGlyphByLetter.TryGetValue(Letter, out Glyph))
            {
                return Glyph;
            }

            return null;
        }

        /// <summary>
        /// GetGaijiW: how far a character moves the next one. A glyph takes its cells; a space or a character without a glyph takes one cell.
        /// </summary>
        public int GetAdvance(char Letter, GaijiTextStyle Style)
        {
            if (Letter >= ShiftLetterBase && Letter < ShiftLetterBase + ShiftLetterCount)
            {
                return Letter - ShiftLetterBase;
            }

            GaijiGlyph Glyph = GetGlyph(Letter);
            if (Glyph == null)
            {
                return Style.CharWidth;
            }

            if (Style.IsNarrowLetters && (Glyph.Code == NarrowCodeI || Glyph.Code == NarrowCodeL || Glyph.Code == NarrowCodeApostrophe))
            {
                return NarrowLetterWidth;
            }

            return Style.CharWidth * Glyph.Cells;
        }

        /// <summary>
        /// The characters a message counts to size its window (NeedMesWinWH): every one of Text, a shift as one, colour marks left out.
        /// </summary>
        public static int CountColumns(string Text)
        {
            int Count = 0;
            for (int L = 0; L < Text.Length; ++L)
            {
                if (IsColorMark(Text, L))
                {
                    ++L;
                    continue;
                }

                ++Count;
            }

            return Count;
        }

        /// <summary>
        /// Text up to its Count first characters, counted as CountColumns does, its colour marks kept.
        /// </summary>
        public static string GetFirstColumns(string Text, int Count)
        {
            int ColumnsLeft = Count;
            for (int L = 0; L < Text.Length; ++L)
            {
                if (IsColorMark(Text, L))
                {
                    ++L;
                    continue;
                }

                if (ColumnsLeft <= 0)
                {
                    return Text.Substring(0, L);
                }

                --ColumnsLeft;
            }

            return Text;
        }

        /// <summary>
        /// The lines of Text, each starting in the colour the one before it ends in.
        /// </summary>
        public static string[] SplitLines(string Text)
        {
            string[] ArrayLine = Text.Replace("\r", string.Empty).Split('\n');
            string CarriedMark = string.Empty;
            for (int L = 0; L < ArrayLine.Length; ++L)
            {
                string LineMark = CarriedMark;
                CarriedMark = GetLastColorMark(ArrayLine[L], CarriedMark);
                ArrayLine[L] = LineMark + ArrayLine[L];
            }

            return ArrayLine;
        }

        /// <summary>
        /// The width of the widest line of Text, colour marks left out.
        /// </summary>
        public int MeasureWidth(string Text, GaijiTextStyle Style)
        {
            int Width = 0;
            int LineWidth = 0;
            for (int L = 0; L < Text.Length; ++L)
            {
                if (IsColorMark(Text, L))
                {
                    ++L;
                    continue;
                }

                if (Text[L] == '\n')
                {
                    LineWidth = 0;
                    continue;
                }

                LineWidth += GetAdvance(Text[L], Style);
                if (LineWidth > Width)
                {
                    Width = LineWidth;
                }
            }

            return Width;
        }

        /// <summary>
        /// Text cut into lines no wider than Width: at its line breaks, then between words where a line would run past Width.
        /// A colour mark carries over to the next line.
        /// </summary>
        public List<string> FitToWidth(string Text, int Width, GaijiTextStyle Style)
        {
            List<string> ListLine = new List<string>();
            string CarriedMark = string.Empty;
            foreach (string Paragraph in Text.Split('\n'))
            {
                StringBuilder ActiveLine = new StringBuilder(CarriedMark);
                bool IsLineEmpty = true;
                foreach (string Word in Paragraph.Split(' '))
                {
                    if (!IsLineEmpty && MeasureWidth(ActiveLine.ToString() + " " + Word, Style) > Width)
                    {
                        ListLine.Add(ActiveLine.ToString());
                        ActiveLine = new StringBuilder(CarriedMark);
                        IsLineEmpty = true;
                    }

                    if (!IsLineEmpty)
                    {
                        ActiveLine.Append(' ');
                    }

                    ActiveLine.Append(Word);
                    IsLineEmpty = false;
                    CarriedMark = GetLastColorMark(Word, CarriedMark);
                }

                ListLine.Add(ActiveLine.ToString());
            }

            return ListLine;
        }

        public void DrawText(CustomSpriteBatch g, Texture2D Sheet, string Text, int X, int Y, GaijiTextStyle Style, int Alpha)
        {
            DrawText(g, Sheet, Text, X, Y, Style, Style.DefaultColor, Alpha);
        }

        /// <summary>
        /// DrawMesWin's text pass for Text laid out from X, Y (the window's text_x, text_y) as MakeMesWinTbl lays it out: a line break goes back
        /// to X and down a cell. WindowColor is the window's default colour (clut_default) and Alpha its edge_alpha, which caps every pass.
        /// Sheet is the gaiji picture, premultiplied.
        /// </summary>
        public void DrawText(CustomSpriteBatch g, Texture2D Sheet, string Text, int X, int Y, GaijiTextStyle Style, int WindowColor, int Alpha)
        {
            DrawText(g, Sheet, Text, X, Y, Style, WindowColor, Alpha, false);
        }

        /// <summary>
        /// The same, IsWide drawing the letters at twice their colour (DrawGaijiFont's wide pass for the rows a cursor does or does not stand on).
        /// </summary>
        public void DrawText(CustomSpriteBatch g, Texture2D Sheet, string Text, int X, int Y, GaijiTextStyle Style, int WindowColor, int Alpha, bool IsWide)
        {
            if (Sheet != SourceSheet && Sheet != null)
            {
                SpreadLetters(Sheet);
            }

            int ColorIndex = WindowColor;
            int LineX = 0;
            int LineY = 0;
            for (int L = 0; L < Text.Length; ++L)
            {
                char Letter = Text[L];
                if (IsColorMark(Text, L))
                {
                    ColorIndex = ColorDigits.IndexOf(char.ToUpperInvariant(Text[L + 1]));
                    if (ColorIndex == DefaultColor)
                    {
                        ColorIndex = WindowColor;
                    }

                    ++L;
                    continue;
                }

                if (Letter == '\n')
                {
                    LineX = 0;
                    LineY += Style.CharHeight;
                    continue;
                }

                GaijiGlyph Glyph = GetGlyph(Letter);
                if (Glyph != null)
                {
                    DrawGlyph(g, Sheet, Glyph, X + LineX, Y + LineY, Style, ColorIndex, Alpha, IsWide);
                }

                LineX += GetAdvance(Letter, Style);
            }
        }

        /// <summary>
        /// The letters touch each other in the game's picture, which it draws texel for texel. Drawn larger, a letter takes a line of those beside it
        /// (the foot of the p over the y): each is drawn from a picture where nothing stands around it.
        /// </summary>
        private void SpreadLetters(Texture2D Sheet)
        {
            SourceSheet = Sheet;
            DicSpreadRectangle.Clear();
            if (SpreadSheet != null)
            {
                SpreadSheet.Dispose();
                SpreadSheet = null;
            }

            Rectangle SheetBounds = new Rectangle(0, 0, Sheet.Width, Sheet.Height);
            List<Rectangle> ListSource = new List<Rectangle>();
            int CellWidth = 0;
            int CellHeight = 0;
            foreach (GaijiGlyph ActiveGlyph in ListGlyph)
            {
                AddSource(ListSource, SheetBounds, new Rectangle(ActiveGlyph.U, ActiveGlyph.V, ActiveGlyph.Width, ActiveGlyph.Height));
                if (ActiveGlyph.Code >= FirstLetterCode)
                {
                    AddSource(ListSource, SheetBounds, new Rectangle(ActiveGlyph.U + NarrowSetShift, ActiveGlyph.V, ActiveGlyph.Width, ActiveGlyph.Height));
                }

                CellWidth = Math.Max(CellWidth, ActiveGlyph.Width + 2 * LetterMargin);
                CellHeight = Math.Max(CellHeight, ActiveGlyph.Height + 2 * LetterMargin);
            }

            if (ListSource.Count == 0)
            {
                return;
            }

            Color[] ArraySourceTexel = new Color[Sheet.Width * Sheet.Height];
            Sheet.GetData(ArraySourceTexel);
            int SpreadWidth = CellWidth * SpreadLettersPerRow;
            int SpreadHeight = CellHeight * ((ListSource.Count + SpreadLettersPerRow - 1) / SpreadLettersPerRow);
            Color[] ArrayTexel = new Color[SpreadWidth * SpreadHeight];
            for (int S = 0; S < ListSource.Count; ++S)
            {
                Rectangle Source = ListSource[S];
                int Left = S % SpreadLettersPerRow * CellWidth + LetterMargin;
                int Top = S / SpreadLettersPerRow * CellHeight + LetterMargin;
                for (int Y = 0; Y < Source.Height; ++Y)
                {
                    Array.Copy(ArraySourceTexel, (Source.Y + Y) * Sheet.Width + Source.X, ArrayTexel, (Top + Y) * SpreadWidth + Left, Source.Width);
                }

                DicSpreadRectangle.Add(Source, new Rectangle(Left, Top, Source.Width, Source.Height));
            }

            SpreadSheet = new Texture2D(Sheet.GraphicsDevice, SpreadWidth, SpreadHeight);
            SpreadSheet.SetData(ArrayTexel);
        }

        private static void AddSource(List<Rectangle> ListSource, Rectangle SheetBounds, Rectangle Source)
        {
            if (Source.Width > 0 && Source.Height > 0 && SheetBounds.Contains(Source) && !ListSource.Contains(Source))
            {
                ListSource.Add(Source);
            }
        }

        private void DrawGlyph(CustomSpriteBatch g, Texture2D Sheet, GaijiGlyph Glyph, int CellX, int CellY, GaijiTextStyle Style, int ColorIndex, int Alpha,
            bool IsWide)
        {
            bool IsLetter = Glyph.Code >= FirstLetterCode;
            int U = Glyph.U;
            if (IsLetter && (Style.IsNarrowSet || Style.CharWidth < NarrowCellWidth))
            {
                U += NarrowSetShift;
            }

            int OffsetX = (Style.CharWidth * Glyph.Cells - Glyph.Width) / 2 + Glyph.OffsetX;
            if (Style.IsNarrowLetters && (Glyph.Code == NarrowCodeI || Glyph.Code == NarrowCodeL))
            {
                OffsetX -= NarrowLetterShift;
            }

            int OffsetY = (Style.CharHeight - Glyph.Height) / 2 + Glyph.OffsetY;
            if (Style.CharHeight == ShortCellHeight)
            {
                OffsetY += 1;
            }

            int ScreenX = CellX + OffsetX;
            int ScreenY = CellY + OffsetY - ScreenLift;
            Rectangle Source = new Rectangle(U, Glyph.V, Glyph.Width, Glyph.Height);
            Rectangle SpreadSource;
            if (DicSpreadRectangle.TryGetValue(Source, out SpreadSource))
            {
                Sheet = SpreadSheet;
                Source = SpreadSource;
            }

            if (!IsLetter)
            {
                DrawPass(g, Sheet, Source, ScreenX, ScreenY, BrightSkyInterface.GetAlpha(Math.Min(Alpha, BrightSkyInterface.FullIntensity)));
                return;
            }

            DrawEdge(g, Sheet, Source, ScreenX, ScreenY, Style.Edge, Alpha);

            if (ColorIndex < 0 || ColorIndex >= ArrayColorRed.Length)
            {
                ColorIndex = DefaultColor;
            }

            int Scale = 1;
            if (IsWide)
            {
                Scale = WideScale;
            }

            int LetterRed = ArrayColorRed[ColorIndex];
            int LetterGreen = ArrayColorGreen[ColorIndex];
            int LetterBlue = ArrayColorBlue[ColorIndex];
            if (ColorIndex == Red && (long)(Constants.TotalGameTime / RedBlinkSeconds) % 2 != 0)
            {
                LetterRed = DarkRed;
                LetterGreen = DarkRedRest;
                LetterBlue = DarkRedRest;
            }

            DrawPass(g, Sheet, Source, ScreenX, ScreenY, BrightSkyInterface.GetColor(LetterRed * Scale, LetterGreen * Scale, LetterBlue * Scale,
                Math.Min(Alpha, BrightSkyInterface.FullIntensity)));
        }

        /// <summary>
        /// Myset2DSprite_Fuchi: the outline passes drawn under a letter.
        /// </summary>
        private void DrawEdge(CustomSpriteBatch g, Texture2D Sheet, Rectangle Source, int ScreenX, int ScreenY, GaijiTextStyle.Edges Edge, int Alpha)
        {
            int SingleAlpha = Math.Min(Alpha, SingleEdgeAlpha);
            int FullAlpha = Math.Min(Alpha, BrightSkyInterface.FullIntensity);
            switch (Edge)
            {
                case GaijiTextStyle.Edges.White:
                    DrawEdgePass(g, Sheet, Source, ScreenX + 1, ScreenY + 1, BrightSkyInterface.GetColor(0xFF, 0xFF, 0xFF, SingleAlpha));
                    break;

                case GaijiTextStyle.Edges.Black:
                    DrawEdgePass(g, Sheet, Source, ScreenX + 1, ScreenY + 1, BrightSkyInterface.GetColor(0, 0, 0, SingleAlpha));
                    break;

                case GaijiTextStyle.Edges.Table:
                    Color TableColor = BrightSkyInterface.GetColor(0, 0, 0, FullAlpha);
                    DrawEdgePass(g, Sheet, Source, ScreenX, ScreenY - TableEdgeDistance, TableColor);
                    DrawEdgePass(g, Sheet, Source, ScreenX, ScreenY + TableEdgeDistance, TableColor);
                    DrawEdgePass(g, Sheet, Source, ScreenX + TableEdgeDistance, ScreenY, TableColor);
                    DrawEdgePass(g, Sheet, Source, ScreenX - TableEdgeDistance, ScreenY, TableColor);
                    break;

                case GaijiTextStyle.Edges.Double:
                    DrawEdgePass(g, Sheet, Source, ScreenX + 1, ScreenY + 1, BrightSkyInterface.GetColor(DoubleEdgeGrey, DoubleEdgeGrey, DoubleEdgeGrey, FullAlpha));
                    DrawEdgePass(g, Sheet, Source, ScreenX + 2, ScreenY + 2, BrightSkyInterface.GetColor(0, 0, 0, FullAlpha));
                    break;
            }
        }

        /// <summary>
        /// The edge stands behind its letter where a scene's box sorts its pictures by their depths.
        /// </summary>
        private void DrawEdgePass(CustomSpriteBatch g, Texture2D Sheet, Rectangle Source, int ScreenX, int ScreenY, Color PassColor)
        {
            g.Draw(Sheet, new Rectangle(ScreenX, ScreenY, Source.Width, Source.Height), Source, PassColor, 0f, Vector2.Zero, SpriteEffects.None, EdgeDepth);
        }

        private void DrawPass(CustomSpriteBatch g, Texture2D Sheet, Rectangle Source, int ScreenX, int ScreenY, Color PassColor)
        {
            g.Draw(Sheet, new Rectangle(ScreenX, ScreenY, Source.Width, Source.Height), Source, PassColor);
        }

        private static bool IsColorMark(string Text, int Index)
        {
            return Text[Index] == ColorMark && Index + 1 < Text.Length && ColorDigits.IndexOf(char.ToUpperInvariant(Text[Index + 1])) >= 0;
        }

        private static string GetLastColorMark(string Word, string PreviousMark)
        {
            string LastMark = PreviousMark;
            for (int W = 0; W < Word.Length; ++W)
            {
                if (IsColorMark(Word, W))
                {
                    LastMark = Word.Substring(W, 2);
                }
            }

            return LastMark;
        }
    }
}
