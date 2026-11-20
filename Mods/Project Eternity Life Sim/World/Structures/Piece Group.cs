using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A house, castle, or loose prop: pieces that belong together, owned by the world instead of a chunk.
    /// Pieces are stored relative to the structure origin, independently of any chunk.
    /// </summary>
    public readonly struct PieceGroup
    {
        public readonly IList<FurnitureItem> Furniture;
        public readonly IList<BuildingItem> Buildings;
        public readonly Vector3 Shift;

        public PieceGroup(IList<FurnitureItem> Furniture, IList<BuildingItem> Buildings, Vector3 Shift)
        {
            this.Furniture = Furniture;
            this.Buildings = Buildings;
            this.Shift = Shift;
        }
    }

    /// <summary>
    /// Lot-owned and wild structures indexed by world-space bounds. Each structure is persisted by its owning domain.
    /// </summary>
}
