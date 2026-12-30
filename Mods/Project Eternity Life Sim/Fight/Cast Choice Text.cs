using System;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The parts of an option of a cast. One made of two choices has the first before a colon, as "When you are hurt: Strike", and the menus ask for one after the other. A choice that
    // is a path, as a creature or a spell, shows its name.
    public static class CastChoiceText
    {
        private const string Separator = ": ";

        // The first of two choices. Empty for an option with only one.
        public static string GetGroup(string CastChoice)
        {
            int SeparatorIndex = CastChoice.IndexOf(Separator, StringComparison.Ordinal);
            if (SeparatorIndex < 0)
            {
                return string.Empty;
            }

            return CastChoice.Substring(0, SeparatorIndex);
        }

        // The second of two choices, or the only one.
        public static string GetOption(string CastChoice)
        {
            int SeparatorIndex = CastChoice.IndexOf(Separator, StringComparison.Ordinal);
            if (SeparatorIndex < 0)
            {
                return CastChoice;
            }

            return CastChoice.Substring(SeparatorIndex + Separator.Length);
        }

        public static string Join(string Group, string Option)
        {
            return Group + Separator + Option;
        }

        public static string GetShownOption(string CastChoice)
        {
            return Path.GetFileName(GetOption(CastChoice));
        }
    }
}
