using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A one-time order the leader of a combatant gave it: go to a place, or use a capability on a target.
    /// The combatant carries it out before its posture takes over again.
    /// </summary>
    public sealed class CombatOrder
    {
        public enum Kinds { MoveTo, UseCapability }

        public readonly Kinds Kind;
        private readonly Vector3 Destination;
        private readonly MapInfo DestinationFrame;
        public readonly CharacterCapability Capability;
        public readonly PlayerCharacter Target;

        public CombatOrder(Vector3 Destination, MapInfo DestinationFrame)
        {
            Kind = Kinds.MoveTo;
            this.Destination = Destination;
            this.DestinationFrame = DestinationFrame;
        }

        public CombatOrder(CharacterCapability Capability, PlayerCharacter Target)
        {
            Kind = Kinds.UseCapability;
            this.Capability = Capability;
            this.Target = Target;
        }

        // The destination in the frame of Frame, where the combatant stands now.
        public Vector3 GetDestination(MapInfo Frame)
        {
            if (DestinationFrame == null || Frame == null || DestinationFrame == Frame)
            {
                return Destination;
            }

            return ChunkOrigin.Rebase(Destination, DestinationFrame, Frame);
        }
    }
}
