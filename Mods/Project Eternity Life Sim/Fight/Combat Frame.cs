using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Each creature stands in its own chunk and its Position is in that chunk's frame. A fight compares creatures across chunk borders by moving
    // a position into the frame of another chunk, as a line of sight or a spell's zone does.
    public static class CombatFrame
    {
        // The chunk whose frame the creature's position is in. Null for a creature outside the world, such as the body of a practice fight.
        public static MapInfo FrameOf(PlayerCharacter Creature)
        {
            if (Creature.SharedMapContex == null)
            {
                return null;
            }

            return Creature.SharedMapContex.CurrentMapInfo;
        }

        // The creature's position in the frame of the chunk given.
        public static Vector3 PositionIn(PlayerCharacter Creature, MapInfo Frame)
        {
            MapInfo Here = FrameOf(Creature);
            if (Here == Frame || Here == null || Frame == null)
            {
                return Creature.Position;
            }

            return ChunkOrigin.Rebase(Creature.Position, Here, Frame);
        }

        // Where the other creature stands, in the frame of the observer's chunk.
        public static Vector3 PositionSeenBy(PlayerCharacter Observer, PlayerCharacter Other)
        {
            return PositionIn(Other, FrameOf(Observer));
        }

        // A point of the frame given, in the frame of the creature's chunk, where its movement and its physics work.
        public static Vector3 PointForCreature(PlayerCharacter Creature, Vector3 Point, MapInfo Frame)
        {
            MapInfo Here = FrameOf(Creature);
            if (Here == Frame || Here == null || Frame == null)
            {
                return Point;
            }

            return ChunkOrigin.Rebase(Point, Frame, Here);
        }

        // A point of the creature's chunk, such as the ground its physics found, in the frame given.
        public static Vector3 PointFromCreature(PlayerCharacter Creature, Vector3 Point, MapInfo Frame)
        {
            MapInfo Here = FrameOf(Creature);
            if (Here == Frame || Here == null || Frame == null)
            {
                return Point;
            }

            return ChunkOrigin.Rebase(Point, Here, Frame);
        }

        // The chunks a creature's move to the point, in the frame of its chunk, touches: its own chunk, and the chunk under the point when it lies beyond it.
        // Ground and solid queries look through them, its own first, whose frame the point is in.
        public static MapInfo[] ChunksToward(PlayerCharacter Creature, Vector3 Point)
        {
            MapInfo Here = FrameOf(Creature);
            Vector3 Shift = ChunkOrigin.Shift(Here);
            MapInfo There = ChunkCross.At(Point.X + Shift.X, Point.Y + Shift.Z);
            if (There == null || There == Here)
            {
                return new MapInfo[] { Here };
            }

            return new MapInfo[] { Here, There };
        }

        // How high a creature stands on the open ground at the point, in the frame of the chunk: on the ground of the next chunk when the point lies past the border.
        // The point's own height where there is no such ground, as in a room or past the edge of the world.
        public static float GetStandingHeight(MapInfo Frame, Vector3 Point)
        {
            MapInfo GroundChunk = Frame;
            if (ChunkCross.Outside(Frame, Point.X, Point.Y))
            {
                Vector3 Shift = ChunkOrigin.Shift(Frame);
                GroundChunk = ChunkCross.At(Point.X + Shift.X, Point.Y + Shift.Z);
            }

            if (GroundChunk == null || GroundChunk.Heights == null)
            {
                return Point.Z;
            }

            Vector3 GroundPoint = ChunkOrigin.Rebase(Point, Frame, GroundChunk);
            return HeightField.Stand(GroundChunk, GroundPoint.X, GroundPoint.Y);
        }

        // The distance between the two creatures, whichever chunks they stand in.
        public static float Distance(PlayerCharacter From, PlayerCharacter To)
        {
            return Vector3.Distance(From.Position, PositionSeenBy(From, To));
        }
    }
}
