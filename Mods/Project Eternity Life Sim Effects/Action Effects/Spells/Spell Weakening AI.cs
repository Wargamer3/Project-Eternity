using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a spell or an action that weakens without damage is worth to the AI, as one that frightens, slows or blinds (WeakenedCreatureAI). Each degree of its save or its check
    // counts as often as it comes up.
    public static class SpellWeakeningAI
    {
        private const int StrikesPerTurn = 2;

        private static readonly StrikeDegree[] ArrayDegree = new StrikeDegree[]
        {
            StrikeDegree.CriticalFailure, StrikeDegree.Failure, StrikeDegree.Success, StrikeDegree.CriticalSuccess
        };

        // Returns false when the cast weakens no hostile, or its allies more than its foes. It prepares the cast on its own: the estimates made before prepared other moments of it.
        public static bool PreviewWeakeningAI(LifeSimCharacterParams Params, Skirmish Fight, CastableSpell SpellToCast, int ActionCost, PlayerCharacter AimTarget,
            List<PlayerCharacter> ListAITarget)
        {
            Params.SpellCasts.BeginNestedCast();
            LifeSimSpellCastContext SpellCastContext = SpellToCast.Prepare(SpellToCast.GetCastRank(), ActionCost, AimTarget);
            // One without a target nor an area, as taking cover, only reaches its user.
            List<PlayerCharacter> ListReachedCreature = SpellToCast.GetReachedCreatures(Fight, ListAITarget, SpellCastContext);
            int Weakening = GetAIWeakening(Fight, SpellToCast, SpellCastContext, ListReachedCreature);
            if (SpellCastContext.LastingSpell.ListZone.Count > 0)
            {
                Weakening += GetAIZoneWeakening(Params, Fight, SpellToCast, SpellCastContext.LastingSpell, ListReachedCreature);
            }

            Params.SpellCasts.EndNestedCast();
            if (Weakening <= 0)
            {
                return false;
            }

            Params.AIActionPreview.ExpectedWeakening = Weakening;
            foreach (PlayerCharacter ReachedCreature in ListReachedCreature)
            {
                if (Fight.Relations.IsHostile(SpellToCast.SpellUser, ReachedCreature))
                {
                    Params.AIActionPreview.ExpectedHostileTargetCount++;
                }
            }

            return true;
        }

        // True when the cast would take something from the target that it doesn't lose already, or deal it damage.
        public static bool TakesSomethingAI(LifeSimCharacterParams Params, Skirmish Fight, CastableSpell SpellToCast, PlayerCharacter Target)
        {
            Params.SpellCasts.BeginNestedCast();
            LifeSimSpellCastContext SpellCastContext = SpellToCast.Prepare(SpellToCast.GetCastRank(), SpellToCast.CastSpell.MinActions, Target);
            List<PlayerCharacter> ListReachedCreature = new List<PlayerCharacter>();
            ListReachedCreature.Add(Target);
            bool TakesSomething = SpellCastContext.ListDamage.Count > 0 || GetAIWeakening(Fight, SpellToCast, SpellCastContext, ListReachedCreature) > 0;
            Params.SpellCasts.EndNestedCast();
            return TakesSomething;
        }

        // A creature in the zone meets one of its moments a round: the one that weakens it the most is counted.
        private static int GetAIZoneWeakening(LifeSimCharacterParams Params, Skirmish Fight, CastableSpell SpellToCast, ActiveSpell ZoneSpell, List<PlayerCharacter> ListReachedCreature)
        {
            string[] ArrayMomentName = new string[]
            {
                LifeSimRequirement.SpellZoneTurnStartRequirementName, LifeSimRequirement.SpellZoneEnterRequirementName, LifeSimRequirement.SpellZoneTurnEndRequirementName
            };
            int Weakening = 0;
            foreach (PlayerCharacter ReachedCreature in ListReachedCreature)
            {
                List<PlayerCharacter> ListZoneCreature = new List<PlayerCharacter>();
                ListZoneCreature.Add(ReachedCreature);
                int MostWeakening = 0;
                foreach (string MomentName in ArrayMomentName)
                {
                    if (!SpellToCast.HasSkillsForMoment(MomentName))
                    {
                        continue;
                    }

                    Params.SpellCasts.BeginNestedCast();
                    LifeSimSpellCastContext ZoneContext = SpellToCast.PrepareMoment(ZoneSpell, ReachedCreature, MomentName);
                    int MomentWeakening = GetAIWeakening(Fight, SpellToCast, ZoneContext, ListZoneCreature);
                    if (Math.Abs(MomentWeakening) > Math.Abs(MostWeakening))
                    {
                        MostWeakening = MomentWeakening;
                    }

                    Params.SpellCasts.EndNestedCast();
                }

                Weakening += MostWeakening;
            }

            return Weakening;
        }

        private static int GetAIWeakening(Skirmish Fight, CastableSpell SpellToCast, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            PlayerCharacter SpellUser = SpellToCast.SpellUser;
            bool IsAimed = !CastableSpell.HasArea(SpellCastContext.Area);
            int SpellUserDamage = WeakenedCreatureAI.GetAITurnDamage(SpellUser);
            int Weakening = 0;
            int CheckWorth = 0;
            foreach (PlayerCharacter ReachedCreature in ListReachedCreature)
            {
                if (ReachedCreature.CurrentHP <= 0 || SpellToCast.IsIgnoredBy(ReachedCreature, SpellCastContext))
                {
                    continue;
                }

                int CreatureWeakening = GetAICreatureWeakening(Fight, SpellToCast, SpellCastContext, ReachedCreature, SpellUserDamage);
                if (IsAimed)
                {
                    CreatureWeakening = FlatCheckAI.ScaleAIEstimate(Fight, SpellUser, ReachedCreature, CreatureWeakening);
                }

                if (Fight.Relations.IsHostile(SpellUser, ReachedCreature))
                {
                    Weakening += CreatureWeakening;
                    CheckWorth = Math.Max(CheckWorth, GetAICheckWorth(SpellUser, SpellCastContext.Outcome.UserCheck, ReachedCreature));
                }
                else
                {
                    Weakening -= CreatureWeakening;
                }
            }

            return Weakening + CheckWorth;
        }

        // What the result of the check of the user against the creature is worth to it besides what the action does. Nothing without a check.
        private static int GetAICheckWorth(PlayerCharacter SpellUser, SpellUserCheck UserCheck, PlayerCharacter Creature)
        {
            if (UserCheck == null)
            {
                return 0;
            }

            return SpellUser.Combat.GetAICheckWorth(UserCheck.ActionName, UserCheck.GetAIDegreeOdds(Creature));
        }

        private static int GetAICreatureWeakening(Skirmish Fight, CastableSpell SpellToCast, LifeSimSpellCastContext SpellCastContext, PlayerCharacter Creature,
            int SpellUserDamage)
        {
            AIDegreeOdds Odds = SpellResultAI.GetAIDegreeOdds(Fight, SpellToCast, Creature, SpellCastContext);
            WeakenedCreatureAI WeakenedCreature = new WeakenedCreatureAI(Fight, SpellUserDamage, Creature);
            foreach (StrikeDegree RolledDegree in ArrayDegree)
            {
                int Naturals = Odds.GetNaturals(RolledDegree);
                if (Naturals == 0)
                {
                    continue;
                }

                foreach (RollCondition GivenCondition in SpellResultAI.GetAIGivenConditions(Creature, SpellCastContext, RolledDegree))
                {
                    // One kept apart from the others is as safe from them as they are from it.
                    if (BattleCondition.Listed(GivenCondition.Flag, ConditionRules.IsolatedFlag))
                    {
                        continue;
                    }

                    WeakenedCreature.AddCondition(GivenCondition);
                    if (BattleCondition.Listed(GivenCondition.Flag, ConditionRules.OffGuardToSourceFlag))
                    {
                        WeakenedCreature.AddLostHitPoints(GetAIOpeningGain(Fight, SpellToCast.SpellUser, Creature, SpellCastContext.ActionsSpent));
                    }
                }

                AddModifiersAI(WeakenedCreature, SpellCastContext, RolledDegree);
                WeakenedCreature.AddLostHitPoints(SpellResultAI.GetAIAfflictionDamage(Creature, SpellCastContext, RolledDegree));
                foreach (SpellFollowUp CastFollowUp in SpellCastContext.ListFollowUp)
                {
                    WeakenedCreature.AddLostHitPoints(CastFollowUp.GetAIDamage(SpellToCast.SpellUser, Creature, RolledDegree));
                }

                SpellMindAI.AddMindEffectsAI(WeakenedCreature, Fight, SpellCastContext, Creature, RolledDegree);
                WeakenedCreature.AddDegree(Naturals);
            }

            return WeakenedCreature.GetWorth();
        }

        // What the Strikes of the spell user gain this turn and the next one against a creature that is off-guard to it alone. Nothing against one that already is.
        private static int GetAIOpeningGain(Skirmish Fight, PlayerCharacter SpellUser, PlayerCharacter Creature, int ActionsSpent)
        {
            Weapon StrikeWeapon = SpellUser.Combat.CombatEncounter.GetAIStrikeWeapon(SpellUser, Creature);
            if (StrikeWeapon == null || Fight.TargetOffGuard(SpellUser, Creature, StrikeWeapon.WeaponType != Weapon.WeaponTypes.Melee))
            {
                return 0;
            }

            int StrikesLeft = StrikeValueAI.GetAIStrikeCount(SpellUser, StrikeWeapon, Creature, SpellUser.Combat.ActionsLeft - ActionsSpent);
            double Gain = StrikeValueAI.GetAIOpeningGain(SpellUser, Creature, StrikeWeapon, SpellUser.Combat.StrikesThisTurn, StrikesLeft)
                + StrikeValueAI.GetAIOpeningGain(SpellUser, Creature, StrikeWeapon, 0, StrikesPerTurn);
            return Math.Max(0, Convert.ToInt32(Gain));
        }

        // The penalties the degree gives for a time, and those the spell gives the creatures it affects while it lasts.
        private static void AddModifiersAI(WeakenedCreatureAI WeakenedCreature, LifeSimSpellCastContext SpellCastContext, StrikeDegree RolledDegree)
        {
            foreach (SpellTimedModifier GivenModifier in SpellCastContext.Outcome.TimedOutcome.ListModifier)
            {
                if (GivenModifier.IsGivenAt(RolledDegree) && !GivenModifier.GoesToSpellUser)
                {
                    WeakenedCreature.AddModifier(GivenModifier.Modifier, Math.Max(1, GivenModifier.TurnCount));
                }
            }

            bool IsSave = SpellCastContext.Defense != Spell.Defenses.None && SpellCastContext.Defense != Spell.Defenses.AC && SpellCastContext.Outcome.UserCheck == null;
            bool IsAffected = IsSave == (RolledDegree < StrikeDegree.Success);
            if (IsAffected)
            {
                foreach (ActiveSpellModifier LastingModifier in SpellCastContext.LastingSpell.ListModifier)
                {
                    WeakenedCreature.AddModifier(LastingModifier, SpellCastContext.LastingSpell.RoundsLeft);
                }
            }
        }
    }
}
