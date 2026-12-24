using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A move a creature finished, from where it stood to where it stands, as the one a reaction follows.
    public sealed class CreatureMove
    {
        private const float LeastFeet = 1f;

        public readonly PlayerCharacter Mover;
        private readonly FramedPoint Start;
        private readonly FramedPoint End;

        public CreatureMove(PlayerCharacter Mover, FramedPoint Start, FramedPoint End)
        {
            this.Mover = Mover;
            this.Start = Start;
            this.End = End;
        }

        // False for a move that led back to where it started, or straight up or down.
        public bool HasChangedPlace()
        {
            return GetOffsetFor(Mover).Length() >= PracticeMath.ToUnits(LeastFeet);
        }

        // True when the mover left from within the distance, in world units, of where the creature stands.
        public bool StartedWithin(PlayerCharacter Creature, float DistanceUnits)
        {
            return Vector3.Distance(Start.GetPointFor(Creature), Creature.Position) <= DistanceUnits;
        }

        // The direction of the move along the ground, in the frame of the creature's chunk. Its length is 1.
        public Vector2 GetDirectionFor(PlayerCharacter Creature)
        {
            return Vector2.Normalize(GetOffsetFor(Creature));
        }

        private Vector2 GetOffsetFor(PlayerCharacter Creature)
        {
            Vector3 Offset = End.GetPointFor(Creature) - Start.GetPointFor(Creature);
            return new Vector2(Offset.X, Offset.Y);
        }
    }
}
