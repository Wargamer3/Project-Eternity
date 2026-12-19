using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The space a spell affects: a sphere around a point, a cone or a line from its origin toward a direction, or a cube centered on a point.
    // Its points are in the frame of one chunk; a creature in another chunk is moved into that frame to be checked.
    public sealed class SpellDamageArea
    {
        public enum Shapes : byte { Sphere, Cone, Line, Cube }

        // Half the angle of a cone: it covers a quarter of the circle around its origin.
        private const float ConeHalfAngleCosine = .7071f;

        // The chunk whose frame the points are in. Null outside the world, as in a practice fight.
        public readonly MapInfo Frame;
        public readonly Shapes Shape;
        public readonly Vector3 Origin;
        // Horizontal and of length 1. Unused by a sphere and a cube.
        public readonly Vector3 Direction;
        // The radius of a sphere, the length of a cone or a line, or half the side of a cube.
        public readonly float Size;
        // How far from its middle a line reaches a creature.
        public readonly float HalfWidth;

        public SpellDamageArea(MapInfo Frame, Vector3 Center, float Radius)
            : this(Frame, Shapes.Sphere, Center, Vector3.UnitX, Radius, 0f)
        {
        }

        public SpellDamageArea(MapInfo Frame, Shapes Shape, Vector3 Origin, Vector3 Direction, float Size, float HalfWidth)
        {
            this.Frame = Frame;
            this.Shape = Shape;
            this.Origin = Origin;
            this.Size = Size;
            this.HalfWidth = HalfWidth;
            Direction.Z = 0f;
            if (Direction.LengthSquared() < .0001f)
            {
                Direction = Vector3.UnitX;
            }

            this.Direction = Vector3.Normalize(Direction);
        }

        // The same area in the frame of another chunk.
        public SpellDamageArea InFrame(MapInfo OtherFrame)
        {
            if (OtherFrame == Frame || OtherFrame == null || Frame == null)
            {
                return this;
            }

            return new SpellDamageArea(OtherFrame, Shape, ChunkOrigin.Rebase(Origin, Frame, OtherFrame), Direction, Size, HalfWidth);
        }

        // True when the creature stands in the area, whichever chunk it stands in.
        public bool Contains(PlayerCharacter Creature)
        {
            return Contains(CombatFrame.PositionIn(Creature, Frame));
        }

        // True when the point, in the area's frame, lies in it.
        public bool Contains(Vector3 Position)
        {
            Vector3 Offset = Position - Origin;
            Vector3 FlatOffset = new Vector3(Offset.X, Offset.Y, 0f);
            switch (Shape)
            {
                case Shapes.Cone:
                    float ConeDistance = Offset.Length();
                    return ConeDistance > .001f && ConeDistance <= Size && FlatOffset.LengthSquared() > .000001f
                        && Vector3.Dot(Vector3.Normalize(FlatOffset), Direction) >= ConeHalfAngleCosine;

                case Shapes.Line:
                    float Along = Vector3.Dot(FlatOffset, Direction);
                    return Along > 0f && Along <= Size && (FlatOffset - Direction * Along).Length() <= HalfWidth;

                case Shapes.Cube:
                    return Math.Abs(Offset.X) <= Size && Math.Abs(Offset.Y) <= Size && Math.Abs(Offset.Z) <= Size;
            }

            return Offset.Length() <= Size;
        }

        // The horizontal direction that leaves the area the fastest from where the creature stands.
        public Vector3 GetExitDirection(PlayerCharacter Creature)
        {
            return GetExitDirection(CombatFrame.PositionIn(Creature, Frame));
        }

        // The horizontal direction that leaves the area the fastest from the position, in the area's frame: sideways for a line, away from the origin otherwise.
        public Vector3 GetExitDirection(Vector3 Position)
        {
            Vector3 FlatOffset = Position - Origin;
            FlatOffset.Z = 0f;
            if (Shape == Shapes.Line)
            {
                FlatOffset -= Direction * Vector3.Dot(FlatOffset, Direction);
                if (FlatOffset.LengthSquared() < .001f)
                {
                    return new Vector3(-Direction.Y, Direction.X, 0f);
                }
            }

            if (FlatOffset.LengthSquared() < .001f)
            {
                return Direction;
            }

            return Vector3.Normalize(FlatOffset);
        }
    }
}
