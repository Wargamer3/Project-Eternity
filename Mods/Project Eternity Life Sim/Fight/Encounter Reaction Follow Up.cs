namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The rest of a reaction once it acted: the offer that used it waits until the reaction's spell is cast, its saves and attacks included, so the reaction is over
    /// before what triggered it goes on. A reaction spell without a defense cast at another creature that isn't hostile to the reactor does that creature a favor:
    /// it is then asked about its reactions to it (EncounterBenefitReactionOffer).
    /// </summary>
    public sealed class EncounterReactionFollowUp : EncounterSequence
    {
        private readonly EncounterSequence ReactionCast;
        // The creature the reaction did a favor to. Null when it did none.
        private readonly EncounterBenefitReactionOffer BenefitOffer;

        /// <param name="ReactionCast">The cast of the reaction spell, or what a lasting spell's reaction starts. Null for a trait's, or a spell that wasn't cast.</param>
        public EncounterReactionFollowUp(Skirmish Fight, CharacterReaction UsedReaction, PlayerCharacter CastTarget, EncounterSequence ReactionCast)
        {
            this.ReactionCast = ReactionCast;
            PlayerCharacter Reactor = UsedReaction.Reactor;
            if (ReactionCast != null && UsedReaction.ReactionSpell != null && UsedReaction.ReactionSpell.CastSpell.Defense == Spell.Defenses.None && CastTarget != null && CastTarget != Reactor
                && !Fight.Relations.IsHostile(Reactor, CastTarget))
            {
                BenefitOffer = new EncounterBenefitReactionOffer(Fight, Reactor, CastTarget);
            }
        }

        public override void PlayStages()
        {
            if (ReactionCast != null && !ReactionCast.IsComplete)
            {
                return;
            }

            if (BenefitOffer != null)
            {
                BenefitOffer.PlayStages();
                if (!BenefitOffer.IsComplete)
                {
                    return;
                }
            }

            IsComplete = true;
        }
    }
}
