using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What Veniccio has done for the future (AnalyzeBenietio): its piers, its iron houses, one paint for each laboratory with a boat near them, and
    /// the village at the end of the cave.
    /// </summary>
    public class VeniccioAnalysis
        : VillageAnalysis
    {
        /// <summary>
        /// The townspeople the conditions name.
        /// </summary>
        private const int ResidentDonny = 4;
        private const int ResidentClaire = 8;

        private const int WantedPierCount = 8;
        private const int WantedLightCount = 8;
        private const int FirstCulturePoint = 30;
        private const int SecondCulturePoint = 50;
        private const int ThirdCulturePoint = 60;
        private const int FourthCulturePoint = 80;

        /// <summary>
        /// The flag of the story: Shigura Village is saved.
        /// </summary>
        private const int ShiguraFlag = 444;

        /// <summary>
        /// The conditions of the four iron houses: the house itself, who lives in it for the first two, and the boat near it.
        /// </summary>
        private const int RedHouse = 3;
        private const int RedHouseClaire = 4;
        private const int RedHouseBoat = 5;
        private const int BlueHouse = 6;
        private const int BlueHouseDonny = 7;
        private const int BlueHouseBoat = 8;
        private const int PurpleHouse = 9;
        private const int PurpleHouseBoat = 10;
        private const int GreenHouse = 11;
        private const int GreenHouseBoat = 12;

        /// <summary>
        /// The condition of the four laboratories, which are requests of their own.
        /// </summary>
        private const int LaboratoryCondition = 13;
        private const int FirstLaboratoryRequest = 1;
        private const int LastLaboratoryRequest = 4;

        /// <summary>
        /// The request each condition stands for.
        /// </summary>
        private static readonly int[] ArrayConditionRequest = { -1, -1, 0, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, 5, -1, -1, -1, -1, -1, -1 };

        public VeniccioAnalysis(string Text)
            : base(Text, VillagePlace.VeniccioNumber, ArrayConditionRequest)
        {
        }

        protected override void UpdateConditions(VillageMap Map, StoryEventPlayer StoryEvents)
        {
            ListCondition[0].IsMet = Map.GetPlacedCount(VillagePart.Pier) >= WantedPierCount;
            ListCondition[1].IsMet = GetResidentCount(Map) > 0;
            for (int C = RedHouse; C <= GreenHouseBoat; ++C)
            {
                ListCondition[C].IsMet = false;
            }

            foreach (VillagePlacedPart ActivePart in Map.ListPlacedPart)
            {
                if (ActivePart.Part.Number == VillagePart.IronHouse)
                {
                    AddIronHouse(Map, ActivePart);
                }
            }

            ListCondition[14].IsMet = StoryEvents.GetFlag(ShiguraFlag) != 0;
            ListCondition[16].IsMet = Map.GetPlacedCount(VillagePart.LunaStoneLight) >= WantedLightCount;
            ListCondition[17].IsMet = Map.GetPlacedCount(VillagePart.Windmill) > 0;
            ListCondition[18].IsMet = CulturePoint >= FirstCulturePoint;
            ListCondition[19].IsMet = CulturePoint >= SecondCulturePoint;
            ListCondition[20].IsMet = CulturePoint >= ThirdCulturePoint;
            ListCondition[21].IsMet = CulturePoint >= FourthCulturePoint;
            ListCondition[LaboratoryCondition].IsMet = AreLaboratoriesMet();
        }

        /// <summary>
        /// An iron house keeps its own colour out of the count; any paint but the three others stands for the red one.
        /// </summary>
        private void AddIronHouse(VillageMap Map, VillagePlacedPart House)
        {
            int Paint = House.ArrayPaint[0];
            if (House.Part.PaintCount > 1)
            {
                Paint = House.ArrayPaint[1];
            }

            if (Paint == VillagePlacedPart.NoPaint)
            {
                return;
            }

            bool HasBoat = false;
            foreach (VillagePlacedPart ActivePart in Map.GetTerritoryParts(House))
            {
                if (ActivePart.Part.Number == VillagePart.ShopBoat)
                {
                    HasBoat = true;
                }
            }

            switch (Paint)
            {
                case VillagePaint.Blue:
                    AddHouse(BlueHouse, BlueHouseBoat, HasBoat);
                    if (House.Resident == ResidentDonny)
                    {
                        ListCondition[BlueHouseDonny].IsMet = true;
                    }

                    break;

                case VillagePaint.Purple:
                    AddHouse(PurpleHouse, PurpleHouseBoat, HasBoat);
                    break;

                case VillagePaint.Green:
                    AddHouse(GreenHouse, GreenHouseBoat, HasBoat);
                    break;

                default:
                    AddHouse(RedHouse, RedHouseBoat, HasBoat);
                    if (House.Resident == ResidentClaire)
                    {
                        ListCondition[RedHouseClaire].IsMet = true;
                    }

                    break;
            }
        }

        private void AddHouse(int HouseCondition, int BoatCondition, bool HasBoat)
        {
            ListCondition[HouseCondition].IsMet = true;
            if (HasBoat)
            {
                ListCondition[BoatCondition].IsMet = true;
            }
        }

        private bool AreLaboratoriesMet()
        {
            for (int R = FirstLaboratoryRequest; R <= LastLaboratoryRequest; ++R)
            {
                if (!AreConditionsMet(R))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
