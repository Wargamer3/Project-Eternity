using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell an action has its user cast, as the effect that asks for it describes it (SpellHeldCastFollowUp).
    public sealed class SpellHeldCastRules
    {
        public enum Recipients { Target, SpellUser, SpellUserAndAlly, AnotherCreature }

        public readonly List<string> ListSpellPath;
        // The spell whose slot is spent instead of that of the spell cast. Empty for its own.
        public string SpentSpellPath;
        // Any prepared spell of this rank or more is spent instead, the weakest one first. 0 for the slot of the spell.
        public int SpentMinimumRank;
        // The circumstance penalty of its target to the save against it.
        public int SavePenalty;
        // The spell comes with the cast it follows: it has its rank and spends nothing.
        public bool SpendsNothing;
        public int ActionsSpent;
        // The results of the Strike, or of the save, on which it is cast, and those on which its slot is spent for nothing.
        public string When;
        public string LostWhen;
        public Recipients Recipient;
        // The target has the result of the Strike as that of its save: a failure for a hit, and a critical failure for a critical hit.
        public bool GivesStrikeResult;
        public bool LeavesOutGestures;
        public bool SpendsReaction;

        public SpellHeldCastRules(string SpellPaths)
        {
            ListSpellPath = new List<string>(SpellPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
            SpentSpellPath = string.Empty;
            When = string.Empty;
            LostWhen = string.Empty;
        }
    }
}
