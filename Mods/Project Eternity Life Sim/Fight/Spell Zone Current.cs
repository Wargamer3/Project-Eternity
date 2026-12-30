using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The way the water of a spell's zone flows. A creature that swims against it moves as through difficult terrain.
    public sealed class SpellZoneCurrent
    {
        // How much of its way a move makes against the current before it counts as one, from 0 for across it to 1 for straight against it.
        private const float AgainstShare = .5f;

        // Toward the user of the spell instead of away from it.
        public readonly bool FlowsTowardSpellUser;

        public SpellZoneCurrent(bool FlowsTowardSpellUser)
        {
            this.FlowsTowardSpellUser = FlowsTowardSpellUser;
        }

        public Vector3 GetDirection(SpellDamageArea Area)
        {
            if (FlowsTowardSpellUser)
            {
                return -Area.Direction;
            }

            return Area.Direction;
        }

        public bool IsAgainst(SpellDamageArea Area, Vector3 Way)
        {
            Vector2 FlatWay = new Vector2(Way.X, Way.Y);
            if (FlatWay.LengthSquared() < .0001f)
            {
                return false;
            }

            FlatWay.Normalize();
            Vector3 Direction = GetDirection(Area);
            return Vector2.Dot(FlatWay, new Vector2(Direction.X, Direction.Y)) < -AgainstShare;
        }
    }
}
