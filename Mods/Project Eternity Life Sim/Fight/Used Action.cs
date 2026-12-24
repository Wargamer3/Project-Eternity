namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // An action a creature used in the fight in progress, and how many times.
    public sealed class UsedAction
    {
        public readonly NamedAction Action;
        public int Uses;

        public UsedAction(NamedAction Action)
        {
            this.Action = Action;
        }
    }
}
