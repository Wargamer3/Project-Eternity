using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the combatants recalled about the kinds of creatures in the fight: what each side believes, for every creature of the kind, and how the attempts of each
    // combatant went. It ends with the fight.
    public sealed class EncounterKnowledge
    {
        public enum Questions : byte { WeakestSave, Attacks, SensesAndMovement, Defenses }

        private readonly List<KnownCreatureFact> ListFact;
        private readonly List<KnowledgeAttempts> ListAttempts;

        public EncounterKnowledge()
        {
            ListFact = new List<KnownCreatureFact>();
            ListAttempts = new List<KnowledgeAttempts>();
        }

        // What those of another fight learned there stays with them.
        public void TakeOver(EncounterKnowledge OtherKnowledge)
        {
            ListFact.AddRange(OtherKnowledge.ListFact);
            ListAttempts.AddRange(OtherKnowledge.ListAttempts);
        }

        // Creatures of the same bestiary entry are of the same kind. Any other character is one of a kind.
        public static bool IsSameKind(PlayerCharacter FirstCreature, PlayerCharacter SecondCreature)
        {
            if (FirstCreature == SecondCreature)
            {
                return true;
            }

            BestiaryEntry FirstEntry = FirstCreature.Combat.Creature;
            BestiaryEntry SecondEntry = SecondCreature.Combat.Creature;
            return FirstEntry != null && SecondEntry != null && FirstEntry.RelativePath.Length > 0 && FirstEntry.RelativePath == SecondEntry.RelativePath;
        }

        // The side believes the last answer it got to the question.
        public void NoteFact(SkirmishSide Side, PlayerCharacter Creature, Questions Question, string Text)
        {
            for (int F = ListFact.Count - 1; F >= 0; F--)
            {
                if (ListFact[F].Side == Side && ListFact[F].Question == Question && IsSameKind(ListFact[F].Creature, Creature))
                {
                    ListFact.RemoveAt(F);
                }
            }

            ListFact.Add(new KnownCreatureFact(Side, Creature, Question, Text));
        }

        // What the side believes about the creature, in the order it learned it.
        public List<string> GetFacts(SkirmishSide Side, PlayerCharacter Creature)
        {
            List<string> ListText = new List<string>();
            foreach (KnownCreatureFact KnownFact in ListFact)
            {
                if (KnownFact.Side == Side && IsSameKind(KnownFact.Creature, Creature))
                {
                    ListText.Add(KnownFact.Text);
                }
            }

            return ListText;
        }

        // The attempts of the learner about the kind of the creature, which start with the first time they are asked for.
        public KnowledgeAttempts GetAttempts(PlayerCharacter Learner, PlayerCharacter Creature)
        {
            foreach (KnowledgeAttempts PastAttempts in ListAttempts)
            {
                if (PastAttempts.Learner == Learner && IsSameKind(PastAttempts.Creature, Creature))
                {
                    return PastAttempts;
                }
            }

            KnowledgeAttempts FirstAttempts = new KnowledgeAttempts(Learner, Creature);
            ListAttempts.Add(FirstAttempts);
            return FirstAttempts;
        }
    }
}
