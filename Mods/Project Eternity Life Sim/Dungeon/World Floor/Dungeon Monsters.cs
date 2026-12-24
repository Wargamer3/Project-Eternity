using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Chooses the creatures a group of characters meets in a dungeon: of its theme, near the level of the group, and as many as the danger allows.
    public sealed class DungeonMonsters
    {
        public const int LargestGroup = 6;

        readonly int GroupLevel;
        readonly int CharacterCount;
        readonly Random Dice;
        readonly List<BestiaryEntry> ListCreature;

        public DungeonMonsters(DungeonTheme Theme, int CharacterLevel, int CharacterCount, Random Dice)
        {
            this.CharacterCount = CharacterCount;
            this.Dice = Dice;
            ListCreature = new List<BestiaryEntry>();
            List<BestiaryEntry> ListResident = new List<BestiaryEntry>();
            int LowestLevel = int.MaxValue;
            int HighestLevel = int.MinValue;
            foreach (BestiaryEntry Creature in LifeSimCharacterParams.GetBestiaryEntries())
            {
                if (Theme.Houses(Creature))
                {
                    ListResident.Add(Creature);
                    LowestLevel = Math.Min(LowestLevel, Creature.Level);
                    HighestLevel = Math.Max(HighestLevel, Creature.Level);
                }
            }

            // Characters beyond the creatures of the theme meet its strongest ones, and those below them its weakest ones.
            GroupLevel = Math.Clamp(CharacterLevel, LowestLevel, HighestLevel + EncounterBudget.LevelSpan);
            foreach (BestiaryEntry Creature in ListResident)
            {
                if (Math.Abs(Creature.Level - GroupLevel) <= EncounterBudget.LevelSpan)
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

        // The creatures of one fight, at most this many, the strongest first: it leads others of its own kind, or of the kind closest to it that the danger still allows.
        public List<BestiaryEntry> ChooseGroup(EncounterBudget.Threats Threat, int MaximumCount)
        {
            int Budget = EncounterBudget.GetExperience(Threat, CharacterCount);
            List<BestiaryEntry> ListGroup = new List<BestiaryEntry>();
            BestiaryEntry Leader = PickOne(GetLeaders(Budget, MaximumCount));
            ListGroup.Add(Leader);
            Budget -= GetExperience(Leader);
            List<BestiaryEntry> ListFollower = GetFollowers(Leader, Budget, MaximumCount - 1);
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

        // Those worth most of the budget by themselves, by two or by three, or the weakest ones when it pays for none.
        List<BestiaryEntry> GetLeaders(int Budget, int MaximumCount)
        {
            List<BestiaryEntry> ListLeader = new List<BestiaryEntry>();
            int LowestExperience = int.MaxValue;
            foreach (BestiaryEntry Creature in ListCreature)
            {
                LowestExperience = Math.Min(LowestExperience, GetExperience(Creature));
                if (FitsBudget(Creature, Budget, Math.Min(MaximumCount, 3), Budget * 3 / 4))
                {
                    ListLeader.Add(Creature);
                }
            }

            if (ListLeader.Count == 0)
            {
                foreach (BestiaryEntry Creature in ListCreature)
                {
                    if (GetExperience(Creature) == LowestExperience)
                    {
                        ListLeader.Add(Creature);
                    }
                }
            }

            return ListLeader;
        }

        // Those worth a good part of the rest of the budget by this many, no stronger than the leader, that share the most traits with it.
        List<BestiaryEntry> GetFollowers(BestiaryEntry Leader, int Budget, int Count)
        {
            List<BestiaryEntry> ListFollower = new List<BestiaryEntry>();
            int MostShared = 0;
            foreach (BestiaryEntry Creature in ListCreature)
            {
                if (!FitsBudget(Creature, Budget, Count, Budget / 2) || Creature.Level > Leader.Level)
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
