namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a reaction spell does for each creature it reaches against the damage of the effect that triggered it, gathered from the effects of its Spell Cast moment
    // (SpellOutcomeRules.ProtectFromTriggeringDamage): a resistance to some damage types, or to the one of them the effect deals the most of, precision damage ignored,
    // a part of the damage the spell user takes instead, and the damage it prevents kept as a charge.
    public sealed class SpellDamageProtection
    {
        // The damage types, separated by |, as Fire, Acid|Cold|Electricity|Fire or All (DamageTypeGroups).
        public readonly string DamageTypes;
        public readonly bool ChoosesOneType;
        public readonly int Resistance;
        public readonly bool IgnoresPrecision;
        public readonly int RedirectedDamage;
        public readonly bool StoresPrevented;

        public SpellDamageProtection(string DamageTypes, bool ChoosesOneType, int Resistance, bool IgnoresPrecision, int RedirectedDamage, bool StoresPrevented)
        {
            this.DamageTypes = DamageTypes;
            this.ChoosesOneType = ChoosesOneType;
            this.Resistance = Resistance;
            this.IgnoresPrecision = IgnoresPrecision;
            this.RedirectedDamage = RedirectedDamage;
            this.StoresPrevented = StoresPrevented;
        }
    }
}
