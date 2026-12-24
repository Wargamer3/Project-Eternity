using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// What a spell or an action leaves its user with once everything it did is over, as a last blow that spends a rage: the lasting spells that end, the conditions it
    /// gets, and the end of its turn.
    /// </summary>
    public sealed class SpellUserAftermath
    {
        public readonly List<string> ListEndedSpellPath;
        public readonly List<RollCondition> ListCondition;
        // It has no action left for its turn.
        public bool EndsTurn;

        public SpellUserAftermath()
        {
            ListEndedSpellPath = new List<string>();
            ListCondition = new List<RollCondition>();
        }

        public void Clear()
        {
            ListEndedSpellPath.Clear();
            ListCondition.Clear();
            EndsTurn = false;
        }

        public void Apply(PlayerCharacter SpellUser)
        {
            if (EndsTurn)
            {
                SpellUser.Combat.LoseRemainingActions();
            }

            foreach (RollCondition LeftCondition in ListCondition)
            {
                SpellUser.Combat.TakeCondition(LeftCondition, SpellUser);
            }

            // A spell that acts as it ends takes the context this belongs to over.
            foreach (string EndedSpellPath in new List<string>(ListEndedSpellPath))
            {
                SpellUser.ActiveSpells.EndOwnSpells(EndedSpellPath);
            }
        }
    }
}
