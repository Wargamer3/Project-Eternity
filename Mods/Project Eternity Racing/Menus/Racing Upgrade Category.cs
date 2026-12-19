using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A category of 11_Customize_Parts, the parts the original's per category scenes list, such as 11_Customize_Engine: its menu label, its
    /// heading, the vehicle's parts it lists, the camera's view of them, and the parts' menu labels in the vehicle's order. The parts are Engine,
    /// Brake, Hull or Wings, the vehicle's performance parts, or the category of its style parts, such as Front. A part past the labels shows its name.
    /// The career opens the parts by their place in the category, the category's label naming them, as FIMenuListDataStore lists only the
    /// unlocked ones (0x82ce4120 in default.xex).
    /// </summary>
    public class RacingUpgradeCategory
    {
        private const string EngineParts = "Engine";
        private const string BrakeParts = "Brake";
        private const string HullParts = "Hull";
        private const string WingParts = "Wings";

        public readonly string Label;
        public readonly string Title;
        public readonly string Parts;
        public readonly RacingShipCameraView.Views View;
        private readonly List<string> ListPartLabel;

        public RacingUpgradeCategory(string Label, Dictionary<string, string> DicCategoryValueByField)
        {
            this.Label = Label;
            Title = DicCategoryValueByField["Title"];
            Parts = DicCategoryValueByField["Parts"];
            View = Enum.Parse<RacingShipCameraView.Views>(DicCategoryValueByField["View"]);

            ListPartLabel = new List<string>();
            for (int N = 0; DicCategoryValueByField.ContainsKey("Name" + N); ++N)
            {
                ListPartLabel.Add(DicCategoryValueByField["Name" + N]);
            }
        }

        /// <summary>
        /// The menu labels of the vehicle's parts of the category, in its order.
        /// </summary>
        public List<string> GetListPartLabel(RacingVehicle Vehicle)
        {
            List<string> ListPartName = GetListPartName(Vehicle);
            List<string> ListShownLabel = new List<string>();
            for (int P = 0; P < ListPartName.Count; ++P)
            {
                if (P < ListPartLabel.Count)
                {
                    ListShownLabel.Add(ListPartLabel[P]);
                }
                else
                {
                    ListShownLabel.Add(ListPartName[P]);
                }
            }

            return ListShownLabel;
        }

        /// <summary>
        /// The places among the vehicle's parts of the category that the career opened, in the vehicle's order.
        /// </summary>
        public List<int> GetListUnlockedPartIndex(RacingVehicle Vehicle, RacingCareerProgress Progress)
        {
            List<int> ListUnlockedPartIndex = new List<int>();
            int PartCount = GetListPartName(Vehicle).Count;
            for (int P = 0; P < PartCount; ++P)
            {
                if (Progress.IsUnlocked(Label, P))
                {
                    ListUnlockedPartIndex.Add(P);
                }
            }

            return ListUnlockedPartIndex;
        }

        /// <summary>
        /// The place of the craft's part among the vehicle's parts of the category, or 0 when it has none.
        /// </summary>
        public int GetCraftPartIndex(RacingVehicle Vehicle, RacingCraft Craft)
        {
            string CraftPartName = GetCraftPartName(Vehicle, Craft);
            List<string> ListPartName = GetListPartName(Vehicle);
            for (int P = 0; P < ListPartName.Count; ++P)
            {
                if (ListPartName[P] == CraftPartName)
                {
                    return P;
                }
            }

            return 0;
        }

        /// <summary>
        /// Puts the vehicle's part at the place in the category on the craft.
        /// </summary>
        public void SetCraftPart(RacingVehicle Vehicle, RacingCraft Craft, int PartIndex)
        {
            switch (Parts)
            {
                case EngineParts:
                    Craft.EngineName = Vehicle.ListEngine[PartIndex].Name;
                    return;

                case BrakeParts:
                    Craft.BrakeName = Vehicle.ListBrake[PartIndex].Name;
                    return;

                case HullParts:
                    Craft.HullName = Vehicle.ListHull[PartIndex].Name;
                    return;

                case WingParts:
                    Craft.WingName = Vehicle.ListWing[PartIndex].Name;
                    return;

                default:
                    Craft.SetStylePart(Vehicle, Vehicle.GetListStylePart(Parts)[PartIndex]);
                    return;
            }
        }

        private string GetCraftPartName(RacingVehicle Vehicle, RacingCraft Craft)
        {
            switch (Parts)
            {
                case EngineParts:
                    return Craft.EngineName;

                case BrakeParts:
                    return Craft.BrakeName;

                case HullParts:
                    return Craft.HullName;

                case WingParts:
                    return Craft.WingName;

                default:
                    return Craft.GetStylePartName(Vehicle, Parts);
            }
        }

        private List<string> GetListPartName(RacingVehicle Vehicle)
        {
            List<string> ListPartName = new List<string>();
            switch (Parts)
            {
                case EngineParts:
                    foreach (EnginePerformance OfferedEngine in Vehicle.ListEngine)
                    {
                        ListPartName.Add(OfferedEngine.Name);
                    }

                    break;

                case BrakeParts:
                    foreach (BrakePerformance OfferedBrake in Vehicle.ListBrake)
                    {
                        ListPartName.Add(OfferedBrake.Name);
                    }

                    break;

                case HullParts:
                    foreach (HullPerformance OfferedHull in Vehicle.ListHull)
                    {
                        ListPartName.Add(OfferedHull.Name);
                    }

                    break;

                case WingParts:
                    foreach (WingPerformance OfferedWing in Vehicle.ListWing)
                    {
                        ListPartName.Add(OfferedWing.Name);
                    }

                    break;

                default:
                    foreach (ShipStylePart OfferedStylePart in Vehicle.GetListStylePart(Parts))
                    {
                        ListPartName.Add(OfferedStylePart.Name);
                    }

                    break;
            }

            return ListPartName;
        }
    }
}
