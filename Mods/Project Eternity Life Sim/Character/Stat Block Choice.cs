using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Which creature of a list someone who takes up arms fights like.
    public static class StatBlockChoice
    {
        // The best of the listed creatures that isn't above the level, or the first one. StatBlocks: paths in the bestiary, separated by |.
        public static string GetPath(string StatBlocks, int HighestLevel)
        {
            string BestPath = string.Empty;
            int BestLevel = 0;
            foreach (string StatBlockPath in StatBlocks.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                BestiaryEntry Entry = new BestiaryEntry(StatBlockPath);
                if (BestPath.Length == 0 || (Entry.Level <= HighestLevel && Entry.Level > BestLevel))
                {
                    BestPath = StatBlockPath;
                    BestLevel = Entry.Level;
                }
            }

            return BestPath;
        }

        // Of the characters the players lead.
        public static int GetHighestPlayerLevel()
        {
            int HighestLevel = 1;
            foreach (PlayerCharacter LedCharacter in GuardRules.GetPlayerCharacters())
            {
                HighestLevel = Math.Max(HighestLevel, LedCharacter.Level);
            }

            return HighestLevel;
        }
    }
}
