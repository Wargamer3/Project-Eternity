namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// One fight a sorcerer has in the world, told how it went by the panel that started it.
    /// </summary>
    public abstract class FightRun
    {
        public abstract void Win();

        public abstract void Lose();
    }
}
