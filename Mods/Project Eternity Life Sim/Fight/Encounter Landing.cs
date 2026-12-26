namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A creature lands from a fall that would hurt it (Skirmish.Land): every creature is asked about it, the falling one first (Lands From A Fall), as one that slows
    /// its fall. Unless a reaction prevented the fall's damage, the creature takes it (EncounterHurt) and lands prone. One that takes none is asked what it does next (Landed Unharmed).
    /// </summary>
    public sealed class EncounterLanding : EncounterSequence
    {
        public enum Stages { OfferReactions, TakeDamage, OfferUnharmedReactions, WaitForHurt }

        private readonly Skirmish Fight;
        public readonly FallLanding Landing;
        private Stages Stage;
        private readonly EncounterCreatureReactionOffer ReactionOffer;
        private readonly EncounterCreatureReactionOffer UnharmedReactionOffer;
        private EncounterHurt FallHurt;

        public EncounterLanding(Skirmish Fight, FallLanding Landing)
        {
            this.Fight = Fight;
            this.Landing = Landing;
            ReactionOffer = new EncounterCreatureReactionOffer(Fight, Landing);
            UnharmedReactionOffer = new EncounterCreatureReactionOffer(Fight, EncounterCreatureReactionOffer.CreatureMoments.LandedUnharmed, Landing);
            Stage = Stages.OfferReactions;
        }

        public override void PlayStages()
        {
            if (Stage == Stages.OfferReactions)
            {
                ReactionOffer.PlayStages();
                if (!ReactionOffer.IsComplete)
                {
                    return;
                }

                Stage = Stages.TakeDamage;
            }

            if (Stage == Stages.TakeDamage)
            {
                int Damage = Landing.GetDamage();
                if (Landing.IsDamagePrevented || Damage <= 0)
                {
                    Stage = Stages.OfferUnharmedReactions;
                }
                else
                {
                    FallHurt = new EncounterHurt(Fight, new HurtEvent(Landing.Creature, null, Damage, false, 1, 1, true, false));
                    Stage = Stages.WaitForHurt;
                }
            }

            if (Stage == Stages.OfferUnharmedReactions)
            {
                UnharmedReactionOffer.PlayStages();
                IsComplete = UnharmedReactionOffer.IsComplete;
                return;
            }

            FallHurt.PlayStages();
            if (!FallHurt.IsComplete)
            {
                return;
            }

            int DamageDealt = FallHurt.Hurt.DamageDealt;
            if (DamageDealt > 0 && Landing.LandsOnFeet)
            {
                Fight.ReportOutcome(new CombatLogLine().AddCombatant(Landing.Creature).AddText(" takes ").AddNumber(DamageDealt).AddText(" bludgeoning damage from the fall and lands on its feet."));
            }
            else if (DamageDealt > 0)
            {
                Landing.Creature.Combat.Prone = true;
                Fight.ReportOutcome(new CombatLogLine().AddCombatant(Landing.Creature).AddText(" takes ").AddNumber(DamageDealt).AddText(" bludgeoning damage from the fall and lands ")
                    .AddCondition("prone").AddText("."));
            }

            IsComplete = true;
        }
    }
}
