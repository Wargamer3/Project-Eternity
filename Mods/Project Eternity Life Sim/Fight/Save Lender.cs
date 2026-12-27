namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The ally whose example a creature follows as it saves.
    public static class SaveLender
    {
        // The conscious ally within the distance with the best modifier for the save, when it is better than that of the creature. Null when none is.
        public static PlayerCharacter GetBestAlly(Skirmish Fight, PlayerCharacter Creature, string Save, int DistanceFeet)
        {
            PlayerCharacter BestAlly = null;
            int BestModifier = Creature.Combat.GetSaveModifier(Save, 0);
            foreach (PlayerCharacter Ally in Fight.Bodies)
            {
                bool IsNear = Ally != Creature && Ally.CurrentHP > 0 && Fight.Relations.IsAllied(Creature, Ally)
                    && CombatFrame.Distance(Creature, Ally) <= OverworldEncounter.GetReachUnits(Creature, Ally, DistanceFeet);
                if (IsNear && Ally.Combat.GetSaveModifier(Save, 0) > BestModifier)
                {
                    BestAlly = Ally;
                    BestModifier = Ally.Combat.GetSaveModifier(Save, 0);
                }
            }

            return BestAlly;
        }
    }
}
