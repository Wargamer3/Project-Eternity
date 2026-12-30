using System.Collections.Generic;
using DotRecast.Detour;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A tile of the shared mesh as one route needs it. Kept, since the next routes often need the same: the others stay where they are while someone looks for its way.
    /// </summary>
    public sealed class PathTileVariant
    {
        public readonly PathTile Tile;
        // Null when nothing can be walked on there.
        public readonly DtMeshData Baked;
        // The change of the tile it was made from, and what is different from it.
        private readonly int Change;
        private readonly List<PathShape> ListDifference;

        public PathTileVariant(PathTile Tile, List<PathShape> ListDifference, DtMeshData Baked)
        {
            this.Tile = Tile;
            this.ListDifference = ListDifference;
            this.Baked = Baked;
            Change = Tile.GetChangeCount();
        }

        public bool Shows(PathTile OtherTile, List<PathShape> ListOtherDifference)
        {
            if (Tile != OtherTile || Change != Tile.GetChangeCount() || ListDifference.Count != ListOtherDifference.Count)
            {
                return false;
            }

            for (int S = 0; S < ListDifference.Count; S++)
            {
                if (!ListDifference[S].Equals(ListOtherDifference[S]))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
