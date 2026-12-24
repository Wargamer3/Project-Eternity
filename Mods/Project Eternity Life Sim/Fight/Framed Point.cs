using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A point of the field with the chunk whose frame it is in, kept while creatures go from chunk to chunk.
    public sealed class FramedPoint
    {
        private readonly MapInfo Frame;
        private readonly Vector3 Point;

        public FramedPoint(MapInfo Frame, Vector3 Point)
        {
            this.Frame = Frame;
            this.Point = Point;
        }

        public static FramedPoint GetPlaceOf(PlayerCharacter Creature)
        {
            return new FramedPoint(CombatFrame.FrameOf(Creature), Creature.Position);
        }

        // The point in the frame of the creature's chunk.
        public Vector3 GetPointFor(PlayerCharacter Creature)
        {
            return CombatFrame.PointForCreature(Creature, Point, Frame);
        }
    }
}
