using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The class DC of a creature, which the saves against its critical specializations are made against.
    public static class ClassDifficulty
    {
        private const int UntrainedDC = 10;

        // The highest of its class DCs, as for a character with the dedication of a second class.
        public static int GetClassDC(PlayerCharacter Creature)
        {
            if (Creature.MasterStatistics.SharesSpellcasting)
            {
                return Creature.Combat.Owner.Combat.GetBestSpellDifficultyClass();
            }

            int HighestDC = UntrainedDC;
            foreach (ProficiencyLink OwnedProficiency in Creature.DicProficiencyLevelByName.Values)
            {
                if (OwnedProficiency.LinkedProficiency.Category == Proficiency.ProficiencyCategories.ClassDC && OwnedProficiency.ProficiencyRank > Proficiency.ProficiencyRanks.None)
                {
                    HighestDC = Math.Max(HighestDC, OwnedProficiency.GetValue(Creature));
                }
            }

            return HighestDC;
        }

        // The DC of a save against an item: its own, or the class DC or spell DC of the character using it when the rules of the world allow it and it is higher.
        // A bestiary creature uses its items with the printed DC.
        public static int GetItemDC(PlayerCharacter ItemUser, int ItemDC)
        {
            if (!LifeSimCharacterParams.Rules.ItemsUseCharacterDC || ItemUser.Combat.Creature != null)
            {
                return ItemDC;
            }

            return Math.Max(ItemDC, Math.Max(GetClassDC(ItemUser), ItemUser.Combat.GetBestSpellDifficultyClass()));
        }
    }
}
