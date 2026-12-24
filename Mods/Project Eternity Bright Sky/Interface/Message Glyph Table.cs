using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// fonttbl: the characters Dark Cloud 2's message font draws, the Shift-JIS code of each glyph in order. The first glyphs are the half-width
    /// ones, a single byte padded with a space.
    /// </summary>
    public class MessageGlyphTable
    {
        public const int NoGlyph = -1;
        private const int TableHeaderSize = 8;
        private const byte HalfWidthPadding = 0x20;

        private readonly Dictionary<int, int> DicGlyphByCode;
        private readonly List<int> ListCodeByGlyph;
        private readonly Encoding ShiftJis;
        private readonly byte[] ArrayCharacterByte;
        private readonly char[] ArrayCharacter;
        private readonly int HalfWidthCount;

        /// <summary>
        /// The half-width count, the first kanji, the glyph count, then each glyph's big-endian Shift-JIS code. The first glyph that has a code
        /// keeps it (GetFontNo's search finds one). A missing file is added to ListLoadError.
        /// </summary>
        public MessageGlyphTable(List<string> ListLoadError)
        {
            DicGlyphByCode = new Dictionary<int, int>();
            ListCodeByGlyph = new List<int>();
            ShiftJis = CodePagesEncodingProvider.Instance.GetEncoding(932);
            ArrayCharacterByte = new byte[4];
            ArrayCharacter = new char[1];
            HalfWidthCount = 0;
            string TablePath = BrightSky2Content.DataPath + BrightSky2Content.FontTablePath;
            if (!File.Exists(TablePath))
            {
                ListLoadError.Add("Missing " + TablePath);
                return;
            }

            byte[] ArrayTable = File.ReadAllBytes(TablePath);
            HalfWidthCount = BitConverter.ToUInt16(ArrayTable, 0);
            int GlyphCount = BitConverter.ToUInt16(ArrayTable, 4);
            for (int G = 0; G < GlyphCount && TableHeaderSize + G * 2 + 1 < ArrayTable.Length; ++G)
            {
                int Code = (ArrayTable[TableHeaderSize + G * 2] << 8) | ArrayTable[TableHeaderSize + G * 2 + 1];
                ListCodeByGlyph.Add(Code);
                if (!DicGlyphByCode.ContainsKey(Code))
                {
                    DicGlyphByCode.Add(Code, G);
                }
            }
        }

        /// <summary>
        /// The character a glyph of a message (.mes) draws, by its code in the table, or the empty text when the table has no such glyph.
        /// </summary>
        public string GetGlyphText(int Glyph)
        {
            if (Glyph < 0 || Glyph >= ListCodeByGlyph.Count)
            {
                return string.Empty;
            }

            int Code = ListCodeByGlyph[Glyph];
            ArrayCharacterByte[0] = (byte)(Code >> 8);
            if ((Code & 0xFF) == HalfWidthPadding)
            {
                return ShiftJis.GetString(ArrayCharacterByte, 0, 1);
            }

            ArrayCharacterByte[1] = (byte)(Code & 0xFF);
            return ShiftJis.GetString(ArrayCharacterByte, 0, 2);
        }

        /// <summary>
        /// GetHalfFontNo or GetFontNo: the glyph of a character, by its Shift-JIS code (a single byte padded with a space), or NoGlyph.
        /// </summary>
        public int GetGlyph(char Character)
        {
            ArrayCharacter[0] = Character;
            int ByteCount = ShiftJis.GetBytes(ArrayCharacter, 0, 1, ArrayCharacterByte, 0);
            int Code;
            if (ByteCount == 1)
            {
                Code = (ArrayCharacterByte[0] << 8) | HalfWidthPadding;
            }
            else if (ByteCount == 2)
            {
                Code = (ArrayCharacterByte[0] << 8) | ArrayCharacterByte[1];
            }
            else
            {
                return NoGlyph;
            }

            int Glyph;
            if (DicGlyphByCode.TryGetValue(Code, out Glyph))
            {
                return Glyph;
            }

            return NoGlyph;
        }

        public bool IsHalfWidth(int Glyph)
        {
            return Glyph >= 0 && Glyph < HalfWidthCount;
        }
    }
}
