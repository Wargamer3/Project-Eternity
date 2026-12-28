using System;
using System.Collections.Generic;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// What the levels of a body let its sorcerer choose: attributes, skills and feats. A choice can be made again at any time.
    /// </summary>
    public sealed class Growth
    {
        // Ends the name of a feat that is only listed so far, and does nothing.
        private const string UnfinishedFeatMark = "(placeholder)";

        private readonly PlayerCharacter Body;
        public readonly List<LevelUpChoice> ListChoice;
        public bool HasChanges;

        public Growth(PlayerCharacter Body)
        {
            this.Body = Body;
            ListChoice = new List<LevelUpChoice>();
            LifeSimCharacterParams.FeatCatalog.Prepare();
        }

        // The feats are read once for every character, and listing them before the end would stop the game.
        public static bool IsReady()
        {
            return LifeSimCharacterParams.FeatCatalog.IsRead();
        }

        // What is still to be chosen comes first. A choice typed as a text has no list to choose from.
        public void ListChoices()
        {
            ListChoice.Clear();
            List<LevelUpChoice> ListMadeChoice = new List<LevelUpChoice>();
            foreach (LevelUpChoice OfferedChoice in Body.GetLevelUpChoices())
            {
                LevelUpChoice ShownChoice = GetFinishedChoice(OfferedChoice);
                if (ShownChoice.ListOption.Count == 0)
                {
                    continue;
                }

                if (IsMade(ShownChoice))
                {
                    ListMadeChoice.Add(ShownChoice);
                }
                else
                {
                    ListChoice.Add(ShownChoice);
                }
            }

            ListChoice.AddRange(ListMadeChoice);
        }

        // The same choice with only what works.
        private static LevelUpChoice GetFinishedChoice(LevelUpChoice OfferedChoice)
        {
            LevelUpChoice FinishedChoice = new LevelUpChoice(OfferedChoice.Name);
            foreach (LevelUpChoiceOption OfferedOption in OfferedChoice.ListOption)
            {
                if (!OfferedOption.Label.EndsWith(UnfinishedFeatMark, StringComparison.Ordinal))
                {
                    FinishedChoice.ListOption.Add(OfferedOption);
                }
            }

            return FinishedChoice;
        }

        public bool IsMade(LevelUpChoice CheckedChoice)
        {
            return !string.IsNullOrEmpty(Body.GetLevelUpSelection(CheckedChoice.Name));
        }

        public string GetSelection(LevelUpChoice CheckedChoice)
        {
            return Body.GetLevelUpSelection(CheckedChoice.Name);
        }

        public void Choose(LevelUpChoice ChangedChoice, LevelUpChoiceOption ChosenOption)
        {
            Body.SetLevelUpSelection(ChangedChoice, ChosenOption.Value);
            Body.UpdateStats();
            Body.HealthRecovery.RecoverFully();
            HasChanges = true;
        }

        // Empty for something else than a feat.
        public static string GetDescription(LevelUpChoiceOption DescribedOption)
        {
            Feat DescribedFeat = LifeSimCharacterParams.FeatCatalog.GetFeat(DescribedOption.Value);
            if (DescribedFeat == null)
            {
                return string.Empty;
            }

            return DescribedFeat.Description;
        }
    }
}
