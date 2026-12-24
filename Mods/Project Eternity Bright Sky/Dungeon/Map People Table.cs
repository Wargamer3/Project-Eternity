using System.IO;
using System.Text;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The people of the maps (CVillagerMngr): who they are and where the story puts them (npc_place4.cfg), and the places themselves (place.cfg).
    /// </summary>
    public class MapPeopleTable
    {
        public const string PeopleFileName = "npc_place4.cfg";
        public const string PlaceFileName = "place.cfg";
        private const int ShiftJisCodePage = 932;

        /// <summary>
        /// GetLoadVillagerList: who takes the place of a townsperson the party has recruited is this far over them.
        /// </summary>
        private const int StandInNumber = 1000;

        /// <summary>
        /// PROGRESS's word for a point of the story and everything after it, and the points of the story that are only the demo's.
        /// </summary>
        private const string KeptWord = "以後";
        private const int DemoProgress = 100;

        private readonly Dictionary<int, MapPersonInfo> DicPersonByNumber;
        private readonly Dictionary<int, MapPersonPlace> DicPlaceByNumber;

        public MapPeopleTable(List<string> ListLoadError)
        {
            DicPersonByNumber = new Dictionary<int, MapPersonInfo>();
            DicPlaceByNumber = new Dictionary<int, MapPersonPlace>();
            ReadPlaces(ReadStatements(PlaceFileName, ListLoadError));
            ReadPeople(ReadStatements(PeopleFileName, ListLoadError));
        }

        private static List<GridMapStatement> ReadStatements(string FileName, List<string> ListLoadError)
        {
            string FilePath = BrightSky2Content.DataPath + FileName;
            if (!File.Exists(FilePath))
            {
                ListLoadError.Add("Missing " + FilePath);
                return new List<GridMapStatement>();
            }

            return GridMapStatement.Split(CodePagesEncodingProvider.Instance.GetEncoding(ShiftJisCodePage).GetString(File.ReadAllBytes(FilePath)));
        }

        private void ReadPlaces(List<GridMapStatement> ListStatement)
        {
            MapPersonPlace ActivePlace = new MapPersonPlace(TownRoom.NoMap);
            foreach (GridMapStatement ActiveStatement in ListStatement)
            {
                if (ActiveStatement.Tag == "NPC_PLACE")
                {
                    ActivePlace = new MapPersonPlace(ActiveStatement.GetInteger(1));
                    DicPlaceByNumber[ActiveStatement.GetInteger(0)] = ActivePlace;
                    continue;
                }

                ActivePlace.Read(ActiveStatement);
            }
        }

        private void ReadPeople(List<GridMapStatement> ListStatement)
        {
            MapPersonInfo ActivePerson = null;
            MapPersonProgress ActiveProgress = null;
            foreach (GridMapStatement ActiveStatement in ListStatement)
            {
                switch (ActiveStatement.Tag)
                {
                    case "NPC_INFO":
                        GetPerson(ActiveStatement.GetInteger(0)).ReadInfo(ActiveStatement);
                        break;

                    case "NPC":
                        ActivePerson = GetPerson(ActiveStatement.GetInteger(0));
                        break;

                    case "PROGRESS":
                        ActiveProgress = AddProgress(ActivePerson, ActiveStatement);
                        break;

                    case "PLACE":
                        ActiveProgress.GetPlaces(false).Add(ActiveStatement.GetInteger(0));
                        ActiveProgress.GetPlaces(true).Add(ActiveStatement.GetInteger(0));
                        break;

                    case "NOON_PLACE":
                        ActiveProgress.GetPlaces(false).Add(ActiveStatement.GetInteger(0));
                        break;

                    case "NIGHT_PLACE":
                        ActiveProgress.GetPlaces(true).Add(ActiveStatement.GetInteger(0));
                        break;
                }
            }
        }

        /// <summary>
        /// Another PROGRESS of the same point of the story gives the person one more place.
        /// </summary>
        private static MapPersonProgress AddProgress(MapPersonInfo ActivePerson, GridMapStatement ProgressStatement)
        {
            int Progress = ProgressStatement.GetInteger(0);
            List<MapPersonProgress> ListProgress = ActivePerson.ListProgress;
            if (ListProgress.Count > 0 && ListProgress[ListProgress.Count - 1].Progress == Progress)
            {
                return ListProgress[ListProgress.Count - 1];
            }

            MapPersonProgress NewProgress = new MapPersonProgress(Progress, ProgressStatement.GetText(2) == KeptWord);
            if (Progress < DemoProgress)
            {
                ListProgress.Add(NewProgress);
            }

            return NewProgress;
        }

        private MapPersonInfo GetPerson(int Number)
        {
            MapPersonInfo FoundPerson;
            if (!DicPersonByNumber.TryGetValue(Number, out FoundPerson))
            {
                FoundPerson = new MapPersonInfo(Number);
                DicPersonByNumber.Add(Number, FoundPerson);
            }

            return FoundPerson;
        }

        /// <summary>
        /// Who lives in a map at a point of the story, the districts of Palm Brinks being one map. The townspeople who joined the party are not in it,
        /// but some of them have someone in their place.
        /// </summary>
        public List<MapPerson> CreatePeople(int MapNumber, int Progress, bool IsNight, TownspeopleRecord Recruits)
        {
            List<MapPerson> ListPerson = new List<MapPerson>();
            foreach (KeyValuePair<int, MapPersonInfo> ActivePerson in DicPersonByNumber)
            {
                if (ActivePerson.Value.ListProgress.Count == 0)
                {
                    continue;
                }

                MapPersonInfo ShownPerson = ActivePerson.Value;
                if (Recruits.HasJoined(ActivePerson.Key) && !DicPersonByNumber.TryGetValue(ActivePerson.Key + StandInNumber, out ShownPerson))
                {
                    continue;
                }

                foreach (int PlaceNumber in ActivePerson.Value.GetPlaces(Progress, IsNight))
                {
                    MapPersonPlace ActivePlace = DicPlaceByNumber[PlaceNumber];
                    if (ActivePlace.MapNumber == MapNumber || (MapNumber == TownRoom.TownMap && PalmBrinksRoom.IsDistrict(ActivePlace.MapNumber)))
                    {
                        ListPerson.Add(new MapPerson(ShownPerson.Number, ShownPerson.PackName, ShownPerson.ShownNodes, ShownPerson.HiddenNodes, ActivePlace));
                    }
                }
            }

            return ListPerson;
        }

        /// <summary>
        /// _GET_MES_ETC's villager: the place and the person of what someone says, both 0 for someone the table does not have.
        /// </summary>
        public MapPersonInfo GetInfo(int Number)
        {
            return GetPerson(Number);
        }
    }
}
