using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A spell attack against the Armor Class of one creature, played one stage at a time: the reaction of the target, the attack roll, the reroll of the target,
    /// the damage and conditions of the degree, then the reaction the target used when the attack missed.
    /// </summary>
    public sealed class EncounterSpellAttack : EncounterSequence
    {
        public enum Stages { OfferDefenseReaction, RollAttack, OfferDefensiveRoll, ApplyAttack, PlayMissReaction }

        private readonly Skirmish Fight;
        private readonly PlayerCharacter SpellUser;
        private readonly PlayerCharacter Target;
        private readonly StrikeRoll Roll;
        private readonly int SpellAttackBonus;
        private readonly EncounterDefenseReactionOffer DefenseReactionOffer;
        private Stages Stage;
        private int Natural;
        private int Bonus;
        private int MultipleAttackPenalty;
        private int Armor;
        private DefensiveRollChoice DefensiveRoll;
        private EncounterMissReaction MissReaction;

        public EncounterSpellAttack(Skirmish Fight, PlayerCharacter SpellUser, PlayerCharacter Target, StrikeRoll Roll, int SpellAttackBonus, int Natural)
        {
            this.Fight = Fight;
            this.SpellUser = SpellUser;
            this.Target = Target;
            this.Roll = Roll;
            this.SpellAttackBonus = SpellAttackBonus;
            this.Natural = Natural;
            DefenseReactionOffer = new EncounterDefenseReactionOffer(Fight, SpellUser, Target);
            Stage = Stages.OfferDefenseReaction;
        }

        public override void PlayStages()
        {
            if (Stage == Stages.OfferDefenseReaction)
            {
                DefenseReactionOffer.PlayStages();
                if (!DefenseReactionOffer.IsComplete)
                {
                    return;
                }

                Stage = Stages.RollAttack;
            }

            if (Stage == Stages.RollAttack)
            {
                if (FightRoll.FailsFlatCheck(Fight, SpellUser, Target))
                {
                    Fight.Report(new CombatLogLine().AddCombatant(SpellUser).AddText(" cast a spell at ").AddCombatant(Target).AddText(": ").AddCondition("flat check failed").AddText("."));
                    SpellUser.Combat.StrikesThisTurn++;
                    IsComplete = true;
                    return;
                }

                RollAttack();
                Stage = Stages.OfferDefensiveRoll;
            }

            if (Stage == Stages.OfferDefensiveRoll)
            {
                if (DefensiveRoll != null)
                {
                    if (!DefensiveRoll.Completed)
                    {
                        return;
                    }

                    Natural = DefensiveRoll.SelectedNatural;
                }

                Stage = Stages.ApplyAttack;
            }

            if (Stage == Stages.ApplyAttack)
            {
                ApplyAttack();
                Stage = Stages.PlayMissReaction;
            }

            if (MissReaction != null)
            {
                MissReaction.PlayStages();
            }

            if (MissReaction == null || MissReaction.IsComplete)
            {
                IsComplete = true;
            }
        }

        // Works out the Armor Class and the bonus of the attack, then lets the target reroll it once its degree is known.
        private void RollAttack()
        {
            int Defense = Fight.GetDefenseBonus(Target, true, false);
            if (DefenseReactionOffer.UsedReaction != null)
            {
                Defense = Math.Max(Defense, DefenseReactionOffer.UsedReaction.CircumstanceArmor);
            }

            Defense = Math.Max(0, Defense - Roll.SpellOutcome.CircumstanceArmorReduction);

            Armor = Fight.ArmorOf(Target, 0, Defense);
            Bonus = SpellAttackBonus + SpellUser.ActiveSpells.GetBonus("Status", "Attack") + SpellUser.ActiveSpells.GetBonus("Circumstance", "Attack")
                - Math.Max(Math.Max(SpellUser.Combat.StatusPenalty("Attack"), SpellUser.Combat.StatusPenalty("Spell")), ConditionRules.GetStatusPenaltyAgainst(SpellUser, Target, "Attack"))
                - Math.Max(SpellUser.Combat.CircumstancePenalty("Attack"), ConditionRules.GetCircumstancePenaltyAgainst(SpellUser, Target, "Attack"));
            Roll.CircumstanceDamageBonus -= ConditionRules.GetCircumstancePenaltyAgainst(SpellUser, Target, "Damage");
            MultipleAttackPenalty = 0;
            if (Roll.StrikesAlreadyMade > 0)
            {
                MultipleAttackPenalty = PracticeMath.MapPenalty(Roll.StrikesAlreadyMade);
            }

            StrikeDegree Degree = Roll.SpellOutcome.GetAttackDegree(Target, PracticeMath.Degree(Natural, Bonus, MultipleAttackPenalty, Armor));
            DefensiveRoll = Fight.AskDefensiveRoll(SpellUser, Target, DefensiveRollKinds.Attack, Degree, Natural, false);
        }

        private void ApplyAttack()
        {
            ConditionRules.EndOnHostileAction(Target);
            int HitPointsBefore = Target.CurrentHP;
            StrikeDegree Degree = Roll.SpellOutcome.GetAttackDegree(Target, PracticeMath.Degree(Natural, Bonus, MultipleAttackPenalty, Armor));
            Fight.LastDegree = Degree;
            Roll.Critical = Degree == StrikeDegree.CriticalSuccess;
            Roll.Hit = Degree == StrikeDegree.Success || Degree == StrikeDegree.CriticalSuccess;
            if (Roll.Hit)
            {
                SpellUser.Combat.ApplyStanceHitDamage(Target, Roll);
            }

            int Damage = FightRoll.SumSpellAttackWithResistance(Target, Roll, Degree, 0);
            string DamageWhen = null;
            if (Degree == StrikeDegree.Failure)
            {
                DamageWhen = "Failure";
            }
            else if (Roll.Hit)
            {
                DamageWhen = "Hit";
            }

            string AdditionalDamageWhen = null;
            int DyingIncrease = 1;
            if (Degree == StrikeDegree.CriticalSuccess)
            {
                AdditionalDamageWhen = "Critical";
                DyingIncrease = 2;
            }

            bool Nonlethal = Damage > 0 && FightRoll.IsNonlethal(Roll, DamageWhen, AdditionalDamageWhen, 2);
            Damage = FightRoll.ApplyHurt(Target, Damage, Nonlethal, DyingIncrease);
            FightRoll.RememberSpellPersistent(Target, Roll, Degree, "Critical");
            FightRoll.ApplyConditions(Target, Roll, Degree, SpellUser);
            Roll.SpellOutcome.GrantImmunity(Target, Degree);
            SpellUser.Combat.StrikesThisTurn++;
            Fight.LastDamage = Damage;
            Fight.Report(new CombatLogLine().AddCombatant(SpellUser).AddText(" cast a spell at ").AddCombatant(Target).AddText(": ").AddDegree(Degree).AddText("."));
            if (Damage > 0)
            {
                Fight.ReportOutcome(new CombatLogLine().AddCombatant(Target).AddText(" was hit for ").AddNumber(Damage).AddText(" damage, ").AddNumber(Target.CurrentHP).AddText(" HP left."));
                ConditionRules.SickenOnDamagingSource(SpellUser, Target);
            }

            Roll.SpellOutcome.KillIfDropped(Target, Fight);
            Roll.SpellOutcome.GiveSpellUserTemporaryHitPoints(SpellUser, Target, Degree, HitPointsBefore - Target.CurrentHP, Fight);
            Roll.SpellOutcome.AfflictCreature(SpellUser, Target, Degree, Fight);
            Roll.SpellOutcome.MoveCreature(SpellUser, Target, Roll, Degree);
            Roll.SpellOutcome.MakeCreatureFall(Target, Degree);
            Roll.SpellOutcome.GroundCreature(Target, Degree);
            Roll.SpellOutcome.PlaceZones(Degree, Fight);
            if (!Roll.Hit && DefenseReactionOffer.UsedReaction != null)
            {
                MissReaction = new EncounterMissReaction(Fight, DefenseReactionOffer.UsedReaction, Target, SpellUser);
            }
        }
    }
}
