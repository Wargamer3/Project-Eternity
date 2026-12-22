using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A square of a spell's zone a creature acts on, as a square of scree it clears with an Interact action.
    public sealed class SpellZoneSquareTarget
    {
        public readonly SpellZone Zone;
        public readonly Point Square;

        public SpellZoneSquareTarget(SpellZone Zone, Point Square)
        {
            this.Zone = Zone;
            this.Square = Square;
        }
    }
}
