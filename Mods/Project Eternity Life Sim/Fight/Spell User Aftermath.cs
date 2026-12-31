using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// What a spell or an action leaves its user with once everything it did is over, as a last blow that spends a rage: the lasting spells that end, the conditions it
    /// gets, the actions it saves on its next one, and the end of its turn.
    /// </summary>
    public sealed class SpellUserAftermath
    {
        public readonly List<string> ListEndedSpellPath;
        public readonly List<RollCondition> ListCondition;
        // It has no action left for its turn.
        public bool EndsTurn;
        // The next capability it uses that has all these traits costs that many fewer actions.
        public readonly List<string> ListDiscountedTraitPath;
        public int DiscountedActions;
        // It lets every other creature of the fight act before it.
        public bool GoesLast;

        public SpellUserAftermath()
        {
            ListEndedSpellPath = new List<string>();
            ListCondition = new List<RollCondition>();
            ListDiscountedTraitPath = new List<string>();
        }

        public void Clear()
        {
            ListEndedSpellPath.Clear();
            ListCondition.Clear();
            EndsTurn = false;
            ListDiscountedTraitPath.Clear();
            DiscountedActions = 0;
            GoesLast = false;
        }

        public void Apply(PlayerCharacter SpellUser)
        {
            if (EndsTurn)
            {
                SpellUser.Combat.LoseRemainingActions();
            }

            if (DiscountedActions > 0)
            {
                SpellUser.Combat.PrepareCapabilityActionDiscount(ListDiscountedTraitPath, DiscountedActions);
            }

            if (GoesLast)
            {
                SpellUser.Combat.CombatEncounter.Fight.GoLast(SpellUser);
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
