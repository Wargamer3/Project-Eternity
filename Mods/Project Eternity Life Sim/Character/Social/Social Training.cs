using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the feats of a character change to the ways it talks people round. Its passive effects fill it again each time they are read.
    public sealed class SocialTraining
    {
        private const int WholePercent = 100;

        public readonly List<SocialSkill> ListSkill;
        public readonly List<SocialPace> ListPace;
        public readonly List<SocialAudience> ListAudience;
        public readonly List<SocialHold> ListHold;
        public readonly List<SocialGain> ListGain;
        // What is taken from the difficulty of a favor that is hard to ask.
        public int RequestEasing;
        // The skill the character asks favors with from people who aren't friends, thanks to those it knows, and how many hours pass before it can again. Empty for none.
        public string ConnectionsSkill;
        public double ConnectionsHours;
        // The skill the character may know at once what others ask around for with, and what is added to the DC. Empty for none.
        public string TownKnowledgeSkill;
        public int TownKnowledgeDifficulty;
        // The bonus to the next check to Recall Knowledge after asking around with the skill. Empty for none.
        public string InsightSkill;
        public int InsightBonus;
        // Nobody notices what the character really asks about.
        public bool IsDiscreet;
        // The character keeps a disguise at hand, ready to be put on at once.
        public bool HasUsualDisguise;

        public SocialTraining()
        {
            ListSkill = new List<SocialSkill>();
            ListPace = new List<SocialPace>();
            ListAudience = new List<SocialAudience>();
            ListHold = new List<SocialHold>();
            ListGain = new List<SocialGain>();
            ConnectionsSkill = string.Empty;
            TownKnowledgeSkill = string.Empty;
            InsightSkill = string.Empty;
        }

        public void Clear()
        {
            ListSkill.Clear();
            ListPace.Clear();
            ListAudience.Clear();
            ListHold.Clear();
            ListGain.Clear();
            RequestEasing = 0;
            IsDiscreet = false;
            HasUsualDisguise = false;
            ConnectionsSkill = string.Empty;
            TownKnowledgeSkill = string.Empty;
            InsightSkill = string.Empty;
        }

        public void SetConnections(string SkillPath, int Days)
        {
            ConnectionsSkill = SkillPath;
            ConnectionsHours = Days * 24d;
        }

        public void SetTownKnowledge(string SkillPath, int AddedDifficulty)
        {
            TownKnowledgeSkill = SkillPath;
            TownKnowledgeDifficulty = AddedDifficulty;
        }

        public void SetInquiryInsight(string SkillPath, int Bonus)
        {
            InsightSkill = SkillPath;
            InsightBonus = Bonus;
        }

        // What a listener remembers of someone who made a good impression with the skill.
        public static string GetImpressionMemory(string SkillPath)
        {
            return "Impressed by " + SkillPath;
        }

        // The fastest pace for the action with the skill, in percent of the usual time.
        public int GetTimePercent(string ActionName, string SkillPath)
        {
            int LowestPercent = WholePercent;
            foreach (SocialPace KnownPace in ListPace)
            {
                if (KnownPace.ActionName == ActionName && (KnownPace.SkillPath.Length == 0 || KnownPace.SkillPath == SkillPath))
                {
                    LowestPercent = Math.Min(LowestPercent, KnownPace.TimePercent);
                }
            }

            return LowestPercent;
        }

        public bool TriesAgain(string ActionName)
        {
            foreach (SocialPace KnownPace in ListPace)
            {
                if (KnownPace.ActionName == ActionName && KnownPace.TriesAgain)
                {
                    return true;
                }
            }

            return false;
        }

        public int GetAudience(PlayerCharacter Speaker, string ActionName, int UsualCount)
        {
            int LargestCount = UsualCount;
            foreach (SocialAudience KnownAudience in ListAudience)
            {
                if (KnownAudience.ActionName == ActionName)
                {
                    LargestCount = Math.Max(LargestCount, KnownAudience.GetCount(Speaker));
                }
            }

            return LargestCount;
        }

        public double GetHoldHours(PlayerCharacter Speaker, string ActionName, double UsualHours)
        {
            double LongestHours = UsualHours;
            foreach (SocialHold KnownHold in ListHold)
            {
                if (KnownHold.ActionName == ActionName)
                {
                    LongestHours = Math.Max(LongestHours, KnownHold.GetHours(Speaker));
                }
            }

            return LongestHours;
        }

        public int GetGainedSteps(string ActionName, StrikeDegree Degree)
        {
            int MostSteps = 0;
            foreach (SocialGain KnownGain in ListGain)
            {
                if (KnownGain.ActionName == ActionName && KnownGain.Degree == Degree)
                {
                    MostSteps = Math.Max(MostSteps, KnownGain.Steps);
                }
            }

            return MostSteps;
        }
    }
}
