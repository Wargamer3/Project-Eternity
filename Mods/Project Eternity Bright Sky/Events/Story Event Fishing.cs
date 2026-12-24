using System;
using System.Globalization;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What the scripts of the fishing contest and of the fish races ask for (_SET_FISHINGTOURNAMENT_ETC, _SET_GYORACE_ETC and their answers): the fish
    /// weighed, the prizes, the fish that races and the results.
    /// </summary>
    public class StoryEventFishing
    {
        /// <summary>
        /// _GOTO_MENU's fish that races and fish that is weighed.
        /// </summary>
        private const int MenuRaceFish = 15;
        private const int MenuWeigh = 22;

        /// <summary>
        /// The menu of the title's Free Race, and its answer when a race starts.
        /// </summary>
        private const int MenuFreeRace = 23;
        private const int FreeRaceStarted = 1000;

        private const int SubGameRace = 2;
        private const int MenuEndTour = 1;
        private const int MenuSquareEvent = 1;
        private const int SaveTour = 6;
        private const int MessageFishCount = 2;

        /// <summary>
        /// The program of the race's room once every fish is back.
        /// </summary>
        private const int RaceEndEvent = 350;
        private const int FreeRaceEndEvent = 352;

        private const int ContestSetRank = 0;
        private const int ContestReset = 1;
        private const int ContestShowPrizes = 2;
        private const int ContestAddWin = 3;
        private const int ContestList = 0;
        private const int ContestPrize = 1;
        private const int ContestEntriesLeft = 2;
        private const int ContestWeight = 3;
        private const int ContestGetRank = 4;
        private const int LastRank = 100;

        private const int RaceTactics = 0;
        private const int RaceRanking = 1;
        private const int RaceClass = 2;
        private const int RaceHeat = 3;
        private const int RaceSetCount = 4;
        private const int RaceName = 5;
        private const int RaceTime = 6;
        private const int RaceShowPrizes = 7;
        private const int RacePrize = 4;
        private const int RaceGetCount = 5;

        /// <summary>
        /// A race's time is written in minutes, seconds and hundredths, in full-width digits.
        /// </summary>
        private const float LongestTime = 360000f;
        private const float MinuteTime = 3600f;
        private const float SecondTime = 60f;
        private const string TimeMark = "：";

        /// <summary>
        /// The columns of the contest's list: the name's in half-width letters.
        /// </summary>
        private const int NameColumn = 22;
        private const int WideSpaceColumns = 2;
        private const char WideSpace = '　';
        private static readonly string[] ArrayPlaceMark = { "　１、", "　２、", "　３、", "　４、", "　５、", "　６、", "　７、", "　８、", "　９、", "１０、" };

        private const int MenuResultCount = 5;

        private readonly IStoryEventStage Stage;
        private readonly StoryEventPlayer StoryEvents;
        private readonly DarkCloud2FishPrizes Prizes;

        /// <summary>
        /// The answers of the last menu (_GET_MENU_PARAM), while it was one of these.
        /// </summary>
        private readonly int[] ArrayMenuResult;
        private bool HasMenuResult;

        public readonly DarkCloud2RaceEntry RaceEntry;

        public StoryEventFishing(IStoryEventStage Stage, StoryEventPlayer StoryEvents, DarkCloud2FishPrizes Prizes)
        {
            this.Stage = Stage;
            this.StoryEvents = StoryEvents;
            this.Prizes = Prizes;
            ArrayMenuResult = new int[MenuResultCount];
            HasMenuResult = false;
            RaceEntry = new DarkCloud2RaceEntry();
        }

        /// <summary>
        /// The program that follows a race.
        /// </summary>
        public int GetRaceEndEvent()
        {
            if (RaceEntry.Roster != null)
            {
                return FreeRaceEndEvent;
            }

            return RaceEndEvent;
        }

        public void EndFreeRaceMenu(bool IsStarted)
        {
            int Answer = 0;
            if (IsStarted)
            {
                Answer = FreeRaceStarted;
            }

            SetMenuResults(Answer, 0, 0, 0, 0);
        }

        public void SetMenuResults(int First, int Second, int Third, int Fourth, int Fifth)
        {
            ArrayMenuResult[0] = First;
            ArrayMenuResult[1] = Second;
            ArrayMenuResult[2] = Third;
            ArrayMenuResult[3] = Fourth;
            ArrayMenuResult[4] = Fifth;
        }

        public bool Call(MonsterScriptMachine Machine, int Function, int A, int ArgumentCount)
        {
            switch (Function)
            {
                case 671: // _SET_FISHINGTOURNAMENT_ETC(kind[, value])
                    SetContest(Machine, A);
                    return true;

                case 584: // _GET_FISHINGTOURNAMENT_ETC(kind, ...)
                    GetContest(Machine, A);
                    return true;

                case 558: // _SET_GYORACE_ETC(kind, ...)
                    SetRace(Machine, A);
                    return true;

                case 559: // _GET_GYORACE_ETC(kind, ...)
                    GetRace(Machine, A);
                    return true;

                case 588: // _GET_OMAKE_FLAG(&on): the races of the title screen
                    int ExtrasFlag = 0;
                    if (RaceEntry.Roster != null)
                    {
                        ExtrasFlag = 1;
                    }

                    Machine.SetInteger(A, ExtrasFlag);
                    return true;

                case 509: // _GOTO_MENU(menu, ...)
                    return OpenMenu(Machine.GetInteger(A));

                case 64: // _GET_MENU_PARAM(&result...)
                    if (!HasMenuResult)
                    {
                        return false;
                    }

                    for (int R = 0; R < Math.Min(ArgumentCount, MenuResultCount); ++R)
                    {
                        Machine.SetInteger(A + R, ArrayMenuResult[R]);
                    }

                    return true;

                case 557: // _GOTO_SUBGAME(game)
                    if (Machine.GetInteger(A) != SubGameRace)
                    {
                        return false;
                    }

                    Stage.StartFishRace();
                    return true;

                case 563: // _SET_MENU_ETC(1): the party leaves the tour
                    if (ArgumentCount < 1 || Machine.GetInteger(A) != MenuEndTour)
                    {
                        return false;
                    }

                    Stage.EndTour();
                    return true;

                case 1274: // _FORCE_BOOT_TOUR
                    Stage.GetPartyFishing().Tour.Start(Stage.GetDay(), DarkCloud2Tour.Tours.Contest);
                    return true;

                case 564: // _GET_MENU_ETC(1, &tour)
                    if (Machine.GetInteger(A) != MenuSquareEvent)
                    {
                        return false;
                    }

                    Machine.SetInteger(A + 1, (int)Stage.GetPartyFishing().Tour.GetRunningTour());
                    return true;

                case 561: // _GET_SAVEDATA_ETC(6, &tour)
                    if (Machine.GetInteger(A) != SaveTour)
                    {
                        return false;
                    }

                    Machine.SetInteger(A + 1, (int)Stage.GetPartyFishing().Tour.GetTour());
                    return true;

                case 227: // _GET_MES_ETC(message, 2, &number)
                    if (Machine.GetInteger(A + 1) != MessageFishCount)
                    {
                        return false;
                    }

                    Machine.SetInteger(A + 2, Stage.GetPartyFishing().GetFishCount(DarkCloud2PartyFishing.TankFirst));
                    return true;

                default:
                    return false;
            }
        }

        private bool OpenMenu(int Menu)
        {
            HasMenuResult = Menu == MenuWeigh || Menu == MenuRaceFish || Menu == MenuFreeRace;
            if (Menu == MenuWeigh)
            {
                Stage.OpenEventWeighChoice();
            }
            else if (Menu == MenuRaceFish)
            {
                Stage.OpenEventRaceFishChoice();
            }
            else if (Menu == MenuFreeRace)
            {
                Stage.OpenEventFreeRaceMenu();
            }

            return HasMenuResult;
        }

        private void SetContest(MonsterScriptMachine Machine, int A)
        {
            DarkCloud2PartyFishing Fishing = Stage.GetPartyFishing();
            switch (Machine.GetInteger(A))
            {
                case ContestSetRank:
                    Fishing.ContestRank = Math.Max(0, Math.Min(LastRank, Machine.GetInteger(A + 1)));
                    break;

                case ContestReset:
                    Fishing.ListContestEntry.Clear();
                    break;

                case ContestShowPrizes:
                    Prizes.ShowContestPrizes(StoryEvents);
                    break;

                case ContestAddWin:
                    DarkCloud2FishPrizes.AddContestWin(StoryEvents);
                    break;
            }
        }

        private void GetContest(MonsterScriptMachine Machine, int A)
        {
            DarkCloud2PartyFishing Fishing = Stage.GetPartyFishing();
            switch (Machine.GetInteger(A))
            {
                case ContestList:
                    if (Fishing.ListContestEntry.Count > 0)
                    {
                        StoryEvents.GetMessage(Machine.GetInteger(A + 1)).SetText(GetContestList(Fishing));
                    }

                    break;

                case ContestPrize:
                    WritePrize(Machine, A + 2, 0, Machine.GetInteger(A + 1));
                    break;

                case ContestEntriesLeft:
                    Machine.SetInteger(A + 1, DarkCloud2PartyFishing.ContestEntryLimit - Fishing.ListContestEntry.Count);
                    break;

                case ContestWeight:
                    Machine.SetInteger(A + 1, Fishing.GetContestWeight());
                    break;

                case ContestGetRank:
                    Machine.SetInteger(A + 1, Fishing.ContestRank);
                    break;
            }
        }

        /// <summary>
        /// The item and the count of a place from 1 (GetFishPrize), written from the argument Result on.
        /// </summary>
        private void WritePrize(MonsterScriptMachine Machine, int Result, int PrizeClass, int Place)
        {
            int PrizeCount;
            Machine.SetInteger(Result, Prizes.GetPrizeItem(PrizeClass, Place - 1, out PrizeCount));
            Machine.SetInteger(Result + 1, PrizeCount);
        }

        private string GetContestList(DarkCloud2PartyFishing Fishing)
        {
            string Text = string.Empty;
            for (int E = 0; E < Fishing.ListContestEntry.Count; ++E)
            {
                DarkCloud2ContestEntry ActiveEntry = Fishing.ListContestEntry[E];
                string Name = Stage.GetItemName(ActiveEntry.ItemNumber);
                string Size = (ActiveEntry.Size / 10f).ToString("0.0", CultureInfo.InvariantCulture).PadLeft(4);
                Text += ArrayPlaceMark[E] + Name + new string(WideSpace, Math.Max(0, (NameColumn - Name.Length) / WideSpaceColumns)) + Size + "cm" + WideSpace
                    + ActiveEntry.Weight.ToString().PadLeft(5) + "g";
                if (E < DarkCloud2PartyFishing.ContestEntryLimit - 1)
                {
                    Text += "\n";
                }
            }

            return Text;
        }

        private void SetRace(MonsterScriptMachine Machine, int A)
        {
            switch (Machine.GetInteger(A))
            {
                case RaceTactics:
                    RaceEntry.Tactics = Machine.GetInteger(A + 1);
                    break;

                case RaceRanking:
                    RaceEntry.SetRanking(Machine.GetInteger(A + 1), StoryEvents);
                    break;

                case RaceClass:
                    RaceEntry.RaceClass = Machine.GetInteger(A + 1);
                    break;

                case RaceHeat:
                    RaceEntry.Heat = Machine.GetInteger(A + 1);
                    break;

                case RaceSetCount:
                    Stage.GetPartyFishing().Tour.AddRace();
                    break;

                case RaceName:
                    WriteResult(Machine, A, false);
                    break;

                case RaceTime:
                    WriteResult(Machine, A, true);
                    break;

                case RaceShowPrizes:
                    Prizes.ShowRacePrizes(StoryEvents);
                    break;
            }
        }

        /// <summary>
        /// The name or the time of a fish of the last race, for the text of a message: the message, the words' slot and the fish's place come after the kind.
        /// </summary>
        private void WriteResult(MonsterScriptMachine Machine, int A, bool IsTime)
        {
            int ResultIndex = Machine.GetInteger(A + 3);
            string Words = string.Empty;
            if (ResultIndex >= 0 && ResultIndex < RaceEntry.ListResult.Count)
            {
                Words = RaceEntry.ListResult[ResultIndex].Name;
                if (IsTime)
                {
                    Words = GetTimeText(RaceEntry.ListResult[ResultIndex].Time);
                }
            }

            StoryEvents.GetMessage(Machine.GetInteger(A + 1)).SetWord(Machine.GetInteger(A + 2), Words);
        }

        private static string GetTimeText(float Time)
        {
            float TimeLeft = Math.Max(0f, Math.Min(LongestTime, Time));
            int Minutes = (int)(TimeLeft / MinuteTime);
            TimeLeft -= Minutes * MinuteTime;
            int Seconds = (int)(TimeLeft / SecondTime);
            int Hundredths = (int)(100f * (TimeLeft - Seconds * SecondTime) / SecondTime);
            return GetTwoDigits(Minutes) + TimeMark + GetTwoDigits(Seconds) + TimeMark + GetTwoDigits(Hundredths);
        }

        private static string GetTwoDigits(int Number)
        {
            return StoryEventMessage.GetWideNumber(Number / 10) + StoryEventMessage.GetWideNumber(Number % 10);
        }

        private void GetRace(MonsterScriptMachine Machine, int A)
        {
            switch (Machine.GetInteger(A))
            {
                case RaceTactics:
                    Machine.SetInteger(A + 1, RaceEntry.Tactics);
                    break;

                case RaceRanking:
                    Machine.SetInteger(A + 1, RaceEntry.Ranking);
                    break;

                case RaceClass:
                    Machine.SetInteger(A + 1, RaceEntry.RaceClass);
                    break;

                case RaceHeat:
                    Machine.SetInteger(A + 1, RaceEntry.Heat);
                    break;

                case RacePrize:
                    WritePrize(Machine, A + 3, Machine.GetInteger(A + 1), Machine.GetInteger(A + 2));
                    break;

                case RaceGetCount:
                    Machine.SetInteger(A + 1, Stage.GetPartyFishing().Tour.RaceCount);
                    break;
            }
        }
    }
}
