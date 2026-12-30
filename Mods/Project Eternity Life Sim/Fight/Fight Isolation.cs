namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Creatures that fate or time keeps apart from the others for a while: those with a condition of the Isolated flag from the same spell only reach each other. Nothing the
    // others do reaches them, and nothing they do reaches the others.
    public static class FightIsolation
    {
        public static bool Separates(PlayerCharacter Source, PlayerCharacter Target)
        {
            return Source != Target && GetIsolatingSpell(Source) != GetIsolatingSpell(Target);
        }

        // Null for a creature that is like the others.
        private static ActiveSpell GetIsolatingSpell(PlayerCharacter Creature)
        {
            foreach (ActiveCondition HeldCondition in Creature.Combat.Conditions)
            {
                if (BattleCondition.Listed(HeldCondition.Flag, ConditionRules.IsolatedFlag))
                {
                    return HeldCondition.OriginSpell;
                }
            }

            return null;
        }
    }
}
