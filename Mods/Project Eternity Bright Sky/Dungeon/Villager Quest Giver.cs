namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A villager who asks for help, after the side quests of the fan patch Dark Cloud Enhanced (SideQuestManager.cs): monsters to beat in the dungeons, or
    /// fish to catch at the water of the village. What the villager waits for is kept in game flags of its own, which the save file already holds.
    /// </summary>
    public class VillagerQuestGiver
    {
        public enum QuestKinds { Monsters, Fish }

        public enum QuestStates { None, Asked, Done }

        public enum QuestValues { State, IsSizeAsked, Dungeon, Target, Left, Total, SmallestSize, LargestSize, IsKnown }

        private const int FirstFlag = 100000;
        private const int FlagsPerGiver = 10;

        /// <summary>
        /// The start of the villager's model name, which tells who it is in every town.
        /// </summary>
        public readonly string ModelName;

        /// <summary>
        /// The villager's name and town, for the notebook.
        /// </summary>
        public readonly string Name;
        public readonly QuestKinds Kind;

        /// <summary>
        /// What the villager says the first time.
        /// </summary>
        public readonly string Introduction;

        /// <summary>
        /// For fish: where, which kinds live there and how rich the reward is.
        /// </summary>
        public readonly string PlaceName;
        public readonly int[] ArrayFishKind;
        public readonly int FishPoints;
        private readonly int Number;

        public VillagerQuestGiver(int Number, string ModelName, string Name, string Introduction)
        {
            this.Number = Number;
            this.ModelName = ModelName;
            this.Name = Name;
            this.Introduction = Introduction;
            Kind = QuestKinds.Monsters;
            PlaceName = string.Empty;
            ArrayFishKind = new int[0];
            FishPoints = 0;
        }

        public VillagerQuestGiver(int Number, string ModelName, string Name, string Introduction, string PlaceName, int[] ArrayFishKind, int FishPoints)
        {
            this.Number = Number;
            this.ModelName = ModelName;
            this.Name = Name;
            this.Introduction = Introduction;
            Kind = QuestKinds.Fish;
            this.PlaceName = PlaceName;
            this.ArrayFishKind = ArrayFishKind;
            this.FishPoints = FishPoints;
        }

        public int GetFlag(QuestValues Value)
        {
            return FirstFlag + Number * FlagsPerGiver + (int)Value;
        }
    }
}
