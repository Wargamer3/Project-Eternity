namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A creature would die (Skirmish.StartDeath): its death is held while the other creatures are asked about it (Would Die), as one that prevents it. It then dies
    /// (FightRoll.Kill), or stays alive (FightRoll.KeepAlive) when a reaction prevented its death or healed it, and once it died the other creatures are asked about
    /// its death (Dies).
    /// </summary>
    public sealed class EncounterDeath : EncounterSequence
    {
        public enum Stages { OfferBeforeDeath, Die, OfferAfterDeath }

        private readonly Skirmish Fight;
        public readonly CreatureDeath Death;
        private Stages Stage;
        private EncounterCreatureReactionOffer ReactionOffer;

        public EncounterDeath(Skirmish Fight, CreatureDeath Death)
        {
            this.Fight = Fight;
            this.Death = Death;
            ReactionOffer = new EncounterCreatureReactionOffer(Fight, EncounterCreatureReactionOffer.CreatureMoments.WouldDie, Death);
            Stage = Stages.OfferBeforeDeath;
        }

        public override void PlayStages()
        {
            if (Stage == Stages.OfferBeforeDeath)
            {
                ReactionOffer.PlayStages();
                if (!ReactionOffer.IsComplete)
                {
                    return;
                }

                ReactionOffer = null;
                Stage = Stages.Die;
            }

            if (Stage == Stages.Die)
            {
                PlayerCharacter Creature = Death.Creature;
                if (Death.IsPrevented || Creature.CurrentHP > 0)
                {
                    if (!Death.KeepsDyingValue)
                    {
                        FightRoll.KeepAlive(Creature);
                    }
                }
                else
                {
                    FightRoll.Kill(Creature);
                    Creature.Combat.DeathRound = Fight.Round;
                    Creature.Combat.DiedOfKillingEffect = Death.Cause == CreatureDeath.DeathCauses.KillingEffect;
                    Fight.ReportOutcome(new CombatLogLine().AddCombatant(Creature).AddText(" dies."));
                    ReactionOffer = new EncounterCreatureReactionOffer(Fight, EncounterCreatureReactionOffer.CreatureMoments.Dies, Death);
                }

                Stage = Stages.OfferAfterDeath;
            }

            if (ReactionOffer != null)
            {
                ReactionOffer.PlayStages();
                if (!ReactionOffer.IsComplete)
                {
                    return;
                }
            }

            IsComplete = true;
        }
    }
}
