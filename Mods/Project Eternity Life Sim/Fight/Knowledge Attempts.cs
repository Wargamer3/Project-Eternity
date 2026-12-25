using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How the attempts of one combatant to recall what it knows about one kind of creature went during the fight. Each success makes the next attempt harder, until the hardest
    // one, and a failure ends them.
    public sealed class KnowledgeAttempts
    {
        // What the DC gains with each success before the attempt.
        private static readonly int[] ArrayDifficultyAdjustment = new int[] { 0, 2, 5, 10 };

        public readonly PlayerCharacter Learner;
        public readonly PlayerCharacter Creature;
        private readonly List<EncounterKnowledge.Questions> ListAskedQuestion;
        private int SuccessCount;
        private bool HasFailed;
        private bool HasMistake;

        public KnowledgeAttempts(PlayerCharacter Learner, PlayerCharacter Creature)
        {
            this.Learner = Learner;
            this.Creature = Creature;
            ListAskedQuestion = new List<EncounterKnowledge.Questions>();
        }

        // The learner identified the creature at least once.
        public bool HasSucceeded()
        {
            return SuccessCount > 0;
        }

        public bool CanContinue()
        {
            return !HasFailed && SuccessCount < ArrayDifficultyAdjustment.Length;
        }

        // The learner believes something false. Nothing tells it, and its next attempt fails whatever it rolls.
        public bool IsMistaken()
        {
            return HasMistake;
        }

        public int GetDifficultyAdjustment()
        {
            return ArrayDifficultyAdjustment[SuccessCount];
        }

        public bool HasAsked(EncounterKnowledge.Questions Question)
        {
            return ListAskedQuestion.Contains(Question);
        }

        public void NoteAnswer(EncounterKnowledge.Questions Question)
        {
            ListAskedQuestion.Add(Question);
        }

        public void NoteSuccess()
        {
            SuccessCount++;
        }

        public void NoteFailure()
        {
            HasFailed = true;
        }

        // The learner takes a critical failure for a success.
        public void NoteMistake()
        {
            HasMistake = true;
            SuccessCount++;
        }
    }
}
