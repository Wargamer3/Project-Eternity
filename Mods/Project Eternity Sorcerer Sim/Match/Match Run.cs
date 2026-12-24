namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// One match a sorcerer plays from the world, told how it went by the panel that opens the board.
    /// </summary>
    public abstract class MatchRun
    {
        public abstract void Win();

        public abstract void Lose();

        // The player gave the match up: nobody won.
        public abstract void Leave();
    }
}
