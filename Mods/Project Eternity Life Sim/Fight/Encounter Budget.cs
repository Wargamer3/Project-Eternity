namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How dangerous a fight is, counted in experience points: what a group of characters can face, and how much of it each creature takes.
    public static class EncounterBudget
    {
        public enum Threats { Trivial, Low, Moderate, Severe, Extreme }

        // Creatures further than this from the level of the group make no fight of it, one way or the other.
        public const int LevelSpan = 4;

        // From a creature four levels under the group to one four levels over it.
        static readonly int[] ArrayCreatureExperience = new int[] { 10, 15, 20, 30, 40, 60, 80, 120, 160 };

        public static int GetExperience(Threats Threat, int CharacterCount)
        {
            return GetExperiencePerCharacter(Threat) * CharacterCount;
        }

        // The creature's level is within LevelSpan of the group's.
        public static int GetCreatureExperience(int CreatureLevel, int GroupLevel)
        {
            return ArrayCreatureExperience[CreatureLevel - GroupLevel + LevelSpan];
        }

        static int GetExperiencePerCharacter(Threats Threat)
        {
            switch (Threat)
            {
                case Threats.Trivial:
                    return 10;

                case Threats.Low:
                    return 15;

                case Threats.Moderate:
                    return 20;

                case Threats.Severe:
                    return 30;

                default:
                    return 40;
            }
        }
    }
}
