namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// Which match to play: where, and against whom.
    /// </summary>
    public sealed class MatchSetup
    {
        // Relative to the folder of the boards, without its extension.
        public readonly string BoardPath;
        // Relative to Content/Sorcerer Street/Story AI, without its extension. Empty for the opponents who come with the board.
        public readonly string OpponentPath;

        public MatchSetup(string BoardPath, string OpponentPath)
        {
            this.BoardPath = BoardPath;
            this.OpponentPath = OpponentPath;
        }

        public bool IsSame(MatchSetup OtherSetup)
        {
            return BoardPath == OtherSetup.BoardPath && OpponentPath == OtherSetup.OpponentPath;
        }
    }
}
