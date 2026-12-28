using System.Collections.Generic;
using BepuPhysics;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The roofs of a building, or of a map, that aren't solid yet: their models are still being read.
    public sealed class WaitingRoofs
    {
        public readonly List<BuildingItem> ListRoof;
        // The solids of the building or the map, which they join.
        public readonly List<StaticHandle> ListHandle;
        // Null for the pieces of a map.
        private readonly Structure Owner;
        private readonly MapInfo Chunk;

        public WaitingRoofs(List<StaticHandle> ListHandle, Structure Owner, MapInfo Chunk)
        {
            ListRoof = new List<BuildingItem>();
            this.ListHandle = ListHandle;
            this.Owner = Owner;
            this.Chunk = Chunk;
        }

        // From where their pieces are placed to where the physics has them now.
        public Vector3 GetShift()
        {
            if (Owner != null)
            {
                return SimOrigin.Shift(Owner.OriginX, Owner.OriginY);
            }

            if (Chunk != null)
            {
                return SimOrigin.Shift(Chunk);
            }

            return Vector3.Zero;
        }
    }
}
