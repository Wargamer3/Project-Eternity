using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the AI foresees of the result of a prepared cast for one creature: how likely each degree is, and what each would give it.
    public static class SpellResultAI
    {
        public static AIDegreeOdds GetAIDegreeOdds(Skirmish Fight, CastableSpell SpellToCast, PlayerCharacter Creature, LifeSimSpellCastContext SpellCastContext)
        {
            if (SpellCastContext.Outcome.UserCheck != null)
            {
                return SpellCastContext.Outcome.UserCheck.GetAIDegreeOdds(Creature);
            }

            AIDegreeOdds Odds = new AIDegreeOdds();
            switch (SpellCastContext.Defense)
            {
                case Spell.Defenses.None:
                    Odds.Add(StrikeDegree.Success, AIDegreeOdds.NaturalCount);
                    return Odds;

                case Spell.Defenses.AC:
                    Odds.AddRoll(SpellCastContext.AttackBonus, PracticeMath.MapPenalty(SpellToCast.SpellUser.Combat.StrikesThisTurn), Creature.Combat.GetArmorClass());
                    return Odds;

                default:
                    return Fight.Spells.CreateAISave(SpellToCast, Creature, SpellCastContext).GetAIDegreeOdds();
            }
        }

        // The conditions the degree gives the creature: those of the cast, the ones it raises, and those of the first stage of an affliction. Without a roll, only the
        // conditions given always apply.
        public static List<RollCondition> GetAIGivenConditions(PlayerCharacter Creature, LifeSimSpellCastContext SpellCastContext, StrikeDegree Degree)
        {
            SpellOutcomeRules Outcome = SpellCastContext.Outcome;
            bool HasRoll = SpellCastContext.Defense != Spell.Defenses.None || Outcome.UserCheck != null;
            List<RollCondition> ListGivenCondition = new List<RollCondition>();
            foreach (RollCondition CastCondition in SpellCastContext.ListCondition)
            {
                bool IsGiven = CastCondition.When == "Always" || (HasRoll && FightRoll.ConditionMatches(CastCondition.When, Degree));
                if (IsGiven && CastCondition.Clock != "Persistent")
                {
                    AddAffectingCondition(ListGivenCondition, CastCondition, Creature, Outcome);
                }
            }

            foreach (SpellConditionIncrease ConditionIncrease in Outcome.ListConditionIncrease)
            {
                if (ConditionIncrease.Increase <= 0 || !FightRoll.ConditionMatches(ConditionIncrease.When, Degree))
                {
                    continue;
                }

                int HeldValue = 0;
                ActiveCondition HeldCondition = Creature.Combat.FindCondition(ConditionIncrease.ConditionName);
                if (HeldCondition != null)
                {
                    HeldValue = HeldCondition.Value;
                }

                RollCondition RaisedCondition = new RollCondition();
                RaisedCondition.Name = ConditionIncrease.ConditionName;
                RaisedCondition.Value = Math.Min(ConditionIncrease.Maximum, HeldValue + ConditionIncrease.Increase);
                AddAffectingCondition(ListGivenCondition, RaisedCondition, Creature, Outcome);
            }

            foreach (AfflictionStage FirstStage in GetAIGivenStages(Creature, Outcome, Degree))
            {
                foreach (AfflictionCondition StageCondition in FirstStage.Conditions)
                {
                    AddAffectingCondition(ListGivenCondition, StageCondition.CreateCondition(), Creature, Outcome);
                }
            }

            return ListGivenCondition;
        }

        // The average damage of the first stage of the afflictions the degree gives the creature.
        public static int GetAIAfflictionDamage(PlayerCharacter Creature, LifeSimSpellCastContext SpellCastContext, StrikeDegree Degree)
        {
            int AverageDamage = 0;
            foreach (AfflictionStage FirstStage in GetAIGivenStages(Creature, SpellCastContext.Outcome, Degree))
            {
                foreach (AfflictionDamage StageDamage in FirstStage.Damages)
                {
                    DamagePacket StagePacket = StageDamage.CreatePacket();
                    AverageDamage += StagePacket.Count * (StagePacket.Faces + 1) / 2 + StagePacket.Flat;
                }
            }

            return AverageDamage;
        }

        // An affliction the creature is immune to or has already gives nothing, nor does one whose first stage comes after the fight.
        private static List<AfflictionStage> GetAIGivenStages(PlayerCharacter Creature, SpellOutcomeRules Outcome, StrikeDegree Degree)
        {
            List<AfflictionStage> ListStage = new List<AfflictionStage>();
            foreach (SpellAfflictionGrant GivenAffliction in Outcome.ListAffliction)
            {
                Affliction Asset = LifeSimCharacterParams.DicAfflictionByPath[GivenAffliction.AfflictionPath];
                bool StartsLater = Asset.OnsetValue > 0 && Asset.OnsetUnit != Affliction.TimeUnits.Rounds;
                bool IsAfflicted = Asset.IsImmune(Creature) || Creature.Afflictions.GetAffliction(Asset) != null;
                if (FightRoll.ConditionMatches(GivenAffliction.When, Degree) && !StartsLater && !IsAfflicted && GivenAffliction.Stage <= Asset.Stages.Count)
                {
                    ListStage.Add(Asset.Stages[Math.Max(1, GivenAffliction.Stage) - 1]);
                }
            }

            return ListStage;
        }

        private static void AddAffectingCondition(List<RollCondition> ListGivenCondition, RollCondition AddedCondition, PlayerCharacter Creature, SpellOutcomeRules Outcome)
        {
            if (Creature.Combat.IsImmune(AddedCondition.Name) || Outcome.IsImmuneToCondition(Creature, AddedCondition.Name))
            {
                return;
            }

            BattleCondition.Ensure(AddedCondition);
            ListGivenCondition.Add(AddedCondition);
        }
    }
}
