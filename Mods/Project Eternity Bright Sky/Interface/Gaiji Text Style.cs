namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// How a message window of the game (ClsMes) lays out and draws its text: the size of a character cell, which half of the gaiji
    /// sheet its letters come from, the outline behind them and the colour of text that sets none.
    /// </summary>
    public class GaijiTextStyle
    {
        /// <summary>
        /// Myset2DSprite_Fuchi: no outline; a white or black copy one pixel down and right at a quarter opacity; four black copies two
        /// pixels away (FuchiTbl_E); a grey copy then a black one, one and two pixels down and right.
        /// </summary>
        public enum Edges { None, White, Black, Table, Double }

        public readonly int CharWidth;
        public readonly int CharHeight;
        public readonly bool IsNarrowSet;
        public readonly bool IsNarrowLetters;
        public readonly Edges Edge;
        public readonly int DefaultColor;

        /// <summary>
        /// IsNarrowSet takes the letters from the right half of the sheet (narrow_gaiji_set 2, every US menu window); a cell narrower than
        /// 11 does too. IsNarrowLetters (narrow_gaiji) gives i, l and the apostrophe a width of 5. DefaultColor is a palette entry of
        /// FontColorTbl, such as GaijiFont.White.
        /// </summary>
        public GaijiTextStyle(int CharWidth, int CharHeight, bool IsNarrowSet, bool IsNarrowLetters, Edges Edge, int DefaultColor)
        {
            this.CharWidth = CharWidth;
            this.CharHeight = CharHeight;
            this.IsNarrowSet = IsNarrowSet;
            this.IsNarrowLetters = IsNarrowLetters;
            this.Edge = Edge;
            this.DefaultColor = DefaultColor;
        }
    }
}
