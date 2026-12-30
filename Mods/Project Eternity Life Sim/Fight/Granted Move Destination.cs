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
                case GrantedMoveRules.Destinations.TowardSpellUser:
                case GrantedMoveRules.Destinations.AwayFromSpellUser:
                case GrantedMoveRules.Destinations.OutOfTheWay:
                case GrantedMoveRules.Destinations.TowardOtherTarget:
                case GrantedMoveRules.Destinations.TowardSpellPlace:
                case GrantedMoveRules.Destinations.TowardNearestEnemy:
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

                case GrantedMoveRules.Destinations.TowardSpellUser:
                    return GetPointFrom(Encounter, Move, Kind, Move.SourceSpell.SpellUser, true, out Destination);

                case GrantedMoveRules.Destinations.AwayFromSpellUser:
                    return GetPointFrom(Encounter, Move, Kind, Move.SourceSpell.SpellUser, false, out Destination);

                case GrantedMoveRules.Destinations.TowardOtherTarget:
                    return GetPointTowardOtherTarget(Encounter, Move, Kind, out Destination);

                case GrantedMoveRules.Destinations.TowardSpellPlace:
                    Destination = Move.Mover.Position;
                    Vector3 SpellPlace;
                    return GetSpellPlace(Move, out SpellPlace) && GetPointFrom(Encounter, Move, Kind, SpellPlace, true, out Destination);

                case GrantedMoveRules.Destinations.TowardNearestEnemy:
                    Destination = Move.Mover.Position;
                    PlayerCharacter NearestEnemy = GetNearestEnemy(Encounter.Fight, Move.Mover);
                    return NearestEnemy != null && GetPointFrom(Encounter, Move, Kind, NearestEnemy, true, out Destination);

                case GrantedMoveRules.Destinations.OutOfTheWay:
                    PlayerCharacter LeftCreature = Move.Rules.LeftCreature;
                    return MakingRoom.GetSpaceAside(Encounter, LeftCreature, LeftCreature.Position, Move.Mover, Move.Rules.Step, out Destination);

                default:
                    return GetEndOfArea(Encounter, Move, out Destination);
            }
        }

        // Null when none is left.
        private static PlayerCharacter GetNearestEnemy(Skirmish Fight, PlayerCharacter Mover)
        {
            PlayerCharacter NearestEnemy = null;
            float NearestDistance = float.MaxValue;
            foreach (PlayerCharacter Enemy in Fight.Bodies)
            {
                float Distance = CombatFrame.Distance(Mover, Enemy);
                if (Enemy.CurrentHP > 0 && Fight.Relations.IsHostile(Mover, Enemy) && Distance < NearestDistance)
                {
                    NearestDistance = Distance;
                    NearestEnemy = Enemy;
                }
            }

            return NearestEnemy;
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

        private static bool GetPointTowardOtherTarget(OverworldEncounter Encounter, GrantedMove Move, GrantedMoveRules.Moves Kind, out Vector3 Destination)
        {
            Destination = Move.Mover.Position;
            PlayerCharacter OtherTarget = Move.SourceSpell.SourceCastableSpell.FollowedSpell.GetOtherCastTarget(Move.Mover);
            return OtherTarget != null && GetPointFrom(Encounter, Move, Kind, OtherTarget, true, out Destination);
        }

        // The place the mover can reach that is the nearest to the creature, or the farthest from it.
        private static bool GetPointFrom(OverworldEncounter Encounter, GrantedMove Move, GrantedMoveRules.Moves Kind, PlayerCharacter Goal, bool GoesCloser, out Vector3 Destination)
        {
            return GetPointFrom(Encounter, Move, Kind, CombatFrame.PositionSeenBy(Move.Mover, Goal), GoesCloser, out Destination);
        }

        // Where the spell of the move is, in the frame of the mover's chunk, or the one it lasts as long as. False for a spell that is nowhere.
        private static bool GetSpellPlace(GrantedMove Move, out Vector3 SpellPlace)
        {
            if (SpellPlaces.GetPlace(Move.SourceSpell, Move.Mover, out SpellPlace))
            {
                return true;
            }

            foreach (ActiveSpell OtherSpell in Move.SourceSpell.SpellUser.ActiveSpells.GetCastSpells())
            {
                if (OtherSpell.CastSpell.RelativePath == Move.SourceSpell.EndsWithSpellPath && SpellPlaces.GetPlace(OtherSpell, Move.Mover, out SpellPlace))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool GetPointFrom(OverworldEncounter Encounter, GrantedMove Move, GrantedMoveRules.Moves Kind, Vector3 GoalPosition, bool GoesCloser, out Vector3 Destination)
        {
            PlayerCharacter Mover = Move.Mover;
            float BestDistance = Vector3.Distance(Mover.Position, GoalPosition);
            bool HasDestination = false;
            Destination = Mover.Position;
            for (float D = Move.GetDistanceUnits(Kind); D > 0f; D -= PracticeMath.ToUnits(LandingStepFeet))
            {
                foreach (Vector3 Arrival in LandingSpace.GetArrivalsAround(Encounter.Fight, Mover, D))
                {
                    float Distance = Vector3.Distance(Arrival, GoalPosition);
                    bool IsBetter = (GoesCloser && Distance < BestDistance) || (!GoesCloser && Distance > BestDistance);
                    if (IsBetter && RangedCover.IsWayOpen(Mover, Arrival))
                    {
                        BestDistance = Distance;
                        Destination = Arrival;
                        HasDestination = true;
                    }
                }
            }

            return HasDestination;
        }

        // The end of a line away from its spell user, or the last space before it that has room and that the mover sees.
        private static bool GetEndOfArea(OverworldEncounter Encounter, GrantedMove Move, out Vector3 Destination)
        {
            PlayerCharacter Mover = Move.Mover;
            for (float D = Move.Area.Size; D > 0f; D -= PracticeMath.ToUnits(LandingStepFeet))
            {
                Vector3 Point = CombatFrame.PointForCreature(Mover, Move.Area.Origin + Move.Area.Direction * D, Move.Area.Frame);
                if (LandingSpace.GetArrival(Encounter.Fight, Mover, Point, out Destination) && RangedCover.IsWayOpen(Mover, Destination))
                {
                    return true;
                }
            }

            Destination = Mover.Position;
            return false;
        }
    }
}
