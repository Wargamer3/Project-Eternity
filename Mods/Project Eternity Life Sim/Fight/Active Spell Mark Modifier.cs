namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A typed bonus to the rolls some creatures make against a creature an active spell affects, as against one the spell marks.
    public sealed class ActiveSpellMarkModifier
    {
        public enum Beneficiaries : byte { SpellUser, SpellUserAndAllies, Everyone, Allies }

        public readonly ActiveSpellModifier Modifier;
        public readonly Beneficiaries Beneficiary;

        public ActiveSpellMarkModifier(ActiveSpellModifier Modifier, Beneficiaries Beneficiary)
        {
            this.Modifier = Modifier;
            this.Beneficiary = Beneficiary;
        }

        // True when the creature is one of those the mark helps.
        public static bool Helps(Beneficiaries Beneficiary, PlayerCharacter SpellUser, PlayerCharacter Creature)
        {
            switch (Beneficiary)
            {
                case Beneficiaries.SpellUser:
                    return Creature == SpellUser;

                case Beneficiaries.SpellUserAndAllies:
                    return Creature == SpellUser || IsAllied(SpellUser, Creature);

                case Beneficiaries.Allies:
                    return Creature != SpellUser && IsAllied(SpellUser, Creature);

                default:
                    return true;
            }
        }

        // True when the two creatures are allies in the fight of the spell user.
        public static bool IsAllied(PlayerCharacter SpellUser, PlayerCharacter Creature)
        {
            OverworldEncounter Encounter = SpellUser.Combat.CombatEncounter;
            return Encounter != null && Encounter.Fight.Relations.IsAllied(SpellUser, Creature);
        }
    }
}
