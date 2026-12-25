using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A creature the user of a spell throws to a free space it chooses, over what is in the way, or leaves where it is. It lands on its feet, and the throw doesn't trigger
    /// reactions. A spell can let it Strike as it lands (EncounterOfferedStrike).
    /// </summary>
    public sealed class EncounterChosenToss : EncounterSequence
    {
        public enum Stages { ChooseSpace, WaitForLanding, OfferStrike }

        private readonly OverworldEncounter Encounter;
        private readonly PlayerCharacter Thrower;
        private readonly PlayerCharacter ThrownCreature;
        private readonly int DistanceFeet;
        private readonly bool OffersStrike;
        private Stages Stage;
        private SpaceChoice DestinationChoice;
        private EncounterSequence Flight;
        private EncounterOfferedStrike LandingStrike;

        public EncounterChosenToss(OverworldEncounter Encounter, PlayerCharacter Thrower, PlayerCharacter ThrownCreature, int DistanceFeet, bool OffersStrike)
        {
            this.Encounter = Encounter;
            this.Thrower = Thrower;
            this.ThrownCreature = ThrownCreature;
            this.DistanceFeet = DistanceFeet;
            this.OffersStrike = OffersStrike;
            Stage = Stages.ChooseSpace;
        }

        public override void PlayStages()
        {
            if (ThrownCreature.CurrentHP <= 0 || ThrownCreature.Combat.CombatEncounter != Encounter)
            {
                IsComplete = true;
                return;
            }

            if (Stage == Stages.ChooseSpace)
            {
                ChooseSpace();
            }

            if (Stage == Stages.WaitForLanding && Flight.IsComplete && !Encounter.IsBeingMoved(ThrownCreature))
            {
                Land();
            }

            if (Stage == Stages.OfferStrike)
            {
                LandingStrike.PlayStages();
                IsComplete = LandingStrike.IsComplete;
            }
        }

        private void ChooseSpace()
        {
            if (DestinationChoice == null)
            {
                DestinationChoice = Encounter.Fight.AskSpace(new SpaceChoice(Thrower, "Choose where to throw " + ThrownCreature.Name + ", up to " + DistanceFeet + " feet away.",
                    Thrower.Position, DistanceFeet, ThrownCreature));
            }

            if (!DestinationChoice.Answered)
            {
                return;
            }

            if (DestinationChoice.HasDestination)
            {
                Throw(CombatFrame.PointForCreature(ThrownCreature, DestinationChoice.Destination, CombatFrame.FrameOf(Thrower)));
            }

            if (Flight == null)
            {
                IsComplete = true;
                return;
            }

            Stage = Stages.WaitForLanding;
        }

        private void Throw(Vector3 Point)
        {
            Vector3 Arrival;
            if (!LandingSpace.GetArrival(Encounter.Fight, ThrownCreature, Point, out Arrival))
            {
                return;
            }

            ThrownCreature.Combat.ReleaseGrapple(Thrower);
            Vector3 Way = Arrival - ThrownCreature.Position;
            GrantedMoveRules FlightRules = new GrantedMoveRules();
            FlightRules.AllowedMoves = GrantedMoveRules.Moves.Carry;
            FlightRules.Distance = GrantedMoveRules.Distances.Feet;
            // The distance was checked from the thrower, on whose far side the creature can start.
            FlightRules.DistanceFeet = (int)(new Vector2(Way.X, Way.Y).Length() / PracticeMath.ToUnits(1f)) + 1;
            FlightRules.ProvokesReactions = false;
            Flight = GrantedMoveStart.Begin(Encounter, new GrantedMove(ThrownCreature, null, "Throw", FlightRules), GrantedMoveRules.Moves.Carry, Arrival);
        }

        private void Land()
        {
            if (!OffersStrike)
            {
                IsComplete = true;
                return;
            }

            LandingStrike = new EncounterOfferedStrike(Encounter, ThrownCreature, "You land near an enemy: Strike with your reaction?", new List<PlayerCharacter>(Encounter.Fight.Bodies));
            Stage = Stages.OfferStrike;
        }
    }
}
