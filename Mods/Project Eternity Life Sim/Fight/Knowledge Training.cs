using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a creature learned about recalling what it knows (Recall Knowledge): how its worst and best attempts go, and the kinds of creatures one of its skills always tells about.
    public sealed class KnowledgeTraining
    {
        private const string LoreSuffix = " Lore";

        // A failure still tells it the true answer, with a false one it can't tell from it.
        public bool RecallsDoubtfully;
        // The same for its checks with some skills only.
        public readonly List<string> ListDoubtfulSkillPath;
        // A critical failure with a Lore is only a failure.
        public bool AvoidsLoreMistakes;
        // How many more questions a critical success with a Lore gives it once it has the rank. 0 for none.
        public int LoreQuestions;
        public Proficiency.ProficiencyRanks LoreQuestionRank;
        private readonly List<TraitKnowledge> ListTraitKnowledge;

        public KnowledgeTraining()
        {
            ListTraitKnowledge = new List<TraitKnowledge>();
            ListDoubtfulSkillPath = new List<string>();
        }

        public void Clear()
        {
            RecallsDoubtfully = false;
            ListDoubtfulSkillPath.Clear();
            AvoidsLoreMistakes = false;
            LoreQuestions = 0;
            LoreQuestionRank = Proficiency.ProficiencyRanks.None;
            ListTraitKnowledge.Clear();
        }

        public void AddTraitKnowledge(TraitKnowledge LearnedKnowledge)
        {
            ListTraitKnowledge.Add(LearnedKnowledge);
        }

        // What it always knows about the creatures with one of the traits.
        public List<TraitKnowledge> GetTraitKnowledge(List<string> ListTraitName)
        {
            List<TraitKnowledge> ListKnown = new List<TraitKnowledge>();
            foreach (TraitKnowledge LearnedKnowledge in ListTraitKnowledge)
            {
                if (ListTraitName.Contains(LearnedKnowledge.TraitName))
                {
                    ListKnown.Add(LearnedKnowledge);
                }
            }

            return ListKnown;
        }

        public static bool IsLore(string SkillPath)
        {
            return SkillPath.EndsWith(LoreSuffix);
        }

        // How many questions a critical success gives after the first one.
        public int GetCriticalQuestions(PlayerCharacter Learner, string SkillPath)
        {
            ProficiencyLink Training;
            if (LoreQuestions > 0 && IsLore(SkillPath) && Learner.DicProficiencyLevelByName.TryGetValue(SkillPath, out Training) && Training.ProficiencyRank >= LoreQuestionRank)
            {
                return 1 + LoreQuestions;
            }

            return 1;
        }
    }
}
