using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The run toward a foe that is part of what a fighter performs, as a charge or a pounce. The rules plan its way once, and the foe doesn't wait there in an action fight:
    // the run follows it for as far as the move goes, and ends as soon as a blow reaches it.
    public sealed class ActionCharge
    {
        private const double RedirectSeconds = .2d;
        // The way stays the same for a foe that moved less than this.
        private const float RedirectMeters = .5f;
        private const float TurnRate = 14f;
        public const float SprintShare = GroundLocomotion.SprintStrength / GroundLocomotion.RunStrength;

        private readonly PlayerCharacter Combatant;
        // The move it runs with. Null when it doesn't run.
        private GrantedMove Move;
        // Where the runner stood at the last update, and the foe when the way was planned.
        private FramedPoint LastPlace;
        private FramedPoint AimedPlace;
        // How much of the distance of the move the run spent, with what the ground adds.
        private float SpentUnits;
        private double SecondsSinceRedirect;
        private bool HasRun;

        public ActionCharge(PlayerCharacter Combatant)
        {
            this.Combatant = Combatant;
        }

        // Something else is performed.
        public void Reset()
        {
            Move = null;
            HasRun = false;
        }

        // How fast the body goes, for one that runs.
        public float GetPaceShare()
        {
            if (Move == null)
            {
                return 1f;
            }

            return SprintShare;
        }

        public void Update(double Seconds)
        {
            OverworldEncounter Encounter = Combatant.Combat.CombatEncounter;
            FollowMove(Encounter);
            if (HasRun)
            {
                ActionStep.HastenLegs(Combatant, Seconds);
            }

            if (Move == null || !Move.GroundMovement.IsOnItsFeet())
            {
                return;
            }

            SecondsSinceRedirect += Seconds;
            if (HasReachedFoe(Encounter))
            {
                Stop();
            }
            else if (SecondsSinceRedirect >= RedirectSeconds && HasFoeMoved())
            {
                Redirect(Encounter);
            }

            // A body that is turned elsewhere walks slowly.
            if (Move.GroundMovement.IsStraight())
            {
                ActionStep.Turn(Combatant, ActionArc.GetYawTo(Combatant, Move.ApproachedCreature), TurnRate, Seconds);
            }
        }

        // The run ends where the body is.
        public void Stop()
        {
            if (Move != null && Move.GroundMovement.HasWayAhead())
            {
                Move.SpentUnits = SpentUnits;
                Move.GroundMovement.StopWalking();
            }
        }

        private void FollowMove(OverworldEncounter Encounter)
        {
            GrantedMove CurrentMove = GrantedMoveQueue.GetMoveOf(Combatant);
            if (CurrentMove == null || CurrentMove.ApproachedCreature == null || !Encounter.IsMoving(Combatant))
            {
                Move = null;
                return;
            }

            if (CurrentMove != Move)
            {
                Move = CurrentMove;
                HasRun = true;
                SpentUnits = 0f;
                SecondsSinceRedirect = 0d;
                AimedPlace = FramedPoint.GetPlaceOf(Move.ApproachedCreature);
            }
            else
            {
                SpentUnits += Vector3.Distance(LastPlace.GetPointFor(Combatant), Combatant.Position) * Move.GroundMovement.GetGroundCost();
            }

            LastPlace = FramedPoint.GetPlaceOf(Combatant);
        }

        // A creature that also shoots runs up to its foe all the same.
        private bool HasReachedFoe(OverworldEncounter Encounter)
        {
            PlayerCharacter Foe = Move.ApproachedCreature;
            float Distance = Vector3.Distance(Combatant.Position, CombatFrame.PositionSeenBy(Combatant, Foe));
            return Distance <= OverworldEncounter.GetReachUnits(Combatant, Foe, MeleeReach.GetFeet(Combatant)) && Encounter.GetAIStrikeWeapon(Combatant, Foe) != null
                && GrantedMoveEnding.IsAllowed(Encounter, Move, Combatant.Position);
        }

        private bool HasFoeMoved()
        {
            PlayerCharacter Foe = Move.ApproachedCreature;
            return Foe.CurrentHP > 0 && Vector3.Distance(AimedPlace.GetPointFor(Foe), Foe.Position) >= RedirectMeters * PracticeMath.UnitsPerMeter;
        }

        private void Redirect(OverworldEncounter Encounter)
        {
            SecondsSinceRedirect = 0d;
            AimedPlace = FramedPoint.GetPlaceOf(Move.ApproachedCreature);
            float DistanceLeft = Move.GetDistanceUnits(GrantedMoveRules.Moves.Stride) - SpentUnits;
            if (DistanceLeft <= 0f)
            {
                return;
            }

            EncounterGroundMovement NewWay = Encounter.PlanGroundMove(Combatant, ApproachAI.GetDestination(Combatant, Move.ApproachedCreature), DistanceLeft, false);
            if (NewWay == null)
            {
                return;
            }

            Encounter.RedirectMovement(Combatant, NewWay);
            Move.GroundMovement = NewWay;
            Move.Crossing = NewWay.Crossing;
            Move.SpentUnits = SpentUnits + NewWay.SpentUnits;
        }
    }
}
