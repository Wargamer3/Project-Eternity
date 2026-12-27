using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Asks the creature an ally's reaction did a favor to about its reactions to it (Ally Reaction Benefit), as one that returns the favor. Only that creature is asked,
    /// the ally that reacted is its opponent, and a reaction it uses is over before the offer ends.
    /// </summary>
    public sealed class EncounterBenefitReactionOffer : EncounterSequence
    {
        private readonly Skirmish Fight;
        private readonly PlayerCharacter HelpingAlly;
        private readonly PlayerCharacter HelpedCreature;
        private readonly ReactionTrigger Trigger;
        private readonly List<CharacterReaction> ListReaction;
        private int NextReactionIndex;
        private bool HasListedReactions;
        private CharacterReaction OfferedReaction;
        private EncounterDecision ReactionDecision;
        private SpellTargetChoice ReactionTargetChoice;
        private EncounterReactionFollowUp ReactionFollowUp;

        public EncounterBenefitReactionOffer(Skirmish Fight, PlayerCharacter HelpingAlly, PlayerCharacter HelpedCreature)
        {
            this.Fight = Fight;
            this.HelpingAlly = HelpingAlly;
            this.HelpedCreature = HelpedCreature;
            Trigger = new ReactionTrigger(HelpingAlly, HelpedCreature, "", null);
            ListReaction = new List<CharacterReaction>();
        }

        public override void PlayStages()
        {
            if (!HasListedReactions)
            {
                HasListedReactions = true;
                if (HelpedCreature.CurrentHP > 0)
                {
                    ListReaction.AddRange(HelpedCreature.GetReactions());
                }
            }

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
                else if (NextReactionIndex < ListReaction.Count)
                {
                    OfferedReaction = ListReaction[NextReactionIndex];
                    NextReactionIndex++;
                    OfferReaction();
                }
                else
                {
                    IsComplete = true;
                }
            }
        }

        private void OfferReaction()
        {
            if (!OfferedReaction.IsAvailable(Fight) || !CanUseOfferedReaction()
                || (OverworldEncounter.GetManualUser(HelpedCreature) == null && !OfferedReaction.IsWorthAI(Fight, LifeSimRequirement.AllyReactionBenefitRequirementName, Trigger)))
            {
                return;
            }

            if (OfferedReaction.ActsWithoutReaction)
            {
                UseOfferedReaction(OfferedReaction.GetCastTarget(Fight, Trigger));
                return;
            }

            string TriggerText = HelpingAlly.Name + " used a reaction to help " + HelpedCreature.Name + ".";
            List<PlayerCharacter> ListTargetChoice = OfferedReaction.GetTargetChoices(Fight, Trigger);
            if (ListTargetChoice.Count > 0)
            {
                ReactionTargetChoice = Fight.AskSpellTarget(HelpedCreature, TriggerText, OfferedReaction.ReactionSpell, ListTargetChoice, OfferedReaction.ReactionSpell.HarmsReactionTarget(Trigger));
                return;
            }

            ReactionDecision = Fight.AskCombatDecision(HelpedCreature, TriggerText, "Use " + OfferedReaction.ReactionName, "Decline");
        }

        // Once it used one, it is asked about no other.
        private void UseOfferedReaction(PlayerCharacter CastTarget)
        {
            if (OfferedReaction.IsKept() && CanUseOfferedReaction() && OfferedReaction.Spend(Fight))
            {
                OfferedReaction.ReportUse(Fight);
                EncounterSequence ReactionCast = OfferedReaction.Activate(Fight, LifeSimRequirement.AllyReactionBenefitRequirementName, Trigger, CastTarget);
                ReactionFollowUp = new EncounterReactionFollowUp(Fight, OfferedReaction, CastTarget, ReactionCast);
                if (!OfferedReaction.ActsWithoutReaction)
                {
                    NextReactionIndex = ListReaction.Count;
                }
            }
        }

        private bool CanUseOfferedReaction()
        {
            LifeSimBattleContext BattleContext = LifeSimCharacterParams.GlobalParams.BattleContext;
            BattleContext.Self = HelpedCreature;
            BattleContext.Opponent = HelpingAlly;
            BattleContext.Roll = null;
            BattleContext.Fight = Fight;
            BattleContext.ThreatenedCreature = HelpedCreature;
            return OfferedReaction.CanUse(Fight, LifeSimRequirement.AllyReactionBenefitRequirementName, Trigger);
        }
    }
}
