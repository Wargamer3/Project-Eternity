using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The townspeople and the houses of a village: who waits for one, who accepts which (CheckLiveChara), and the inside each makes of it.
    /// </summary>
    public class VillageResidents
    {
        /// <summary>
        /// The end of the name of the inside each of the residents gives their house, by its number.
        /// </summary>
        private static readonly string[] ArrayRoomEnd = { "ia", "ib", "ic", "id" };

        /// <summary>
        /// The doors that name the four insides of a house, and not the only one.
        /// </summary>
        private const int SharedNameLength = 4;

        private readonly VillagePlace Village;
        private readonly List<VillagePlace> ListVillage;
        private readonly DarkCloud2Townspeople Townspeople;

        private StoryEventPlayer StoryEvents;

        /// <summary>
        /// The townspeople who joined the party.
        /// </summary>
        private TownspeopleRecord Recruits;

        public VillageResidents(VillagePlace Village, List<VillagePlace> ListVillage, DarkCloud2Townspeople Townspeople)
        {
            this.Village = Village;
            this.ListVillage = ListVillage;
            this.Townspeople = Townspeople;
            StoryEvents = null;
            Recruits = null;
        }

        /// <summary>
        /// What the story lets the townspeople do.
        /// </summary>
        public void SetStory(StoryEventPlayer StoryEvents)
        {
            this.StoryEvents = StoryEvents;
            Recruits = StoryEvents.Recruits;
        }

        /// <summary>
        /// Whether the townsperson has a house in one of the villages.
        /// </summary>
        public static bool IsHoused(List<VillagePlace> ListVillage, int TownspersonNumber)
        {
            foreach (VillagePlace ActiveVillage in ListVillage)
            {
                if (ActiveVillage.Map != null && ActiveVillage.Map.GetResidentHouse(TownspersonNumber) != null)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Those who may move in (CRemovalMenu::MakeNPCList).
        /// </summary>
        public List<DarkCloud2Townsperson> GetWaiting()
        {
            List<DarkCloud2Townsperson> ListWaiting = new List<DarkCloud2Townsperson>();
            foreach (DarkCloud2Townsperson ActiveTownsperson in Townspeople.ListTownsperson)
            {
                bool HasJoined = Recruits != null && Recruits.HasJoined(ActiveTownsperson.Number);
                VillageResident Resident = GetResident(ActiveTownsperson.Number);
                if (HasJoined && Resident != null && StoryEvents.GetChapter() >= Resident.FirstChapter && !IsHoused(ListVillage, ActiveTownsperson.Number))
                {
                    ListWaiting.Add(ActiveTownsperson);
                }
            }

            return ListWaiting;
        }

        /// <summary>
        /// The name of the inside of a house (CEditEvent::Step), from the one its door gives.
        /// </summary>
        public string GetRoomName(string DoorTarget, int TownspersonNumber)
        {
            if (DoorTarget.Length >= SharedNameLength)
            {
                return DoorTarget;
            }

            VillageResident Resident = GetResident(TownspersonNumber);
            if (Resident == null)
            {
                return DoorTarget + ArrayRoomEnd[0];
            }

            return DoorTarget + ArrayRoomEnd[(int)Resident.HouseInside];
        }

        /// <summary>
        /// Null for someone who does not live in the villages.
        /// </summary>
        private VillageResident GetResident(int TownspersonNumber)
        {
            foreach (VillageResident ActiveResident in Village.ListResident)
            {
                if (ActiveResident.Number == TownspersonNumber)
                {
                    return ActiveResident;
                }
            }

            return null;
        }

        public bool IsAccepted(VillagePlacedPart House, int TownspersonNumber)
        {
            foreach (VillageWish ActiveWish in GetResident(TownspersonNumber).ListWish)
            {
                if (!IsGranted(House, ActiveWish))
                {
                    return false;
                }
            }

            return true;
        }

        private bool IsGranted(VillagePlacedPart House, VillageWish Wish)
        {
            VillageMap Map = Village.Map;
            int[] ArrayValue = Wish.ArrayValue;
            switch (Wish.Kind)
            {
                case VillageWish.Kinds.StoryFlag:
                    return StoryEvents.GetFlag(ArrayValue[0]) != 0;

                case VillageWish.Kinds.PartType:
                    return VillageAnalysis.CountType(Map.GetTerritoryParts(House), ArrayValue[1]) >= ArrayValue[0];

                case VillageWish.Kinds.Part:
                    return VillageRuleCheck.CountPart(Map.GetTerritoryParts(House), ArrayValue[1]) >= ArrayValue[0];

                case VillageWish.Kinds.Paint:
                    int PaintIndex = Math.Min(ArrayValue[1], House.Part.PaintCount - 1);
                    return PaintIndex >= 0 && House.ArrayPaint[PaintIndex] == ArrayValue[0];

                case VillageWish.Kinds.OtherVillage:
                    return Village.Number != ArrayValue[0];

                case VillageWish.Kinds.House:
                    return House.Part.Number == ArrayValue[0];

                case VillageWish.Kinds.OtherHouse:
                    return House.Part.Number != ArrayValue[0];

                case VillageWish.Kinds.CulturePoints:
                    return VillageAnalysis.GetCulturePoint(Map, House) >= ArrayValue[0];

                case VillageWish.Kinds.Height:
                    return (ArrayValue[1] != VillageWish.EveryVillage && ArrayValue[1] != Village.Number) || House.Position.Y >= ArrayValue[0];

                case VillageWish.Kinds.River:
                    return Map.River.GetCellCount(House.Position, ArrayValue[1]) >= ArrayValue[0];

                case VillageWish.Kinds.NoRiver:
                    return Map.River.GetCellCount(House.Position, ArrayValue[0]) == 0;

                default:
                    return true;
            }
        }
    }
}
