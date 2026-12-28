namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// A Cepter of the logic of the world, told how each of their duels ended.
    /// </summary>
    public abstract class CepterRun
    {
        // The sorcerer won.
        public abstract void WinDuel();

        public abstract void LoseDuel();

        // The sorcerer gave the duel up.
        public abstract void LeaveDuel();
    }
}
