using System;
using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The characters the residents of a generated village are made from: every file of the Villagers folder, so adding or removing a character there changes who
    // lives in the next worlds.
    public static class VillagerTemplates
    {
        private const string FolderName = "Villagers";

        // The paths under the Characters folder, without their extension, as TownPerson.Template keeps them.
        public static List<string> GetTemplates()
        {
            List<string> ListTemplate = new List<string>();
            string Folder = Path.Combine("Content", "Life Sim", "Characters", FolderName);
            if (Directory.Exists(Folder))
            {
                foreach (string FilePath in Directory.EnumerateFiles(Folder, "*.pec"))
                {
                    ListTemplate.Add(FolderName + "/" + Path.GetFileNameWithoutExtension(FilePath));
                }
            }

            ListTemplate.Sort(StringComparer.OrdinalIgnoreCase);
            return ListTemplate;
        }

        public static bool IsVillager(TownPerson Resident)
        {
            return Resident.Template.StartsWith(FolderName + "/", StringComparison.Ordinal);
        }
    }
}
