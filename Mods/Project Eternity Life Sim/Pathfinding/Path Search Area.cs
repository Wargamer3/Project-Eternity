using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The ground a route is looked for on, in the space of the world: the chunk the walker is in, and what lies around the start and the goal. A route that would have to leave it
    /// is not found, so a walker opens the door in front of it instead of going around the village.
    /// </summary>
    public sealed class PathSearchArea
    {
        public readonly float MinX;
        public readonly float MinY;
        public readonly float MaxX;
        public readonly float MaxY;
        private readonly float HomeMinX;
        private readonly float HomeMinY;
        private readonly float HomeMaxX;
        private readonly float HomeMaxY;

        public PathSearchArea(MapInfo Home, float LocalMinX, float LocalMinY, float LocalMaxX, float LocalMaxY)
        {
            Vector2 Origin = StructureWorld.OriginOf(Home);
            Vector2 Span = PathWorld.GetSpan(Home);
            HomeMinX = Origin.X;
            HomeMinY = Origin.Y;
            HomeMaxX = HomeMinX + Span.X;
            HomeMaxY = HomeMinY + Span.Y;
            MinX = LocalMinX + HomeMinX;
            MinY = LocalMinY + HomeMinY;
            MaxX = LocalMaxX + HomeMinX;
            MaxY = LocalMaxY + HomeMinY;
        }

        // One rectangle, in the space of the world.
        public PathSearchArea(Vector2 Lowest, Vector2 Highest)
        {
            HomeMinX = Lowest.X;
            HomeMinY = Lowest.Y;
            HomeMaxX = Highest.X;
            HomeMaxY = Highest.Y;
            MinX = Lowest.X;
            MinY = Lowest.Y;
            MaxX = Highest.X;
            MaxY = Highest.Y;
        }

        public bool Contains(Vector2 Lowest, Vector2 Highest)
        {
            bool IsInHome = Lowest.X >= HomeMinX && Highest.X <= HomeMaxX && Lowest.Y >= HomeMinY && Highest.Y <= HomeMaxY;
            return IsInHome || (Lowest.X >= MinX && Highest.X <= MaxX && Lowest.Y >= MinY && Highest.Y <= MaxY);
        }

        public bool Touches(Vector2 Lowest, Vector2 Highest)
        {
            bool TouchesHome = Highest.X >= HomeMinX && Lowest.X <= HomeMaxX && Highest.Y >= HomeMinY && Lowest.Y <= HomeMaxY;
            return TouchesHome || (Highest.X >= MinX && Lowest.X <= MaxX && Highest.Y >= MinY && Lowest.Y <= MaxY);
        }
    }
}
