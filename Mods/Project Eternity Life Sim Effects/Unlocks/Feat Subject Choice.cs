using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The subject of a feat granted by a choice, a slot or a grant, such as the Lore of Additional Lore.
    public static class FeatSubjectChoice
    {
        // A feat is offered while the character can take it for one of the offered subjects; a feat the character has is offered again only when it is repeatable.
        public static bool CanTakeFeat(PlayerCharacter FeatOwner, Feat OfferedFeat, List<string> ListOfferedSubject)
        {
            bool HasOfferedFeat = FeatOwner.HasFeat(OfferedFeat.RelativePath);
            if (!OfferedFeat.HasSubjects())
            {
                return !HasOfferedFeat;
            }

            if (HasOfferedFeat && !OfferedFeat.IsRepeatable)
            {
                return false;
            }

            foreach (string Subject in ListOfferedSubject)
            {
                if (IsSubjectAvailable(FeatOwner, OfferedFeat, Subject))
                {
                    return true;
                }
            }

            return false;
        }

        // A subject the character does not have the feat for yet, that every prerequisite of the feat allows, and is trained in when the feat asks for it, as Assurance does.
        private static bool IsSubjectAvailable(PlayerCharacter FeatOwner, Feat OfferedFeat, string Subject)
        {
            if (FeatOwner.HasFeat(OfferedFeat.RelativePath, Subject))
            {
                return false;
            }

            foreach (UnlockRequirementEvaluator ActivePrerequisite in OfferedFeat.ListPrerequisite)
            {
                ActivePrerequisite.Init(FeatOwner.SharedMapContex);
                if (!ActivePrerequisite.AllowsSubject(Subject))
                {
                    return false;
                }
            }

            if (!OfferedFeat.SubjectMustBeTrained)
            {
                return true;
            }

            return FeatOwner.DicProficiencyLevelByName.TryGetValue(Subject, out ProficiencyLink SubjectProficiency) && SubjectProficiency.ProficiencyRank >= Proficiency.ProficiencyRanks.Trained;
        }

        // Offers the subjects the character does not have the feat for yet, such as the Lores of Additional Lore.
        // Returns true once a subject is selected, with that subject.
        public static bool OfferSubjectChoice(PlayerCharacter FeatOwner, Feat OfferedFeat, List<string> ListOfferedSubject, string SubjectChoiceName, out string SelectedSubject)
        {
            SelectedSubject = FeatOwner.GetLevelUpSelection(SubjectChoiceName);
            if (FeatOwner.IsLevelUpChoiceApplied(SubjectChoiceName))
            {
                return true;
            }

            LevelUpChoice SubjectChoice = new LevelUpChoice(SubjectChoiceName);
            foreach (string Subject in ListOfferedSubject)
            {
                if (IsSubjectAvailable(FeatOwner, OfferedFeat, Subject))
                {
                    SubjectChoice.ListOption.Add(new LevelUpChoiceOption(Subject, Feat.GetSubjectLabel(Subject)));
                }
            }

            FeatOwner.OfferLevelUpChoice(SubjectChoice);
            if (!SubjectChoice.Allows(SelectedSubject))
            {
                return false;
            }

            FeatOwner.RecordAppliedLevelUpChoice(SubjectChoiceName);
            return true;
        }
    }
}
