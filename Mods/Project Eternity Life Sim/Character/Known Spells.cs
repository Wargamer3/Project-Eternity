using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spells a character knows, from what its class, feats and traits grant, each with the source it casts it from. They are read again from nothing with the other unlocks.
    public sealed class KnownSpells
    {
        private readonly List<KnownSpell> ListKnownSpell;
        private bool SpellGranted;

        public KnownSpells()
        {
            ListKnownSpell = new List<KnownSpell>();
        }

        public void Clear()
        {
            ListKnownSpell.Clear();
            SpellGranted = false;
        }

        // The character knows the spell from the source, at the rank when the rank is above 0, such as a spell added to a repertoire.
        // A spell already known from the source only gains the rank.
        public void Learn(Spell LearnedSpell, string SourceName, int Rank)
        {
            KnownSpell SourceSpell = null;
            foreach (KnownSpell OwnedSpell in ListKnownSpell)
            {
                if (string.Equals(OwnedSpell.LearnedSpell.RelativePath, LearnedSpell.RelativePath, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(OwnedSpell.SourceName, SourceName, StringComparison.OrdinalIgnoreCase))
                {
                    SourceSpell = OwnedSpell;
                }
            }

            if (SourceSpell == null)
            {
                SourceSpell = new KnownSpell(LearnedSpell, SourceName);
                ListKnownSpell.Add(SourceSpell);
                SpellGranted = true;
            }

            if (Rank > 0 && !SourceSpell.IsKnownAtRank(Rank))
            {
                SourceSpell.ListKnownRank.Add(Rank);
            }
        }

        // The character knows the spell from the source as an innate spell, cast at the rank a number of times a day.
        public void LearnInnate(Spell LearnedSpell, string SourceName, int InnateRank, int InnateUsesPerDay)
        {
            Learn(LearnedSpell, SourceName, 0);
            foreach (KnownSpell SourceSpell in GetSpellsFromSource(SourceName))
            {
                if (string.Equals(SourceSpell.LearnedSpell.RelativePath, LearnedSpell.RelativePath, StringComparison.OrdinalIgnoreCase))
                {
                    SourceSpell.IsInnate = true;
                    SourceSpell.InnateRank = InnateRank;
                    SourceSpell.InnateUsesPerDay = InnateUsesPerDay;
                }
            }
        }

        // True when a spell was granted since the last pass, so the unlocks are read again for what knowing it gives.
        public bool CompletePass()
        {
            bool HasChanges = SpellGranted;
            SpellGranted = false;
            return HasChanges;
        }

        // SpellPath is the spell's path under Life Sim/Spells, without the extension.
        public bool Knows(string SpellPath)
        {
            foreach (KnownSpell OwnedSpell in ListKnownSpell)
            {
                if (string.Equals(OwnedSpell.LearnedSpell.RelativePath, SpellPath, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        // The first entry of a spell the character knows.
        public KnownSpell GetKnownSpell(string SpellPath)
        {
            foreach (KnownSpell OwnedSpell in ListKnownSpell)
            {
                if (string.Equals(OwnedSpell.LearnedSpell.RelativePath, SpellPath, StringComparison.OrdinalIgnoreCase))
                {
                    return OwnedSpell;
                }
            }

            return null;
        }

        // The spells the character knows from the source, such as the repertoire of Sorcerer Spellcasting.
        public List<KnownSpell> GetSpellsFromSource(string SourceName)
        {
            List<KnownSpell> ListSourceSpell = new List<KnownSpell>();
            foreach (KnownSpell OwnedSpell in ListKnownSpell)
            {
                if (string.Equals(OwnedSpell.SourceName, SourceName, StringComparison.OrdinalIgnoreCase))
                {
                    ListSourceSpell.Add(OwnedSpell);
                }
            }

            return ListSourceSpell;
        }

        // The spell known from the source becomes a signature spell.
        public void MakeSignature(string SpellPath, string SourceName)
        {
            foreach (KnownSpell OwnedSpell in GetSpellsFromSource(SourceName))
            {
                if (string.Equals(OwnedSpell.LearnedSpell.RelativePath, SpellPath, StringComparison.OrdinalIgnoreCase))
                {
                    OwnedSpell.IsSignature = true;
                }
            }
        }

        // The spell known from the source becomes a psi cantrip.
        public void MakePsiCantrip(string SpellPath, string SourceName)
        {
            foreach (KnownSpell OwnedSpell in GetSpellsFromSource(SourceName))
            {
                if (string.Equals(OwnedSpell.LearnedSpell.RelativePath, SpellPath, StringComparison.OrdinalIgnoreCase))
                {
                    OwnedSpell.IsPsiCantrip = true;
                }
            }
        }

        // True when the character knows the spell as a psi cantrip from one of its sources.
        public bool IsPsiCantrip(string SpellPath)
        {
            foreach (KnownSpell OwnedSpell in ListKnownSpell)
            {
                if (OwnedSpell.IsPsiCantrip && string.Equals(OwnedSpell.LearnedSpell.RelativePath, SpellPath, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        public bool KnowsSpellWithTrait(string TraitPath)
        {
            foreach (KnownSpell OwnedSpell in ListKnownSpell)
            {
                if (OwnedSpell.LearnedSpell.HasTrait(TraitPath))
                {
                    return true;
                }
            }

            return false;
        }

        // A spell known from several sources counts once.
        public int CountSpellsOfType(Spell.SpellTypes SpellType)
        {
            List<string> ListCountedPath = new List<string>();
            foreach (KnownSpell OwnedSpell in ListKnownSpell)
            {
                if (OwnedSpell.LearnedSpell.SpellType == SpellType && !ListCountedPath.Contains(OwnedSpell.LearnedSpell.RelativePath))
                {
                    ListCountedPath.Add(OwnedSpell.LearnedSpell.RelativePath);
                }
            }

            return ListCountedPath.Count;
        }

        // A copy: reading what a spell gives can grant other spells.
        public List<KnownSpell> GetSpells()
        {
            return new List<KnownSpell>(ListKnownSpell);
        }

        public void CopyFrom(KnownSpells Source)
        {
            ListKnownSpell.Clear();
            ListKnownSpell.AddRange(Source.ListKnownSpell);
        }
    }
}
