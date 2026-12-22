using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The point of the ground a spell user aims the area of its spell at instead of a creature: the middle of a burst or a cube, or where a cone or a line points.
    public sealed class SpellAimPoint
    {
        public readonly MapInfo Frame;
        public readonly Vector3 Position;

        public SpellAimPoint(MapInfo Frame, Vector3 Position)
        {
            this.Frame = Frame;
            this.Position = Position;
        }
    }
}
