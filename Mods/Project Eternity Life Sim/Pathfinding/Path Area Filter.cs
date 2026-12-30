using DotRecast.Core.Numerics;
using DotRecast.Detour;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Keeps a route on the shared mesh inside its search area.
    /// </summary>
    public sealed class PathAreaFilter : IDtQueryFilter
    {
        private readonly DtQueryDefaultFilter WalkerFilter;
        private readonly PathSearchArea Area;

        public PathAreaFilter(DtQueryDefaultFilter WalkerFilter, PathSearchArea Area)
        {
            this.WalkerFilter = WalkerFilter;
            this.Area = Area;
        }

        public bool PassFilter(long PolygonRef, DtMeshTile Tile, DtPoly Polygon)
        {
            if (!WalkerFilter.PassFilter(PolygonRef, Tile, Polygon))
            {
                return false;
            }

            // Most tiles are wholly in the area or wholly out of it.
            RcVec3f TileMin = Tile.data.header.bmin;
            RcVec3f TileMax = Tile.data.header.bmax;
            if (!Area.Touches(new Vector2(TileMin.X, TileMin.Z), new Vector2(TileMax.X, TileMax.Z)))
            {
                return false;
            }

            if (Area.Contains(new Vector2(TileMin.X, TileMin.Z), new Vector2(TileMax.X, TileMax.Z)))
            {
                return true;
            }

            Vector2 Lowest = new Vector2(float.MaxValue);
            Vector2 Highest = new Vector2(float.MinValue);
            for (int V = 0; V < Polygon.vertCount; V++)
            {
                int First = Polygon.verts[V] * 3;
                Vector2 Corner = new Vector2(Tile.data.verts[First], Tile.data.verts[First + 2]);
                Lowest = Vector2.Min(Lowest, Corner);
                Highest = Vector2.Max(Highest, Corner);
            }

            return Area.Touches(Lowest, Highest);
        }

        public float GetCost(RcVec3f From, RcVec3f To, long PreviousRef, DtMeshTile PreviousTile, DtPoly PreviousPolygon, long CurrentRef, DtMeshTile CurrentTile, DtPoly CurrentPolygon, long NextRef,
            DtMeshTile NextTile, DtPoly NextPolygon)
        {
            return WalkerFilter.GetCost(From, To, PreviousRef, PreviousTile, PreviousPolygon, CurrentRef, CurrentTile, CurrentPolygon, NextRef, NextTile, NextPolygon);
        }
    }
}
