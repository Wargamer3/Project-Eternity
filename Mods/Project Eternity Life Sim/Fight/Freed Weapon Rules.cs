namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How a weapon released to fight on its own fights, and how long it waits before it can be released again once it fell.
    public sealed class FreedWeaponRules
    {
        public readonly int AttackModifier;
        public readonly int FlySpeedFeet;
        // The DC of the flat check that keeps it in the air at the end of each of its turns.
        public readonly int FallDifficulty;
        public readonly int WaitMinutes;

        public FreedWeaponRules(int AttackModifier, int FlySpeedFeet, int FallDifficulty, int WaitMinutes)
        {
            this.AttackModifier = AttackModifier;
            this.FlySpeedFeet = FlySpeedFeet;
            this.FallDifficulty = FallDifficulty;
            this.WaitMinutes = WaitMinutes;
        }
    }
}
