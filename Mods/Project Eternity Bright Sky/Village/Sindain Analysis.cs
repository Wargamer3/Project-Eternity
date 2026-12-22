using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What the village of Sindain has done for the future (AnalyzeSharlot).
    /// </summary>
    public class SindainAnalysis
        : VillageAnalysis
    {
        /// <summary>
        /// The request that brings Elder Jurak back.
        /// </summary>
        public const int JurakRequest = 3;

        /// <summary>
        /// The townspeople the conditions name.
        /// </summary>
        public const int ResidentGordon = 3;
        public const int ResidentAdel = 11;
        public const int ResidentPolly = 12;
        public const int ResidentMilane = 15;

        private const int WantedRiverCount = 15;
        private const int WantedTreeCount = 10;
        private const int WantedFenceCount = 15;
        private const int FirstCulturePoint = 30;
        private const int SecondCulturePoint = 40;
        private const int ThirdCulturePoint = 50;

        /// <summary>
        /// How far the Eye Trees may be from each other, the Nose Tree from the line between them, and the river from each of the three.
        /// </summary>
        private const float EyeTreeDistance = 800f;
        private const float NoseTreeDistance = 100f;
        private const float TreeRiverDistance = 350f;
        private const int EyeTreeRiverCount = 6;
        private const int NoseTreeRiverCount = 4;

        /// <summary>
        /// The request each condition stands for.
        /// </summary>
        private static readonly int[] ArrayConditionRequest = { -1, -1, -1, 2, 0, -1, 3, -1, -1, -1, -1, -1, 7, -1, -1, -1, -1, -1 };

        public SindainAnalysis(string Text)
            : base(Text, VillagePlace.SindainNumber, ArrayConditionRequest)
        {
        }

        protected override void UpdateConditions(VillageMap Map, StoryEventPlayer StoryEvents)
        {
            ListCondition[0].IsMet = Map.River.GetCellCount() >= WantedRiverCount;
            ListCondition[1].IsMet = IsNoseBetweenEyes(Map);
            ListCondition[2].IsMet = GetTreeRiverCount(Map) >= WantedRiverCount;
            ListCondition[5].IsMet = Map.GetResidentHouse(ResidentGordon) != null;
            ListCondition[7].IsMet = CulturePoint >= FirstCulturePoint;
            ListCondition[8].IsMet = Map.GetResidentHouse(ResidentAdel) != null;
            ListCondition[9].IsMet = Map.GetResidentHouse(ResidentPolly) != null;
            ListCondition[10].IsMet = Map.GetResidentHouse(ResidentMilane) != null;
            ListCondition[11].IsMet = GetTreeCount(Map) >= WantedTreeCount;
            ListCondition[13].IsMet = HasStrawHouseResident(Map);
            ListCondition[14].IsMet = IsFirbitsHouseOnHill(Map);
            ListCondition[15].IsMet = GetFirbitsFenceCount(Map) >= WantedFenceCount;
            ListCondition[16].IsMet = CulturePoint >= SecondCulturePoint;
            ListCondition[17].IsMet = CulturePoint >= ThirdCulturePoint;
        }

        private static bool IsNoseBetweenEyes(VillageMap Map)
        {
            List<VillagePlacedPart> ListFirstEye = Map.GetPlacedParts(VillagePart.FirstEyeTree);
            List<VillagePlacedPart> ListSecondEye = Map.GetPlacedParts(VillagePart.SecondEyeTree);
            List<VillagePlacedPart> ListNose = Map.GetPlacedParts(VillagePart.NoseTree);
            if (ListFirstEye.Count == 0 || ListSecondEye.Count == 0 || ListNose.Count == 0)
            {
                return false;
            }

            Vector2 FirstEye = GetFlat(ListFirstEye[0].Position);
            Vector2 ToSecondEye = GetFlat(ListSecondEye[0].Position) - FirstEye;
            Vector2 ToNose = GetFlat(ListNose[0].Position) - FirstEye;
            float Length = ToSecondEye.Length();
            if (Length > EyeTreeDistance)
            {
                return false;
            }

            ToSecondEye /= Length;
            float Along = Vector2.Dot(ToSecondEye, ToNose);
            return Along >= 0f && Along < Length && (ToNose - ToSecondEye * Along).Length() <= NoseTreeDistance;
        }

        private static Vector2 GetFlat(Vector3 Position)
        {
            return new Vector2(Position.X, Position.Z);
        }

        private static int GetTreeRiverCount(VillageMap Map)
        {
            return GetTreeRiverCount(Map, VillagePart.FirstEyeTree, EyeTreeRiverCount) + GetTreeRiverCount(Map, VillagePart.SecondEyeTree, EyeTreeRiverCount)
                + GetTreeRiverCount(Map, VillagePart.NoseTree, NoseTreeRiverCount);
        }

        private static int GetTreeRiverCount(VillageMap Map, int TreeNumber, int MaximumCount)
        {
            List<VillagePlacedPart> ListTree = Map.GetPlacedParts(TreeNumber);
            if (ListTree.Count == 0)
            {
                return 0;
            }

            return Math.Min(MaximumCount, Map.River.GetCellCount(ListTree[0].Position, TreeRiverDistance));
        }

        private static bool HasStrawHouseResident(VillageMap Map)
        {
            foreach (VillagePlacedPart ActiveHouse in Map.GetPlacedParts(VillagePart.StrawHouse))
            {
                if (ActiveHouse.Resident != VillagePlacedPart.NoResident)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsFirbitsHouseOnHill(VillageMap Map)
        {
            List<VillagePlacedPart> ListHill = Map.GetPlacedParts(VillagePart.Hill);
            if (ListHill.Count == 0)
            {
                return false;
            }

            foreach (VillagePlacedPart ActivePart in Map.GetChildParts(ListHill[0]))
            {
                if (ActivePart.Part.Number == VillagePart.FirbitsHouse)
                {
                    return true;
                }
            }

            return false;
        }

        private static int GetFirbitsFenceCount(VillageMap Map)
        {
            List<VillagePlacedPart> ListHouse = Map.GetPlacedParts(VillagePart.FirbitsHouse);
            if (ListHouse.Count == 0)
            {
                return 0;
            }

            return CountType(Map.GetTerritoryParts(ListHouse[0]), VillagePart.TypeFence);
        }
    }
}
