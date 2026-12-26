using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A skill a creature can use for checks that ask for others, as one that reads every magic through the arcane.
    public sealed class SkillSubstitute
    {
        public readonly string SkillPath;
        private readonly List<string> ListReplacedSkillPath;

        public SkillSubstitute(string SkillPath, List<string> ListReplacedSkillPath)
        {
            this.SkillPath = SkillPath;
            this.ListReplacedSkillPath = ListReplacedSkillPath;
        }

        public bool Replaces(string AskedSkillPath)
        {
            return ListReplacedSkillPath.Contains(AskedSkillPath);
        }
    }
}
