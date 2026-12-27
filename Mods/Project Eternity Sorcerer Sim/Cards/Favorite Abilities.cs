using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// Every ability a favorite creature can learn, in the order they are offered. A file of the content lists them.
    /// </summary>
    public static class FavoriteAbilities
    {
        private const string AbilitiesPath = "Content/Sorcerer Sim/Favorite Abilities.ini";

        public static readonly List<FavoriteAbility> ListAbility = ReadAbilities();

        private static List<FavoriteAbility> ReadAbilities()
        {
            IniFile IniAbilities = IniFile.ReadFromFile(AbilitiesPath);
            List<FavoriteAbility> ListReadAbility = new List<FavoriteAbility>();
            foreach (string AbilityName in IniAbilities.ReadAllKeys())
            {
                ListReadAbility.Add(new FavoriteAbility(AbilityName, IniAbilities.ReadHeader(AbilityName)));
            }

            return ListReadAbility;
        }

        public static FavoriteAbility GetAbility(string Name)
        {
            foreach (FavoriteAbility OfferedAbility in ListAbility)
            {
                if (OfferedAbility.Name == Name)
                {
                    return OfferedAbility;
                }
            }

            return null;
        }
    }
}
