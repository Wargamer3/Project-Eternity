using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // To Request: only from someone friendly or helpful. A critical failure makes them think a little less of the speaker.
    public static class RequestRules
    {
        public const string ActionName = "Request";
        private const string SkillName = "Diplomacy";
        private const string WillDefense = "Will";
        private const int HelpfulEasing = 2;
        private const double OffenseHours = 24d;
        private const string ConnectionsMemory = "Connections";

        public static bool WouldHear(PlayerCharacter Speaker, PlayerCharacter Listener)
        {
            return AttitudeRules.GetAttitude(Listener, Speaker) >= Attitudes.Friendly || CanUseConnections(Speaker, Listener);
        }

        // Someone who isn't a friend does a favor now and then to a character who knows the right people.
        private static bool CanUseConnections(PlayerCharacter Speaker, PlayerCharacter Listener)
        {
            return Speaker.SocialTraining.ConnectionsSkill.Length > 0 && AttitudeRules.GetAttitude(Listener, Speaker) == Attitudes.Indifferent
                && !Speaker.Combat.RememberedCreatures.Remembers(ConnectionsMemory, Speaker, Speaker.SimHour);
        }

        public static FavorAnswer GetAnswer(PlayerCharacter Speaker, PlayerCharacter Listener, int Difficulty, double Hours)
        {
            string UsedSkill = SkillName;
            if (AttitudeRules.GetAttitude(Listener, Speaker) < Attitudes.Friendly)
            {
                UsedSkill = Speaker.SocialTraining.ConnectionsSkill;
                Speaker.Combat.RememberedCreatures.Remember(ConnectionsMemory, Speaker, Speaker.SimHour + Speaker.SocialTraining.ConnectionsHours);
            }

            SocialCheck Check = new SocialCheck(Speaker, ActionName, UsedSkill, WillDefense);
            Check.Penalty = GetPenalty(Speaker, Listener, Difficulty);
            switch (Check.GetDegree(Listener))
            {
                case StrikeDegree.CriticalSuccess:
                    return new FavorAnswer(true, Hours, "agrees gladly.");

                case StrikeDegree.Success:
                    return new FavorAnswer(true, Hours, "agrees.");

                case StrikeDegree.CriticalFailure:
                    AttitudeRules.MoveAttitude(Listener, Speaker, -1, OffenseHours);
                    return new FavorAnswer(false, 0d, "refuses, and takes offense at being asked.");

                default:
                    return new FavorAnswer(false, 0d, "refuses.");
            }
        }

        private static int GetPenalty(PlayerCharacter Speaker, PlayerCharacter Listener, int Difficulty)
        {
            int Penalty = Difficulty;
            if (Penalty > 0)
            {
                Penalty = Math.Max(0, Penalty - Speaker.SocialTraining.RequestEasing);
            }

            if (AttitudeRules.GetAttitude(Listener, Speaker) == Attitudes.Helpful)
            {
                Penalty -= HelpfulEasing;
            }

            return Penalty;
        }
    }
}
