using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The reactions of the combatants watching a creature that gives them an opening, one reactor at a time, allies and enemies alike, each about its reactions in turn
    /// until it uses one: reaction Strikes their traits start, and reaction spells. Their requirements say which creatures they react to, as an enemy or an ally.
    /// Offered as a move action starts, for each space the creature leaves and enters, as it uses a manipulate or a concentrate action, and as it makes a ranged attack.
    /// Once it is complete, IsInterrupted says whether one of them stopped the move or the action.
    /// </summary>
    public sealed class EncounterWatcherReactions : EncounterSequence
    {
        public enum Openings : byte { Movement, ManipulateAction, RangedAttack, ConcentrateAction, Maneuver }
        public enum Stages { BeginReactions, OfferReactions, WaitForAnswer, WaitForStrike, WaitForReaction }

        public bool IsInterrupted;
        private readonly OverworldEncounter Encounter;
        private readonly PlayerCharacter WatchedCreature;
        private readonly Openings Opening;
        private readonly HashSet<PlayerCharacter> Reacted;
        // The one whose blow gives the opening, to only one of its allies. Null for the openings the creature gives by itself.
        private PlayerCharacter OpeningAttacker;
        // The maneuver that gives the opening, which a reaction can waste. Null for the other openings.
        public CreatureAction WatchedAction;
        private readonly bool StartsMoveAction;
        private readonly bool IsStride;
        private readonly bool IsLeap;
        // Opponent Movement as a move starts and as the creature leaves a space, Opponent Enters Space as it enters one, Opponent Maneuver for a maneuver that gives no other
        // opening, as an Escape, and Opponent Opening for the other openings.
        private readonly string MomentRequirementName;
        private readonly List<PlayerCharacter> ListReactor;
        private readonly List<CharacterReaction> ListReactorReaction;
        private readonly ReactionTrigger Trigger;
        private Stages Stage;
        private int NextReactorIndex;
        private int NextReactionIndex;
        private PlayerCharacter ActiveReactor;
        private CharacterReaction OfferedReaction;
        private EncounterDecision ReactionDecision;
        private SpellTargetChoice ReactionTargetChoice;
        private EncounterReactionStrike ActiveStrike;
        private EncounterReactionFollowUp ReactionFollowUp;

        // The reactions to a move.
        /// <param name="Reacted">The combatants that already reacted to this move. Each one that reacts here is added to it.</param>
        /// <param name="StartsMoveAction">True for the reactions offered as a move action starts, before the creature has moved.</param>
        public EncounterWatcherReactions(OverworldEncounter Encounter, PlayerCharacter WatchedCreature, HashSet<PlayerCharacter> Reacted, bool StartsMoveAction, bool IsStride,
            bool IsLeap, string MomentRequirementName)
            : this(Encounter, WatchedCreature, Openings.Movement, Reacted, StartsMoveAction, IsStride, IsLeap, MomentRequirementName)
        {
        }

        // The reactions to another opening than a move.
        public EncounterWatcherReactions(OverworldEncounter Encounter, PlayerCharacter WatchedCreature, Openings Opening)
            : this(Encounter, WatchedCreature, Opening, new HashSet<PlayerCharacter>(), false, false, false, LifeSimRequirement.OpponentOpeningRequirementName)
        {
        }

        // The reactions to a maneuver that is neither a move action nor a manipulate action.
        public EncounterWatcherReactions(OverworldEncounter Encounter, CreatureAction WatchedAction)
            : this(Encounter, WatchedAction.ActingCreature, Openings.Maneuver, new HashSet<PlayerCharacter>(), false, false, false, LifeSimRequirement.OpponentManeuverRequirementName)
        {
            this.WatchedAction = WatchedAction;
        }

        // The reaction of one ally of the attacker to a creature its blow left open, as if the creature did something that gives that opening.
        public EncounterWatcherReactions(OverworldEncounter Encounter, PlayerCharacter WatchedCreature, Openings Opening, PlayerCharacter OpeningAttacker)
            : this(Encounter, WatchedCreature, Opening)
        {
            this.OpeningAttacker = OpeningAttacker;
        }

        private EncounterWatcherReactions(OverworldEncounter Encounter, PlayerCharacter WatchedCreature, Openings Opening, HashSet<PlayerCharacter> Reacted, bool StartsMoveAction,
            bool IsStride, bool IsLeap, string MomentRequirementName)
        {
            this.Encounter = Encounter;
            this.WatchedCreature = WatchedCreature;
            this.Opening = Opening;
            this.Reacted = Reacted;
            this.StartsMoveAction = StartsMoveAction;
            this.IsStride = IsStride;
            this.IsLeap = IsLeap;
            this.MomentRequirementName = MomentRequirementName;
            ListReactor = new List<PlayerCharacter>();
            ListReactorReaction = new List<CharacterReaction>();
            Trigger = new ReactionTrigger(WatchedCreature);
            Stage = Stages.BeginReactions;
        }

        public override void PlayStages()
        {
            if (Stage == Stages.BeginReactions)
            {
                if (StartsMoveAction)
                {
                    WatchedCreature.Combat.TookMoveAction = true;
                    WatchedCreature.Combat.StartingMoveAction = true;
                }

                if (Encounter.Fight.PlayedAct.InReaction)
                {
                    EndReactions(false);
                    return;
                }

                foreach (PlayerCharacter Combatant in Encounter.Fight.Bodies)
                {
                    if (OpeningAttacker == null || Encounter.Fight.Relations.IsAllied(Combatant, OpeningAttacker))
                    {
                        ListReactor.Add(Combatant);
                    }
                }

                Stage = Stages.OfferReactions;
            }

            while (!IsComplete)
            {
                if (Stage == Stages.WaitForAnswer)
                {
                    if (!ReadAnswer())
                    {
                        return;
                    }
                }
                else if (Stage == Stages.WaitForStrike)
                {
                    if (!ActiveStrike.IsComplete)
                    {
                        return;
                    }

                    bool IsStopped = ReactionStrikeInterrupts() || WatchedCreature.CurrentHP <= 0;
                    if (OpeningAttacker != null)
                    {
                        // The creature was doing nothing the reaction could stop.
                        EndReactions(false);
                    }
                    else if (IsStopped)
                    {
                        ReportInterruption();
                        EndReactions(true);
                    }
                    else
                    {
                        Stage = Stages.OfferReactions;
                    }
                }
                else if (Stage == Stages.WaitForReaction)
                {
                    ReactionFollowUp.PlayStages();
                    if (!ReactionFollowUp.IsComplete)
                    {
                        return;
                    }

                    ReactionFollowUp = null;
                    Stage = Stages.OfferReactions;
                    if (WatchedCreature.CurrentHP <= 0)
                    {
                        EndReactions(true);
                    }
                    else if (WatchedAction != null && WatchedAction.IsWasted)
                    {
                        ReportInterruption();
                        EndReactions(true);
                    }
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
                    if (ActiveReactor != WatchedCreature && ActiveReactor.CurrentHP > 0 && !ActiveReactor.Combat.IsRestrained() && !Reacted.Contains(ActiveReactor))
                    {
                        ListReactorReaction.AddRange(ActiveReactor.GetReactions());
                    }
                }
                else
                {
                    EndReactions(false);
                }
            }
        }

        // Activates what the reaction adds once its Strike is made. True when one of its effects stops the move or the action.
        private bool ReactionStrikeInterrupts()
        {
            LifeSimBattleContext BattleContext = LifeSimCharacterParams.GlobalParams.BattleContext;
            LifeSimWatcherReactionContext ReactionContext = LifeSimCharacterParams.GlobalParams.WatcherReactionContext;
            ReactionContext.InterruptsCreature = false;
            foreach (BaseAutomaticSkill ActiveSkill in ActiveStrike.ListActiveSkill)
            {
                WriteMomentContext();
                BattleContext.Roll = ActiveStrike.Context.Roll;
                ActiveSkill.AddSkillEffectsToTarget(LifeSimRequirement.AfterMovementReactionStrikeRequirementName);
            }

            return ReactionContext.InterruptsCreature;
        }

        private void ReportInterruption()
        {
            string InterruptionText = "'s action is disrupted.";
            if (Opening == Openings.Movement && WatchedAction == null)
            {
                InterruptionText = "'s movement is interrupted.";
            }

            Encounter.Fight.ReportOutcome(new CombatLogLine().AddCombatant(WatchedCreature).AddText(InterruptionText));
        }

        private string GetTriggerText()
        {
            if (OpeningAttacker != null)
            {
                return OpeningAttacker.Name + " leaves " + WatchedCreature.Name + " open.";
            }

            if (WatchedAction != null)
            {
                return WatchedCreature.Name + " uses " + WatchedAction.Name + ".";
            }

            switch (Opening)
            {
                case Openings.ManipulateAction:
                    return WatchedCreature.Name + " uses a manipulate action.";

                case Openings.ConcentrateAction:
                    return WatchedCreature.Name + " uses a concentrate action.";

                case Openings.RangedAttack:
                    return WatchedCreature.Name + " makes a ranged attack.";

                default:
                    return WatchedCreature.Name + " moves.";
            }
        }

        // Asks the reactor about the offered reaction when it can use it: which creature to cast it at for a spell that needs one, or else whether to use it.
        // The AI skips a reaction it finds not worth it.
        private void OfferReaction()
        {
            WriteMomentContext();
            if (!OfferedReaction.IsAvailable(Encounter.Fight) || !OfferedReaction.CanUse(Encounter.Fight, MomentRequirementName, Trigger)
                || (OverworldEncounter.GetManualUser(ActiveReactor) == null && !OfferedReaction.IsWorthAI(Encounter.Fight, MomentRequirementName, Trigger)))
            {
                return;
            }

            if (OfferedReaction.ActsWithoutReaction)
            {
                UseOfferedReaction(OfferedReaction.GetCastTarget(Encounter.Fight, Trigger));
                return;
            }

            List<PlayerCharacter> ListTargetChoice = OfferedReaction.GetTargetChoices(Encounter.Fight, Trigger);
            if (ListTargetChoice.Count > 0)
            {
                ReactionTargetChoice = Encounter.Fight.AskSpellTarget(ActiveReactor, GetTriggerText(), OfferedReaction.ReactionSpell, ListTargetChoice,
                    OfferedReaction.ReactionSpell.HarmsReactionTarget(Trigger));
            }
            else
            {
                ReactionDecision = Encounter.Fight.AskCombatDecision(ActiveReactor, GetTriggerText(), "Use " + OfferedReaction.ReactionName, "Decline");
            }

            Stage = Stages.WaitForAnswer;
        }

        // Uses the offered reaction once the reactor accepted it, at the creature it chose. False while the answer waits.
        private bool ReadAnswer()
        {
            PlayerCharacter CastTarget;
            bool Accepted;
            if (ReactionTargetChoice != null)
            {
                if (!ReactionTargetChoice.Answered)
                {
                    return false;
                }

                CastTarget = ReactionTargetChoice.ChosenTarget;
                Accepted = CastTarget != null;
            }
            else
            {
                if (!ReactionDecision.Answered)
                {
                    return false;
                }

                Accepted = ReactionDecision.Accepted;
                CastTarget = OfferedReaction.GetCastTarget(Encounter.Fight, Trigger);
            }

            ReactionTargetChoice = null;
            ReactionDecision = null;
            Stage = Stages.OfferReactions;
            if (Accepted)
            {
                UseOfferedReaction(CastTarget);
            }
            else
            {
                ForgetDeclinedReaction();
            }

            return true;
        }

        // The answer can come later: the reactor must still have the reaction and be able to use it. Once it used one, it is asked about no other.
        private void UseOfferedReaction(PlayerCharacter CastTarget)
        {
            WriteMomentContext();
            if (!OfferedReaction.IsKept() || !OfferedReaction.CanUse(Encounter.Fight, MomentRequirementName, Trigger) || !OfferedReaction.Spend(Encounter.Fight))
            {
                return;
            }

            if (!OfferedReaction.ActsWithoutReaction)
            {
                Reacted.Add(ActiveReactor);
                NextReactionIndex = ListReactorReaction.Count;
                if (OpeningAttacker != null)
                {
                    NextReactorIndex = ListReactor.Count;
                }
            }

            LifeSimWatcherReactionContext ReactionContext = LifeSimCharacterParams.GlobalParams.WatcherReactionContext;
            ReactionContext.ReactionName = OfferedReaction.ReactionName;
            ReactionContext.StartedStrike = null;
            EncounterSequence ReactionCast = OfferedReaction.Activate(Encounter.Fight, MomentRequirementName, Trigger, CastTarget);
            // A spell cast as a reaction makes no reaction Strike: the one the context names then is that of another opening.
            if (OfferedReaction.ReactionSpell == null && ReactionContext.StartedStrike != null)
            {
                ActiveStrike = ReactionContext.StartedStrike;
                Stage = Stages.WaitForStrike;
                return;
            }

            ReactionFollowUp = new EncounterReactionFollowUp(Encounter.Fight, OfferedReaction, CastTarget, ReactionCast);
            Stage = Stages.WaitForReaction;
        }

        // The same reaction from another source, as Reactive Strike from a class and from a spell, isn't offered again.
        private void ForgetDeclinedReaction()
        {
            for (int R = ListReactorReaction.Count - 1; R >= NextReactionIndex; R--)
            {
                if (ListReactorReaction[R].ReactionName == OfferedReaction.ReactionName)
                {
                    ListReactorReaction.RemoveAt(R);
                }
            }
        }

        private void WriteMomentContext()
        {
            LifeSimBattleContext BattleContext = LifeSimCharacterParams.GlobalParams.BattleContext;
            BattleContext.Self = ActiveReactor;
            BattleContext.Opponent = WatchedCreature;
            BattleContext.Roll = null;
            BattleContext.Fight = Encounter.Fight;
            BattleContext.TriggeringAction = WatchedAction;
            LifeSimWatcherReactionContext ReactionContext = LifeSimCharacterParams.GlobalParams.WatcherReactionContext;
            ReactionContext.Opening = Opening;
            ReactionContext.StartsMoveAction = StartsMoveAction;
            ReactionContext.IsStride = IsStride;
            ReactionContext.IsLeap = IsLeap;
        }

        private void EndReactions(bool Interrupted)
        {
            if (StartsMoveAction)
            {
                WatchedCreature.Combat.StartingMoveAction = false;
            }

            IsInterrupted = Interrupted;
            IsComplete = true;
        }
    }
}
