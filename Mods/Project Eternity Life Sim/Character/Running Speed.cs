namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a character adds to its land Speed at some moments, as one that runs on all fours when its hands are free, or faster when it flees.
    public sealed class RunningSpeed
    {
        public readonly int Feet;
        // The hands that must hold nothing. 0 for none.
        private readonly int FreeHands;
        // The condition it must have. Empty for none.
        private readonly string ConditionName;

        public RunningSpeed(int Feet, int FreeHands, string ConditionName)
        {
            this.Feet = Feet;
            this.FreeHands = FreeHands;
            this.ConditionName = ConditionName;
        }

        public bool Counts(PlayerCharacter Runner)
        {
            return Runner.Combat.GetFreeHandCount() >= FreeHands && (ConditionName.Length == 0 || Runner.Combat.FindCondition(ConditionName) != null);
        }
    }
}
