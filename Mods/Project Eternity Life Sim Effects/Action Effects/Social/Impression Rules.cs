using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a conversation meant to please does to those who hear it: two steps better on a critical success, one on a success, one worse on a critical failure.
    public sealed class ImpressionRules
    {
        private const string WillDefense = "Will";
        private const int CriticalSteps = 2;
        // What a step of a passing impression leaves in a friendship.
        private const float LastingProgress = 8f;

        private readonly string SkillPath;
        private readonly int Audience;
        private readonly double Hours;
        private readonly string PleasedLines;
        private readonly string OffendedLines;

        public ImpressionRules(string SkillPath, int Audience, double Hours, string PleasedLines, string OffendedLines)
        {
            this.SkillPath = SkillPath;
            this.Audience = Audience;
            this.Hours = Hours;
            this.PleasedLines = PleasedLines;
            this.OffendedLines = OffendedLines;
        }

        // Whether the listener already has an opinion of what the speaker told them lately.
        public static bool IsMadeUp(PlayerCharacter Speaker, PlayerCharacter Listener)
        {
            return Listener.Combat.RememberedCreatures.Remembers(MakeImpressionEffect.ActionName, Speaker, Listener.SimHour);
        }

        public SocialCheck CreateCheck(PlayerCharacter Speaker)
        {
            return new SocialCheck(Speaker, MakeImpressionEffect.ActionName, SkillPath, WillDefense);
        }

        public List<PlayerCharacter> GetListeners(Conversation Talk)
        {
            List<PlayerCharacter> ListListener = ListenersAround.GetListeners(Talk, Audience);
            for (int L = ListListener.Count - 1; L > 0; L--)
            {
                if (IsMadeUp(Talk.Speaker, ListListener[L]))
                {
                    ListListener.RemoveAt(L);
                }
            }

            return ListListener;
        }

        public void Apply(PlayerCharacter Speaker, PlayerCharacter Listener, StrikeDegree Degree)
        {
            Listener.Combat.RememberedCreatures.Remember(MakeImpressionEffect.ActionName, Speaker, Listener.SimHour + Hours);
            CharacterRelationship Bond = Listener.RelationshipWith(Speaker);
            switch (Degree)
            {
                case StrikeDegree.CriticalSuccess:
                    Please(Speaker, Listener, Bond, CriticalSteps);
                    break;

                case StrikeDegree.Success:
                    Please(Speaker, Listener, Bond, 1);
                    break;

                case StrikeDegree.CriticalFailure:
                    AttitudeRules.MoveAttitude(Listener, Speaker, -1, Hours);
                    Bond.AddProgress(-LastingProgress);
                    SpokenLines.Say(Listener, OffendedLines);
                    break;

                default:
                    break;
            }

            Speaker.Logs.AddLog(Listener.Name + " is " + AttitudeRules.GetName(AttitudeRules.GetAttitude(Listener, Speaker)) + ".");
        }

        // The first step makes someone who is angry with the speaker forget it, for good.
        private void Please(PlayerCharacter Speaker, PlayerCharacter Listener, CharacterRelationship Bond, int Steps)
        {
            Social.Talk(Bond, LastingProgress * Steps);
            string UsedSkill = SocialCheck.GetSkill(Speaker, Listener, MakeImpressionEffect.ActionName, SkillPath);
            Listener.Combat.RememberedCreatures.Remember(SocialTraining.GetImpressionMemory(UsedSkill), Speaker, Listener.SimHour + Hours);
            if (Bond.Mood == RelationshipMood.Angry)
            {
                Bond.Mood = RelationshipMood.Neutral;
                Steps--;
            }

            AttitudeRules.MoveAttitude(Listener, Speaker, Steps, Hours);
            SpokenLines.Say(Listener, PleasedLines);
        }
    }
}
