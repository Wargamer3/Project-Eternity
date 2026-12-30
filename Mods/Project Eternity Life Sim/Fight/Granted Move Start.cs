using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The kinds of moves a granted move can still be made with, and its start toward a destination, measured with its own rules instead of those of the move's action.
    /// </summary>
    public static class GrantedMoveStart
    {
        // In the order a list shows them.
        private static readonly GrantedMoveRules.Moves[] ArrayMove = new GrantedMoveRules.Moves[]
        {
            GrantedMoveRules.Moves.Stand, GrantedMoveRules.Moves.Stride, GrantedMoveRules.Moves.Travel, GrantedMoveRules.Moves.Fly, GrantedMoveRules.Moves.Teleport,
            GrantedMoveRules.Moves.Carry, GrantedMoveRules.Moves.Passage, GrantedMoveRules.Moves.Burrow, GrantedMoveRules.Moves.Glide, GrantedMoveRules.Moves.Leap,
            GrantedMoveRules.Moves.Step
        };

        public static List<GrantedMoveRules.Moves> GetPossibleMoves(OverworldEncounter Encounter, GrantedMove Move)
        {
            List<GrantedMoveRules.Moves> ListPossibleMove = new List<GrantedMoveRules.Moves>();
            PlayerCharacter Mover = Move.Mover;
            if (Mover.Combat.CombatEncounter != Encounter || Mover.CurrentHP <= 0 || Encounter.IsMoving(Mover))
            {
                return ListPossibleMove;
            }

            // A creature that can't act still goes where a spell takes it.
            if (Mover.Combat.PreventsActions() && !GrantedMoveDestination.IsSet(Move.Rules))
            {
                return ListPossibleMove;
            }

            foreach (GrantedMoveRules.Moves ActiveKind in ArrayMove)
            {
                if (Move.Rules.Allows(ActiveKind) && IsPossible(Encounter, Move, ActiveKind))
                {
                    ListPossibleMove.Add(ActiveKind);
                }
            }

            return ListPossibleMove;
        }

        private static bool IsPossible(OverworldEncounter Encounter, GrantedMove Move, GrantedMoveRules.Moves Kind)
        {
            PlayerCharacter Mover = Move.Mover;
            switch (Kind)
            {
                case GrantedMoveRules.Moves.Stand:
                    return Mover.Combat.Prone && !Mover.Combat.Grabbed && !Mover.Combat.HasFlag(ConditionRules.CannotStandFlag);

                case GrantedMoveRules.Moves.Step:
                    return Encounter.CanStepHere(Mover, Move.Rules.Step) && Move.GetDistanceFeet(Kind) > 0;

                case GrantedMoveRules.Moves.Leap:
                    return Encounter.CanLeapHere(Mover) && Move.GetDistanceFeet(Kind) > 0;

                case GrantedMoveRules.Moves.Fly:
                    return Encounter.CanFlyHere(Mover) && Move.GetDistanceUnits(Kind) > 0f;

                case GrantedMoveRules.Moves.Burrow:
                    return Encounter.CanStride(Mover) && Move.GetDistanceUnits(Kind) > 0f && DiggableGround.IsAt(Mover, Mover.Position);

                case GrantedMoveRules.Moves.Glide:
                    return OverworldEncounter.CanLeaveGround(Mover) && Move.GetDistanceUnits(Kind) > 0f;

                case GrantedMoveRules.Moves.Teleport:
                case GrantedMoveRules.Moves.Carry:
                    return Move.GetDistanceUnits(Kind) > 0f;

                default:
                    if (Move.Rules.IsCrawl)
                    {
                        return Mover.Combat.Prone && !Mover.Combat.Immobilized && !Mover.Combat.Grabbed && Move.GetDistanceUnits(Kind) > 0f;
                    }

                    return Encounter.CanStride(Mover) && Move.GetDistanceUnits(Kind) > 0f;
            }
        }

        // Where a move toward the point ends. One that isn't made along the ground lands where the body of its mover rests.
        public static Vector3 GetEndPoint(PlayerCharacter Mover, GrantedMoveRules.Moves Kind, Vector3 Point)
        {
            switch (Kind)
            {
                case GrantedMoveRules.Moves.Fly:
                case GrantedMoveRules.Moves.Teleport:
                case GrantedMoveRules.Moves.Carry:
                case GrantedMoveRules.Moves.Burrow:
                case GrantedMoveRules.Moves.Passage:
                    return LandingSpace.GetRestingPlace(Mover, Point);

                default:
                    return Point;
            }
        }

        // Starts the move. Null, with the reason in the fight's last result, when it can't be made so.
        public static EncounterSequence Begin(OverworldEncounter Encounter, GrantedMove Move, GrantedMoveRules.Moves Kind, Vector3 Destination)
        {
            PlayerCharacter Mover = Move.Mover;
            if (IsHeldBack(Encounter, Move, Kind, Destination))
            {
                return null;
            }

            switch (Kind)
            {
                case GrantedMoveRules.Moves.Step:
                    return BeginStep(Encounter, Move, Destination);

                case GrantedMoveRules.Moves.Leap:
                    return Encounter.BeginLeap(Mover, Move.Rules.Leap, Destination, Move.Rules.ProvokesReactions);

                case GrantedMoveRules.Moves.Fly:
                    return BeginFlight(Encounter, Move, Destination);

                case GrantedMoveRules.Moves.Burrow:
                case GrantedMoveRules.Moves.Passage:
                    return StraightPassage.Begin(Encounter, Move, Kind, Destination);

                case GrantedMoveRules.Moves.Glide:
                    return Gliding.Begin(Encounter, Move, Destination);

                case GrantedMoveRules.Moves.Carry:
                    return BeginCarry(Encounter, Move, Destination);

                default:
                    return BeginGroundMove(Encounter, Move, Kind, Destination);
            }
        }

        // True for a move that isn't measured along the ground and that a leash would stop.
        private static bool IsHeldBack(OverworldEncounter Encounter, GrantedMove Move, GrantedMoveRules.Moves Kind, Vector3 Destination)
        {
            bool IsMeasured = Kind == GrantedMoveRules.Moves.Step || Kind == GrantedMoveRules.Moves.Stride || Kind == GrantedMoveRules.Moves.Travel;
            if (IsMeasured || !CreatureLeashes.Stops(Move.Mover, Destination))
            {
                return false;
            }

            Encounter.Fight.ShowPrompt("Something holds you back.");
            return true;
        }

        private static EncounterSequence BeginStep(OverworldEncounter Encounter, GrantedMove Move, Vector3 Destination)
        {
            PlayerCharacter Mover = Move.Mover;
            List<PathSegment> ListStep = Encounter.PlanStep(Mover, Move.Rules.Step, Destination, Move.Rules.Step.GetDistance(Mover));
            if (ListStep.Count == 0)
            {
                return null;
            }

            Report(Encounter, Mover, "Step");
            EncounterGroundMovement StepMovement = new EncounterGroundMovement(Encounter.Fight, Mover, ListStep, CombatFrame.FrameOf(Mover), 0f);
            return Encounter.BeginGroundMovement(Mover, StepMovement, 0, false, false, false, CreatureAction.CreateMove(Mover, "Step", CreatureAction.Scopes.Part));
        }

        private static EncounterSequence BeginFlight(OverworldEncounter Encounter, GrantedMove Move, Vector3 Destination)
        {
            if (!GrantedMoveEnding.CheckEnd(Encounter, Move, Destination))
            {
                return null;
            }

            SpaceCrossing Crossing = SpaceCrossing.GetCrossingToward(Encounter.Fight, Move.Mover, Destination);
            if (!Encounter.HasFlightPath(Move.Mover, Destination, Crossing))
            {
                Encounter.Fight.ShowPrompt("Choose a clear flight path within " + Move.GetDistanceFeet(GrantedMoveRules.Moves.Fly) + " feet.");
                return null;
            }

            Move.Crossing = Crossing;
            Move.SpentUnits = Encounter.GetFlightCost(Move.Mover, Destination);
            CreatureAction FlyAction = CreatureAction.CreateMove(Move.Mover, "Fly", CreatureAction.Scopes.Part);
            return Encounter.BeginFlight(Move.Mover, Destination, Move.Crossing, Move.Rules.ProvokesReactions, FlyAction);
        }

        // The wind sets the mover down at the end, whatever is on the way.
        private static EncounterSequence BeginCarry(OverworldEncounter Encounter, GrantedMove Move, Vector3 Destination)
        {
            if (!GrantedMoveEnding.CheckEnd(Encounter, Move, Destination))
            {
                return null;
            }

            CarryPlan Plan = CarryPlan.Create(Encounter, Move, Destination);
            if (Plan == null)
            {
                return null;
            }

            foreach (CarriedCreature LiftedCreature in Plan.ListCarriedCreature)
            {
                Encounter.Fight.ReportOutcome(new CombatLogLine().AddCombatant(LiftedCreature.Creature).AddText(" is carried away."));
            }

            EncounterMovementStepStart Start = new EncounterMovementStepStart(Encounter, Move.Mover, new EncounterCarryStep(Move.Mover, Plan), Move.Rules.ProvokesReactions, false);
            Encounter.Fight.StartSequence(Start, Move.Mover);
            return Start;
        }

        // Straight toward the destination, as far as the distance goes, over whoever is there. Null when a wall, a hole or a high step is in the way.
        private static EncounterGroundMovement PlanStraightWay(OverworldEncounter Encounter, PlayerCharacter Mover, Vector3 Destination, float Distance)
        {
            Vector3 Way = Destination - Mover.Position;
            Way.Z = 0f;
            float Length = Way.Length();
            if (Length > Distance)
            {
                Way *= Distance / Length;
                Length = Distance;
            }

            Vector3 Start = ArenaGround.GetWorldPosition(Mover);
            List<Vector3> ListGroundPoint = OpenGround.GetPoints(Mover, Start, Start + Way);
            if (ListGroundPoint.Count == 0)
            {
                return null;
            }

            PathSegment StraightSegment = new PathSegment();
            StraightSegment.Polyline.Add(Mover.Position);
            foreach (Vector3 GroundPoint in ListGroundPoint)
            {
                StraightSegment.Polyline.Add(ArenaGround.GetLocalPosition(Mover, GroundPoint));
            }

            List<PathSegment> ListSegment = new List<PathSegment>();
            ListSegment.Add(StraightSegment);
            SpaceCrossing Crossing = SpaceCrossing.GetCrossingToward(Encounter.Fight, Mover, Destination);
            EncounterGroundMovement Movement = new EncounterGroundMovement(Encounter.Fight, Mover, ListSegment, CombatFrame.FrameOf(Mover), 0f, Crossing);
            Movement.SpentUnits = Length;
            return Movement;
        }

        // A Stride or a Travel, as far as its distance goes on the way to the destination.
        private static EncounterSequence BeginGroundMove(OverworldEncounter Encounter, GrantedMove Move, GrantedMoveRules.Moves Kind, Vector3 Destination)
        {
            PlayerCharacter Mover = Move.Mover;
            EncounterGroundMovement Movement = null;
            if (Move.Rules.PrefersStraightWay)
            {
                Movement = PlanStraightWay(Encounter, Mover, Destination, Move.GetDistanceUnits(Kind));
            }

            if (Movement == null)
            {
                Movement = Encounter.PlanGroundMove(Mover, Destination, Move.GetDistanceUnits(Kind), Move.FollowsSpeed());
            }

            if (Movement == null || !GrantedMoveEnding.CheckEnd(Encounter, Move, Movement.GetEnd()))
            {
                return null;
            }

            if (Move.Rules.IsStraight && !Movement.IsStraight())
            {
                Encounter.Fight.ShowPrompt("Choose a space in a straight line.");
                return null;
            }

            Move.GroundMovement = Movement;
            Move.Crossing = Movement.Crossing;
            Move.SpentUnits = Movement.SpentUnits;
            Movement.Pace = Move.Rules.Pace;
            if (Move.Rules.IsSneak)
            {
                Report(Encounter, Mover, "Sneak");
                return Encounter.BeginSneak(Mover, Movement, Move.Rules.ProvokesReactions, CreatureAction.CreateMove(Mover, "Sneak", CreatureAction.Scopes.Part));
            }

            if (Move.Rules.IsCrawl)
            {
                Report(Encounter, Mover, "Crawl");
                Movement.IsCrawl = true;
                Movement.Pace = OverworldEncounter.CrawlPace;
                return Encounter.BeginGroundMovement(Mover, Movement, 0, Move.Rules.ProvokesReactions, false, false, CreatureAction.CreateMove(Mover, "Crawl", CreatureAction.Scopes.Part));
            }

            Report(Encounter, Mover, GetName(Kind));
            // A Travel isn't an action of its mover: the spell takes it there.
            CreatureAction StrideAction = null;
            if (Kind == GrantedMoveRules.Moves.Stride)
            {
                StrideAction = CreatureAction.CreateMove(Mover, "Stride", CreatureAction.Scopes.Part);
            }

            return Encounter.BeginGroundMovement(Mover, Movement, 0, Move.Rules.ProvokesReactions, Kind == GrantedMoveRules.Moves.Stride, false, StrideAction);
        }

        // Adds the destination to those the move draws from or keeps. False when the move doesn't reach it, or when it is too close to one of the others.
        public static bool PickDestination(OverworldEncounter Encounter, GrantedMove Move, GrantedMoveRules.Moves Kind, Vector3 Destination)
        {
            if (!CanPick(Encounter, Move, Kind, Destination))
            {
                return false;
            }

            foreach (Vector3 PickedDestination in Move.ListPickedDestination)
            {
                if (Vector3.Distance(PickedDestination, Destination) < PracticeMath.ToUnits(Move.Rules.DestinationSpacingFeet))
                {
                    Encounter.Fight.ShowPrompt("The spaces must be at least " + Move.Rules.DestinationSpacingFeet + " feet from each other.");
                    return false;
                }
            }

            Move.ListPickedDestination.Add(Destination);
            return true;
        }

        private static bool CanPick(OverworldEncounter Encounter, GrantedMove Move, GrantedMoveRules.Moves Kind, Vector3 Destination)
        {
            if (Kind == GrantedMoveRules.Moves.Teleport)
            {
                return GrantedTeleport.CheckDestination(Encounter, Move, Destination);
            }

            EncounterGroundMovement Movement = Encounter.PlanGroundMove(Move.Mover, Destination, Move.GetDistanceUnits(Kind), false);
            if (Movement == null || !GroundController.IsPathEndAtDestination(Movement.GetEnd(), Destination, 2f))
            {
                Encounter.Fight.ShowPrompt("Choose a space within " + Move.GetDistanceFeet(Kind) + " feet of walk.");
                return false;
            }

            return true;
        }

        public static string GetName(GrantedMoveRules.Moves Kind)
        {
            switch (Kind)
            {
                case GrantedMoveRules.Moves.Travel:
                    return "Move";

                case GrantedMoveRules.Moves.Passage:
                    return "Go through";

                case GrantedMoveRules.Moves.Carry:
                    return "Land";

                default:
                    return Kind.ToString();
            }
        }

        private static void Report(OverworldEncounter Encounter, PlayerCharacter Mover, string MoveName)
        {
            Encounter.Fight.Report(new CombatLogLine().AddCombatant(Mover).AddText(" used ").AddAction(MoveName).AddText("."));
        }
    }
}
