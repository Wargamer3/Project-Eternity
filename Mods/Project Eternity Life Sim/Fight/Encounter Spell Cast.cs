using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A spell being cast once its checks passed and its cost was paid (CastableSpell.Cast): the foes it is cast against answer it and can make its user waste it, those
    /// watching its user react to its gestures or to its ranged attack and can disrupt it, the creatures of the fight are asked about it (Casts A Spell), its user makes the
    /// motion of the spell, then it takes effect (CastableSpell.ApplyCast) when it leaves the hands, and it is complete once the sequences it started, as the saves against
    /// it, are. It keeps its own spell context, which it takes up again each time it goes on, as after a player answered.
    /// </summary>
    public sealed class EncounterSpellCast : EncounterSequence
    {
        public enum Stages { WaitForHostileActionAnswers, OfferWatcherReactions, OfferReactions, WaitForRelease, ApplyCast, WaitForStartedSequences }

        private readonly Skirmish Fight;
        private readonly CastableSpell SpellToCast;
        private readonly List<PlayerCharacter> ListTarget;
        private readonly int ActionsSpent;
        private readonly int Natural;
        // What triggered the spell when it is a reaction, null for a cast with actions.
        private readonly ReactionTrigger Trigger;
        private readonly LifeSimSpellCastContext SpellCastContext;
        private readonly HostileAction CastAction;
        private readonly EncounterHostileActionOffer HostileActionOffer;
        // Null for a cast that gives those who watch it no opening.
        private readonly EncounterWatcherReactions WatcherReactions;
        private readonly EncounterCastReactionOffer ReactionOffer;
        private readonly List<EncounterSequence> ListStartedSequence;
        // The moment the spell leaves its user's hands.
        private StrikeContact Release;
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
            bool IsAttack = SpellCastContext.Defense == Spell.Defenses.AC && !SpellCastContext.Outcome.MakesMeleeStrike;
            CastAction = new HostileAction(SpellToCast.SpellUser, SpellToCast.GetThreatenedFoes(Fight, ListTarget, SpellCastContext), IsAttack);
            HostileActionOffer = new EncounterHostileActionOffer(Fight, CastAction);
            Stage = Stages.WaitForHostileActionAnswers;
            // A spell cast as a reaction gives no opening.
            if (Trigger != null)
            {
                return;
            }

            if (SpellToCast.IsManipulateCast(SpellCastContext))
            {
                WatcherReactions = new EncounterWatcherReactions(SpellToCast.SpellUser.Combat.CombatEncounter, SpellToCast.SpellUser, EncounterWatcherReactions.Openings.ManipulateAction);
            }
            else if (SpellToCast.MakesRangedAttack(SpellCastContext))
            {
                WatcherReactions = new EncounterWatcherReactions(SpellToCast.SpellUser.Combat.CombatEncounter, SpellToCast.SpellUser, EncounterWatcherReactions.Openings.RangedAttack);
            }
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
            if (Stage == Stages.WaitForHostileActionAnswers)
            {
                HostileActionOffer.PlayStages();
                if (!HostileActionOffer.IsComplete)
                {
                    return;
                }

                if (CastAction.IsWasted)
                {
                    LoseSpell("The spell is wasted.");
                    return;
                }

                Stage = Stages.OfferWatcherReactions;
            }

            if (Stage == Stages.OfferWatcherReactions)
            {
                if (WatcherReactions != null)
                {
                    WatcherReactions.PlayStages();
                    if (!WatcherReactions.IsComplete)
                    {
                        return;
                    }

                    if (WatcherReactions.IsInterrupted)
                    {
                        LoseSpell("The spell is disrupted.");
                        return;
                    }
                }

                Stage = Stages.OfferReactions;
            }

            if (Stage == Stages.OfferReactions)
            {
                ReactionOffer.PlayStages();
                if (!ReactionOffer.IsComplete)
                {
                    return;
                }

                Release = SpellToCast.SpellUser.Combat.CombatEncounter.StartSpellMotion(SpellToCast, ListTarget, SpellCastContext, Trigger != null);
                Stage = Stages.WaitForRelease;
            }

            if (Stage == Stages.WaitForRelease)
            {
                if (!Release.IsReached())
                {
                    return;
                }

                Stage = Stages.ApplyCast;
            }

            if (Stage == Stages.ApplyCast)
            {
                SpellToCast.ApplyCast(Fight, ListTarget, ActionsSpent, Natural, Trigger, SpellCastContext, ListStartedSequence);
                OfferTouches();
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

        // A spell with a range of touch touches its targets. One that attacks touches the target it hits (EncounterSpellAttack).
        private void OfferTouches()
        {
            if (SpellToCast.CastSpell.Range != Spell.Ranges.Touch || SpellCastContext.Defense == Spell.Defenses.AC || SpellCastContext.Outcome.CastingSpell.Counteracted)
            {
                return;
            }

            foreach (PlayerCharacter TouchedCreature in SpellCastContext.Outcome.CastingSpell.ListTarget)
            {
                if (TouchedCreature != SpellToCast.SpellUser)
                {
                    Fight.OfferTouch(SpellToCast.SpellUser, TouchedCreature);
                }
            }
        }

        // The spell does nothing, and what it cost is spent.
        private void LoseSpell(string Result)
        {
            Fight.LastDegree = null;
            Fight.LastDamage = 0;
            Fight.LastResult = Result;
            IsComplete = true;
        }
    }
}
