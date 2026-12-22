using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The parts the party made and did not place yet (CSaveData's build parts), which all its villages share, and the geostones that taught it how to make
    /// them, seen from one of the villages. The materials are items of the bag.
    /// </summary>
    public class VillageStock
    {
        /// <summary>
        /// A part every village has can be made for all of them, up to this many.
        /// </summary>
        private const int VillageCount = 4;
        private const int MaximumMadeCount = 99;

        private readonly VillagePlace Village;
        private readonly List<VillagePlace> ListVillage;
        private readonly PartyBag Bag;
        private readonly DarkCloud2ItemTable ItemTable;
        private readonly Dictionary<int, int> DicMadeCount;
        private readonly List<int> ListGeostone;

        public VillageStock(VillagePlace Village, List<VillagePlace> ListVillage, PartyBag Bag, DarkCloud2ItemTable ItemTable, List<int> ListGeostone,
            Dictionary<int, int> DicMadeCount)
        {
            this.Village = Village;
            this.ListVillage = ListVillage;
            this.Bag = Bag;
            this.ItemTable = ItemTable;
            this.ListGeostone = ListGeostone;
            this.DicMadeCount = DicMadeCount;
        }

        public bool HasGeostone(int Geostone)
        {
            return Geostone <= 0 || ListGeostone.Contains(Geostone);
        }

        /// <summary>
        /// The party knows how to make the part.
        /// </summary>
        public bool IsKnown(VillagePart Part)
        {
            return !Part.IsLost && HasGeostone(Part.Geostone);
        }

        public int GetMadeCount(VillagePart Part)
        {
            int MadeCount;
            DicMadeCount.TryGetValue(Part.Number, out MadeCount);
            return MadeCount;
        }

        public void AddMade(VillagePart Part, int Count)
        {
            DicMadeCount[Part.Number] = Math.Max(0, GetMadeCount(Part) + Count);
        }

        /// <summary>
        /// What was taken from the village comes back, but for what was there before the party.
        /// </summary>
        public void TakeBack(List<VillagePlacedPart> ListRemoved)
        {
            foreach (VillagePlacedPart ActivePart in ListRemoved)
            {
                if (!ActivePart.Part.IsLost)
                {
                    AddMade(ActivePart.Part, 1);
                }
            }
        }

        /// <summary>
        /// The most of the part there can be, made and placed in all the villages.
        /// </summary>
        public int GetMaximumCount(VillagePart Part)
        {
            if (Part.IsInEveryVillage)
            {
                return Math.Min(MaximumMadeCount, Part.MaximumCount * VillageCount);
            }

            return Math.Min(MaximumMadeCount, Part.MaximumCount);
        }

        /// <summary>
        /// How many more can be made, whatever the materials.
        /// </summary>
        public int GetMakeLimit(VillagePart Part)
        {
            int PlacedCount = 0;
            foreach (VillagePlace ActiveVillage in ListVillage)
            {
                if (ActiveVillage.Map != null)
                {
                    PlacedCount += ActiveVillage.Map.GetPlacedCount(Part.Number);
                }
            }

            return Math.Max(0, GetMaximumCount(Part) - PlacedCount - GetMadeCount(Part));
        }

        /// <summary>
        /// How many of the made ones the village still has room for.
        /// </summary>
        public int GetPlaceLimit(VillagePart Part)
        {
            return Math.Max(0, Math.Min(GetMadeCount(Part), Part.MaximumCount - Village.Map.GetPlacedCount(Part.Number)));
        }

        public bool HasMaterials(VillagePart Part, int Count)
        {
            foreach (VillageMaterial ActiveMaterial in Part.ListMaterial)
            {
                if (GetMissingCount(ActiveMaterial, Count) > 0)
                {
                    return false;
                }
            }

            return true;
        }

        public int GetMissingCount(VillageMaterial Material, int Count)
        {
            return Math.Max(0, Material.Count * Count - Bag.GetCount(Material.ItemNumber));
        }

        public void Make(VillagePart Part, int Count)
        {
            foreach (VillageMaterial ActiveMaterial in Part.ListMaterial)
            {
                Bag.RemoveItem(ActiveMaterial.ItemNumber, ActiveMaterial.Count * Count);
            }

            AddMade(Part, Count);
        }

        /// <summary>
        /// Made parts broken up give back half of each material they took more than one of.
        /// </summary>
        public void Break(VillagePart Part, int Count)
        {
            AddMade(Part, -Count);
            foreach (VillageMaterial ActiveMaterial in Part.ListMaterial)
            {
                if (ActiveMaterial.Count > 1)
                {
                    Bag.GetItem(ActiveMaterial.ItemNumber, ActiveMaterial.Count / 2 * Count, ItemTable);
                }
            }
        }

        public int GetPaintCount(int PaintNumber)
        {
            return Bag.GetCount(VillagePaint.ArrayPaint[PaintNumber].ItemNumber);
        }

        public void UsePaint(int PaintNumber, int Count)
        {
            Bag.RemoveItem(VillagePaint.ArrayPaint[PaintNumber].ItemNumber, Count);
        }

        /// <summary>
        /// GetTotalPolyn: what is left of the village's budget.
        /// </summary>
        public int GetPolygonLeft()
        {
            int PolygonCount = 0;
            foreach (VillagePlacedPart ActivePart in Village.Map.ListPlacedPart)
            {
                PolygonCount += ActivePart.Part.PolygonCount;
            }

            if (Village.RiverView != null)
            {
                PolygonCount += Village.Map.River.GetCellCount() * Village.Map.GetPart(VillagePart.River).PolygonCount;
            }

            return Village.MaximumPolygonCount - PolygonCount;
        }
    }
}
