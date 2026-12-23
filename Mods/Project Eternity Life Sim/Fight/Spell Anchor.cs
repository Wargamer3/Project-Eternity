using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // An end of a line a spell draws: a creature, which the line follows as it moves, or a solid object at a point.
    public sealed class SpellAnchor
    {
        // Two points of objects nearer than this are the same object.
        private const float SameObjectFeet = 2.5f;

        // Null for an object.
        public readonly PlayerCharacter Creature;
        private readonly MapInfo Frame;
        private readonly Vector3 Position;

        public SpellAnchor(PlayerCharacter Creature)
        {
            this.Creature = Creature;
        }

        // An object, at the point of it the line reaches.
        public SpellAnchor(MapInfo Frame, Vector3 Position)
        {
            this.Frame = Frame;
            this.Position = Position;
        }

        public Vector3 GetPosition(MapInfo OtherFrame)
        {
            if (Creature != null)
            {
                return CombatFrame.PositionIn(Creature, OtherFrame);
            }

            if (Frame == OtherFrame || Frame == null || OtherFrame == null)
            {
                return Position;
            }

            return ChunkOrigin.Rebase(Position, Frame, OtherFrame);
        }

        // How far the edge of the anchor is from its middle: half the space of a creature.
        public float GetSpaceRadiusUnits()
        {
            if (Creature != null)
            {
                return Creature.CreatureSize.GetSpaceRadiusUnits();
            }

            return 0f;
        }

        public bool IsSameAs(SpellAnchor OtherAnchor)
        {
            if (Creature != null || OtherAnchor.Creature != null)
            {
                return Creature == OtherAnchor.Creature;
            }

            return Vector3.Distance(Position, OtherAnchor.GetPosition(Frame)) < PracticeMath.ToUnits(SameObjectFeet);
        }

        public string GetName()
        {
            if (Creature != null)
            {
                return Creature.Name;
            }

            return "the object";
        }
    }
}
