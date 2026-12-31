using System;
using System.IO;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The quests the villagers give (VillagerQuestGiver): what they ask for, what they say, and what counts for them. A monster quest is worth a Powerup
    /// Powder, a fish quest fishing points.
    /// </summary>
    public class VillagerQuests
    {
        /// <summary>
        /// The row the talk menu of these villagers has besides the game's.
        /// </summary>
        public const string MenuRow = "  Do you have any work for me?";
        public const string MonsterReward = "Powerup Powder";

        private const int LineLength = 36;
        private const int LinesPerPage = 3;
        private const int FewestMonsters = 8;
        private const int MostMonsters = 18;
        private const int FewestFish = 2;
        private const int MostFish = 3;
        private const int SizeRange = 5;
        private const float CentimetresPerUnit = 10f;

        /// <summary>
        /// The part of a kind's sizes where most of its fish are.
        /// </summary>
        private const float CommonSizeShare = 0.5f;
        private const int PointsRange = 31;
        private const int SizeQuestPoints = 80;

        /// <summary>
        /// By the fish's kind (FishKind.ArrayKind); the empty ones are in no water of the quests.
        /// </summary>
        private static readonly string[] ArrayFishName =
        {
            "Bobos", "Gobblers", "Nonkies", "Kajis", "Baku Bakus", "Mardan Garayans", "Gummies", "Nilers", "", "Umadakaras", "Tartons", "Piccolys", "Bons",
            "Hamahamas", "Negies", "Dens", "Heelas", "Baron Garayans",
        };

        private static readonly string[] ArrayDungeonName = { "Divine Beast Cave", "Wise Owl Forest", "Shipwreck", "Sun & Moon Temple", "Moon Sea", "Gallery of Time",
            "Demon Shaft" };

        private readonly List<VillagerQuestGiver> ListGiver;
        private readonly Dictionary<int, int> DicGameIntFlag;
        private readonly Dictionary<int, List<string>> DicMonsterNamesByDungeon;
        private readonly Random QuestRandom;

        /// <summary>
        /// What the last talk gives: a Powerup Powder, or fishing points.
        /// </summary>
        public bool IsPowderGiven;
        public int GivenPoints;

        public VillagerQuests(Dictionary<int, int> DicGameIntFlag)
        {
            this.DicGameIntFlag = DicGameIntFlag;
            DicMonsterNamesByDungeon = new Dictionary<int, List<string>>();
            QuestRandom = new Random();
            IsPowderGiven = false;
            GivenPoints = 0;
            ListGiver = new List<VillagerQuestGiver>();
            ListGiver.Add(new VillagerQuestGiver(0, "p01", "Macho, Norune", "Prove me your true strength! I can assign you some monster slaying quests. Talk to me again to get your first one!"));
            ListGiver.Add(new VillagerQuestGiver(1, "p25", "Gob, Matataki", "I might be a cook, but I'm also a hunter, and I respect those who can fight. I can assign you some monster slaying quests."));
            ListGiver.Add(new VillagerQuestGiver(2, "p43", "Jake, Queens",
                "A message from King: to gain more reputation for the elections, we need to show that we can be strong. How about you kill some evil monsters and let us take the credit?"));
            ListGiver.Add(new VillagerQuestGiver(3, "p48", "Chief Bonka, Muska Racka", "To survive against the fearful enemies in your travels, you can always use some training. I can assign you some monster slaying quests."));
            ListGiver.Add(new VillagerQuestGiver(4, "p06", "Pike, Norune", "Oh, I bet you can already guess what I have in store for you. That's right, fishing quests! I hope you like fishing!",
                "the Norune Pond", new int[] { 7, 6, 2, 1 }, 35));
            ListGiver.Add(new VillagerQuestGiver(5, "p24", "Pao, Matataki", "Do you like fishing? Then I have some fishing quests for you!", "Matataki Village",
                new int[] { 4, 1, 10, 9, 2, 6 }, 43));
            ListGiver.Add(new VillagerQuestGiver(6, "p34", "Sam, Queens", "The sea is full of fish, but I am always busy. Do you want to do some fishing for me?", "Queens",
                new int[] { 0, 3, 11, 12, 13 }, 51));
            ListGiver.Add(new VillagerQuestGiver(7, "p53", "Devia, Muska Racka", "Fresh fish is precious in the desert. I can give you some fishing quests.", "the Muska Racka Oasis",
                new int[] { 14, 15, 16 }, 60));
        }

        /// <summary>
        /// The quest giver of this villager's model, or null.
        /// </summary>
        public VillagerQuestGiver GetGiver(string VillagerModelName)
        {
            foreach (VillagerQuestGiver ActiveGiver in ListGiver)
            {
                if (VillagerModelName.StartsWith(ActiveGiver.ModelName, StringComparison.OrdinalIgnoreCase))
                {
                    return ActiveGiver;
                }
            }

            return null;
        }

        /// <summary>
        /// Whether a villager already told he has quests, which brings the notebook in the menu.
        /// </summary>
        public bool HasNotebook
        {
            get
            {
                foreach (VillagerQuestGiver ActiveGiver in ListGiver)
                {
                    if (Get(ActiveGiver, VillagerQuestGiver.QuestValues.IsKnown) != 0)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        /// <summary>
        /// The quests asked, those done first.
        /// </summary>
        public List<VillagerQuestEntry> GetEntries(List<DungeonFloorSetup> ListDungeon)
        {
            List<VillagerQuestEntry> ListEntry = new List<VillagerQuestEntry>();
            int DoneCount = 0;
            foreach (VillagerQuestGiver ActiveGiver in ListGiver)
            {
                if (GetState(ActiveGiver) == VillagerQuestGiver.QuestStates.Done)
                {
                    ListEntry.Insert(DoneCount, new VillagerQuestEntry(ActiveGiver.Name, "Completed! A reward is waiting for you."));
                    ++DoneCount;
                }
                else if (GetState(ActiveGiver) == VillagerQuestGiver.QuestStates.Asked)
                {
                    ListEntry.Add(new VillagerQuestEntry(ActiveGiver.Name, GetShortText(ActiveGiver, ListDungeon)));
                }
            }

            return ListEntry;
        }

        private int Get(VillagerQuestGiver Giver, VillagerQuestGiver.QuestValues Value)
        {
            int FlagValue;
            if (DicGameIntFlag.TryGetValue(Giver.GetFlag(Value), out FlagValue))
            {
                return FlagValue;
            }

            return 0;
        }

        private void Set(VillagerQuestGiver Giver, VillagerQuestGiver.QuestValues Value, int FlagValue)
        {
            DicGameIntFlag[Giver.GetFlag(Value)] = FlagValue;
        }

        private VillagerQuestGiver.QuestStates GetState(VillagerQuestGiver Giver)
        {
            return (VillagerQuestGiver.QuestStates)Get(Giver, VillagerQuestGiver.QuestValues.State);
        }

        private void SetState(VillagerQuestGiver Giver, VillagerQuestGiver.QuestStates State)
        {
            Set(Giver, VillagerQuestGiver.QuestValues.State, (int)State);
        }

        /// <summary>
        /// The villager is asked for work: he says who he is the first time, then gives a quest, tells how far it is, or rewards it. ListDungeon and
        /// ListRecord are the game's dungeons and how far the party went in each.
        /// </summary>
        public string Ask(VillagerQuestGiver Giver, List<DungeonFloorSetup> ListDungeon, List<DungeonRecord> ListRecord, bool HasBagRoom)
        {
            IsPowderGiven = false;
            GivenPoints = 0;
            if (Get(Giver, VillagerQuestGiver.QuestValues.IsKnown) == 0)
            {
                Set(Giver, VillagerQuestGiver.QuestValues.IsKnown, 1);
                return Giver.Introduction;
            }

            switch (GetState(Giver))
            {
                case VillagerQuestGiver.QuestStates.None:
                    return Give(Giver, ListDungeon, ListRecord);

                case VillagerQuestGiver.QuestStates.Asked:
                    return "You're still on the quest to " + Describe(Giver, ListDungeon) + GetLeftText(Giver);
            }

            if (Giver.Kind == VillagerQuestGiver.QuestKinds.Monsters)
            {
                if (!HasBagRoom)
                {
                    return "Well done, you completed it! But your bag is full. Come back with some room for your reward.";
                }

                IsPowderGiven = true;
                SetState(Giver, VillagerQuestGiver.QuestStates.None);
                return "Well done, you completed it! Here's your reward: a " + MonsterReward + "!";
            }

            GivenPoints = SizeQuestPoints + Giver.FishPoints / 2 + QuestRandom.Next(PointsRange);
            if (Get(Giver, VillagerQuestGiver.QuestValues.IsSizeAsked) == 0)
            {
                GivenPoints = (Giver.FishPoints + QuestRandom.Next(PointsRange)) * Get(Giver, VillagerQuestGiver.QuestValues.Total);
            }

            SetState(Giver, VillagerQuestGiver.QuestStates.None);
            return "Nicely done! Here's your reward: " + GivenPoints + " fishing points!";
        }

        private string Give(VillagerQuestGiver Giver, List<DungeonFloorSetup> ListDungeon, List<DungeonRecord> ListRecord)
        {
            if (Giver.Kind == VillagerQuestGiver.QuestKinds.Fish)
            {
                GiveFishQuest(Giver);
            }
            else if (!GiveMonsterQuest(Giver, ListDungeon, ListRecord))
            {
                return "I have nothing for you yet. Come back once you have been in a dungeon.";
            }

            SetState(Giver, VillagerQuestGiver.QuestStates.Asked);
            return "Your quest is to " + Describe(Giver, ListDungeon) + ". Good luck!";
        }

        /// <summary>
        /// A monster of a floor the party has reached, that no other villager asks for if it can be.
        /// </summary>
        private bool GiveMonsterQuest(VillagerQuestGiver Giver, List<DungeonFloorSetup> ListDungeon, List<DungeonRecord> ListRecord)
        {
            List<int> ListOpenDungeon = new List<int>();
            for (int D = 0; D < ListDungeon.Count; ++D)
            {
                if (ListRecord[D].FloorReached != DungeonRecord.NotEntered)
                {
                    ListOpenDungeon.Add(D);
                }
            }

            if (ListOpenDungeon.Count == 0)
            {
                return false;
            }

            int ChosenDungeon = ListOpenDungeon[QuestRandom.Next(ListOpenDungeon.Count)];
            List<string> ListAllName = GetMonsterNames(ChosenDungeon, ListDungeon[ChosenDungeon]);
            List<int> ListMonsterNumber = new List<int>();
            List<int> ListFreeNumber = new List<int>();
            foreach (string FoundName in LoadMonsterNames(ListDungeon[ChosenDungeon], ListRecord[ChosenDungeon].FloorReached))
            {
                int MonsterNumber = ListAllName.IndexOf(FoundName);
                ListMonsterNumber.Add(MonsterNumber);
                if (!IsMonsterAsked(ChosenDungeon, MonsterNumber))
                {
                    ListFreeNumber.Add(MonsterNumber);
                }
            }

            if (ListMonsterNumber.Count == 0)
            {
                return false;
            }

            if (ListFreeNumber.Count == 0)
            {
                ListFreeNumber = ListMonsterNumber;
            }

            int Count = QuestRandom.Next(FewestMonsters, MostMonsters + 1);
            Set(Giver, VillagerQuestGiver.QuestValues.IsSizeAsked, 0);
            Set(Giver, VillagerQuestGiver.QuestValues.Dungeon, ChosenDungeon);
            Set(Giver, VillagerQuestGiver.QuestValues.Target, ListFreeNumber[QuestRandom.Next(ListFreeNumber.Count)]);
            Set(Giver, VillagerQuestGiver.QuestValues.Left, Count);
            Set(Giver, VillagerQuestGiver.QuestValues.Total, Count);
            return true;
        }

        /// <summary>
        /// The names of the monsters worth a quest on a dungeon's floors down to LastFloor, each once.
        /// </summary>
        private static List<string> LoadMonsterNames(DungeonFloorSetup Dungeon, int LastFloor)
        {
            DungeonDefinition Definition = new DungeonDefinition(Dungeon.DungeonPath);
            List<string> ListPath = new List<string>();
            List<string> ListName = new List<string>();
            for (int F = 1; F <= Math.Max(1, LastFloor); ++F)
            {
                DungeonMonsterSet FloorSet = Definition.GetFloorMonsterSet(F);
                if (FloorSet == null)
                {
                    continue;
                }

                foreach (string MonsterPath in FloorSet.GetMonsterPaths())
                {
                    if (ListPath.Contains(MonsterPath) || !File.Exists(Monster.ContentPath + MonsterPath + Monster.FileExtension))
                    {
                        continue;
                    }

                    ListPath.Add(MonsterPath);
                    Monster FloorMonster = new Monster(MonsterPath);
                    if (FloorMonster.Name.Length > 0 && FloorMonster.DropsItems && FloorMonster.Family != Monster.MonsterFamilies.Mimic && !ListName.Contains(FloorMonster.Name))
                    {
                        ListName.Add(FloorMonster.Name);
                    }
                }
            }

            return ListName;
        }

        /// <summary>
        /// The names of the whole dungeon, whose places are the numbers the quests keep.
        /// </summary>
        private List<string> GetMonsterNames(int DungeonNumber, DungeonFloorSetup Dungeon)
        {
            List<string> ListName;
            if (!DicMonsterNamesByDungeon.TryGetValue(DungeonNumber, out ListName))
            {
                ListName = LoadMonsterNames(Dungeon, Dungeon.FloorCount);
                DicMonsterNamesByDungeon.Add(DungeonNumber, ListName);
            }

            return ListName;
        }

        private bool IsMonsterAsked(int DungeonNumber, int MonsterNumber)
        {
            foreach (VillagerQuestGiver ActiveGiver in ListGiver)
            {
                if (ActiveGiver.Kind == VillagerQuestGiver.QuestKinds.Monsters && GetState(ActiveGiver) == VillagerQuestGiver.QuestStates.Asked
                    && Get(ActiveGiver, VillagerQuestGiver.QuestValues.Dungeon) == DungeonNumber
                    && Get(ActiveGiver, VillagerQuestGiver.QuestValues.Target) == MonsterNumber)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Two or three fish of a kind, or one fish of any kind whose size is asked to a few centimetres.
        /// </summary>
        private void GiveFishQuest(VillagerQuestGiver Giver)
        {
            int Kind = Giver.ArrayFishKind[QuestRandom.Next(Giver.ArrayFishKind.Length)];
            int IsSizeAsked = QuestRandom.Next(2);
            int Count = 1;
            if (IsSizeAsked == 0)
            {
                Count = QuestRandom.Next(FewestFish, MostFish + 1);
            }

            FishKind Definition = FishKind.ArrayKind[Kind];
            float Growth = (Definition.MaximumSize - Definition.MinimumSize) * CommonSizeShare * (float)QuestRandom.NextDouble();
            int Smallest = (int)(CentimetresPerUnit * (Definition.MinimumSize + Growth));
            Set(Giver, VillagerQuestGiver.QuestValues.IsSizeAsked, IsSizeAsked);
            Set(Giver, VillagerQuestGiver.QuestValues.Target, Kind);
            Set(Giver, VillagerQuestGiver.QuestValues.Left, Count);
            Set(Giver, VillagerQuestGiver.QuestValues.Total, Count);
            Set(Giver, VillagerQuestGiver.QuestValues.SmallestSize, Smallest);
            Set(Giver, VillagerQuestGiver.QuestValues.LargestSize, Smallest + SizeRange);
        }

        /// <summary>
        /// The same for the notebook, on one line.
        /// </summary>
        private string GetShortText(VillagerQuestGiver Giver, List<DungeonFloorSetup> ListDungeon)
        {
            int Target = Get(Giver, VillagerQuestGiver.QuestValues.Target);
            string Text = Get(Giver, VillagerQuestGiver.QuestValues.Left) + " ";
            if (Giver.Kind == VillagerQuestGiver.QuestKinds.Monsters)
            {
                int DungeonNumber = Get(Giver, VillagerQuestGiver.QuestValues.Dungeon);
                return Text + GetMonsterName(Target, DungeonNumber, ListDungeon[DungeonNumber]) + " left, " + ArrayDungeonName[DungeonNumber] + ".";
            }

            if (Get(Giver, VillagerQuestGiver.QuestValues.IsSizeAsked) != 0)
            {
                return "A fish from " + Get(Giver, VillagerQuestGiver.QuestValues.SmallestSize) + " to " + Get(Giver, VillagerQuestGiver.QuestValues.LargestSize)
                    + " cm, caught in town.";
            }

            return Text + ArrayFishName[Target] + " left, caught in town.";
        }

        /// <summary>
        /// What the villager asked for, as the end of a sentence.
        /// </summary>
        private string Describe(VillagerQuestGiver Giver, List<DungeonFloorSetup> ListDungeon)
        {
            int Total = Get(Giver, VillagerQuestGiver.QuestValues.Total);
            int Target = Get(Giver, VillagerQuestGiver.QuestValues.Target);
            if (Giver.Kind == VillagerQuestGiver.QuestKinds.Monsters)
            {
                int DungeonNumber = Get(Giver, VillagerQuestGiver.QuestValues.Dungeon);
                return "defeat " + Total + " " + GetMonsterName(Target, DungeonNumber, ListDungeon[DungeonNumber]) + " in the " + ArrayDungeonName[DungeonNumber];
            }

            if (Get(Giver, VillagerQuestGiver.QuestValues.IsSizeAsked) != 0)
            {
                return "catch any fish from " + Get(Giver, VillagerQuestGiver.QuestValues.SmallestSize) + " to " + Get(Giver, VillagerQuestGiver.QuestValues.LargestSize)
                    + " cm at " + Giver.PlaceName;
            }

            return "catch " + Total + " " + ArrayFishName[Target] + " at " + Giver.PlaceName;
        }

        private string GetLeftText(VillagerQuestGiver Giver)
        {
            if (Get(Giver, VillagerQuestGiver.QuestValues.IsSizeAsked) != 0)
            {
                return ".";
            }

            return ", just " + Get(Giver, VillagerQuestGiver.QuestValues.Left) + " left!";
        }

        private string GetMonsterName(int MonsterNumber, int DungeonNumber, DungeonFloorSetup Dungeon)
        {
            List<string> ListName = GetMonsterNames(DungeonNumber, Dungeon);
            if (MonsterNumber < 0 || MonsterNumber >= ListName.Count)
            {
                return "monsters";
            }

            return ListName[MonsterNumber];
        }

        /// <summary>
        /// A monster was beaten in this dungeon. What to tell the player, empty when nobody asked for it.
        /// </summary>
        public string CountMonster(int DungeonNumber, DungeonFloorSetup Dungeon, Monster BeatenMonster)
        {
            string Message = string.Empty;
            foreach (VillagerQuestGiver ActiveGiver in ListGiver)
            {
                if (ActiveGiver.Kind == VillagerQuestGiver.QuestKinds.Monsters && GetState(ActiveGiver) == VillagerQuestGiver.QuestStates.Asked
                    && Get(ActiveGiver, VillagerQuestGiver.QuestValues.Dungeon) == DungeonNumber
                    && GetMonsterName(Get(ActiveGiver, VillagerQuestGiver.QuestValues.Target), DungeonNumber, Dungeon) == BeatenMonster.Name)
                {
                    Message = CountOne(ActiveGiver, BeatenMonster.Name);
                }
            }

            return Message;
        }

        /// <summary>
        /// A fish was caught in the town of this villager's quest.
        /// </summary>
        public string CountFish(int Kind, int Size)
        {
            string Message = string.Empty;
            foreach (VillagerQuestGiver ActiveGiver in ListGiver)
            {
                if (ActiveGiver.Kind != VillagerQuestGiver.QuestKinds.Fish || GetState(ActiveGiver) != VillagerQuestGiver.QuestStates.Asked
                    || Array.IndexOf(ActiveGiver.ArrayFishKind, Kind) < 0)
                {
                    continue;
                }

                bool IsAsked = Get(ActiveGiver, VillagerQuestGiver.QuestValues.Target) == Kind;
                if (Get(ActiveGiver, VillagerQuestGiver.QuestValues.IsSizeAsked) != 0)
                {
                    IsAsked = Size >= Get(ActiveGiver, VillagerQuestGiver.QuestValues.SmallestSize) && Size <= Get(ActiveGiver, VillagerQuestGiver.QuestValues.LargestSize);
                }

                if (IsAsked)
                {
                    Message = CountOne(ActiveGiver, ArrayFishName[Kind]);
                }
            }

            return Message;
        }

        private string CountOne(VillagerQuestGiver Giver, string TargetName)
        {
            int Left = Get(Giver, VillagerQuestGiver.QuestValues.Left) - 1;
            Set(Giver, VillagerQuestGiver.QuestValues.Left, Left);
            if (Left > 0)
            {
                return "Quest: " + Left + " " + TargetName + " left.";
            }

            SetState(Giver, VillagerQuestGiver.QuestStates.Done);
            return "Quest completed! Go back to the villager for your reward.";
        }

        /// <summary>
        /// A text cut into the lines and pages of a talk balloon.
        /// </summary>
        public static DungeonEventMessage CreateMessage(string Text)
        {
            DungeonEventMessage NewMessage = new DungeonEventMessage(new short[0]);
            NewMessage.ListPage.Clear();
            List<DungeonEventLine> ActivePage = new List<DungeonEventLine>();
            string Line = string.Empty;
            foreach (string Word in Text.Split(' '))
            {
                if (Line.Length > 0 && Line.Length + 1 + Word.Length > LineLength)
                {
                    ActivePage = AddLine(NewMessage, ActivePage, Line);
                    Line = string.Empty;
                }

                if (Line.Length > 0)
                {
                    Line += " ";
                }

                Line += Word;
            }

            ActivePage.Add(new DungeonEventLine(Line, Line));
            NewMessage.ListPage.Add(ActivePage);
            return NewMessage;
        }

        private static List<DungeonEventLine> AddLine(DungeonEventMessage NewMessage, List<DungeonEventLine> ActivePage, string Line)
        {
            ActivePage.Add(new DungeonEventLine(Line, Line));
            if (ActivePage.Count < LinesPerPage)
            {
                return ActivePage;
            }

            NewMessage.ListPage.Add(ActivePage);
            return new List<DungeonEventLine>();
        }
    }
}
