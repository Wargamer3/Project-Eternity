using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The reactions of the combatants watching a mover, one reactor at a time, allies and enemies alike: reaction Strikes their traits start, and reaction spells
    /// they choose to cast. Their requirements say which movers they react to, as an enemy or an ally. Offered as a move action starts, for each space the mover
    /// leaves, and for each space it enters. Once it is complete, MovementInterrupted says whether one of them stopped the move.
    /// </summary>
    public sealed class EncounterMovementReactions : EncounterSequence
    {
        public enum Stages { BeginReactions, ChooseReactor, WaitForStrike, WaitForSpellAnswer, WaitForSpellReaction }

        public bool MovementInterrupted;
        private readonly OverworldEncounter Encounter;
        private readonly PlayerCharacter Mover;
        private readonly HashSet<PlayerCharacter> Reacted;
        private readonly bool StartsMoveAction;
        private readonly bool IsStride;
        private readonly bool IsLeap;
        // Opponent Movement as the move starts and as the mover leaves a space, Opponent Enters Space as it enters one.
        private readonly string MomentRequirementName;
        private readonly List<PlayerCharacter> ListReactor;
        private readonly ReactionTrigger Trigger;
        private Stages Stage;
        private EncounterReactionFollowUp ReactionFollowUp;
        private int NextReactorIndex;
        private PlayerCharacter ActiveReactor;
        private EncounterReactionStrike ActiveStrike;
        private CharacterReaction OfferedSpellReaction;
        private EncounterDecision SpellDecision;
        private SpellTargetChoice SpellTargetChoice;

        /// <param name="Reacted">The combatants that already reacted to this move. Each one that reacts here is added to it.</param>
        /// <param name="StartsMoveAction">True for the reactions offered as a move action starts, before the mover has moved.</param>
        public EncounterMovementReactions(OverworldEncounter Encounter, PlayerCharacter Mover, HashSet<PlayerCharacter> Reacted, bool StartsMoveAction, bool IsStride,
            bool IsLeap, string MomentRequirementName)
        {
            this.Encounter = Encounter;
            this.Mover = Mover;
            this.Reacted = Reacted;
            this.StartsMoveAction = StartsMoveAction;
            this.IsStride = IsStride;
            this.IsLeap = IsLeap;
            this.MomentRequirementName = MomentRequirementName;
            ListReactor = new List<PlayerCharacter>();
            Trigger = new ReactionTrigger(Mover);
            Stage = Stages.BeginReactions;
        }

        public override void PlayStages()
        {
            if (Stage == Stages.BeginReactions)
            {
                if (StartsMoveAction)
                {
                    Mover.Combat.TookMoveAction = true;
                    Mover.Combat.StartingMoveAction = true;
                }

                if (Encounter.Fight.InReaction)
                {
                    EndReactions(false);
                    return;
                }

                ListReactor.AddRange(Encounter.Fight.Bodies);
                Stage = Stages.ChooseReactor;
            }

            while (!IsComplete)
            {
                if (Stage == Stages.ChooseReactor)
                {
                    if (NextReactorIndex >= ListReactor.Count)
                    {
                        EndReactions(false);
                    }
                    else
                    {
                        PlayerCharacter NextReactor = ListReactor[NextReactorIndex];
                        NextReactorIndex++;
                        OfferReactorReactions(NextReactor);
                    }
                }
                else if (Stage == Stages.WaitForSpellReaction)
                {
                    ReactionFollowUp.PlayStages();
                    if (!ReactionFollowUp.IsComplete)
                    {
                        return;
                    }

                    ReactionFollowUp = null;
                    if (Mover.CurrentHP <= 0)
                    {
                        EndReactions(true);
                    }
                    else
                    {
                        Stage = Stages.ChooseReactor;
                    }
                }
                else if (Stage == Stages.WaitForStrike)
                {
                    if (!ActiveStrike.IsComplete)
                    {
                        return;
                    }

                    if (Mover.CurrentHP <= 0 || ReactionStrikeDisruptsMovement())
                    {
                        Encounter.Fight.ReportOutcome(new CombatLogLine().AddCombatant(Mover).AddText("'s movement is interrupted."));
                        EndReactions(true);
                    }
                    else
                    {
                        Stage = Stages.ChooseReactor;
                    }
                }
                else if (!AnswerSpellReaction())
                {
                    return;
                }
            }
        }

        // Activates what the reaction adds once its Strike is made. True when one of its effects stops the move.
        private bool ReactionStrikeDisruptsMovement()
        {
            LifeSimBattleContext BattleContext = LifeSimCharacterParams.GlobalParams.BattleContext;
            LifeSimMovementReactionContext ReactionContext = LifeSimCharacterParams.GlobalParams.MovementReactionContext;
            ReactionContext.DisruptsMovement = false;
            foreach (BaseAutomaticSkill ActiveSkill in ActiveStrike.ListActiveSkill)
            {
                BattleContext.Self = ActiveReactor;
                BattleContext.Opponent = Mover;
                BattleContext.Roll = ActiveStrike.Context.Roll;
                BattleContext.Fight = Encounter.Fight;
                ActiveSkill.AddSkillEffectsToTarget(LifeSimRequirement.AfterMovementReactionStrikeRequirementName);
            }

            return ReactionContext.DisruptsMovement;
        }

        // Lets the reactor make the first reaction Strike its traits give it against the mover, or else offers it a reaction spell it can cast at the moment.
        private void OfferReactorReactions(PlayerCharacter Reactor)
        {
            if (Reactor == Mover || Reactor.CurrentHP <= 0 || Reactor.Combat.IsRestrained() || Reacted.Contains(Reactor))
            {
                return;
            }

            LifeSimMovementReactionContext ReactionContext = LifeSimCharacterParams.GlobalParams.MovementReactionContext;
            foreach (CharacterReaction ReactorReaction in Reactor.GetReactions())
            {
                WriteMomentContext(Reactor);
                if (ReactorReaction.ReactionSpell == null)
                {
                    ReactionContext.ReactionName = ReactorReaction.ReactionName;
                    ReactionContext.StartedStrike = null;
                    ReactorReaction.ReactionSkill.AddSkillEffectsToTarget(MomentRequirementName);
                    if (ReactionContext.StartedStrike != null)
                    {
                        Reacted.Add(Reactor);
                        ActiveReactor = Reactor;
                        ActiveStrike = ReactionContext.StartedStrike;
                        Stage = Stages.WaitForStrike;
                        return;
                    }
                }
                else if (Encounter.Fight.HasReaction(Reactor, ReactorReaction.ReactionName) && ReactorReaction.CanUse(Encounter.Fight, MomentRequirementName, Trigger)
                    && (OverworldEncounter.GetManualUser(Reactor) != null || ReactorReaction.IsWorthAI(Encounter.Fight, MomentRequirementName, Trigger)))
                {
                    ActiveReactor = Reactor;
                    OfferedSpellReaction = ReactorReaction;
                    string TriggerText = Mover.Name + " moves.";
                    List<PlayerCharacter> ListTargetChoice = ReactorReaction.GetTargetChoices(Encounter.Fight, Trigger);
                    if (ListTargetChoice.Count > 0)
                    {
                        SpellTargetChoice = Encounter.Fight.AskSpellTarget(Reactor, TriggerText, ReactorReaction.ReactionSpell, ListTargetChoice,
                            ReactorReaction.ReactionSpell.CastSpell.Defense != Spell.Defenses.None);
                    }
                    else
                    {
                        SpellDecision = Encounter.Fight.AskCombatDecision(Reactor, TriggerText, "Use " + ReactorReaction.ReactionName, "Decline");
                    }

                    Stage = Stages.WaitForSpellAnswer;
                    return;
                }
            }
        }

        // Casts the offered reaction spell once the reactor accepted it, at the creature it chose. False while the answer waits.
        private bool AnswerSpellReaction()
        {
            PlayerCharacter CastTarget = null;
            bool Accepted = false;
            if (SpellTargetChoice != null)
            {
                if (!SpellTargetChoice.Answered)
                {
                    return false;
                }

                CastTarget = SpellTargetChoice.ChosenTarget;
                Accepted = CastTarget != null;
            }
            else
            {
                if (!SpellDecision.Answered)
                {
                    return false;
                }

                Accepted = SpellDecision.Accepted;
                CastTarget = OfferedSpellReaction.GetCastTarget(Encounter.Fight, Trigger);
            }

            SpellTargetChoice = null;
            SpellDecision = null;
            Stage = Stages.ChooseReactor;
            WriteMomentContext(ActiveReactor);
            // The answer can come later: the reactor must still have the reaction and be able to use it.
            if (Accepted && OfferedSpellReaction.IsKept() && OfferedSpellReaction.CanUse(Encounter.Fight, MomentRequirementName, Trigger)
                && Encounter.Fight.SpendReaction(ActiveReactor, OfferedSpellReaction.ReactionName))
            {
                Reacted.Add(ActiveReactor);
                EncounterSequence ReactionCast = OfferedSpellReaction.Activate(Encounter.Fight, MomentRequirementName, Trigger, CastTarget);
                ReactionFollowUp = new EncounterReactionFollowUp(Encounter.Fight, OfferedSpellReaction, CastTarget, ReactionCast);
                Stage = Stages.WaitForSpellReaction;
            }

            return true;
        }

        private void WriteMomentContext(PlayerCharacter Reactor)
        {
            LifeSimBattleContext BattleContext = LifeSimCharacterParams.GlobalParams.BattleContext;
            BattleContext.Self = Reactor;
            BattleContext.Opponent = Mover;
            BattleContext.Roll = null;
            BattleContext.Fight = Encounter.Fight;
            LifeSimMovementReactionContext ReactionContext = LifeSimCharacterParams.GlobalParams.MovementReactionContext;
            ReactionContext.StartsMoveAction = StartsMoveAction;
            ReactionContext.IsStride = IsStride;
            ReactionContext.IsLeap = IsLeap;
        }

        private void EndReactions(bool Interrupted)
        {
            if (StartsMoveAction)
            {
                Mover.Combat.StartingMoveAction = false;
            }

            MovementInterrupted = Interrupted;
            IsComplete = true;
        }
    }
}
