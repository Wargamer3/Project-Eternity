namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What stays on the patient on the degree of the check, as the care that helps its next save: an action that does nothing but last. It takes the degree as its option,
    // as CriticalSuccess, when it offers one of that name.
    public sealed class TreatmentLastingAction
    {
        public readonly string When;
        // Path of the action under Life Sim/Spells.
        public readonly string ActionPath;

        public TreatmentLastingAction(string When, string ActionPath)
        {
            this.When = When;
            this.ActionPath = ActionPath;
        }
    }
}
