namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A condition a creature ignores until some of its turns end, after which it suffers from it again.
    public sealed class SuspendedCondition
    {
        public readonly ActiveCondition HeldCondition;
        public int TurnEndsLeft;

        public SuspendedCondition(ActiveCondition HeldCondition, int TurnEndsLeft)
        {
            this.HeldCondition = HeldCondition;
            this.TurnEndsLeft = TurnEndsLeft;
        }
    }
}
