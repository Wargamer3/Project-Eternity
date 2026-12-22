namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The rolls of one prepared Strike, played one stage at a time: the reactions to it before it is rolled, the attack roll, the reroll of the target,
    /// the reactions to a Strike that would hit, then to one that hits, the damage roll, then the reactions to the Strike once it is rolled, as an ally's quick reload. It stops while a creature has a question to answer and goes on once the answer is written.
    /// The damage is left in the context, not applied.
    /// </summary>
    public sealed class EncounterStrikeRolls : EncounterSequence
    {
        public enum Stages { OfferBeforeRollReactions, RollAttack, OfferDefensiveRoll, OfferWouldHitReactions, OfferHitReactions, RollDamage, OfferAfterRollReactions }

        public readonly StrikeContext Context;
        private readonly Skirmish Fight;
        private readonly EncounterAttackReactionOffer BeforeRollReactionOffer;
        private EncounterAttackReactionOffer WouldHitReactionOffer;
        private EncounterAttackReactionOffer HitReactionOffer;
        private EncounterAttackReactionOffer AfterRollReactionOffer;
        private Stages Stage;
        private DefensiveRollChoice DefensiveRoll;

        // Set when the flat check fails: the Strike ends there, without a damage roll.
        public bool FlatCheckFailed;

        public EncounterStrikeRolls(Skirmish Fight, StrikeContext Context)
        {
            this.Fight = Fight;
            this.Context = Context;
            BeforeRollReactionOffer = new EncounterAttackReactionOffer(Fight, Context.Attacker, Context.Target, true, Context.Ranged, Context.Roll, Context.Attack.Name,
                StrikeDegree.Failure, LifeSimRequirement.BeforeTargetedByAttackRequirementName, Context.Reactions);
            Stage = Stages.OfferBeforeRollReactions;
        }

        public override void PlayStages()
        {
            if (Stage == Stages.OfferBeforeRollReactions)
            {
                BeforeRollReactionOffer.PlayStages();
                if (!BeforeRollReactionOffer.IsComplete)
                {
                    return;
                }

                // A reaction that swapped its user with another creature, as a transposition, has the Strike resolved against that creature.
                PlayerCharacter RedirectedTarget = Context.Reactions.GetRedirectedTarget();
                if (RedirectedTarget != null)
                {
                    Fight.Strikes.RedirectStrike(Context, RedirectedTarget);
                }

                Stage = Stages.RollAttack;
            }

            if (Stage == Stages.RollAttack)
            {
                if (Fight.Strikes.RollStrikeAttack(Context))
                {
                    Stage = Stages.OfferDefensiveRoll;
                }
                else
                {
                    FlatCheckFailed = true;
                    IsComplete = true;
                    return;
                }
            }

            if (Stage == Stages.OfferDefensiveRoll)
            {
                if (!OfferDefensiveRoll())
                {
                    return;
                }

                StartWouldHitReactions();
            }

            if (Stage == Stages.OfferWouldHitReactions)
            {
                WouldHitReactionOffer.PlayStages();
                if (!WouldHitReactionOffer.IsComplete)
                {
                    return;
                }

                // A reaction to the hit can raise the target's Armor Class against it, as a repelling field: the damage roll reads the degree again.
                Fight.Strikes.ApplyReactionArmor(Context);
                StartHitReactions();
            }

            if (Stage == Stages.OfferHitReactions)
            {
                HitReactionOffer.PlayStages();
                if (!HitReactionOffer.IsComplete)
                {
                    return;
                }

                // What the reactions to the hit do after it, as a Step away, comes once the Strike is resolved.
                Context.Reactions.ListFollowUpSequence.AddRange(HitReactionOffer.ListReactionSequence);
                Stage = Stages.RollDamage;
            }

            if (Stage == Stages.RollDamage)
            {
                Fight.Strikes.RollStrikeDamage(Context);
                // The creatures are asked about the attack roll once its degree is final, after the target's reroll and the reactions to its hit.
                FightRoll.OfferCheckResult(new CheckEvent(Context.Attacker, CheckEvent.CheckKinds.Attack, "", Context.Degree));
                // A reaction can make the attacker pay for a Strike that ends badly, as force that lashes out once it critically fails.
                Context.Reactions.ApplyBacklash(Fight, Context.Attacker, Context.Degree);
                StartAfterRollReactions();
            }

            if (Stage == Stages.OfferAfterRollReactions)
            {
                AfterRollReactionOffer.PlayStages();
                if (!AfterRollReactionOffer.IsComplete)
                {
                    return;
                }

                IsComplete = true;
            }
        }

        // Lets the target reroll the attack once its degree is known. An image takes the blow before any reroll. False while the target chooses.
        private bool OfferDefensiveRoll()
        {
            if (DefensiveRoll == null)
            {
                if (Context.Target.Combat.Images <= 0)
                {
                    DefensiveRoll = Fight.AskDefensiveRoll(Context.Attacker, Context.Target, DefensiveRollKinds.Attack, Context.Degree, Context.Natural, Context.UsesFortune);
                }

                if (DefensiveRoll == null)
                {
                    return true;
                }
            }

            if (!DefensiveRoll.Completed)
            {
                return false;
            }

            Context.Natural = DefensiveRoll.SelectedNatural;
            return true;
        }

        // Asks the creatures of the fight about a Strike that would hit once the target kept its roll. A Strike an image takes, or one that misses, asks nothing.
        private void StartWouldHitReactions()
        {
            StrikeDegree Degree = PracticeMath.Degree(Context.Natural, Context.AttackBonus, Context.AttackPenalty, Context.Armor);
            if (Context.Target.Combat.Images > 0 || (Degree != StrikeDegree.Success && Degree != StrikeDegree.CriticalSuccess))
            {
                Stage = Stages.RollDamage;
                return;
            }

            WouldHitReactionOffer = new EncounterAttackReactionOffer(Fight, Context.Attacker, Context.Target, true, Context.Ranged, Context.Roll, Context.Attack.Name,
                Degree, LifeSimRequirement.TargetedAttackWouldHitRequirementName, Context.Reactions);
            Stage = Stages.OfferWouldHitReactions;
        }

        // Asks the creatures of the fight about a Strike that still hits once the reactions to a hit that would land are over, before its damage roll.
        private void StartHitReactions()
        {
            StrikeDegree Degree = PracticeMath.Degree(Context.Natural, Context.AttackBonus, Context.AttackPenalty, Context.Armor);
            if (Degree != StrikeDegree.Success && Degree != StrikeDegree.CriticalSuccess)
            {
                Stage = Stages.RollDamage;
                return;
            }

            HitReactionOffer = new EncounterAttackReactionOffer(Fight, Context.Attacker, Context.Target, true, Context.Ranged, Context.Roll, Context.Attack.Name,
                Degree, LifeSimRequirement.TargetedAttackHitRequirementName, Context.Reactions);
            Stage = Stages.OfferHitReactions;
        }

        // Asks the creatures of the fight about the Strike once it is rolled, before its damage is applied.
        private void StartAfterRollReactions()
        {
            AfterRollReactionOffer = new EncounterAttackReactionOffer(Fight, Context.Attacker, Context.Target, true, Context.Ranged, Context.Roll, Context.Attack.Name,
                Context.Degree, LifeSimRequirement.AfterTargetedAttackRollRequirementName, Context.Reactions);
            Stage = Stages.OfferAfterRollReactions;
        }
    }
}
