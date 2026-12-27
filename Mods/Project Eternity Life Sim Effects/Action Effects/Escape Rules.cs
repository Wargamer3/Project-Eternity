using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a creature Escapes from, and how: the creatures that hold it, or a condition with an Escape DC, as that of a web. It Escapes from the latter as from itself.
    public static class EscapeRules
    {
        public static bool IsHeld(PlayerCharacter Creature)
        {
            return Creature.Combat.Grabbed || Creature.Combat.GetEscapableCondition() != null;
        }

        // The creatures that hold it, then itself for a condition.
        public static List<PlayerCharacter> GetObstacles(Skirmish Fight, PlayerCharacter Creature)
        {
            List<PlayerCharacter> ListObstacle = new List<PlayerCharacter>();
            foreach (PlayerCharacter Holder in Fight.Bodies)
            {
                if (Creature.Combat.IsHeldBy(Holder))
                {
                    ListObstacle.Add(Holder);
                }
            }

            if (Creature.Combat.GetEscapableCondition() != null)
            {
                ListObstacle.Add(Creature);
            }

            return ListObstacle;
        }

        public static string GetObstacleName(PlayerCharacter Creature, PlayerCharacter Obstacle)
        {
            if (Obstacle == Creature)
            {
                return Creature.Combat.GetEscapableCondition().Name;
            }

            return Obstacle.Name;
        }

        // Rolls the check and frees the creature on a success. On a critical failure it can't Escape again before its next turn, which the cooldown keeps.
        public static StrikeDegree Escape(Skirmish Fight, PlayerCharacter Creature, PlayerCharacter Obstacle, EscapeCheck Check, int Natural, int Penalty, string CooldownKey)
        {
            string ObstacleName = GetObstacleName(Creature, Obstacle);
            ActiveCondition Binding = null;
            if (Obstacle == Creature)
            {
                Binding = Creature.Combat.GetEscapableCondition();
            }

            StrikeDegree Degree = FightRoll.RollCheck(Creature, null, Check.Kind, Check.SkillName, Natural, Check.Modifier, Penalty, GetDifficulty(Obstacle, Binding), RollNames.Escape);
            Creature.ActiveSpells.EndSpellsForAction(RollNames.Escape);
            if (EscapesFreely(Creature, Binding))
            {
                Degree = StrikeDegree.Success;
            }

            if (Degree == StrikeDegree.CriticalFailure)
            {
                Creature.Combat.StartEncounterCooldown(CooldownKey, 1);
            }
            else if (Degree != StrikeDegree.Failure)
            {
                if (Binding != null)
                {
                    Creature.Combat.EndCondition(Binding);
                }
                else
                {
                    Creature.Combat.ReleaseGrapple(Obstacle);
                }
            }

            Fight.Report(new CombatLogLine().AddCombatant(Creature).AddText(" used ").AddAction("Escape").AddText(" against " + ObstacleName + ": ").AddDegree(Degree).AddText("."));
            if (Degree == StrikeDegree.Success || Degree == StrikeDegree.CriticalSuccess)
            {
                Fight.OfferEscape(Creature, Obstacle);
            }

            return Degree;
        }

        // The chance, in percent, that the creature frees itself, for the AI, which never rolls the check.
        public static int GetAIEscapePercent(PlayerCharacter Creature, PlayerCharacter Obstacle, EscapeCheck Check, int Penalty)
        {
            ActiveCondition Binding = null;
            if (Obstacle == Creature)
            {
                Binding = Creature.Combat.GetEscapableCondition();
            }

            if (EscapesFreely(Creature, Binding))
            {
                return 100;
            }

            AIDegreeOdds Odds = new AIDegreeOdds();
            Odds.AddSkillRoll(Creature, Check.SkillName, Check.Modifier, Penalty, GetDifficulty(Obstacle, Binding));
            return (Odds.GetNaturals(StrikeDegree.Success) + Odds.GetNaturals(StrikeDegree.CriticalSuccess)) * 100 / AIDegreeOdds.NaturalCount;
        }

        private static int GetDifficulty(PlayerCharacter Obstacle, ActiveCondition Binding)
        {
            if (Binding != null)
            {
                return Binding.EscapeDifficulty;
            }

            return 10 + Obstacle.Combat.GetSkillAttackModifier("Athletics") - Obstacle.Combat.CircumstancePenalty("Athletics") + Obstacle.Combat.GetStanceEscapeDifficultyBonus();
        }

        // A spell can free the creature from anything but the spells of a higher rank.
        private static bool EscapesFreely(PlayerCharacter Creature, ActiveCondition Binding)
        {
            foreach (ActiveCondition HeldCondition in Creature.Combat.Conditions)
            {
                if (!BattleCondition.Listed(HeldCondition.Flag, ConditionRules.EscapesFreelyFlag))
                {
                    continue;
                }

                // A condition kept in a save no longer knows its spell: it frees the creature from everything but spells.
                bool IsBoundBySpell = Binding != null && Binding.OriginSpell != null;
                if (!IsBoundBySpell || (HeldCondition.OriginSpell != null && Binding.OriginSpell.CastRank <= HeldCondition.OriginSpell.CastRank))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
