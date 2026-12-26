using System.IO;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The file every option of the game is saved in.
    /// </summary>
    public static class OptionsFile
    {
        private const string OptionsFolder = "User data/Profiles/Sorcerer Street/";
        private const string OptionsFileName = "Options.ini";

        /// <summary>
        /// Empty when the option was never saved.
        /// </summary>
        public static string ReadValue(string Header, string Field)
        {
            string SavedValue;
            if (ReadOptions().ReadHeader(Header).TryGetValue(Field, out SavedValue))
            {
                return SavedValue;
            }

            return string.Empty;
        }

        public static void WriteValue(string Header, string Field, string Value)
        {
            IniFile OptionsIni = ReadOptions();
            OptionsIni.SetValue(Header, Field, Value);
            Directory.CreateDirectory(ContentPaths.GetUserPath(OptionsFolder));
            OptionsIni.SaveToFile(ContentPaths.GetUserPath(OptionsFolder + OptionsFileName));
        }

        private static IniFile ReadOptions()
        {
            string OptionsPath = ContentPaths.GetUserPath(OptionsFolder + OptionsFileName);
            if (File.Exists(OptionsPath))
            {
                return IniFile.ReadFromFile(OptionsPath);
            }

            return new IniFile();
        }
    }
}
