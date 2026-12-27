using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A granted move of a creature that glides, as on webbed hands: some feet down and up to its distance forward. What holds it in the air lasts until it lands or ends a
    /// turn without gliding on.
    /// </summary>
    public static class Gliding
    {
        // From flat ground there is nothing to glide down from.
        private const float LeastDropFeet = 1f;
        // How far over the ground a creature still stands on it, in world units.
        private const float EdgeGapUnits = 2f;

        // Null, with the reason in the fight's last result, when the mover can't go there.
        public static EncounterSequence Begin(OverworldEncounter Encounter, GrantedMove Move, Vector3 Destination)
        {
            PlayerCharacter Mover = Move.Mover;
            Vector3 End = GetEnd(Move, Destination, Move.Rules.GlideDescentFeet);
            if (End.Z > Mover.Position.Z - PracticeMath.ToUnits(LeastDropFeet))
            {
                Encounter.Fight.ShowPrompt("Glide toward lower ground.");
                return null;
            }

            // One that leaves the edge of a cliff goes level enough to clear it.
            for (int F = Move.Rules.GlideDescentFeet - 1; F >= 0 && !HasPath(Encounter, Mover, End) && LandingSpace.StandsOnGround(Mover, EdgeGapUnits); F--)
            {
                End = GetEnd(Move, Destination, F);
            }

            if (!HasPath(Encounter, Mover, End))
            {
                Encounter.Fight.ShowPrompt("Something is in the way.");
                return null;
            }

            if (Mover.Combat.Flight == null)
            {
                Mover.Combat.AddFlight(new EncounterFlight(new EncounterFlightRule(true, 0, 0)));
            }

            Vector3 Way = End - Mover.Position;
            Move.SpentUnits = new Vector2(Way.X, Way.Y).Length();
            CreatureAction GlideAction = CreatureAction.CreateMove(Mover, "Glide", CreatureAction.Scopes.Part);
            return Encounter.BeginFlight(Mover, End, new SpaceCrossing(Mover), Move.Rules.ProvokesReactions, GlideAction);
        }

        private static bool HasPath(OverworldEncounter Encounter, PlayerCharacter Mover, Vector3 End)
        {
            return Encounter.Fight.Spells.IsSpaceFree(End, CombatFrame.FrameOf(Mover), Mover, new List<PlayerCharacter>()) && FlightPath.IsClear(Mover, End);
        }

        // Toward the point as far as the glide goes, and down to its height or to the ground when that comes first.
        private static Vector3 GetEnd(GrantedMove Move, Vector3 Destination, int DescentFeet)
        {
            PlayerCharacter Mover = Move.Mover;
            Vector3 Way = Destination - Mover.Position;
            Way.Z = 0f;
            float Distance = Move.GetDistanceUnits(GrantedMoveRules.Moves.Glide);
            if (Way.Length() > Distance)
            {
                Way = Vector3.Normalize(Way) * Distance;
            }

            Vector3 End = Mover.Position + Way - Vector3.UnitZ * PracticeMath.ToUnits(DescentFeet);
            Vector3 Ground;
            if (LandingSpace.GetGround(Mover, End, out Ground) && Ground.Z >= End.Z)
            {
                return Ground;
            }

            return End;
        }
    }
}
