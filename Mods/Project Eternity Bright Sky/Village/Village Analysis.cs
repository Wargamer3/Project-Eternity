using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What a village has done for the future (CEditData::Analize, CEditMap::CultureAnalyze): its conditions, its requests and its culture points.
    /// </summary>
    public abstract class VillageAnalysis
    {
        private static readonly int[] ArrayTree = { 7, 0x13, 0x1D, 0x23, 0x28, 0x29, 0x2A };

        public readonly List<VillageCondition> ListCondition;
        public readonly List<VillageRequest> ListRequest;
        public int CulturePoint;

        /// <summary>
        /// The village of that number in geo1.cfg; ArrayConditionRequest has the request each condition stands for.
        /// </summary>
        protected VillageAnalysis(string Text, int VillageNumber, int[] ArrayConditionRequest)
        {
            ListCondition = new List<VillageCondition>();
            ListRequest = new List<VillageRequest>();
            CulturePoint = 0;
            bool IsVillage = false;
            VillageRequest ActiveRequest = null;
            foreach (GridMapStatement ActiveStatement in GridMapStatement.Split(Text))
            {
                if (ActiveStatement.Tag == "GEO_ANALYZE")
                {
                    IsVillage = ActiveStatement.GetInteger(0) == VillageNumber;
                }
                else if (IsVillage && ActiveStatement.Tag == "CONDITION")
                {
                    ListCondition.Add(new VillageCondition(ActiveStatement.GetText(1), ActiveStatement.GetInteger(2), ArrayConditionRequest[ListCondition.Count]));
                }
                else if (IsVillage && ActiveStatement.Tag == "ANALYZE")
                {
                    ActiveRequest = new VillageRequest(ActiveStatement.GetText(2), ActiveStatement.GetInteger(3));
                    ListRequest.Add(ActiveRequest);
                }
                else if (IsVillage && ActiveRequest != null)
                {
                    ActiveRequest.Read(ActiveStatement);
                }
            }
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

            UpdateConditions(Map, StoryEvents);
            foreach (VillageCondition ActiveCondition in ListCondition)
            {
                if (ActiveCondition.Request != VillageCondition.NoRequest)
                {
                    ActiveCondition.IsMet = AreConditionsMet(ActiveCondition.Request);
                }
            }
        }

        /// <summary>
        /// The conditions that stand for no request.
        /// </summary>
        protected abstract void UpdateConditions(VillageMap Map, StoryEventPlayer StoryEvents);

        /// <summary>
        /// CEditData::Analyze: a request's conditions, through the requests they stand for.
        /// </summary>
        protected bool AreConditionsMet(int Request)
        {
            foreach (int ConditionIndex in ListRequest[Request].ListCondition)
            {
                VillageCondition ActiveCondition = ListCondition[ConditionIndex];
                if (ActiveCondition.Request != VillageCondition.NoRequest)
                {
                    ActiveCondition.IsMet = AreConditionsMet(ActiveCondition.Request);
                }

                if (!ActiveCondition.IsMet)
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

        protected static int GetTreeCount(VillageMap Map)
        {
            int TreeCount = 0;
            foreach (int TreeNumber in ArrayTree)
            {
                TreeCount += Map.GetPlacedCount(TreeNumber);
            }

            return TreeCount;
        }

        protected static int GetResidentCount(VillageMap Map)
        {
            int ResidentCount = 0;
            foreach (VillagePlacedPart ActivePart in Map.ListPlacedPart)
            {
                if (ActivePart.Part.IsHouse && ActivePart.Resident != VillagePlacedPart.NoResident)
                {
                    ++ResidentCount;
                }
            }

            return ResidentCount;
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
