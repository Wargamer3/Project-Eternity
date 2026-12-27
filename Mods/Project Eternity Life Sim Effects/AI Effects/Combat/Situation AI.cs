using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// How a creature feels about the fight it is in: how hurt it is, how many stand against it, and whether its leader just fell. What it measures goes from 0, when all is well,
    /// to 100.
    /// </summary>
    public static class SituationAI
    {
        // Its wounds only worry it past half its Hit Points, and all of it is worth this much.
        private const float WoundedShare = .5f;
        private const float WoundsWorth = 70f;
        private const float OddsWorth = 12f;
        private const float MostOddsWorth = 36f;
        // The leader of its group fell, in a real-time fight (ActionMorale).
        private const int ShakenWorth = 45;
        // Those within this distance count for the odds.
        private const float NearFeet = 30f;

        /// <summary>The danger the creature is in. The odds alone never scare one that isn't hurt.</summary>
        public static int GetDanger(PlayerCharacter Creature)
        {
            int Fear = 0;
            OverworldEncounter Encounter = Creature.Combat.CombatEncounter;
            if (Encounter.RealTime && Encounter.Action.Morale.IsShaken(Creature))
            {
                Fear = ShakenWorth;
            }

            float Wounds = GetWounds(Creature);
            if (Wounds <= 0f)
            {
                return Fear;
            }

            float Odds = Math.Min(MostOddsWorth, OddsWorth * GetOdds(Creature));
            return Fear + Math.Max(0, Convert.ToInt32(WoundsWorth * Wounds + Odds));
        }

        /// <summary>From 0 at half its Hit Points or more to 1 when it has none left.</summary>
        public static float GetWounds(PlayerCharacter Creature)
        {
            float Share = Convert.ToSingle(Creature.CurrentHP) / Math.Max(1, Creature.MaxHP);
            return Math.Max(0f, 1f - Share / WoundedShare);
        }

        // How many more hostiles than friends stand near it, itself among them. Under 0 when its side is the larger one.
        private static int GetOdds(PlayerCharacter Creature)
        {
            Skirmish Fight = Creature.Combat.CombatEncounter.Fight;
            int Odds = -1;
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Combatant == Creature || Combatant.CurrentHP <= 0 || CombatFrame.Distance(Creature, Combatant) > PracticeMath.ToUnits(NearFeet))
                {
                    continue;
                }

                if (Fight.Relations.IsHostile(Creature, Combatant))
                {
                    Odds++;
                }
                else if (Fight.Relations.IsAlly(Creature, Combatant))
                {
                    Odds--;
                }
            }

            return Odds;
        }

        /// <summary>How many times the creature already chose the behavior in this fight.</summary>
        public static int CountChoices(PlayerCharacter Creature, string BehaviorName)
        {
            int Count = 0;
            foreach (FightAIDecisionRecord PastDecision in Creature.Combat.CombatEncounter.Fight.Record.ListAIDecision)
            {
                if (PastDecision.Decider == Creature && PastDecision.Decision.ChosenBehaviorName == BehaviorName)
                {
                    Count++;
                }
            }

            return Count;
        }

        /// <summary>True when the last thing the creature chose is the behavior.</summary>
        public static bool HasJustChosen(PlayerCharacter Creature, string BehaviorName)
        {
            List<FightAIDecisionRecord> ListDecision = Creature.Combat.CombatEncounter.Fight.Record.ListAIDecision;
            for (int D = ListDecision.Count - 1; D >= 0; D--)
            {
                if (ListDecision[D].Decider == Creature)
                {
                    return ListDecision[D].Decision.ChosenBehaviorName == BehaviorName;
                }
            }

            return false;
        }
    }
}
