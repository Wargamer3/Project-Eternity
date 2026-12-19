using System.IO;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One row of the game's GaijiDataTbl: a character of the message font, its rectangle in the gaiji sheet, where it sits in its cells
    /// and how many cells it takes. Letter is the character a message writes with it, or NoLetter for an icon.
    /// </summary>
    public class GaijiGlyph
    {
        public const char NoLetter = '\0';

        public readonly int Code;
        public readonly int U;
        public readonly int V;
        public readonly int Width;
        public readonly int Height;
        public readonly int OffsetX;
        public readonly int OffsetY;
        public readonly int Cells;
        public readonly char Letter;

        public GaijiGlyph(int Code, int U, int V, int Width, int Height, int OffsetX, int OffsetY, int Cells, char Letter)
        {
            this.Code = Code;
            this.U = U;
            this.V = V;
            this.Width = Width;
            this.Height = Height;
            this.OffsetX = OffsetX;
            this.OffsetY = OffsetY;
            this.Cells = Cells;
            this.Letter = Letter;
        }

        public GaijiGlyph(BinaryReader BR)
        {
            Code = BR.ReadInt16();
            U = BR.ReadInt16();
            V = BR.ReadInt16();
            Width = BR.ReadInt16();
            Height = BR.ReadInt16();
            OffsetX = BR.ReadInt16();
            OffsetY = BR.ReadInt16();
            Cells = BR.ReadInt16();
            Letter = BR.ReadChar();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write((short)Code);
            BW.Write((short)U);
            BW.Write((short)V);
            BW.Write((short)Width);
            BW.Write((short)Height);
            BW.Write((short)OffsetX);
            BW.Write((short)OffsetY);
            BW.Write((short)Cells);
            BW.Write(Letter);
        }
    }
}
