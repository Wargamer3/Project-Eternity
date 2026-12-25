using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Chooses the creatures a group of characters meets in a dungeon: of its theme, near the level of the group, and as many as the danger allows.
    public sealed class DungeonMonsters
    {
        public const int LargestGroup = 6;
        // A leader is worth most of the danger by itself, or with others as strong as it, up to this many.
        const int MostLeaders = 3;

        readonly int GroupLevel;
        readonly int CharacterCount;
        readonly Random Dice;
        // Those of the theme near the level of the group.
        readonly List<BestiaryEntry> ListCreature;
        // Those of the whole bestiary near that level, and those of them fit to walk the halls of a dungeon.
        readonly List<BestiaryEntry> ListNearCreature;
        readonly List<BestiaryEntry> ListHallCreature;
        // The ones each resident of a room stands for, once a room asked for them.
        readonly Dictionary<DungeonResident, List<BestiaryEntry>> DicCreatureByResident;

        public DungeonMonsters(DungeonTheme Theme, int CharacterLevel, int CharacterCount, Random Dice)
        {
            this.CharacterCount = CharacterCount;
            this.Dice = Dice;
            ListCreature = new List<BestiaryEntry>();
            ListNearCreature = new List<BestiaryEntry>();
            ListHallCreature = new List<BestiaryEntry>();
            DicCreatureByResident = new Dictionary<DungeonResident, List<BestiaryEntry>>();
            HashSet<BestiaryEntry> SetHousedCreature = new HashSet<BestiaryEntry>();
            int LowestLevel = int.MaxValue;
            int HighestLevel = int.MinValue;
            foreach (BestiaryEntry Creature in LifeSimCharacterParams.GetBestiaryEntries())
            {
                if (Theme.Houses(Creature))
                {
                    SetHousedCreature.Add(Creature);
                    LowestLevel = Math.Min(LowestLevel, Creature.Level);
                    HighestLevel = Math.Max(HighestLevel, Creature.Level);
                }
            }

            // Characters beyond the creatures of the theme meet its strongest ones, and those below them its weakest ones.
            GroupLevel = Math.Clamp(CharacterLevel, LowestLevel, HighestLevel + EncounterBudget.LevelSpan);
            foreach (BestiaryEntry Creature in LifeSimCharacterParams.GetBestiaryEntries())
            {
                if (Math.Abs(Creature.Level - GroupLevel) > EncounterBudget.LevelSpan)
                {
                    continue;
                }

                ListNearCreature.Add(Creature);
                if (DungeonTheme.SuitsHalls(Creature))
                {
                    ListHallCreature.Add(Creature);
                }

                if (SetHousedCreature.Contains(Creature))
                {
                    ListCreature.Add(Creature);
                }
            }
        }

        // The creature of the bestiary with this name, or null. Of two with the same name, the one in a folder comes last and counts.
        public static BestiaryEntry GetCreature(string Name)
        {
            BestiaryEntry NamedCreature = null;
            foreach (BestiaryEntry Creature in LifeSimCharacterParams.GetBestiaryEntries())
            {
                if (Creature.Name == Name)
                {
                    NamedCreature = Creature;
                }
            }

            return NamedCreature;
        }

        // The creatures of one fight in a room of this kind, at most this many, the strongest first: it leads others of its own kind, or of the kind closest to it that the
        // danger still allows. A chief is worth half of the danger or a little more, which leaves room for its guards, or all of it when no other creature will do. Its guards are
        // all weaker than it.
        public List<BestiaryEntry> ChooseGroup(EncounterBudget.Threats Threat, int MaximumCount, DungeonRoomKind RoomKind, bool HasChief)
        {
            List<BestiaryEntry> ListGroup = GetSettledGroup(RoomKind, MaximumCount);
            if (ListGroup.Count > 0)
            {
                return ListGroup;
            }

            int Budget = EncounterBudget.GetExperience(Threat, CharacterCount);
            List<BestiaryEntry> ListResident = GetResidents(RoomKind);
            List<BestiaryEntry> ListLeader = new List<BestiaryEntry>();
            if (HasChief)
            {
                AddFirstFound(ListLeader, GetResidentLeaders(RoomKind, Budget * 2 / 3, 1, Budget / 2), GetResidentLeaders(RoomKind, Budget, 1, Budget / 2));
                AddFirstFound(ListLeader, GetLeaders(ListCreature, Budget * 2 / 3, 1, Budget / 2), GetLeaders(ListCreature, Budget, 1, Budget / 2));
            }

            int LeaderCount = Math.Min(MaximumCount, MostLeaders);
            AddFirstFound(ListLeader, GetResidentLeaders(RoomKind, Budget, LeaderCount, Budget * 3 / 4), GetLeaders(ListCreature, Budget, LeaderCount, Budget * 3 / 4));
            AddFirstFound(ListLeader, GetWeakest(ListResident, Budget), GetWeakest(ListCreature, int.MaxValue));
            BestiaryEntry Leader = PickOne(ListLeader);
            ListGroup.Add(Leader);
            Budget -= GetExperience(Leader);
            int HighestFollowerLevel = Leader.Level;
            if (HasChief)
            {
                HighestFollowerLevel--;
            }

            List<BestiaryEntry> ListFollower = GetFollowers(ListResident, Leader, Budget, MaximumCount - 1, HighestFollowerLevel);
            AddFirstFound(ListFollower, GetFollowers(ListCreature, Leader, Budget, MaximumCount - 1, HighestFollowerLevel), new List<BestiaryEntry>());
            if (ListFollower.Count > 0)
            {
                BestiaryEntry Follower = PickOne(ListFollower);
                while (Budget >= GetExperience(Follower) && ListGroup.Count < MaximumCount)
                {
                    ListGroup.Add(Follower);
                    Budget -= GetExperience(Follower);
                }
            }

            return ListGroup;
        }

        // The creatures the room holds whatever the level of the group, the strongest first. None when nobody chose them.
        static List<BestiaryEntry> GetSettledGroup(DungeonRoomKind RoomKind, int MaximumCount)
        {
            List<BestiaryEntry> ListGroup = new List<BestiaryEntry>();
            foreach (DungeonResident RoomResident in RoomKind.ListResident)
            {
                for (int C = 0; C < RoomResident.Count && RoomResident.IsAlwaysThere() && ListGroup.Count < MaximumCount; C++)
                {
                    ListGroup.Add(GetCreature(RoomResident.Name));
                }
            }

            ListGroup.Sort((First, Second) => Second.Level.CompareTo(First.Level));
            return ListGroup;
        }

        // The creatures near the level of the group that live in rooms of this kind.
        List<BestiaryEntry> GetResidents(DungeonRoomKind RoomKind)
        {
            List<BestiaryEntry> ListCreatureInRoom = new List<BestiaryEntry>();
            foreach (DungeonResident RoomResident in RoomKind.ListResident)
            {
                ListCreatureInRoom.AddRange(GetNearCreatures(RoomResident));
            }

            return ListCreatureInRoom;
        }

        // Only those fit to walk the halls of a dungeon, unless the room asks for that very creature.
        List<BestiaryEntry> GetNearCreatures(DungeonResident RoomResident)
        {
            if (DicCreatureByResident.ContainsKey(RoomResident))
            {
                return DicCreatureByResident[RoomResident];
            }

            List<BestiaryEntry> ListChoice = ListHallCreature;
            if (RoomResident.Kind == DungeonResident.Kinds.Creature)
            {
                ListChoice = ListNearCreature;
            }

            List<BestiaryEntry> ListFound = new List<BestiaryEntry>();
            foreach (BestiaryEntry Creature in ListChoice)
            {
                if (RoomResident.Includes(Creature))
                {
                    ListFound.Add(Creature);
                }
            }

            DicCreatureByResident.Add(RoomResident, ListFound);
            return ListFound;
        }

        // One of the residents that have leaders worth this, for its chance, and those leaders. None when no resident has any.
        List<BestiaryEntry> GetResidentLeaders(DungeonRoomKind RoomKind, int Budget, int Count, int WantedExperience)
        {
            List<BestiaryEntry> ListLeader = new List<BestiaryEntry>();
            int TotalChance = 0;
            foreach (DungeonResident RoomResident in RoomKind.ListResident)
            {
                List<BestiaryEntry> ListResidentLeader = GetLeaders(GetNearCreatures(RoomResident), Budget, Count, WantedExperience);
                if (ListResidentLeader.Count == 0)
                {
                    continue;
                }

                // Each one takes the place of those before it for its share of the chances so far.
                TotalChance += RoomResident.Chance;
                if (Dice.Next(TotalChance) < RoomResident.Chance)
                {
                    ListLeader = ListResidentLeader;
                }
            }

            return ListLeader;
        }

        // Fills an empty list with the first of the two choices that has something.
        static void AddFirstFound(List<BestiaryEntry> ListFound, List<BestiaryEntry> ListFirstChoice, List<BestiaryEntry> ListSecondChoice)
        {
            if (ListFound.Count == 0)
            {
                ListFound.AddRange(ListFirstChoice);
            }

            if (ListFound.Count == 0)
            {
                ListFound.AddRange(ListSecondChoice);
            }
        }

        int GetExperience(BestiaryEntry Creature)
        {
            return EncounterBudget.GetCreatureExperience(Creature.Level, GroupLevel);
        }

        BestiaryEntry PickOne(List<BestiaryEntry> ListChoice)
        {
            return ListChoice[Dice.Next(ListChoice.Count)];
        }

        // Whether the budget pays for the creature, and this many of its kind are worth the experience wanted.
        bool FitsBudget(BestiaryEntry Creature, int Budget, int Count, int WantedExperience)
        {
            int Experience = GetExperience(Creature);
            return Experience <= Budget && Experience * Count >= WantedExperience;
        }

        // Those the budget pays for that are worth the experience wanted by this many.
        List<BestiaryEntry> GetLeaders(List<BestiaryEntry> ListChoice, int Budget, int Count, int WantedExperience)
        {
            List<BestiaryEntry> ListLeader = new List<BestiaryEntry>();
            foreach (BestiaryEntry Creature in ListChoice)
            {
                if (FitsBudget(Creature, Budget, Count, WantedExperience))
                {
                    ListLeader.Add(Creature);
                }
            }

            return ListLeader;
        }

        // The weakest ones, when the budget pays for them.
        List<BestiaryEntry> GetWeakest(List<BestiaryEntry> ListChoice, int Budget)
        {
            int LowestExperience = Budget;
            foreach (BestiaryEntry Creature in ListChoice)
            {
                LowestExperience = Math.Min(LowestExperience, GetExperience(Creature));
            }

            List<BestiaryEntry> ListWeakest = new List<BestiaryEntry>();
            foreach (BestiaryEntry Creature in ListChoice)
            {
                if (GetExperience(Creature) == LowestExperience)
                {
                    ListWeakest.Add(Creature);
                }
            }

            return ListWeakest;
        }

        // Those worth a good part of the rest of the budget by this many, up to this level, that share the most traits with the leader.
        List<BestiaryEntry> GetFollowers(List<BestiaryEntry> ListChoice, BestiaryEntry Leader, int Budget, int Count, int HighestLevel)
        {
            List<BestiaryEntry> ListFollower = new List<BestiaryEntry>();
            int MostShared = 0;
            foreach (BestiaryEntry Creature in ListChoice)
            {
                if (!FitsBudget(Creature, Budget, Count, Budget / 2) || Creature.Level > HighestLevel)
                {
                    continue;
                }

                int Shared = CountSharedTraits(Leader, Creature);
                if (Shared > MostShared)
                {
                    MostShared = Shared;
                    ListFollower.Clear();
                }

                if (Shared == MostShared)
                {
                    ListFollower.Add(Creature);
                }
            }

            return ListFollower;
        }

        static int CountSharedTraits(BestiaryEntry First, BestiaryEntry Second)
        {
            int Shared = 0;
            foreach (string TraitPath in First.GetAbilityPaths())
            {
                if (Second.GetAbilityPaths().Contains(TraitPath))
                {
                    Shared++;
                }
            }

            return Shared;
        }
    }
}
