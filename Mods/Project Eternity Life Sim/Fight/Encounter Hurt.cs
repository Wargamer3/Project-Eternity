namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A creature takes a hurt in a fight (Skirmish.Hurt). When the hurt would bring it to 0 Hit Points, the creature is asked about it first (Would Be Reduced To 0
    /// Hit Points), as one that keeps 1 Hit Point or gives part of the damage to another creature. The hurt is then taken (FightRoll.TakeHurt), the other creatures
    /// are asked about it once it brought the creature to 0 Hit Points (Reduced To 0 Hit Points), and a death it would cause is held for the reactions to it
    /// (EncounterDeath).
    /// </summary>
    public sealed class EncounterHurt : EncounterSequence
    {
        public enum Stages { ShareDamage, OfferBeforeHurt, TakeHurt, OfferAfterHurt, WaitForDeath }

        private readonly Skirmish Fight;
        public readonly HurtEvent Hurt;
        private Stages Stage;
        private EncounterCreatureReactionOffer ReactionOffer;
        private EncounterDeath HeldDeath;
        // True when the creature took time to answer before the hurt: what reported the hurt in the meantime told the Hit Points it had before.
        private bool WaitedForReactions;

        public EncounterHurt(Skirmish Fight, HurtEvent Hurt)
        {
            this.Fight = Fight;
            this.Hurt = Hurt;
            Stage = Stages.ShareDamage;
        }

        public override void PlayStages()
        {
            if (Stage == Stages.ShareDamage)
            {
                Hurt.Target.ActiveSpells.ShareDamage(Hurt, Fight);
                Stage = Stages.OfferBeforeHurt;
            }

            if (Stage == Stages.OfferBeforeHurt)
            {
                if (ReactionOffer == null && FightRoll.WouldReduceToZeroHitPoints(Hurt))
                {
                    ReactionOffer = new EncounterCreatureReactionOffer(Fight, EncounterCreatureReactionOffer.CreatureMoments.WouldBeReducedToZeroHitPoints, Hurt);
                }

                if (ReactionOffer != null)
                {
                    ReactionOffer.PlayStages();
                    if (!ReactionOffer.IsComplete)
                    {
                        WaitedForReactions = true;
                        return;
                    }

                    ReactionOffer = null;
                }

                Stage = Stages.TakeHurt;
            }

            if (Stage == Stages.TakeHurt)
            {
                FightRoll.TakeHurt(Hurt);
                if (WaitedForReactions)
                {
                    Fight.ReportOutcome(new CombatLogLine().AddCombatant(Hurt.Target).AddText(" has ").AddNumber(Hurt.Target.CurrentHP).AddText(" HP left."));
                }

                foreach (HurtHealing ActiveHealing in Hurt.ListHealing)
                {
                    ActiveHealing.Heal(Hurt, Fight);
                }

                foreach (HurtLateOutcome ActiveOutcome in Hurt.ListLateOutcome)
                {
                    ActiveOutcome.Give(Fight);
                }

                if (Hurt.ReducedToZeroHitPoints)
                {
                    Hurt.Target.ActiveSpells.EndDamageShares();
                    ReactionOffer = new EncounterCreatureReactionOffer(Fight, EncounterCreatureReactionOffer.CreatureMoments.ReducedToZeroHitPoints, Hurt);
                }

                Stage = Stages.OfferAfterHurt;
            }

            if (Stage == Stages.OfferAfterHurt)
            {
                if (ReactionOffer != null)
                {
                    ReactionOffer.PlayStages();
                    if (!ReactionOffer.IsComplete)
                    {
                        return;
                    }
                }

                if (Hurt.DeathCause != CreatureDeath.DeathCauses.None)
                {
                    HeldDeath = new EncounterDeath(Fight, new CreatureDeath(Hurt.Target.Vitality.Holder, Hurt.DeathCause));
                }

                Stage = Stages.WaitForDeath;
            }

            if (HeldDeath != null)
            {
                HeldDeath.PlayStages();
                if (!HeldDeath.IsComplete)
                {
                    return;
                }
            }

            IsComplete = true;
        }
    }
}
