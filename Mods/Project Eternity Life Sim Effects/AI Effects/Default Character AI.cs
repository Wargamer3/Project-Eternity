using System.Runtime.CompilerServices;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class DefaultCharacterAI
    {
        public static void Assign(PlayerCharacter Character)
        {
            if (Character == null)
            {
                return;
            }

            Add(Character, new WalkToPositionBehavior());
            Add(Character, new RunToPositionBehavior());
            Add(Character, new TiptoeBehavior());
            Add(Character, new DriveBehavior());
            AddEatingBehavior(Character, new EatFoodBehavior());
            Add(Character, new WashBehavior());
            Add(Character, new UseToiletBehavior());
            Add(Character, new TalkBehavior());
            Add(Character, new GoToRestaurantBehavior());
            Add(Character, new SleepInBedBehavior());
            Add(Character, new WatchTelevisionBehavior());
            Add(Character, new SitForComfortBehavior());
            Add(Character, new GoThroughDoorBehavior());
            Add(Character, new LockDoorBehavior());
            Add(Character, new UnlockDoorBehavior());
            Add(Character, new CombatStrikeBehavior());
            Add(Character, new CombatSpellBehavior());
            Add(Character, new CombatStrideBehavior());
            Add(Character, new DungeonMeleeBehavior());
            Add(Character, new DungeonSpellBehavior());
            Add(Character, new DungeonSpellPositionBehavior());
            Add(Character, new DungeonFollowBehavior());
        }

        static void Add(PlayerCharacter Character, LifeSimBehavior Behavior)
        {
            if (Character.AI.HasBehavior(Behavior.BehaviorName))
            {
                return;
            }

            Behavior.Init(Character.SharedMapContex);
            Character.AI.AddBehavior(Behavior);
        }

        static void AddEatingBehavior(PlayerCharacter Character, LifeSimBehavior Behavior)
        {
            if (Character.AI.HasBehavior("Eat Food") || Character.AI.HasBehavior("Eat Jerky"))
            {
                return;
            }

            Add(Character, Behavior);
        }
    }

    static class DefaultAIStartup
    {
        [ModuleInitializer]
        internal static void Start()
        {
            DefaultAI.Fill = DefaultCharacterAI.Assign;
        }
    }
}
