namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // To Lie: against the Perception of the listener, who does the favor believing in something false. Someone who saw through a lie is harder to fool for a while.
    public static class LieRules
    {
        public const string ActionName = "Lie";
        private const string SkillName = "Deception";
        private const string PerceptionDefense = "Perception";
        private const int Wariness = 4;
        private const double WarinessHours = 24d;
        // Nobody unfriendly is glad to believe what they hear.
        private const int UnfriendlyDifficulty = 2;

        public static bool WouldHear(PlayerCharacter Speaker, PlayerCharacter Listener)
        {
            return AttitudeRules.GetAttitude(Listener, Speaker) >= Attitudes.Unfriendly;
        }

        public static FavorAnswer GetAnswer(PlayerCharacter Speaker, PlayerCharacter Listener, int Difficulty, double Hours)
        {
            SocialCheck Check = new SocialCheck(Speaker, ActionName, SkillName, PerceptionDefense);
            Check.WarinessBonus = Wariness;
            Check.Penalty = Difficulty;
            if (AttitudeRules.GetAttitude(Listener, Speaker) == Attitudes.Unfriendly)
            {
                Check.Penalty += UnfriendlyDifficulty;
            }

            StrikeDegree Degree = Check.GetDegree(Listener);
            if (Degree >= StrikeDegree.Success)
            {
                AttitudeRules.MoveAttitude(Listener, Speaker, Speaker.SocialTraining.GetGainedSteps(ActionName, Degree), WarinessHours);
                return new FavorAnswer(true, Hours, "believes it.");
            }

            Listener.Combat.RememberedCreatures.Remember(ActionName, Speaker, Listener.SimHour + WarinessHours);
            if (Degree == StrikeDegree.CriticalFailure)
            {
                AttitudeRules.MoveAttitude(Listener, Speaker, -1, WarinessHours);
                return new FavorAnswer(false, 0d, "sees through the lie, and resents it.");
            }

            return new FavorAnswer(false, 0d, "doesn't believe it.");
        }
    }
}
