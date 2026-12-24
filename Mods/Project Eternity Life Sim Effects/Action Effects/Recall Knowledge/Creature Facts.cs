using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a character can recall about a creature, a question at a time: the true answer, or the false one a critical failure gives in its place. The answers have no numbers.
    public static class CreatureFacts
    {
        private static readonly EncounterKnowledge.Questions[] ArrayQuestion =
        {
            EncounterKnowledge.Questions.WeakestSave,
            EncounterKnowledge.Questions.Attacks,
            EncounterKnowledge.Questions.SensesAndMovement,
            EncounterKnowledge.Questions.Defenses,
        };

        // The questions that have an answer about the creature: nothing is asked about the weaknesses of a creature without any, nor about its immunities.
        public static List<EncounterKnowledge.Questions> GetQuestions(PlayerCharacter Creature)
        {
            List<EncounterKnowledge.Questions> ListQuestion = new List<EncounterKnowledge.Questions>();
            foreach (EncounterKnowledge.Questions AskedQuestion in ArrayQuestion)
            {
                if (HasAnswer(Creature, AskedQuestion))
                {
                    ListQuestion.Add(AskedQuestion);
                }
            }

            return ListQuestion;
        }

        // The question as the menu shows it.
        public static string GetQuestionText(EncounterKnowledge.Questions Question)
        {
            switch (Question)
            {
                case EncounterKnowledge.Questions.WeakestSave:
                    return "Its weakest save";

                case EncounterKnowledge.Questions.Attacks:
                    return "Its attacks";

                case EncounterKnowledge.Questions.SensesAndMovement:
                    return "Its senses and movement";

                default:
                    return "Its weaknesses, resistances and immunities";
            }
        }

        public static string GetAnswer(PlayerCharacter Creature, EncounterKnowledge.Questions Question)
        {
            switch (Question)
            {
                case EncounterKnowledge.Questions.WeakestSave:
                    return WeakestSaveFact.GetAnswer(Creature);

                case EncounterKnowledge.Questions.Attacks:
                    return AttackFact.GetAnswer(Creature);

                case EncounterKnowledge.Questions.SensesAndMovement:
                    return SenseFact.GetAnswer(Creature);

                default:
                    return DefenseFact.GetAnswer(Creature);
            }
        }

        public static string GetFalseAnswer(PlayerCharacter Creature, EncounterKnowledge.Questions Question)
        {
            switch (Question)
            {
                case EncounterKnowledge.Questions.WeakestSave:
                    return WeakestSaveFact.GetFalseAnswer(Creature);

                case EncounterKnowledge.Questions.Attacks:
                    return AttackFact.GetFalseAnswer(Creature);

                case EncounterKnowledge.Questions.SensesAndMovement:
                    return SenseFact.GetFalseAnswer(Creature);

                default:
                    return DefenseFact.GetFalseAnswer(Creature);
            }
        }

        // The words as a sentence lists them: fire, cold and poison.
        public static string JoinWords(List<string> ListWord)
        {
            string Text = ListWord[0];
            for (int W = 1; W < ListWord.Count; W++)
            {
                if (W == ListWord.Count - 1)
                {
                    Text += " and " + ListWord[W];
                }
                else
                {
                    Text += ", " + ListWord[W];
                }
            }

            return Text;
        }

        private static bool HasAnswer(PlayerCharacter Creature, EncounterKnowledge.Questions Question)
        {
            switch (Question)
            {
                case EncounterKnowledge.Questions.Attacks:
                    return AttackFact.HasAnswer(Creature);

                case EncounterKnowledge.Questions.Defenses:
                    return DefenseFact.HasAnswer(Creature);

                default:
                    return true;
            }
        }
    }
}
