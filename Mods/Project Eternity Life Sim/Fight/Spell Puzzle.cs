using System;
using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A spell that shuts a creature in a maze or a room of riddles, until it finds the way out.
    public static class SpellPuzzle
    {
        private const string PerceptionName = "Perception";

        // SkillNames: separated by |. Returns what happened.
        public static string LookForWayOut(Skirmish Fight, ActiveSpell PuzzleSpell, PlayerCharacter ShutCreature, string SkillNames, int SuccessesNeeded)
        {
            string BestSkillName = string.Empty;
            int BestModifier = 0;
            foreach (string SkillName in SkillNames.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                int Modifier = GetModifier(ShutCreature, SkillName);
                if (BestSkillName.Length == 0 || Modifier > BestModifier)
                {
                    BestSkillName = SkillName;
                    BestModifier = Modifier;
                }
            }

            StrikeDegree Degree = PracticeMath.Degree(RandomHelper.Next(20) + 1, BestModifier, 0, PuzzleSpell.DifficultyClass);
            CombatLogLine SearchLine = new CombatLogLine().AddCombatant(ShutCreature).AddText(" looks for the way out with ").AddAction(BestSkillName).AddText(": ");
            Fight.ReportOutcome(SearchLine.AddDegree(Degree).AddText("."));
            int Progress;
            PuzzleSpell.DicPuzzleProgressByCreature.TryGetValue(ShutCreature, out Progress);
            if (Degree == StrikeDegree.Success)
            {
                Progress++;
            }
            else if (Degree == StrikeDegree.CriticalFailure)
            {
                Progress = 0;
            }

            PuzzleSpell.DicPuzzleProgressByCreature[ShutCreature] = Progress;
            if (Degree != StrikeDegree.CriticalSuccess && Progress < SuccessesNeeded)
            {
                return "Still looks for the way out";
            }

            PuzzleSpell.SpellUser.ActiveSpells.EndForCreature(PuzzleSpell, ShutCreature);
            Fight.ReportOutcome(new CombatLogLine().AddCombatant(ShutCreature).AddText(" finds the way out."));
            return "Finds the way out";
        }

        private static int GetModifier(PlayerCharacter ShutCreature, string SkillName)
        {
            if (SkillName == PerceptionName)
            {
                return StealthRules.GetPerceptionModifier(ShutCreature);
            }

            return ShutCreature.Combat.GetSkillCheckModifier(SkillName);
        }
    }
}
