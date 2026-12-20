using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class Activities
    {
        readonly Skirmish Field;

        public Activities(Skirmish Field)
        {
            this.Field = Field;
        }

        internal EncounterStrikePair BeginUnarmedStrikePair(PlayerCharacter Attacker, PlayerCharacter FirstTarget, PlayerCharacter SecondTarget, UnarmedStrikePair Pair,
            string Activity, int ActionCost, int FirstNatural, int SecondNatural, int FirstDieFace, int SecondDieFace, bool FirstLethal, bool SecondLethal, string StrikePairPath)
        {
            return BeginAugmentedStrikePair(Attacker, FirstTarget, SecondTarget, Pair, Activity, ActionCost, FirstNatural, SecondNatural,
                FirstDieFace, SecondDieFace, FirstLethal, SecondLethal, null, null, StrikePairPath);
        }

        internal EncounterStrikePair BeginAugmentedStrikePair(PlayerCharacter Attacker, PlayerCharacter FirstTarget, PlayerCharacter SecondTarget, UnarmedStrikePair Pair,
            string Activity, int ActionCost, int FirstNatural, int SecondNatural, int FirstDieFace, int SecondDieFace, bool FirstLethal, bool SecondLethal,
            StrikeAugmentation FirstAugmentation, StrikeAugmentation SecondAugmentation, string StrikePairPath, IReadOnlyList<string> ListSpellTraitPath = null)
        {
            if (Attacker.Combat.ActionsLeft < ActionCost || (Pair.Flourish && !TryFlourish(Attacker)))
            {
                return null;
            }

            SpellResistanceBypass Bypass = null;
            if (ListSpellTraitPath == null)
            {
                // Each Strike reveals its attacker as it is rolled.
                Attacker.Combat.SpendStealthyEncounterActions(ActionCost);
            }
            else
            {
                Bypass = Attacker.Combat.SpendSpellActions(ActionCost, ListSpellTraitPath, false);
            }
            return new EncounterStrikePair(Field, Attacker, FirstTarget, SecondTarget, Pair.Attack, FirstNatural, SecondNatural, FirstDieFace, SecondDieFace, Activity, FirstLethal,
                SecondLethal, FirstAugmentation, SecondAugmentation, StrikePairPath, Bypass);
        }

        public void Reload(PlayerCharacter Combatant)
        {
            if (Combatant == null || Combatant.Combat.ActionsLeft < 1)
            {
                return;
            }

            Combatant.Combat.SpendEncounterActions(1);
            Combatant.Combat.Loaded = true;
            Field.LastResult = "Reloaded.";
        }

        internal bool TryFlourish(PlayerCharacter Who)
        {
            if (Who == null || Who.Combat.FlourishUsed)
            {
                Field.LastResult = "Flourish already used.";
                return false;
            }

            Who.Combat.FlourishUsed = true;
            return true;
        }

    }
}
