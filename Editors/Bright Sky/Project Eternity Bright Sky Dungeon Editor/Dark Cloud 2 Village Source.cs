using System.Collections;
using ProjectEternity.Editors.BrightSkyControls;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyDungeonEditor
{
    /// <summary>
    /// A list of the village editor, of one village or of all. It knows which of its elements name something that is not there.
    /// </summary>
    public class DarkCloud2VillageSource : ElementSource
    {
        public const int EveryVillage = -1;

        private readonly DarkCloud2VillageFiles Files;
        private readonly int VillageNumber;

        public DarkCloud2VillageSource(DarkCloud2VillageFiles Files, int VillageNumber, string GroupName, IList ListElement, bool IsFixed)
            : base(GroupName, ListElement, IsFixed)
        {
            this.Files = Files;
            this.VillageNumber = VillageNumber;
        }

        /// <summary>
        /// Conditions and wishes are shown with the fields of their kind, the first parts with their names.
        /// </summary>
        public override object GetShownObject(int ElementIndex)
        {
            VillageCondition ShownCondition = ListElement[ElementIndex] as VillageCondition;
            if (ShownCondition != null)
            {
                return new VillageConditionEntry(ShownCondition);
            }

            VillageWish ShownWish = ListElement[ElementIndex] as VillageWish;
            if (ShownWish != null)
            {
                return new VillageWishEntry(ShownWish);
            }

            VillageStartPart ShownPart = ListElement[ElementIndex] as VillageStartPart;
            if (ShownPart != null)
            {
                return new VillageStartEntry(ShownPart, Files.Names);
            }

            return base.GetShownObject(ElementIndex);
        }

        public override bool IsMissing(object ShownObject)
        {
            VillageStartEntry CheckedPart = ShownObject as VillageStartEntry;
            if (CheckedPart != null)
            {
                return !Files.HasPart(VillageNumber, CheckedPart.PartNumber);
            }

            VillageMaterial CheckedMaterial = ShownObject as VillageMaterial;
            if (CheckedMaterial != null)
            {
                return !DarkCloud2Names.HasItem(CheckedMaterial.ItemNumber);
            }

            VillageRequest CheckedRequest = ShownObject as VillageRequest;
            if (CheckedRequest != null)
            {
                int ConditionCount = Files.Conditions.GetFuture(VillageNumber).ListCondition.Count;
                foreach (int ConditionNumber in CheckedRequest.ListCondition)
                {
                    if (ConditionNumber < 0 || ConditionNumber >= ConditionCount)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        protected override ElementSource CreateChildSource(string ChildGroupName, IList ListChild)
        {
            return new DarkCloud2VillageSource(Files, VillageNumber, ChildGroupName, ListChild, false);
        }
    }
}
