using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// What is under way in a fight for the creature that acts: the sequences that wait, the moves it makes and has others make, the minion that has its hand, and what its next
    /// result will tell. A fight in turns has a single one, as its creatures act one after the other. In real time each combatant has its own (Skirmish.GetAct): a creature that waits
    /// for its blow to land, or for the reactions to what it does, holds nobody else.
    /// </summary>
    public sealed class EncounterAct
    {
        public readonly List<EncounterSequence> ListActiveSequence;
        public readonly Queue<AreaDamageStepChoice> PendingAreaDamage;
        // The moves made without their cost that something waits for, as a Stride that is part of a spell or a Step a reaction gives.
        public readonly GrantedMoveQueue GrantedMoves;
        public MovementContestChoice PendingMovementContest;
        public UnarmedStrikePairPlayback ActiveStrikePair;
        public EncounterPairedMovement PairedMovement;
        public EncounterJumpStep ActiveJump;
        public EncounterSurfaceStride ActiveSurfaceStride;
        public EncounterAirEndpoint HeldAirEndpoint;
        public EncounterActivity ActiveActivity;
        // True while a Strike made as a reaction plays: no reaction to a movement is offered until it is over.
        public bool InReaction;

        // The minion its master commanded on the master's turn, such as an animal companion: it acts until it has used its actions, then the master goes on.
        public PlayerCharacter CommandedMinion;
        // Whether the minion that has the hand took it without being commanded, with the actions its uncommanded actions allow.
        public bool MinionActsUncommanded;
        // The companion that has the hand acts with the actions its master has left, how many it was given, and whether it gave the hand back without using any.
        public bool ActsWithMasterActions;
        public int SharedActionCount;
        public bool HasPassedSharedActions;
        // The minions that took their actions on the current turn: a minion acts once per turn of its master.
        public readonly List<PlayerCharacter> ListMinionThatActed;

        // The rolls and the combatants of the next result, gathered while it is worked out.
        public readonly List<string> ListPendingDetail;
        public readonly List<PlayerCharacter> ListPendingInvolved;

        // In real time, a round went by: the turn of the combatant ends and its next one starts once nothing it does is under way.
        public bool IsTurnDue;

        // Encounter: null for a roll made outside a fight.
        public EncounterAct(OverworldEncounter Encounter)
        {
            ListActiveSequence = new List<EncounterSequence>();
            PendingAreaDamage = new Queue<AreaDamageStepChoice>();
            GrantedMoves = new GrantedMoveQueue(Encounter);
            ListMinionThatActed = new List<PlayerCharacter>();
            ListPendingDetail = new List<string>();
            ListPendingInvolved = new List<PlayerCharacter>();
        }

        // True while a blow or a sequence started by the act is under way.
        public bool IsResolving()
        {
            return ListActiveSequence.Count > 0 || ActiveStrikePair != null || PendingAreaDamage.Count > 0;
        }

        // True while something the creature does still plays.
        public bool HasSequenceOf(PlayerCharacter Creature)
        {
            foreach (EncounterSequence ActiveSequence in ListActiveSequence)
            {
                if (ActiveSequence.Participant == Creature)
                {
                    return true;
                }
            }

            return false;
        }

        // The same, or while a move is contested: the creature can't start anything else.
        public bool IsWaiting()
        {
            return IsResolving() || PendingMovementContest != null;
        }

        // True while another creature than the one that acts is moved or lifted by what this act does: it does nothing on its own meanwhile.
        public bool IsMoving(PlayerCharacter Creature)
        {
            if (PairedMovement != null && PairedMovement.IsMoving(Creature))
            {
                return true;
            }

            GrantedMove CurrentMove = GrantedMoves.GetCurrent();
            return (CurrentMove != null && CurrentMove.Mover == Creature) || (PendingAreaDamage.Count > 0 && PendingAreaDamage.Peek().Impact.Target == Creature);
        }
    }
}
