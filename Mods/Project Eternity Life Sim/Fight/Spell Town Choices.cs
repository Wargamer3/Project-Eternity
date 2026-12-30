using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The towns of the world, offered as the options of a cast under their names.
    public static class SpellTownChoices
    {
        public static List<string> GetNames()
        {
            List<string> ListName = new List<string>();
            if (TownLife.Book == null)
            {
                return ListName;
            }

            foreach (TownRecord WorldTown in TownLife.Book.Towns)
            {
                SpellItemChoices.AddName(ListName, WorldTown.Name);
            }

            return ListName;
        }

        // Null when no town has the name.
        public static TownRecord Find(string OptionName)
        {
            int Rank = GetNames().IndexOf(OptionName);
            if (Rank < 0)
            {
                return null;
            }

            return TownLife.Book.Towns[Rank];
        }
    }
}
