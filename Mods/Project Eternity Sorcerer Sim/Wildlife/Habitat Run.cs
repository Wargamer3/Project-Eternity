namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// The habitat of the logic of the world, told how each of its creatures left a fight.
    /// </summary>
    public abstract class HabitatRun
    {
        public abstract void CaptureCreature();

        public abstract void BeatCreature();

        public abstract void LoseFight();

        public abstract void LetCreatureEscape();
    }
}
