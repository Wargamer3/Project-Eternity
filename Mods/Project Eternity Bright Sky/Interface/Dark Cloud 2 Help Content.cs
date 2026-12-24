namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Where the pages of the main menu's Help are: a movie for most of them, pictures for the two about the icons and the power up items.
    /// </summary>
    public static class DarkCloud2HelpContent
    {
        public const string MenuScriptName = "manual.cfg";
        public const string BackPictureName = "op_bg";
        public const string WindowPictureName = "mn";
        public const string PagePictureStart = "help";
        public const string PagePictureMiddle = "_";
        public const string MovieNameStart = "VTUTO";
        public const int MovieCount = 44;

        public const int IconsEntry = 21;
        public const int PowerUpItemsEntry = 22;
        private const int LateMovieEntry = 20;
        private const int LateMovie = 44;
        private const int FirstShiftedEntry = 23;
        private const int EntryShift = 2;

        /// <summary>
        /// The movie of an entry that has one: the twenty first ones are in order, the next is the last movie, and the two pages of pictures take no number.
        /// </summary>
        public static int GetMovieNumber(int Entry)
        {
            if (Entry == LateMovieEntry)
            {
                return LateMovie;
            }

            if (Entry >= FirstShiftedEntry)
            {
                return Entry - EntryShift;
            }

            return Entry + 1;
        }

        public static bool IsPicture(int Entry)
        {
            return Entry == IconsEntry || Entry == PowerUpItemsEntry;
        }

        public static string GetPagePictureName(int Entry, int Page)
        {
            return PagePictureStart + Entry + PagePictureMiddle + Page;
        }
    }
}
