using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spells a character knows, from what its class, feats and traits grant, each with the source it casts it from. They are read again from nothing with the other unlocks.
    public sealed class KnownSpells
    {
        private readonly List<KnownSpell> ListKnownSpell;
        // How many times the innate spells of a pool are cast in a day, by what adds them.
        private readonly Dictionary<string, Dictionary<string, int>> DicUsesBySpellPathsByPoolName;
        private bool SpellGranted;

        public KnownSpells()
        {
            ListKnownSpell = new List<KnownSpell>();
            DicUsesBySpellPathsByPoolName = new Dictionary<string, Dictionary<string, int>>(StringComparer.OrdinalIgnoreCase);
        }

        public void Clear()
        {
            ListKnownSpell.Clear();
            DicUsesBySpellPathsByPoolName.Clear();
            SpellGranted = false;
        }

        // The character knows the spell from the source, at the rank when the rank is above 0, such as a spell added to a repertoire.
        // A spell already known from the source only gains the rank.
        public void Learn(Spell LearnedSpell, string SourceName, int Rank)
        {
            KnownSpell SourceSpell = null;
            foreach (KnownSpell OwnedSpell in ListKnownSpell)
            {
                bool IsSameSpell = string.Equals(OwnedSpell.LearnedSpell.RelativePath, LearnedSpell.RelativePath, StringComparison.OrdinalIgnoreCase);
                if (IsSameSpell && OwnedSpell.InnateRules == null && string.Equals(OwnedSpell.SourceName, SourceName, StringComparison.OrdinalIgnoreCase))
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
                if (SourceSpell.InnateRules == null && string.Equals(SourceSpell.LearnedSpell.RelativePath, LearnedSpell.RelativePath, StringComparison.OrdinalIgnoreCase))
                {
                    SourceSpell.IsInnate = true;
                    SourceSpell.InnateRank = InnateRank;
                    SourceSpell.InnateUsesPerDay = InnateUsesPerDay;
                }
            }
        }

        // The character knows the spell as an innate spell of a pool, beside the same spell of its class or of another pool. One it already has from the pool rises to the
        // rank, and is cast as this one says.
        public void LearnFromPool(Spell LearnedSpell, string SourceName, int InnateRank, InnateSpellRules PoolRules)
        {
            foreach (KnownSpell OwnedSpell in ListKnownSpell)
            {
                bool IsSameSpell = string.Equals(OwnedSpell.LearnedSpell.RelativePath, LearnedSpell.RelativePath, StringComparison.OrdinalIgnoreCase);
                if (IsSameSpell && OwnedSpell.InnateRules != null && string.Equals(OwnedSpell.InnateRules.PoolName, PoolRules.PoolName, StringComparison.OrdinalIgnoreCase))
                {
                    if (InnateRank > OwnedSpell.InnateRank)
                    {
                        OwnedSpell.InnateRank = InnateRank;
                        OwnedSpell.InnateRules = PoolRules;
                    }

                    return;
                }
            }

            KnownSpell PoolSpell = new KnownSpell(LearnedSpell, SourceName);
            PoolSpell.IsInnate = true;
            PoolSpell.InnateRank = InnateRank;
            PoolSpell.InnateRules = PoolRules;
            ListKnownSpell.Add(PoolSpell);
            SpellGranted = true;
        }

        // SpellPaths: the spells that come with these uses. The unlocks are read several times: each one counts once.
        public void SetPoolUses(string PoolName, string SpellPaths, int Uses)
        {
            Dictionary<string, int> DicUsesBySpellPaths;
            if (!DicUsesBySpellPathsByPoolName.TryGetValue(PoolName, out DicUsesBySpellPaths))
            {
                DicUsesBySpellPaths = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                DicUsesBySpellPathsByPoolName.Add(PoolName, DicUsesBySpellPaths);
            }

            DicUsesBySpellPaths[SpellPaths] = Uses;
        }

        // How many times the spells of the pool can be cast in a day, all together. 0 for spells cast at will.
        public int GetPoolUses(string PoolName)
        {
            int PoolUses = 0;
            Dictionary<string, int> DicUsesBySpellPaths;
            if (DicUsesBySpellPathsByPoolName.TryGetValue(PoolName, out DicUsesBySpellPaths))
            {
                foreach (int Uses in DicUsesBySpellPaths.Values)
                {
                    PoolUses += Uses;
                }
            }

            return PoolUses;
        }

        // The entry that took the place of one the character had before its spells were learned again: the same spell of the same source and pool. When it lost that one,
        // or for a spell it didn't know then, the first entry of the spell. Null for a spell it doesn't know.
        public KnownSpell GetCurrentEntry(string SpellPath, KnownSpell EarlierEntry)
        {
            if (EarlierEntry == null)
            {
                return GetKnownSpell(SpellPath);
            }

            foreach (KnownSpell OwnedSpell in ListKnownSpell)
            {
                if (OwnedSpell.IsSameWay(EarlierEntry))
                {
                    return OwnedSpell;
                }
            }

            return GetKnownSpell(SpellPath);
        }

        // True when the day decides some of the innate spells.
        public bool HasDrawnSpells()
        {
            foreach (KnownSpell OwnedSpell in ListKnownSpell)
            {
                if (OwnedSpell.InnateRules != null && OwnedSpell.InnateRules.IsDrawn)
                {
                    return true;
                }
            }

            return false;
        }

        public bool KnowsInnately(string SpellPath, string SourceName)
        {
            foreach (KnownSpell OwnedSpell in GetSpellsFromSource(SourceName))
            {
                if (OwnedSpell.IsInnate && string.Equals(OwnedSpell.LearnedSpell.RelativePath, SpellPath, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        // The ways the character has to cast the spell: once from its class or its other sources, then each innate one that has a cast left.
        public List<KnownSpell> GetWaysToCast(string SpellPath, PlayerCharacter SpellUser)
        {
            List<KnownSpell> ListWay = new List<KnownSpell>();
            foreach (KnownSpell OwnedSpell in ListKnownSpell)
            {
                if (!string.Equals(OwnedSpell.LearnedSpell.RelativePath, SpellPath, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (OwnedSpell.IsInnate)
                {
                    if (OwnedSpell.HasInnateUseLeft(SpellUser))
                    {
                        ListWay.Add(OwnedSpell);
                    }
                }
                else if (ListWay.Count == 0 || ListWay[0].IsInnate)
                {
                    ListWay.Insert(0, OwnedSpell);
                }
            }

            return ListWay;
        }

        // The way the character casts the spell when it doesn't choose one: an innate cast that costs nothing more, at the highest rank, before a slot. A cantrip is cast
        // as its class casts it. Null for a spell it doesn't know.
        public KnownSpell GetSpellToCast(string SpellPath, PlayerCharacter SpellUser)
        {
            KnownSpell ChosenSpell = null;
            foreach (KnownSpell Way in GetWaysToCast(SpellPath, SpellUser))
            {
                if (!Way.IsInnate && Way.LearnedSpell.SpellType != Spell.SpellTypes.Spell)
                {
                    return Way;
                }

                if (ChosenSpell == null || (Way.IsInnate && (!ChosenSpell.IsInnate || Way.InnateRank > ChosenSpell.InnateRank)))
                {
                    ChosenSpell = Way;
                }
            }

            if (ChosenSpell == null)
            {
                return GetKnownSpell(SpellPath);
            }

            return ChosenSpell;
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

        // The first entry of a spell the character knows, one of its class before an innate one.
        public KnownSpell GetKnownSpell(string SpellPath)
        {
            KnownSpell InnateSpell = null;
            foreach (KnownSpell OwnedSpell in ListKnownSpell)
            {
                if (!string.Equals(OwnedSpell.LearnedSpell.RelativePath, SpellPath, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (!OwnedSpell.IsInnate)
                {
                    return OwnedSpell;
                }

                if (InnateSpell == null)
                {
                    InnateSpell = OwnedSpell;
                }
            }

            return InnateSpell;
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
            DicUsesBySpellPathsByPoolName.Clear();
            foreach (KeyValuePair<string, Dictionary<string, int>> SourcePool in Source.DicUsesBySpellPathsByPoolName)
            {
                DicUsesBySpellPathsByPoolName.Add(SourcePool.Key, new Dictionary<string, int>(SourcePool.Value, StringComparer.OrdinalIgnoreCase));
            }
        }
    }
}
