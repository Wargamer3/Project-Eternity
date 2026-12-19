using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A circle of the world where the tree brushes plant nothing, kept for the editor session to hold a sightline or a clearing open.
    sealed class TreeExclusionZone
    {
        public readonly Vector2 Center;
        public readonly float Radius;

        public TreeExclusionZone(Vector2 Center, float Radius)
        {
            this.Center = Center;
            this.Radius = Radius;
        }

        public bool Contains(Vector2 Site)
        {
            return Vector2.DistanceSquared(Site, Center) <= Radius * Radius;
        }
    }
}
