namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A condition of the spell a creature gets only once: on the degree that gives it, the creature becomes temporarily immune to getting it from this spell again,
    // whoever casts it, as one that swarms of fireflies can't blind anymore for 24 hours. What else the spell does still affects it.
    public sealed class SpellConditionImmunity
    {
        // The name for being killed by the spell (SpellOutcomeRules.KillCreature).
        public const string DeathName = "Death";

        public readonly string When;
        public readonly string ConditionName;
        // How long the immunity lasts, in rounds or in hours.
        public readonly int Rounds;
        public readonly double Hours;
        public readonly string Key;

        public SpellConditionImmunity(Spell ImmuneSpell, string When, string ConditionName, int Rounds, double Hours)
        {
            this.When = When;
            this.ConditionName = ConditionName;
            this.Rounds = Rounds;
            this.Hours = Hours;
            Key = GetKey(ImmuneSpell, ConditionName);
        }

        public static string GetKey(Spell ImmuneSpell, string ConditionName)
        {
            return SpellOutcomeRules.GetImmunityKey(ImmuneSpell) + ":" + ConditionName;
        }
    }
}
