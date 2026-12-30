using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // To Coerce: anyone can be threatened, and does what they are told for a day. Whatever comes out of it, they hold it against the speaker until someone makes up for it.
    public static class CoercionRules
    {
        public const string ActionName = "Coerce";
        // What someone threatened so well that they won't dare tell anyone remembers.
        public const string FearMemory = "Afraid to tell";
        private const string SkillName = "Intimidation";
        private const string WillDefense = "Will";
        private const double LongestHours = 24d;

        public static bool WouldHear(PlayerCharacter Speaker, PlayerCharacter Listener)
        {
            return !Listener.Combat.RememberedCreatures.Remembers(ActionName, Speaker, Listener.SimHour);
        }

        // One check for everyone the threat is meant for.
        public static SocialCheck CreateCheck(PlayerCharacter Speaker, int Difficulty)
        {
            SocialCheck Check = new SocialCheck(Speaker, ActionName, SkillName, WillDefense);
            Check.Penalty = Difficulty;
            return Check;
        }

        public static FavorAnswer GetAnswer(SocialCheck Check, PlayerCharacter Speaker, PlayerCharacter Listener)
        {
            double Hours = Speaker.SocialTraining.GetHoldHours(Speaker, ActionName, LongestHours);
            switch (Check.GetDegree(Listener))
            {
                case StrikeDegree.CriticalSuccess:
                    Offend(Speaker, Listener);
                    Listener.Combat.RememberedCreatures.Remember(FearMemory, Speaker, Listener.SimHour + Hours);
                    TownLife.Book.Crimes.Silence(Listener.TownPersonId);
                    return new FavorAnswer(true, Hours, "obeys, too scared to tell anyone.");

                case StrikeDegree.Success:
                    Offend(Speaker, Listener);
                    Law.Commit(CrimeKinds.Threat, Speaker, Listener, true, new List<PlayerCharacter>());
                    return new FavorAnswer(true, Hours, "obeys, and will remember it.");

                case StrikeDegree.CriticalFailure:
                    Offend(Speaker, Listener);
                    Law.Commit(CrimeKinds.Threat, Speaker, Listener, true, new List<PlayerCharacter>());
                    AttitudeRules.SetAttitude(Listener, Speaker, Attitudes.Hostile, AttitudeRules.WeekHours);
                    Listener.Combat.RememberedCreatures.Remember(ActionName, Speaker, Listener.SimHour + AttitudeRules.WeekHours);
                    return new FavorAnswer(false, 0d, "stands up to the threat, and is now hostile.");

                default:
                    Offend(Speaker, Listener);
                    Law.Commit(CrimeKinds.Threat, Speaker, Listener, true, new List<PlayerCharacter>());
                    return new FavorAnswer(false, 0d, "isn't impressed by the threat.");
            }
        }

        // They become unfriendly for a day, and stay angry afterwards.
        private static void Offend(PlayerCharacter Speaker, PlayerCharacter Listener)
        {
            Listener.RelationshipWith(Speaker).Mood = RelationshipMood.Angry;
            if (AttitudeRules.GetAttitude(Listener, Speaker) > Attitudes.Unfriendly)
            {
                AttitudeRules.SetAttitude(Listener, Speaker, Attitudes.Unfriendly, LongestHours);
            }
        }
    }
}
