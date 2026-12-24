namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One skill a character can recall what it knows about a creature with, its modifier and the DC with that skill.
    public sealed class RecallKnowledgeCheck
    {
        public readonly string SkillPath;
        public readonly int Modifier;
        public readonly int CircumstancePenalty;
        public readonly int DifficultyClass;

        public RecallKnowledgeCheck(string SkillPath, int Modifier, int CircumstancePenalty, int DifficultyClass)
        {
            this.SkillPath = SkillPath;
            this.Modifier = Modifier;
            this.CircumstancePenalty = CircumstancePenalty;
            this.DifficultyClass = DifficultyClass;
        }

        public bool IsEasierThan(RecallKnowledgeCheck OtherCheck)
        {
            return Modifier - CircumstancePenalty - DifficultyClass > OtherCheck.Modifier - OtherCheck.CircumstancePenalty - OtherCheck.DifficultyClass;
        }
    }
}
