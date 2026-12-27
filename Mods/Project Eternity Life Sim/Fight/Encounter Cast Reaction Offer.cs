using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Asks the creatures of the fight about their reactions to a spell being cast (Casts A Spell), before it takes effect: the creatures it targets first, then the others
    /// in the fight's order, never its user. Each creature is asked about its reactions in turn until it uses one or declines them all, and a reaction used is over
    /// before the next creature is asked (EncounterReactionFollowUp). What the reactions do is kept on the spell being cast (TriggeringSpell), which its resolution reads.
    /// </summary>
    public sealed class EncounterCastReactionOffer : EncounterSequence
    {
        private readonly Skirmish Fight;
        private readonly TriggeringSpell CastingSpell;
        private readonly ReactionTrigger Trigger;
        private readonly List<PlayerCharacter> ListReactor;
        private readonly List<CharacterReaction> ListReactorReaction;
        private int NextReactorIndex;
        private int NextReactionIndex;
        private PlayerCharacter ActiveReactor;
        private CharacterReaction OfferedReaction;
        private EncounterDecision ReactionDecision;
        private SpellTargetChoice ReactionTargetChoice;
        private EncounterReactionFollowUp ReactionFollowUp;

        public EncounterCastReactionOffer(Skirmish Fight, TriggeringSpell CastingSpell)
        {
            this.Fight = Fight;
            this.CastingSpell = CastingSpell;
            Trigger = new ReactionTrigger(CastingSpell.SpellUser, CastingSpell.ListTarget, "", null, CastingSpell);
            ListReactor = new List<PlayerCharacter>();
            ListReactorReaction = new List<CharacterReaction>();
            foreach (PlayerCharacter SpellTarget in CastingSpell.ListTarget)
            {
                if (SpellTarget != CastingSpell.SpellUser && !ListReactor.Contains(SpellTarget))
                {
                    ListReactor.Add(SpellTarget);
                }
            }

            foreach (PlayerCharacter Body in Fight.Bodies)
            {
                if (Body != CastingSpell.SpellUser && !ListReactor.Contains(Body))
                {
                    ListReactor.Add(Body);
                }
            }
        }

        public override void PlayStages()
        {
            while (!IsComplete)
            {
                if (ReactionFollowUp != null)
                {
                    ReactionFollowUp.PlayStages();
                    if (!ReactionFollowUp.IsComplete)
                    {
                        return;
                    }

                    ReactionFollowUp = null;
                }
                else if (ReactionTargetChoice != null)
                {
                    if (!ReactionTargetChoice.Answered)
                    {
                        return;
                    }

                    PlayerCharacter ChosenTarget = ReactionTargetChoice.ChosenTarget;
                    ReactionTargetChoice = null;
                    if (ChosenTarget != null)
                    {
                        UseOfferedReaction(ChosenTarget);
                    }
                }
                else if (ReactionDecision != null)
                {
                    if (!ReactionDecision.Answered)
                    {
                        return;
                    }

                    bool Accepted = ReactionDecision.Accepted;
                    ReactionDecision = null;
                    if (Accepted)
                    {
                        UseOfferedReaction(OfferedReaction.GetCastTarget(Fight, Trigger));
                    }
                }
                else if (CastingSpell.Counteracted)
                {
                    IsComplete = true;
                }
                else if (NextReactionIndex < ListReactorReaction.Count)
                {
                    OfferedReaction = ListReactorReaction[NextReactionIndex];
                    NextReactionIndex++;
                    OfferReaction();
                }
                else if (NextReactorIndex < ListReactor.Count)
                {
                    ActiveReactor = ListReactor[NextReactorIndex];
                    NextReactorIndex++;
                    ListReactorReaction.Clear();
                    NextReactionIndex = 0;
                    if (ActiveReactor.CurrentHP > 0)
                    {
                        // What it does without its reaction comes first, as recognizing the spell at a glance.
                        AddReactions(true);
                        AddReactions(false);
                    }
                }
                else
                {
                    IsComplete = true;
                }
            }
        }

        private void AddReactions(bool ActsWithoutReaction)
        {
            foreach (CharacterReaction OwnedReaction in ActiveReactor.GetReactions())
            {
                if (OwnedReaction.ActsWithoutReaction == ActsWithoutReaction)
                {
                    ListReactorReaction.Add(OwnedReaction);
                }
            }
        }

        // Asks the reactor about the offered reaction when it can use it: which creature to cast it at for a spell that needs one, or else whether to use it.
        // The AI skips a reaction it finds not worth it.
        private void OfferReaction()
        {
            if (!OfferedReaction.IsAvailable(Fight) || !CanUseOfferedReaction()
                || (OverworldEncounter.GetManualUser(ActiveReactor) == null && !OfferedReaction.IsWorthAI(Fight, LifeSimRequirement.CastsSpellRequirementName, Trigger)))
            {
                return;
            }

            if (OfferedReaction.ActsWithoutReaction)
            {
                UseOfferedReaction(OfferedReaction.GetCastTarget(Fight, Trigger));
                return;
            }

            string TriggerText = CastingSpell.SpellUser.Name + " casts " + CastingSpell.SpellName + ".";
            List<PlayerCharacter> ListTargetChoice = OfferedReaction.GetTargetChoices(Fight, Trigger);
            if (ListTargetChoice.Count > 0)
            {
                ReactionTargetChoice = Fight.AskSpellTarget(ActiveReactor, TriggerText, OfferedReaction.ReactionSpell, ListTargetChoice, OfferedReaction.ReactionSpell.HarmsReactionTarget(Trigger));
                return;
            }

            ReactionDecision = Fight.AskCombatDecision(ActiveReactor, TriggerText, "Use " + OfferedReaction.ReactionName, "Decline");
        }

        // The answer can come later: the reactor must still have the reaction and be able to use it. Once it used one, it is asked about no other.
        private void UseOfferedReaction(PlayerCharacter CastTarget)
        {
            if (OfferedReaction.IsKept() && CanUseOfferedReaction() && OfferedReaction.Spend(Fight))
            {
                OfferedReaction.ReportUse(Fight);
                EncounterSequence ReactionCast = OfferedReaction.Activate(Fight, LifeSimRequirement.CastsSpellRequirementName, Trigger, CastTarget);
                ReactionFollowUp = new EncounterReactionFollowUp(Fight, OfferedReaction, CastTarget, ReactionCast);
                if (!OfferedReaction.ActsWithoutReaction)
                {
                    NextReactionIndex = ListReactorReaction.Count;
                }
            }
        }

        // The contexts the reaction's requirements read: the reactor facing the spell's user, and the first creature the spell targets, if any.
        private bool CanUseOfferedReaction()
        {
            LifeSimBattleContext BattleContext = LifeSimCharacterParams.GlobalParams.BattleContext;
            BattleContext.Self = ActiveReactor;
            BattleContext.Opponent = CastingSpell.SpellUser;
            BattleContext.Roll = null;
            BattleContext.Fight = Fight;
            BattleContext.ThreatenedCreature = Trigger.ThreatenedCreature;
            return OfferedReaction.CanUse(Fight, LifeSimRequirement.CastsSpellRequirementName, Trigger);
        }
    }
}
