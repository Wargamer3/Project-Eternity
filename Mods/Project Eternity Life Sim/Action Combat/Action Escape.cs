using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A body that something holds, as a grab or a web, struggles free when its player makes it dodge: it Escapes by the rules, the way the most likely to succeed.
    public static class ActionEscape
    {
        public static void Struggle(OverworldEncounter Encounter, PlayerCharacter Combatant)
        {
            CharacterCapability BestCapability = null;
            PlayerCharacter BestObstacle = null;
            int BestPercent = 0;
            foreach (CharacterCapability KnownCapability in Encounter.GetCapabilitiesInEncounter(Combatant))
            {
                foreach (PlayerCharacter Obstacle in GetObstacles(Encounter, Combatant))
                {
                    int EscapePercent = ActionAim.GetPreview(Combatant, KnownCapability, Obstacle).ExpectedEscapePercent;
                    if (EscapePercent > BestPercent)
                    {
                        BestPercent = EscapePercent;
                        BestCapability = KnownCapability;
                        BestObstacle = Obstacle;
                    }
                }
            }

            if (BestCapability != null)
            {
                ActionCapabilityUse.UseOn(Encounter, Combatant, BestCapability, BestObstacle);
            }
        }

        // The creatures that hold the combatant, or itself for what binds it.
        private static List<PlayerCharacter> GetObstacles(OverworldEncounter Encounter, PlayerCharacter Combatant)
        {
            List<PlayerCharacter> ListObstacle = new List<PlayerCharacter>();
            foreach (PlayerCharacter Holder in Encounter.Fight.Bodies)
            {
                if (Combatant.Combat.IsHeldBy(Holder))
                {
                    ListObstacle.Add(Holder);
                }
            }

            if (Combatant.Combat.GetEscapableCondition() != null)
            {
                ListObstacle.Add(Combatant);
            }

            return ListObstacle;
        }
    }
}
