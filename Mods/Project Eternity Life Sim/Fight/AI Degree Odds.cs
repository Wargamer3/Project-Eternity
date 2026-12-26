namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How many of the 20 natural rolls of a check or a save give each degree, for the AI to weigh an action by before it is rolled.
    public sealed class AIDegreeOdds
    {
        public const int NaturalCount = 20;

        private int CriticalFailureCount;
        private int FailureCount;
        private int SuccessCount;
        private int CriticalSuccessCount;

        // Every natural roll of a check or an attack against the DC.
        public void AddRoll(int Bonus, int Penalty, int DifficultyClass)
        {
            for (int N = 1; N <= NaturalCount; N++)
            {
                Add(PracticeMath.Degree(N, Bonus, Penalty, DifficultyClass), 1);
            }
        }

        // Every natural roll of a skill check of the creature, or the one result of a check it wouldn't roll.
        public void AddSkillRoll(PlayerCharacter Creature, string SkillPath, int Bonus, int Penalty, int DifficultyClass)
        {
            if (Creature.Combat.AssuredChecks.IsBetterAI(SkillPath, Bonus, Penalty, DifficultyClass))
            {
                Add(Creature.Combat.AssuredChecks.GetDegree(SkillPath, DifficultyClass), NaturalCount);
            }
            else
            {
                AddRoll(Bonus, Penalty, DifficultyClass);
            }
        }

        public void Add(StrikeDegree Degree, int AddedNaturals)
        {
            switch (Degree)
            {
                case StrikeDegree.CriticalFailure:
                    CriticalFailureCount += AddedNaturals;
                    break;

                case StrikeDegree.Failure:
                    FailureCount += AddedNaturals;
                    break;

                case StrikeDegree.Success:
                    SuccessCount += AddedNaturals;
                    break;

                default:
                    CriticalSuccessCount += AddedNaturals;
                    break;
            }
        }

        public int GetNaturals(StrikeDegree Degree)
        {
            switch (Degree)
            {
                case StrikeDegree.CriticalFailure:
                    return CriticalFailureCount;

                case StrikeDegree.Failure:
                    return FailureCount;

                case StrikeDegree.Success:
                    return SuccessCount;

                default:
                    return CriticalSuccessCount;
            }
        }
    }
}
