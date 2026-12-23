using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The lines the AI draws for a spell that connects creatures, as a constellation: one after the other, the line that passes through the most hostiles still outside
    /// them. The creatures a line connects take nothing from it, so it ends at an ally, or at a hostile when more of them stand on the way.
    /// </summary>
    public static class SpellLineAI
    {
        /// <summary>The spell aimed along the lines the AI chooses, or as it is when no line passes through a hostile without passing through another creature.</summary>
        public static CastableSpell CreateDrawnAI(PlayerCharacter SpellUser, CastableSpell SpellToCast, int ActionsSpent, int LineCount, int LineFeet)
        {
            Skirmish Fight = SpellUser.Combat.CombatEncounter.Fight;
            SpellAnchorLines Lines = new SpellAnchorLines(SpellUser, LineFeet);
            int Value = 0;
            bool HasBetterLine = true;
            while (HasBetterLine && Lines.ListLine.Count < LineCount)
            {
                HasBetterLine = false;
                SpellAnchorLines BestLines = Lines;
                foreach (SpellAnchor StartAnchor in Lines.GetAnchors())
                {
                    foreach (PlayerCharacter EndCreature in Fight.Bodies)
                    {
                        if (EndCreature.CurrentHP <= 0 || !EncounterAwareness.CanTarget(Fight, SpellUser, EndCreature))
                        {
                            continue;
                        }

                        SpellAnchorLine Option = new SpellAnchorLine(StartAnchor, new SpellAnchor(EndCreature));
                        if (Lines.GetLineError(Option).Length > 0)
                        {
                            continue;
                        }

                        SpellAnchorLines OptionLines = new SpellAnchorLines(Lines);
                        OptionLines.ListLine.Add(Option);
                        int OptionValue = CountHostilesAI(Fight, SpellUser, OptionLines);
                        if (OptionValue > Value && SpellToCast.CreateAimedAlong(OptionLines).GetAimError(ActionsSpent).Length == 0)
                        {
                            Value = OptionValue;
                            BestLines = OptionLines;
                            HasBetterLine = true;
                        }
                    }
                }

                Lines = BestLines;
            }

            if (Lines.ListLine.Count == 0)
            {
                return SpellToCast;
            }

            return SpellToCast.CreateAimedAlong(Lines);
        }

        // How many hostiles stand in the lines without being one of their ends. 0 when another creature does.
        private static int CountHostilesAI(Skirmish Fight, PlayerCharacter SpellUser, SpellAnchorLines Lines)
        {
            SpellDamageArea LineArea = Lines.GetArea(CombatFrame.FrameOf(SpellUser));
            int HostileCount = 0;
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Combatant.CurrentHP <= 0 || Lines.HasAnchor(Combatant) || !LineArea.Contains(Combatant))
                {
                    continue;
                }

                if (!Fight.Relations.IsHostile(SpellUser, Combatant))
                {
                    return 0;
                }

                HostileCount++;
            }

            return HostileCount;
        }
    }
}
