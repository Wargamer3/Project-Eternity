using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The reaction Strikes of the combatants watching a mover, one reactor at a time.
    /// Once it is complete, MovementInterrupted says whether one of them stopped the move.
    /// </summary>
    public sealed class EncounterMovementReactions : EncounterSequence
    {
        public enum Stages { BeginReactions, ChooseReactor, WaitForStrike }

        public bool MovementInterrupted;
        private readonly OverworldEncounter Encounter;
        private readonly PlayerCharacter Mover;
        private readonly HashSet<PlayerCharacter> Reacted;
        private readonly bool StartsMoveAction;
        private readonly List<PlayerCharacter> ListReactor;
        private Stages Stage;
        private int NextReactorIndex;
        private PlayerCharacter ActiveReactor;
        private EncounterReactionStrike ActiveStrike;

        /// <param name="Reacted">The combatants that already reacted to this move. Each one that reacts here is added to it.</param>
        /// <param name="StartsMoveAction">True for the reactions offered as a move action starts, before the mover has moved.</param>
        public EncounterMovementReactions(OverworldEncounter Encounter, PlayerCharacter Mover, HashSet<PlayerCharacter> Reacted, bool StartsMoveAction)
        {
            this.Encounter = Encounter;
            this.Mover = Mover;
            this.Reacted = Reacted;
            this.StartsMoveAction = StartsMoveAction;
            ListReactor = new List<PlayerCharacter>();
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
                        StartReactorStrike(NextReactor);
                    }
                }
                else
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

        // Lets the reactor make the first reaction Strike its traits give it against the mover.
        private void StartReactorStrike(PlayerCharacter Reactor)
        {
            if (Reactor.CurrentHP <= 0 || Reactor.Combat.IsRestrained() || Reacted.Contains(Reactor)
                || Reactor.SharedMapContex.CurrentMapInfo != Mover.SharedMapContex.CurrentMapInfo || !Encounter.Fight.Relations.IsHostile(Reactor, Mover))
            {
                return;
            }

            LifeSimBattleContext BattleContext = LifeSimCharacterParams.GlobalParams.BattleContext;
            LifeSimMovementReactionContext ReactionContext = LifeSimCharacterParams.GlobalParams.MovementReactionContext;
            foreach (BaseAutomaticSkill ActiveSkill in Reactor.GetTraitSkills())
            {
                BattleContext.Self = Reactor;
                BattleContext.Opponent = Mover;
                BattleContext.Roll = null;
                BattleContext.Fight = Encounter.Fight;
                ReactionContext.ReactionName = ActiveSkill.Description;
                ReactionContext.StartedStrike = null;
                ActiveSkill.AddSkillEffectsToTarget(LifeSimRequirement.OpponentMovementRequirementName);
                if (ReactionContext.StartedStrike != null)
                {
                    Reacted.Add(Reactor);
                    ActiveReactor = Reactor;
                    ActiveStrike = ReactionContext.StartedStrike;
                    Stage = Stages.WaitForStrike;
                    return;
                }
            }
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
