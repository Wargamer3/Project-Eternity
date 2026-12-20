using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A space an attacker guesses for a creature it can't detect, as the undetected condition allows: it picks a point and attacks there, with a Strike or a spell attack.
    // The attack is at the creature it doesn't observe whose space holds the point, and with none there it misses. A creature found there asks the DC 11 flat check of a hidden
    // one before the roll. A miss is told without its reason, a wrong space, the flat check or the roll, and without the creature. A hit gives the creature's
    // space away: it is hidden from the attacker instead of undetected.
    public static class EncounterGuessedSpace
    {
        // The creature the attacker doesn't observe, undetected or hidden, whose space holds the point, the nearest to it, or null.
        // The point is in the frame of the attacker's chunk.
        public static PlayerCharacter GetCreatureInSpace(Skirmish Fight, PlayerCharacter Attacker, Vector3 Point)
        {
            PlayerCharacter GuessedCreature = null;
            float NearestDistance = float.MaxValue;
            foreach (PlayerCharacter Creature in Fight.Bodies)
            {
                if (Creature == Attacker || Creature.CurrentHP <= 0 || EncounterAwareness.GetDetectionState(Fight, Attacker, Creature) == EncounterAwareness.DetectionStates.Observed)
                {
                    continue;
                }

                Vector3 Offset = CombatFrame.PositionSeenBy(Attacker, Creature) - Point;
                Offset.Z = 0f;
                float Distance = Offset.Length();
                if (Distance <= Creature.CreatureSize.GetSpaceRadiusUnits() && Distance < NearestDistance)
                {
                    GuessedCreature = Creature;
                    NearestDistance = Distance;
                }
            }

            return GuessedCreature;
        }

        // The space the AI guesses for a creature it can't detect: the last place it knew it in, in the frame of the observer's chunk.
        // Only for an observer that has one, as EncounterAwareness.HasLastKnownPlace tells.
        public static Vector3 GetAIGuessedSpace(Skirmish Fight, PlayerCharacter Observer, PlayerCharacter Creature)
        {
            DetectedPlace LastPlace = Fight.Awareness.GetLastKnownPlace(Observer, Creature);
            return CombatFrame.PointForCreature(Observer, LastPlace.Position, LastPlace.Frame);
        }

        // What the log says of an attack at a guessed space that misses, whatever the reason.
        public static CombatLogLine CreateMissLine(PlayerCharacter Attacker, string AttackName)
        {
            return new CombatLogLine().AddCombatant(Attacker).AddText(" used ").AddAction(AttackName).AddText(" on a space: miss.");
        }
    }
}
