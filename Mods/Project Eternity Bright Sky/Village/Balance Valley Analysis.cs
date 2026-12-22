using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What Balance Valley has done for the future (AnalyzeStera): its grounds level, its trees, its people, and two steps of the story.
    /// </summary>
    public class BalanceValleyAnalysis
        : VillageAnalysis
    {
        /// <summary>
        /// The townspeople the conditions name.
        /// </summary>
        private const int ResidentParn = 5;
        private const int ResidentFerdinand = 7;
        private const int ResidentStewart = 10;
        private const int ResidentBlinkhorn = 14;
        private const int ResidentBruno = 18;

        private const int WantedTreeCount = 15;
        private const int WantedTorchCount = 4;
        private const int WantedResidentCount = 2;
        private const int FirstCulturePoint = 20;
        private const int SecondCulturePoint = 30;
        private const int ThirdCulturePoint = 40;
        private const int FourthCulturePoint = 50;

        /// <summary>
        /// The flags of the story: the bridge of the future is open again, and the ship of its canyon is beaten.
        /// </summary>
        private const int BridgeFlag = 330;
        private const int ShipFlag = 356;

        /// <summary>
        /// The request each condition stands for.
        /// </summary>
        private static readonly int[] ArrayConditionRequest = { -1, -1, 0, -1, -1, 2, -1, -1, -1, -1, -1, -1, -1, -1, 1, -1, -1, -1, -1, 4 };

        public BalanceValleyAnalysis(string Text)
            : base(Text, VillagePlace.BalanceValleyNumber, ArrayConditionRequest)
        {
        }

        protected override void UpdateConditions(VillageMap Map, StoryEventPlayer StoryEvents)
        {
            ListCondition[0].IsMet = Map.Balance.IsLevel;
            ListCondition[1].IsMet = CulturePoint >= FirstCulturePoint;
            ListCondition[3].IsMet = GetTreeCount(Map) >= WantedTreeCount;
            ListCondition[4].IsMet = CulturePoint >= SecondCulturePoint;
            ListCondition[6].IsMet = Map.GetPlacedCount(VillagePart.PotTorch) >= WantedTorchCount;
            ListCondition[7].IsMet = Map.GetResidentHouse(ResidentBruno) != null;
            ListCondition[8].IsMet = Map.GetResidentHouse(ResidentStewart) != null;
            ListCondition[9].IsMet = CulturePoint >= ThirdCulturePoint;
            ListCondition[10].IsMet = IsFerdinandAtStand(Map);
            ListCondition[11].IsMet = StoryEvents.GetFlag(BridgeFlag) != 0;
            ListCondition[12].IsMet = Map.GetResidentHouse(ResidentParn) != null;
            ListCondition[13].IsMet = StoryEvents.GetFlag(ShipFlag) != 0;
            ListCondition[15].IsMet = GetResidentCount(Map) >= WantedResidentCount;
            ListCondition[16].IsMet = Map.GetPlacedCount(VillagePart.StarLamp) > 0;
            ListCondition[17].IsMet = Map.GetResidentHouse(ResidentBlinkhorn) != null;
            ListCondition[18].IsMet = CulturePoint >= FourthCulturePoint;
        }

        private static bool IsFerdinandAtStand(VillageMap Map)
        {
            VillagePlacedPart House = Map.GetResidentHouse(ResidentFerdinand);
            return House != null && House.Part.Number == VillagePart.ChineseStand;
        }
    }
}
