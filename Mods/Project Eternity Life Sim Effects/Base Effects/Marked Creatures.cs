using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creatures the lasting casts of a character keep a mark on, for the effects of its Strikes against them.
    public static class MarkedCreatures
    {
        // Those of the casts shared with the character count too. For the AI, a cast it weighs keeps the marks its success would give (ActiveSpell.ListAIExpectedMark).
        public static List<PlayerCharacter> GetMarkedCreatures(LifeSimBattleContext BattleContext, string SpellPath, string MarkName)
        {
            List<PlayerCharacter> ListMarkedCreature = new List<PlayerCharacter>();
            StrikeRoll Roll = BattleContext.Roll;
            if (Roll != null && Roll.AIPreviewedSpell != null && Roll.AIPreviewedSpell.ListAIExpectedMark.Contains(MarkName) && Roll.AIPreviewedSpell.IsCastAt(SpellPath, BattleContext.Opponent))
            {
                ListMarkedCreature.Add(BattleContext.Opponent);
            }

            foreach (ActiveSpell MarkingSpell in BattleContext.Self.ActiveSpells.GetLastingCasts(SpellPath))
            {
                foreach (CreatureMark ActiveMark in MarkingSpell.GetMarks())
                {
                    if (ActiveMark.MarkName == MarkName && !ListMarkedCreature.Contains(ActiveMark.Creature))
                    {
                        ListMarkedCreature.Add(ActiveMark.Creature);
                    }
                }
            }

            return ListMarkedCreature;
        }

        // Two creatures of the same bestiary entry.
        public static bool IsSameKind(PlayerCharacter FirstCreature, PlayerCharacter SecondCreature)
        {
            BestiaryEntry FirstEntry = FirstCreature.Combat.Creature;
            BestiaryEntry SecondEntry = SecondCreature.Combat.Creature;
            if (FirstEntry == null || SecondEntry == null || FirstEntry.RelativePath.Length == 0)
            {
                return false;
            }

            return string.Equals(FirstEntry.RelativePath, SecondEntry.RelativePath, StringComparison.OrdinalIgnoreCase);
        }
    }
}
