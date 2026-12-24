using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The townspeople and the houses of a village: who waits for one, who accepts which (CheckLiveChara), and the inside each makes of it.
    /// </summary>
    public class VillageResidents
    {
        private const int Borneo = 2;
        private const int Gordon = 3;
        private const int Parn = 5;
        private const int DoctorDell = 6;
        private const int Claire = 8;
        private const int Pau = 9;
        private const int Stewart = 10;
        private const int Polly = 12;
        private const int Erik = 13;
        private const int Blinkhorn = 14;
        private const int Milane = 15;
        private const int Gerald = 16;
        private const int MayorNeed = 17;
        private const int Bruno = 18;
        private const int Rufio = 19;
        private const int Fabio = 20;
        private const int Mina = 23;
        private const int Corinne = 24;

        /// <summary>
        /// What they want around their house.
        /// </summary>
        private const float WaterDistance = 300f;
        private const int FabioRiverCount = 3;
        private const int BlinkhornFenceCount = 7;
        private const int GeraldCulturePoint = 20;
        private const float RufioHeight = 84f;
        private const float RufioVeniccioHeight = 134f;

        /// <summary>
        /// How each arranges their house, by their number (NPC_INFO of npc_place4.cfg), and the end of the name of the inside it gives.
        /// </summary>
        private static readonly int[] ArrayHouseType = { 0, 0, 0, 0, 2, 2, 0, 2, 3, 2, 0, 3, 1, 2, 0, 3, 0, 0, 0, 2, 2, 3, 1, 1, 3, 1, 3 };
        private static readonly string[] ArrayRoomEnd = { "ia", "ib", "ic", "id" };

        /// <summary>
        /// The doors that name the four insides of a house, and not the only one.
        /// </summary>
        private const int SharedNameLength = 4;

        private const int DoctorFreeFlag = 306;

        private readonly VillagePlace Village;
        private readonly List<VillagePlace> ListVillage;
        private readonly DarkCloud2Townspeople Townspeople;

        /// <summary>
        /// The chapter from which Borneo and Erik leave the train to others (CRemovalMenu::MakeNPCList).
        /// </summary>
        private const int TrainCrewChapter = 5;

        /// <summary>
        /// The story lets Doctor Dell leave Palm Brinks.
        /// </summary>
        private bool IsDoctorFree;
        private bool IsTrainCrewFree;

        /// <summary>
        /// The townspeople who joined the party.
        /// </summary>
        private TownspeopleRecord Recruits;

        public VillageResidents(VillagePlace Village, List<VillagePlace> ListVillage, DarkCloud2Townspeople Townspeople)
        {
            this.Village = Village;
            this.ListVillage = ListVillage;
            this.Townspeople = Townspeople;
            IsDoctorFree = false;
            IsTrainCrewFree = false;
            Recruits = null;
        }

        /// <summary>
        /// What the story lets the townspeople do.
        /// </summary>
        public void SetStory(StoryEventPlayer StoryEvents)
        {
            IsDoctorFree = StoryEvents.GetFlag(DoctorFreeFlag) != 0;
            IsTrainCrewFree = StoryEvents.GetChapter() >= TrainCrewChapter;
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
        /// Those who may move in.
        /// </summary>
        public List<DarkCloud2Townsperson> GetWaiting()
        {
            List<DarkCloud2Townsperson> ListWaiting = new List<DarkCloud2Townsperson>();
            foreach (DarkCloud2Townsperson ActiveTownsperson in Townspeople.ListTownsperson)
            {
                bool HasJoined = Recruits != null && Recruits.HasJoined(ActiveTownsperson.Number);
                bool IsOnTrain = !IsTrainCrewFree && (ActiveTownsperson.Number == Borneo || ActiveTownsperson.Number == Erik);
                if (HasJoined && !IsOnTrain && ActiveTownsperson.Number < ArrayHouseType.Length && !IsHoused(ListVillage, ActiveTownsperson.Number))
                {
                    ListWaiting.Add(ActiveTownsperson);
                }
            }

            return ListWaiting;
        }

        /// <summary>
        /// The name of the inside of a house (CEditEvent::Step), from the one its door gives.
        /// </summary>
        public static string GetRoomName(string DoorTarget, int Resident)
        {
            if (DoorTarget.Length >= SharedNameLength)
            {
                return DoorTarget;
            }

            return DoorTarget + ArrayRoomEnd[ArrayHouseType[Resident]];
        }

        public bool IsAccepted(VillagePlacedPart House, int Resident)
        {
            VillageMap Map = Village.Map;
            List<VillagePlacedPart> ListAround = Map.GetTerritoryParts(House);
            switch (Resident)
            {
                case Gordon:
                    return VillageAnalysis.CountType(ListAround, VillagePart.TypeTree) >= 1;

                case Parn:
                    return House.ArrayPaint[1] == VillagePaint.Purple || (House.Part.PaintCount == 1 && House.ArrayPaint[0] == VillagePaint.Purple);

                case DoctorDell:
                    return IsDoctorFree;

                case Claire:
                    return VillageAnalysis.CountType(ListAround, VillagePart.TypeTorch) >= 1;

                case Pau:
                    return HasPart(ListAround, VillagePart.FruitTree);

                case Stewart:
                    return Village.Number != VillagePlace.VeniccioNumber && Map.River.GetCellCount(House.Position, WaterDistance) == 0;

                case Polly:
                    return HasPart(ListAround, VillagePart.Cart);

                case Blinkhorn:
                    return VillageAnalysis.CountType(ListAround, VillagePart.TypeFence) >= BlinkhornFenceCount
                        && VillageAnalysis.CountType(ListAround, VillagePart.TypeGate) >= 1;

                case Milane:
                    return House.Part.Number != VillagePart.StrawHouse;

                case Gerald:
                    return VillageAnalysis.GetCulturePoint(Map, House) >= GeraldCulturePoint;

                case MayorNeed:
                    return HasPart(ListAround, VillagePart.Mailbox);

                case Bruno:
                    return House.Part.Number == VillagePart.Church;

                case Rufio:
                    if (Village.Number == VillagePlace.VeniccioNumber)
                    {
                        return House.Position.Y >= RufioVeniccioHeight;
                    }

                    return House.Position.Y >= RufioHeight;

                case Fabio:
                    return Map.River.GetCellCount(House.Position, WaterDistance) >= FabioRiverCount;

                case Mina:
                    return Village.Number != VillagePlace.SindainNumber;

                case Corinne:
                    return House.Part.Number == VillagePart.BrickHouse && House.ArrayPaint[0] == VillagePaint.Pink && HasPart(ListAround, VillagePart.Mailbox);

                default:
                    return true;
            }
        }

        private static bool HasPart(List<VillagePlacedPart> ListPlacedPart, int PartNumber)
        {
            foreach (VillagePlacedPart ActivePart in ListPlacedPart)
            {
                if (ActivePart.Part.Number == PartNumber)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
