namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What one reaction does for one creature against the damage of the effect that triggered it: a resistance to some types, precision damage ignored,
    // a reduction of the damage left, a part of the damage taken by another creature, and the damage it prevents stored in a spell for later.
    public sealed class DamageProtection
    {
        public readonly PlayerCharacter Creature;
        // The damage types the resistance counts against, separated by |, as Fire, Physical or All (DamageTypeGroups).
        public readonly string DamageTypes;
        public readonly int Resistance;
        public bool IgnoresPrecision;
        // How much of the damage the creature takes after its resistances goes to RedirectTo instead, who takes it without its own defenses. 0 for none.
        public int RedirectedDamage;
        public PlayerCharacter RedirectTo;
        // How much less of the damage the creature takes once its resistances applied, as a barrier of earth. 0 for none.
        public int DamageReduction;
        // The spell that keeps the damage this resistance prevents, as a charge for an attack later. Null for none.
        public ActiveSpell StoringSpell;

        public DamageProtection(PlayerCharacter Creature, string DamageTypes, int Resistance)
        {
            this.Creature = Creature;
            this.DamageTypes = DamageTypes;
            this.Resistance = Resistance;
        }
    }
}
