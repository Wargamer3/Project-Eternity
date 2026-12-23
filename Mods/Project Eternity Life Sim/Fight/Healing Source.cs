using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell that restores Hit Points to a creature, for what changes its healing: its spell, its traits, the rank it was cast at and its DC.
    public sealed class HealingSource
    {
        public readonly ActiveSpell SourceSpell;
        public readonly List<string> ListTraitPath;
        public readonly int DifficultyClass;

        public HealingSource(ActiveSpell SourceSpell, List<string> ListTraitPath, int DifficultyClass)
        {
            this.SourceSpell = SourceSpell;
            this.ListTraitPath = ListTraitPath;
            this.DifficultyClass = DifficultyClass;
        }

        // True when the healing has one of the traits, separated by |, or when none is asked for.
        public bool HasOneTrait(string TraitPaths)
        {
            if (TraitPaths.Length == 0)
            {
                return true;
            }

            foreach (string TraitPath in TraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (SaveEffect.HasTraitName(ListTraitPath, TraitPath))
                {
                    return true;
                }
            }

            return false;
        }

        // True when the healing comes from one of the spells, separated by |, or when none is asked for.
        public bool IsOneSpell(string SpellPaths)
        {
            return SpellPaths.Length == 0 || Array.IndexOf(SpellPaths.Split('|', StringSplitOptions.TrimEntries), SourceSpell.CastSpell.RelativePath) >= 0;
        }
    }
}
