using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A granted move made by teleporting: its mover appears in a free space it sees within the distance.
    public static class GrantedTeleport
    {
        // Tells the player why the mover can't teleport there.
        public static bool CheckDestination(OverworldEncounter Encounter, GrantedMove Move, Vector3 Destination)
        {
            PlayerCharacter Mover = Move.Mover;
            bool IsInRange = Vector3.Distance(Mover.Position, Destination) <= Move.GetDistanceUnits(GrantedMoveRules.Moves.Teleport) + .01f;
            if (!IsInRange || !RangedCover.HasClearSight(Mover, Destination))
            {
                Encounter.Fight.ShowPrompt("Choose a space you see within " + Move.GetDistanceFeet(GrantedMoveRules.Moves.Teleport) + " feet.");
                return false;
            }

            bool IsFree = Encounter.Fight.Spells.IsSpaceFree(Destination, CombatFrame.FrameOf(Mover), Mover, new List<PlayerCharacter>());
            if (!IsFree || !LandingSpace.HoldsBody(Mover, Destination))
            {
                Encounter.Fight.ShowPrompt("There is no room there.");
                return false;
            }

            return GrantedMoveEnding.CheckEnd(Encounter, Move, Destination);
        }

        // Puts the mover at the destination, unless something counteracts the spell that moves it. One that flies holds its place there.
        public static void Teleport(OverworldEncounter Encounter, PlayerCharacter Mover, Vector3 Destination, ActiveSpell SourceSpell)
        {
            if (PlanarBars.StopsTeleport(Encounter.Fight, Mover, Destination, SourceSpell))
            {
                return;
            }

            Mover.Movement.PlaceAt(Destination);
            Mover.Combat.Fall.Reset(Mover, Mover.Position.Z);
            if (Mover.Combat.Flight != null)
            {
                Mover.Combat.Flight.SetPosition(Mover, false);
            }

            Encounter.Fight.ReportOutcome(new CombatLogLine().AddCombatant(Mover).AddText(" teleports."));
        }
    }
}
