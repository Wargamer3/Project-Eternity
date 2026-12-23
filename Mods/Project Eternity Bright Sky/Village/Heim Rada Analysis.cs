namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What Heim Rada has done for the future (AnalyzeHeim): its houses on the hills with their cranes and chimneys, its generator, and the fire the story
    /// puts out.
    /// </summary>
    public class HeimRadaAnalysis
        : VillageAnalysis
    {
        /// <summary>
        /// The flag of the story: Mount Gundor's fire is out, and nothing burns in the village anymore.
        /// </summary>
        public const int FireOutFlag = 520;

        /// <summary>
        /// The flag of the story: the workshop of the future is saved.
        /// </summary>
        private const int WorkshopFlag = 536;

        /// <summary>
        /// The townspeople the conditions name.
        /// </summary>
        private const int ResidentCedric = 1;
        private const int ResidentBorneo = 2;
        private const int ResidentErik = 13;
        private const int ResidentGerald = 16;

        private const int WantedHouseCount = 3;
        private const int WantedPotCount = 10;
        private const float HighHouseHeight = 125f;
        private const float HighestHouseHeight = 167f;
        private const int FirstCulturePoint = 30;
        private const int SecondCulturePoint = 60;
        private const int ThirdCulturePoint = 70;
        private const int FourthCulturePoint = 80;
        private const int FifthCulturePoint = 100;

        /// <summary>
        /// The conditions of the houses, by what they are about.
        /// </summary>
        private const int HighHouse = 1;
        private const int CraneHouse = 9;
        private const int ArmHouse = 11;
        private const int HighestHouse = 16;
        private const int ChimneyHouse = 17;
        private const int WindmillHouse = 18;

        /// <summary>
        /// The condition of the two requests about the workshop's weapons.
        /// </summary>
        private const int WeaponsCondition = 5;
        private const int FirstWeaponsRequest = 4;
        private const int SecondWeaponsRequest = 5;

        /// <summary>
        /// The request each condition stands for.
        /// </summary>
        private static readonly int[] ArrayConditionRequest = { -1, -1, 0, 1, -1, -1, -1, -1, 3, -1, -1, -1, 6, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, 2 };

        public HeimRadaAnalysis(string Text)
            : base(Text, VillagePlace.HeimRadaNumber, ArrayConditionRequest)
        {
        }

        protected override void UpdateConditions(VillageMap Map, StoryEventPlayer StoryEvents)
        {
            int HouseCount = 0;
            ListCondition[HighHouse].IsMet = false;
            ListCondition[CraneHouse].IsMet = false;
            ListCondition[ArmHouse].IsMet = false;
            ListCondition[HighestHouse].IsMet = false;
            ListCondition[ChimneyHouse].IsMet = false;
            ListCondition[WindmillHouse].IsMet = false;
            foreach (VillagePlacedPart ActivePart in Map.ListPlacedPart)
            {
                if (ActivePart.Part.IsHouse)
                {
                    ++HouseCount;
                    AddHouse(Map, ActivePart);
                }
            }

            ListCondition[0].IsMet = HouseCount >= WantedHouseCount;
            ListCondition[4].IsMet = Map.GetResidentHouse(ResidentBorneo) != null;
            ListCondition[6].IsMet = Map.GetPlacedCount(VillagePart.Generator) > 0;
            ListCondition[7].IsMet = Map.GetResidentHouse(ResidentCedric) != null;
            ListCondition[10].IsMet = Map.GetPlacedCount(VillagePart.Windmill) > 0;
            ListCondition[13].IsMet = Map.GetPlacedCount(VillagePart.Pot) + Map.GetPlacedCount(VillagePart.PotTorch) >= WantedPotCount;
            ListCondition[14].IsMet = StoryEvents.GetFlag(FireOutFlag) != 0;
            ListCondition[15].IsMet = Map.GetResidentHouse(ResidentGerald) != null;
            ListCondition[19].IsMet = StoryEvents.GetFlag(WorkshopFlag) != 0;
            ListCondition[20].IsMet = CulturePoint >= FirstCulturePoint;
            ListCondition[21].IsMet = CulturePoint >= SecondCulturePoint;
            ListCondition[22].IsMet = CulturePoint >= ThirdCulturePoint;
            ListCondition[23].IsMet = CulturePoint >= FourthCulturePoint;
            ListCondition[24].IsMet = CulturePoint >= FifthCulturePoint;
            ListCondition[WeaponsCondition].IsMet = AreConditionsMet(FirstWeaponsRequest) && AreConditionsMet(SecondWeaponsRequest);
        }

        private void AddHouse(VillageMap Map, VillagePlacedPart House)
        {
            if (House.Position.Y >= HighHouseHeight)
            {
                ListCondition[HighHouse].IsMet = true;
            }

            if (House.Resident == VillagePlacedPart.NoResident)
            {
                return;
            }

            if (House.Position.Y >= HighestHouseHeight)
            {
                ListCondition[HighestHouse].IsMet = true;
            }

            foreach (VillagePlacedPart ActivePart in Map.GetChildParts(House))
            {
                if (ActivePart.Part.Number == VillagePart.Crane)
                {
                    ListCondition[CraneHouse].IsMet = true;
                }
                else if (ActivePart.Part.Number == VillagePart.PowerArm)
                {
                    ListCondition[ArmHouse].IsMet = true;
                }

                if (ActivePart.Part.Type == VillagePart.TypeChimney)
                {
                    ListCondition[ChimneyHouse].IsMet = true;
                }
            }

            if (House.Resident != ResidentErik)
            {
                return;
            }

            foreach (VillagePlacedPart ActivePart in Map.GetTerritoryParts(House))
            {
                if (ActivePart.Part.Number == VillagePart.Windmill)
                {
                    ListCondition[WindmillHouse].IsMet = true;
                }
            }
        }
    }
}
