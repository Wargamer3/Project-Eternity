using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A spell being cast once its checks passed and its cost was paid (CastableSpell.Cast): the creatures of the fight are asked about it (Casts A Spell), then it
    /// takes effect (CastableSpell.ApplyCast), and it is complete once the sequences it started, as the saves against it, are. It keeps its own spell context, which it
    /// takes up again each time it goes on, as after a player answered.
    /// </summary>
    public sealed class EncounterSpellCast : EncounterSequence
    {
        public enum Stages { OfferReactions, ApplyCast, WaitForStartedSequences }

        private readonly Skirmish Fight;
        private readonly CastableSpell SpellToCast;
        private readonly List<PlayerCharacter> ListTarget;
        private readonly int ActionsSpent;
        private readonly int Natural;
        // What triggered the spell when it is a reaction, null for a cast with actions.
        private readonly ReactionTrigger Trigger;
        private readonly LifeSimSpellCastContext SpellCastContext;
        private readonly EncounterCastReactionOffer ReactionOffer;
        private readonly List<EncounterSequence> ListStartedSequence;
        private Stages Stage;

        public EncounterSpellCast(Skirmish Fight, CastableSpell SpellToCast, List<PlayerCharacter> ListTarget, int ActionsSpent, int Natural, ReactionTrigger Trigger,
            LifeSimSpellCastContext SpellCastContext)
        {
            this.Fight = Fight;
            this.SpellToCast = SpellToCast;
            this.ListTarget = new List<PlayerCharacter>(ListTarget);
            this.ActionsSpent = ActionsSpent;
            this.Natural = Natural;
            this.Trigger = Trigger;
            this.SpellCastContext = SpellCastContext;
            ReactionOffer = new EncounterCastReactionOffer(Fight, SpellCastContext.Outcome.CastingSpell);
            ListStartedSequence = new List<EncounterSequence>();
            Stage = Stages.OfferReactions;
        }

        public override void PlayStages()
        {
            LifeSimCharacterParams Params = LifeSimCharacterParams.GlobalParams;
            Params.SpellCasts.ResumeCast(SpellCastContext);
            PlayCastStages();
            Params.SpellCasts.EndNestedCast();
        }

        private void PlayCastStages()
        {
            if (Stage == Stages.OfferReactions)
            {
                ReactionOffer.PlayStages();
                if (!ReactionOffer.IsComplete)
                {
                    return;
                }

                Stage = Stages.ApplyCast;
            }

            if (Stage == Stages.ApplyCast)
            {
                SpellToCast.ApplyCast(Fight, ListTarget, ActionsSpent, Natural, Trigger, SpellCastContext, ListStartedSequence);
                Stage = Stages.WaitForStartedSequences;
            }

            foreach (EncounterSequence StartedSequence in ListStartedSequence)
            {
                if (!StartedSequence.IsComplete)
                {
                    return;
                }
            }

            IsComplete = true;
        }
    }
}
