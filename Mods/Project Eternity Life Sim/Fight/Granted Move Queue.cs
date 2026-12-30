using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The moves granted to the combatants of an encounter (GrantedMove), made one after the other while what gave them waits. Each waits for its mover's choice, unless its
    /// destination is set, then for its movement and the reactions to it. The moves such a reaction gives are made before the move goes on. Once a move its spell needs is
    /// missed, the next ones of that spell aren't made.
    /// </summary>
    public sealed class GrantedMoveQueue
    {
        private readonly OverworldEncounter Encounter;
        // The first one is being chosen or made.
        private readonly List<GrantedMove> ListPendingMove;

        public GrantedMoveQueue(OverworldEncounter Encounter)
        {
            this.Encounter = Encounter;
            ListPendingMove = new List<GrantedMove>();
        }

        public void Offer(List<GrantedMove> ListOfferedMove)
        {
            foreach (GrantedMove OfferedMove in ListOfferedMove)
            {
                if (OfferedMove.Rules.GivesFlight)
                {
                    GrantedFlight.Give(OfferedMove);
                }
            }

            // A move already under way waits for the reactions to it, and so for the moves they give.
            int FirstIndex = ListPendingMove.Count;
            if (FirstIndex > 0 && ListPendingMove[0].HasStarted())
            {
                FirstIndex = 0;
            }

            ListPendingMove.InsertRange(FirstIndex, ListOfferedMove);
        }

        // The move being chosen or made. Null when there is none.
        public GrantedMove GetCurrent()
        {
            if (Encounter.Ended || ListPendingMove.Count == 0)
            {
                return null;
            }

            return ListPendingMove[0];
        }

        // The granted move the creature is making or choosing in its encounter, whose rules its Speed and the ground follow. Null when there is none.
        public static GrantedMove GetMoveOf(PlayerCharacter Mover)
        {
            if (Mover.Combat.CombatEncounter == null)
            {
                return null;
            }

            foreach (EncounterAct CombatantAct in Mover.Combat.CombatEncounter.Fight.ListAct)
            {
                GrantedMove Move = CombatantAct.GrantedMoves.GetCurrent();
                if (Move != null && Move.Mover == Mover)
                {
                    return Move;
                }
            }

            return null;
        }

        // Makes the granted move of the character, or picks one of the destinations it draws from or keeps. False, with the reason in the fight's last result, when it can't be made so.
        public bool Choose(PlayerCharacter Character, GrantedMoveRules.Moves Kind, Vector3 Destination)
        {
            GrantedMove Move = GetCurrent();
            if (Move == null || Move.Mover != Character || Move.HasStarted() || !GrantedMoveStart.GetPossibleMoves(Encounter, Move).Contains(Kind))
            {
                return false;
            }

            if (Kind == GrantedMoveRules.Moves.Stand)
            {
                Character.Combat.Prone = false;
                Encounter.Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" stands."));
                Move.IsMade = true;
                Complete();
                return true;
            }

            Vector3 EndPoint = GrantedMoveStart.GetEndPoint(Character, Kind, Destination);
            if (Move.Rules.PickedDestinations == 0)
            {
                return StartMove(Move, Kind, EndPoint);
            }

            if (!GrantedMoveStart.PickDestination(Encounter, Move, Kind, EndPoint))
            {
                return false;
            }

            if (Move.ListPickedDestination.Count < Move.Rules.PickedDestinations)
            {
                return true;
            }

            if (Move.Rules.Destination == GrantedMoveRules.Destinations.KeptForLater)
            {
                KeepPickedDestinations(Move);
                return true;
            }

            return StartMove(Move, Kind, Move.ListPickedDestination[RandomHelper.Next(Move.ListPickedDestination.Count)]);
        }

        // The spell keeps the destinations its user picked, in their order, for the moves it makes later.
        private void KeepPickedDestinations(GrantedMove Move)
        {
            foreach (Vector3 PickedDestination in Move.ListPickedDestination)
            {
                Move.SourceSpell.KeptSpaces.Add(new FramedPoint(CombatFrame.FrameOf(Move.Mover), PickedDestination));
            }

            Move.IsMade = true;
            Complete();
        }

        // False, with the reason in the fight's last result, when the move can't go there. A teleportation is over at once.
        private bool StartMove(GrantedMove Move, GrantedMoveRules.Moves Kind, Vector3 Goal)
        {
            if (Kind == GrantedMoveRules.Moves.Teleport)
            {
                if (!GrantedMoveDestination.IsSet(Move.Rules) && !GrantedTeleport.CheckDestination(Encounter, Move, Goal))
                {
                    return false;
                }

                GrantedTeleport.Teleport(Encounter, Move.Mover, Goal, Move.SourceSpell);
                Move.IsMade = true;
                Complete();
                return true;
            }

            Move.Start = GrantedMoveStart.Begin(Encounter, Move, Kind, Goal);
            Move.IsMade = Move.HasStarted();
            return Move.HasStarted();
        }

        // False when nothing lets the move be made now, or when it has nowhere to go.
        private bool MakeSetMove(GrantedMove Move)
        {
            List<GrantedMoveRules.Moves> ListPossibleMove = GrantedMoveStart.GetPossibleMoves(Encounter, Move);
            Vector3 Destination;
            return ListPossibleMove.Count > 0 && GrantedMoveDestination.GetDestination(Encounter, Move, ListPossibleMove[0], out Destination)
                && StartMove(Move, ListPossibleMove[0], Destination);
        }

        // The character stays where it is, for the other moves the same source still offers it too.
        public void Decline(PlayerCharacter Character)
        {
            GrantedMove Move = GetCurrent();
            if (Move == null || Move.Mover != Character || Move.HasStarted())
            {
                return;
            }

            while (ListPendingMove.Count > 0 && ListPendingMove[0].Mover == Character && ListPendingMove[0].SourceName == Move.SourceName)
            {
                Complete();
            }
        }

        public void Update(GameTime Time)
        {
            GrantedMove Move = ListPendingMove[0];
            if (Move.HasStarted())
            {
                if (Encounter.HasMovementContest())
                {
                    Encounter.AnswerMovementContest();
                }
                else if (IsOver(Move, Time))
                {
                    Complete();
                }

                return;
            }

            if (GrantedMoveDestination.IsSet(Move.Rules))
            {
                if (!MakeSetMove(Move))
                {
                    Complete();
                }

                return;
            }

            bool CanMove = GrantedMoveStart.GetPossibleMoves(Encounter, Move).Count > 0;
            if (CanMove && (OverworldEncounter.GetManualUser(Move.Mover) != null || GrantedMoveAI.ChooseMove(Encounter, Move)))
            {
                return;
            }

            Complete();
        }

        // Nothing moves while the reactions to the start of the move wait for an answer.
        private bool IsOver(GrantedMove Move, GameTime Time)
        {
            if (!Move.Start.IsComplete && !Encounter.IsMoving(Move.Mover))
            {
                return false;
            }

            return Encounter.AdvanceMovement(Move.Mover, Time) && Move.Start.IsComplete;
        }

        private void Complete()
        {
            GrantedMove Move = RemoveFirst();
            Move.Complete(Encounter);
            MakingRoom.Follow(Encounter, Move);
            while (Move.IsMissed && ListPendingMove.Count > 0 && ListPendingMove[0].SourceSpell == Move.SourceSpell)
            {
                RemoveFirst().Complete(Encounter);
            }
        }

        private GrantedMove RemoveFirst()
        {
            GrantedMove FirstMove = ListPendingMove[0];
            ListPendingMove.RemoveAt(0);
            return FirstMove;
        }

        /// <summary>The encounter ends: nothing waits for the moves anymore.</summary>
        public void CompleteAll()
        {
            while (ListPendingMove.Count > 0)
            {
                Complete();
            }
        }
    }
}
