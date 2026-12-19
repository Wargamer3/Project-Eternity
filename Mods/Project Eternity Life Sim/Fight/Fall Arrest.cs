namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How a falling creature can arrest its fall, a reaction of a creature with a fly Speed: the DC of its Acrobatics check, whether it can try at all, and the multiplier
    // of its fall damage, as a spell that doubles it.
    public sealed class FallArrest
    {
        public const int DefaultDifficulty = 15;

        public readonly int Difficulty;
        public readonly bool CanArrest;
        public readonly int DamageMultiplier;

        public FallArrest(int Difficulty, bool CanArrest, int DamageMultiplier)
        {
            this.Difficulty = Difficulty;
            this.CanArrest = CanArrest;
            this.DamageMultiplier = DamageMultiplier;
        }
    }
}
