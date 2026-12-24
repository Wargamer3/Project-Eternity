using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What a village has done for the future (CEditData::Analize, CEditMap::CultureAnalyze): its conditions, its requests and its culture points.
    /// </summary>
    public class VillageAnalysis
    {
        /// <summary>
        /// The request of Sindain that brings Elder Jurak back.
        /// </summary>
        public const int JurakRequest = 3;

        /// <summary>
        /// The flag of the story: Mount Gundor's fire is out, and nothing burns in Heim Rada anymore.
        /// </summary>
        public const int FireOutFlag = 520;

        public readonly List<VillageCondition> ListCondition;
        public readonly List<VillageRequest> ListRequest;
        public int CulturePoint;

        public VillageAnalysis(VillageFuture Future)
        {
            ListCondition = Future.ListCondition;
            ListRequest = Future.ListRequest;
            CulturePoint = 0;
        }

        /// <summary>
        /// What the village made true, for the future it is seen from without its map.
        /// </summary>
        public void Save(BinaryWriter BW)
        {
            BW.Write(CulturePoint);
            foreach (VillageCondition ActiveCondition in ListCondition)
            {
                BW.Write(ActiveCondition.IsMet);
            }
        }

        public void Load(BinaryReader BR)
        {
            CulturePoint = BR.ReadInt32();
            foreach (VillageCondition ActiveCondition in ListCondition)
            {
                ActiveCondition.IsMet = BR.ReadBoolean();
            }
        }

        /// <summary>
        /// EditDataSave: the village changed.
        /// </summary>
        public void Update(VillageMap Map, StoryEventPlayer StoryEvents)
        {
            CulturePoint = 0;
            foreach (VillagePlacedPart ActivePart in Map.ListPlacedPart)
            {
                CulturePoint += GetCulturePoint(Map, ActivePart);
            }

            VillageRuleCheck Check = new VillageRuleCheck(Map, StoryEvents, CulturePoint, ListCondition);
            foreach (VillageCondition ActiveCondition in ListCondition)
            {
                ActiveCondition.IsMet = Check.IsKept(ActiveCondition.Rule);
            }

            // CEditData::Analyze: what a request brings back can make another one's condition true.
            bool IsChanged = true;
            while (IsChanged)
            {
                IsChanged = false;
                foreach (VillageCondition ActiveCondition in ListCondition)
                {
                    if (ActiveCondition.Rule.Kind == VillageRule.Kinds.Requests && !ActiveCondition.IsMet && AreRequestsMet(ActiveCondition.Rule))
                    {
                        ActiveCondition.IsMet = true;
                        IsChanged = true;
                    }
                }
            }
        }

        private bool AreRequestsMet(VillageRule Rule)
        {
            foreach (int RequestNumber in Rule.ArrayValue)
            {
                if (RequestNumber != VillageRule.None && !IsRequestMet(RequestNumber))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// GetAnalyzeFlag: what the request brings back is there.
        /// </summary>
        public bool IsRequestMet(int Request)
        {
            foreach (int ConditionIndex in ListRequest[Request].ListCondition)
            {
                if (!ListCondition[ConditionIndex].IsMet)
                {
                    return false;
                }
            }

            return true;
        }

        public int GetPercent()
        {
            int Percent = 0;
            for (int R = 0; R < ListRequest.Count; ++R)
            {
                if (IsRequestMet(R))
                {
                    Percent += ListRequest[R].Percent;
                }
            }

            return Percent;
        }

        /// <summary>
        /// CultureAnalyzeParts: a house has its own points, those of the garden parts around it and those of what is on it.
        /// </summary>
        public static int GetCulturePoint(VillageMap Map, VillagePlacedPart PlacedPart)
        {
            if (PlacedPart.Part.CultureKind == VillagePart.CultureKinds.Alone)
            {
                return PlacedPart.Part.CulturePoint;
            }

            if (PlacedPart.Part.CultureKind != VillagePart.CultureKinds.House)
            {
                return 0;
            }

            int HousePoint = PlacedPart.Part.CulturePoint;
            foreach (VillagePlacedPart ActivePart in Map.GetTerritoryParts(PlacedPart))
            {
                if (ActivePart.Part.CultureKind == VillagePart.CultureKinds.Garden)
                {
                    HousePoint += ActivePart.Part.CulturePoint;
                }
            }

            foreach (VillagePlacedPart ActivePart in Map.GetChildParts(PlacedPart))
            {
                if (ActivePart.Part.CultureKind == VillagePart.CultureKinds.OnHouse || ActivePart.Part.CultureKind == VillagePart.CultureKinds.OnRoof)
                {
                    HousePoint += ActivePart.Part.CulturePoint;
                }
            }

            return HousePoint;
        }

        public static int CountType(List<VillagePlacedPart> ListPlacedPart, int PartType)
        {
            int PartCount = 0;
            foreach (VillagePlacedPart ActivePart in ListPlacedPart)
            {
                if (ActivePart.Part.Type == PartType)
                {
                    ++PartCount;
                }
            }

            return PartCount;
        }
    }
}
