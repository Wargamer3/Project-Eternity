using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A building inside the region to regenerate: a lot with its house, or a wild structure placed by hand. A protected building
    // stays as it is, with the ground under it, and generated pieces that would overlap it are left out.
    sealed class RegionBuilding
    {
        public readonly string Name;
        // The lot, or null for a wild structure.
        public readonly BuildingZone Lot;
        // The wild structure, or null for a lot.
        public readonly Structure House;
        public bool Protected;

        public RegionBuilding(string Name, BuildingZone Lot, Structure House, bool Protected)
        {
            this.Name = Name;
            this.Lot = Lot;
            this.House = House;
            this.Protected = Protected;
        }

        // How far a world point is from the building's footprint. Points inside give zero or less.
        public float GetDistance(double WorldX, double WorldY)
        {
            if (Lot != null)
            {
                return Lot.SignedDistanceWorld(WorldX, WorldY);
            }

            BoundingBox Box = House.Bounds;
            double OutsideX = Math.Max(0d, Math.Max(Box.Min.X - WorldX, WorldX - Box.Max.X));
            double OutsideY = Math.Max(0d, Math.Max(Box.Min.Y - WorldY, WorldY - Box.Max.Y));
            return Convert.ToSingle(Math.Sqrt(OutsideX * OutsideX + OutsideY * OutsideY));
        }

        public Vector2 GetCenter()
        {
            if (Lot != null)
            {
                return RegionRegeneration.GetLotCenter(Lot);
            }

            BoundingBox Box = House.Bounds;
            return new Vector2((Box.Min.X + Box.Max.X) * .5f, (Box.Min.Y + Box.Max.Y) * .5f);
        }
    }
}
