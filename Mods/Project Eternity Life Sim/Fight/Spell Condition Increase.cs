namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A condition the spell raises on a degree of the save or of the spell attack, as fear that deepens: its value goes up by the increase, never above the maximum.
    // A negative increase lowers it instead.
    // Gathered from the effects of the Spell Cast moment.
    public sealed class SpellConditionIncrease
    {
        public readonly string When;
        public readonly string ConditionName;
        public readonly int Increase;
        public readonly int Maximum;

        public SpellConditionIncrease(string When, string ConditionName, int Increase, int Maximum)
        {
            this.When = When;
            this.ConditionName = ConditionName;
            this.Increase = Increase;
            this.Maximum = Maximum;
        }
    }
}
