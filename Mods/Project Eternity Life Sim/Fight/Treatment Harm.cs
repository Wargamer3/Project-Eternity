namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The damage a treatment deals to its patient on the degree of its check, before it heals, as a surgery.
    public sealed class TreatmentHarm
    {
        public readonly string When;
        public readonly DamageExpression Damage;
        // Empty for damage without a type.
        public readonly string DamageType;

        public TreatmentHarm(string When, DamageExpression Damage, string DamageType)
        {
            this.When = When;
            this.Damage = Damage;
            this.DamageType = DamageType;
        }
    }
}
