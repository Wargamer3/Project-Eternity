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
    }
}
