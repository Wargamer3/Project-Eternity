using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The destinations a mover doesn't choose, as straight up or 10 feet away in a random direction: the move is made there at once, by a creature of a player and by one
    /// of the AI alike.
    /// </summary>
    public static class GrantedMoveDestination
    {
        // The end of an area where nothing can land is looked for this much closer each time.
        private const float LandingStepFeet = 5f;

        public static bool IsSet(GrantedMoveRules Rules)
        {
            switch (Rules.Destination)
            {
                case GrantedMoveRules.Destinations.KeptSpace:
                case GrantedMoveRules.Destinations.StraightUp:
                case GrantedMoveRules.Destinations.RandomDirection:
                case GrantedMoveRules.Destinations.EndOfArea:
                    return true;

                default:
                    return false;
            }
        }

        // Where the move goes now, in the frame of the mover's chunk. False when it has nowhere to go.
        public static bool GetDestination(OverworldEncounter Encounter, GrantedMove Move, GrantedMoveRules.Moves Kind, out Vector3 Destination)
        {
            switch (Move.Rules.Destination)
            {
                case GrantedMoveRules.Destinations.KeptSpace:
                    return GetKeptSpace(Encounter, Move, out Destination);

                case GrantedMoveRules.Destinations.StraightUp:
                    return GetPointAbove(Encounter, Move, Kind, out Destination);

                case GrantedMoveRules.Destinations.RandomDirection:
                    return GetRandomPoint(Encounter, Move, Kind, out Destination);

                default:
                    return GetEndOfArea(Encounter, Move, out Destination);
            }
        }

        private static bool GetKeptSpace(OverworldEncounter Encounter, GrantedMove Move, out Vector3 Destination)
        {
            Destination = Move.Mover.Position;
            KeptSpaces SpellSpaces = Move.SourceSpell.KeptSpaces;
            return SpellSpaces.HasSpace() && LandingSpace.GetNearestArrival(Encounter.Fight, Move.Mover, SpellSpaces.TakeNext(Move.Mover).GetPointFor(Move.Mover), out Destination);
        }

        // As high as the distance, or as a ceiling lets it.
        private static bool GetPointAbove(OverworldEncounter Encounter, GrantedMove Move, GrantedMoveRules.Moves Kind, out Vector3 Destination)
        {
            for (int F = Move.GetDistanceFeet(Kind); F > 0; F--)
            {
                Destination = Move.Mover.Position + Vector3.UnitZ * PracticeMath.ToUnits(F);
                if (Encounter.HasFlightPath(Move.Mover, Destination, new SpaceCrossing(Move.Mover)))
                {
                    return true;
                }
            }

            Destination = Move.Mover.Position;
            return false;
        }

        // Among the directions that have room for the mover.
        private static bool GetRandomPoint(OverworldEncounter Encounter, GrantedMove Move, GrantedMoveRules.Moves Kind, out Vector3 Destination)
        {
            Destination = Move.Mover.Position;
            List<Vector3> ListArrival = LandingSpace.GetArrivalsAround(Encounter.Fight, Move.Mover, Move.GetDistanceUnits(Kind));
            if (ListArrival.Count == 0)
            {
                return false;
            }

            Destination = ListArrival[RandomHelper.Next(ListArrival.Count)];
            return true;
        }

        // The end of a line away from its spell user, or the last space before it that has room and that the mover sees.
        private static bool GetEndOfArea(OverworldEncounter Encounter, GrantedMove Move, out Vector3 Destination)
        {
            PlayerCharacter Mover = Move.Mover;
            for (float D = Move.Area.Size; D > 0f; D -= PracticeMath.ToUnits(LandingStepFeet))
            {
                Vector3 Point = CombatFrame.PointForCreature(Mover, Move.Area.Origin + Move.Area.Direction * D, Move.Area.Frame);
                if (LandingSpace.GetArrival(Encounter.Fight, Mover, Point, out Destination) && RangedCover.HasClearSight(Mover, Destination))
                {
                    return true;
                }
            }

            Destination = Mover.Position;
            return false;
        }
    }
}
