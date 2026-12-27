namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The one-byte text (ISO 8859-1) of the game's scripts and tables, by its number: the Xbox's framework has no name for it.
    /// </summary>
    public static class LatinText
    {
        private const int CodePage = 28591;

        public static readonly System.Text.Encoding Encoding = System.Text.Encoding.GetEncoding(CodePage);
    }
}
