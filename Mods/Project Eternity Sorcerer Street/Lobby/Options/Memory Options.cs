using Microsoft.Xna.Framework.Content;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// How much of the creatures and cards stays in memory. Low loads them when they are needed. High keeps all of them ready.
    /// </summary>
    public static class MemoryOptions
    {
        public enum MemoryUses { Low, High }

        private const string MemoryHeader = "Memory";
        private const string UseField = "Use";

        public static MemoryUses SelectedMemoryUse = MemoryUses.Low;

        public static void ChooseMemoryUse(MemoryUses NewMemoryUse)
        {
            SelectedMemoryUse = NewMemoryUse;
            OptionsFile.WriteValue(MemoryHeader, UseField, NewMemoryUse.ToString());
        }

        /// <summary>
        /// Where the cards of a profile load their illustrations, or null when each screen loads the ones it shows.
        /// </summary>
        public static ContentManager GetProfileCardContent(ContentManager ProfileContent)
        {
            if (SelectedMemoryUse == MemoryUses.High)
            {
                return ProfileContent;
            }

            return null;
        }

        public static void LoadOptions()
        {
            SelectedMemoryUse = MemoryUses.Low;
            if (OptionsFile.ReadValue(MemoryHeader, UseField) == MemoryUses.High.ToString())
            {
                SelectedMemoryUse = MemoryUses.High;
            }
        }
    }
}
