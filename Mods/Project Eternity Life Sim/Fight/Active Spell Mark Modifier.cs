namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A typed bonus to the rolls some creatures make against a creature an active spell affects, as against one the spell marks.
    public sealed class ActiveSpellMarkModifier
    {
        public enum Beneficiaries : byte { SpellUser, SpellUserAndAllies, Everyone, Allies }

        public readonly ActiveSpellModifier Modifier;
        public readonly Beneficiaries Beneficiary;
        // The trait of the spell user a creature that shares the spell with it (CastShare) needs to share too for a bonus of the spell user, as what a masterful hunter adds.
        // Empty for a bonus it always shares.
        public readonly string SharedTraitPath;

        public ActiveSpellMarkModifier(ActiveSpellModifier Modifier, Beneficiaries Beneficiary, string SharedTraitPath)
        {
            this.Modifier = Modifier;
            this.Beneficiary = Beneficiary;
            this.SharedTraitPath = SharedTraitPath;
        }

        // True when the mark helps the creature against those the spell affects.
        public bool Helps(ActiveSpell MarkingSpell, PlayerCharacter Creature)
        {
            if (Helps(Beneficiary, MarkingSpell.SpellUser, Creature))
            {
                return true;
            }

            return Beneficiary == Beneficiaries.SpellUser && Creature.ActiveSpells.SharesCast(MarkingSpell)
                && (SharedTraitPath.Length == 0 || Creature.ActiveSpells.HasSharedTrait(SharedTraitPath));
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
