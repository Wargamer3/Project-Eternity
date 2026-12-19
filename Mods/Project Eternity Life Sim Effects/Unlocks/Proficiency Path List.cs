using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The proficiencies a choice offers: its listed paths, then every proficiency of its categories, such as every Lore.
    public static class ProficiencyPathList
    {
        public static List<string> GetOfferedPaths(string ProficiencyPaths, string ProficiencyCategories)
        {
            List<string> ListOfferedPath = new List<string>(ProficiencyPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
            List<Proficiency.ProficiencyCategories> ListCategory = new List<Proficiency.ProficiencyCategories>();
            foreach (string CategoryName in ProficiencyCategories.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                ListCategory.Add(Enum.Parse<Proficiency.ProficiencyCategories>(CategoryName));
            }

            foreach (string CategoryPath in LifeSimCharacterParams.GetProficiencyPathsInCategories(ListCategory))
            {
                if (!ListOfferedPath.Contains(CategoryPath))
                {
                    ListOfferedPath.Add(CategoryPath);
                }
            }

            return ListOfferedPath;
        }
    }
}
