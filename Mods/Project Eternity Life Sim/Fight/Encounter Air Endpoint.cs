using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The place in the air where a creature ended its run on a wall, which it holds until its next action.
    public sealed class EncounterAirEndpoint
    {
        public readonly PlayerCharacter Character;
        public readonly EncounterWallRun Rules;
        public readonly Vector3 Position;
        // The chunk whose frame Position is in.
        public readonly MapInfo Frame;
        public readonly int ActionsAtEndpoint;
        public bool UsedFreeAction;

        public EncounterAirEndpoint(PlayerCharacter Character, EncounterWallRun Rules)
        {
            this.Character = Character;
            this.Rules = Rules;
            Position = Character.Position;
            Frame = CombatFrame.FrameOf(Character);
            ActionsAtEndpoint = Character.Combat.EncounterActionsLeft;
        }
    }
}
