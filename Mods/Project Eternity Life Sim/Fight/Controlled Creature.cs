namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A creature someone else decides for: the one that gave it a condition with the Controlled By Source flag. Whoever plays that one plays its turns, and it fights on that
    // side as long as an enemy nobody controls still stands. Once only creatures under control are left, they are enemies again, that still do nothing but what they are told.
    public static class ControlledCreature
    {
        public static PlayerCharacter GetController(PlayerCharacter Creature)
        {
            foreach (ActiveCondition HeldCondition in Creature.Combat.Conditions)
            {
                bool HasOther = HeldCondition.OriginCreature != null && HeldCondition.OriginCreature != Creature;
                if (HasOther && BattleCondition.Listed(HeldCondition.Flag, ConditionRules.ControlledBySourceFlag))
                {
                    return HeldCondition.OriginCreature;
                }
            }

            return null;
        }

        // The one whose side it takes. Null for a creature on its own side.
        public static PlayerCharacter GetLeader(PlayerCharacter Creature)
        {
            if (!Creature.Combat.SidesWithController)
            {
                return null;
            }

            return GetController(Creature);
        }

        // True for a creature under control that has nobody left to be sent against.
        public static bool WaitsForOrders(PlayerCharacter Creature)
        {
            return !Creature.Combat.SidesWithController && GetController(Creature) != null;
        }

        public static void UpdateSides(Skirmish Fight)
        {
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                PlayerCharacter Controller = GetController(Combatant);
                Combatant.Combat.SidesWithController = Controller == null || HasFreeEnemy(Fight, Controller);
            }
        }

        private static bool HasFreeEnemy(Skirmish Fight, PlayerCharacter Controller)
        {
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                bool IsFree = Combatant != Controller && Combatant.CurrentHP > 0 && !Combatant.Combat.IsDecoy && GetController(Combatant) == null;
                if (IsFree && Fight.Relations.AreSidesHostile(Controller, Combatant))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
