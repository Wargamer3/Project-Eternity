using System;
using System.IO;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The slots a prepared caster fills during its daily preparations, from the slots its source of slot spells gives every day.
    // A slot spell or a cantrip of a prepared source is cast only from a slot it is prepared in, at the rank of that slot.
    public sealed class PreparedSpells
    {
        private readonly PlayerCharacter Character;
        private readonly List<PreparedSpellSlot> ListSlot;
        // The prepared spells, loaded for this character: the spells of the catalog are shared by every character.
        private readonly Dictionary<string, Spell> DicPreparedSpellByPath;
        // The rank of the slot the daily preparations put into the prepared staff for as many more charges. 0 for none.
        public int StaffChargeRank;

        public PreparedSpells(PlayerCharacter Character)
        {
            this.Character = Character;
            ListSlot = new List<PreparedSpellSlot>();
            DicPreparedSpellByPath = new Dictionary<string, Spell>(StringComparer.OrdinalIgnoreCase);
        }

        // True when the source the character casts its slot spells from prepares them in its slots.
        public bool PreparesSlotSpells()
        {
            CharacterCombat Combat = Character.Combat;
            return Combat.HasSlotSpellcastingSource() && Combat.HasSpellcastingSource(Combat.SlotSpellcastingSourceName)
                && Combat.GetSpellcastingSource(Combat.SlotSpellcastingSourceName).Preparation != SpellcastingSource.Preparations.Spontaneous;
        }

        // Daily preparations: the slots follow the slots the character has every day. Each slot keeps the plan of the slot of the same rank and list it replaces,
        // a slot without a plan gets one chosen for it, and every slot prepares its plan and is available again.
        // Returns true when the prepared spells changed, so the character reads again what they give, such as their capabilities.
        public bool Prepare()
        {
            List<string> ListPreviousPath = GetPreparedSpellPaths();
            List<PreparedSpellSlot> ListPreviousSlot = new List<PreparedSpellSlot>(ListSlot);
            ListSlot.Clear();
            if (PreparesSlotSpells())
            {
                CharacterCombat Combat = Character.Combat;
                for (int R = 0; R < Combat.Slots.Length; R++)
                {
                    AddSlots(R, string.Empty, Combat.GetDailySpellSlots(R), ListPreviousSlot);
                    foreach (string SpellListName in Combat.DicReservedSlotsBySpellListName.Keys)
                    {
                        AddSlots(R, SpellListName, Combat.GetDailyReservedSpellSlots(SpellListName, R), ListPreviousSlot);
                    }
                }
            }

            foreach (PreparedSpellSlot ActiveSlot in ListSlot)
            {
                if (!IsPreparable(ActiveSlot, ActiveSlot.PlannedSpellPath))
                {
                    ActiveSlot.PlannedSpellPath = ChooseSpellAI(ActiveSlot);
                }

                ActiveSlot.SpellPath = ActiveSlot.PlannedSpellPath;
                ActiveSlot.IsSpent = false;
            }

            List<string> ListPreparedPath = GetPreparedSpellPaths();
            if (ListPreparedPath.Count != ListPreviousPath.Count)
            {
                return true;
            }

            foreach (string PreparedPath in ListPreparedPath)
            {
                if (!ListPreviousPath.Contains(PreparedPath))
                {
                    return true;
                }
            }

            return false;
        }

        private void AddSlots(int Rank, string SpellListName, int Count, List<PreparedSpellSlot> ListPreviousSlot)
        {
            for (int S = 0; S < Count; S++)
            {
                string PlannedSpellPath = string.Empty;
                foreach (PreparedSpellSlot PreviousSlot in ListPreviousSlot)
                {
                    if (PreviousSlot.Rank == Rank && PreviousSlot.SpellListName == SpellListName)
                    {
                        PlannedSpellPath = PreviousSlot.PlannedSpellPath;
                        ListPreviousSlot.Remove(PreviousSlot);
                        break;
                    }
                }

                ListSlot.Add(new PreparedSpellSlot(Rank, SpellListName, PlannedSpellPath));
            }
        }

        // The spells the slot can hold, in the order of the catalog.
        public List<Spell> GetPreparableSpells(PreparedSpellSlot ActiveSlot)
        {
            List<Spell> ListPreparableSpell = new List<Spell>();
            foreach (Spell CatalogSpell in GetSourceSpells())
            {
                if (CanHold(ActiveSlot, CatalogSpell))
                {
                    ListPreparableSpell.Add(CatalogSpell);
                }
            }

            return ListPreparableSpell;
        }

        // True when any spell of a tradition can be prepared, so the choice goes through the whole catalog. A spellbook has only the spells the character knows.
        public bool PreparesWholeTradition()
        {
            return Character.Combat.GetSpellcastingSource(Character.Combat.SlotSpellcastingSourceName).Preparation != SpellcastingSource.Preparations.FromKnownSpells;
        }

        private List<Spell> GetSourceSpells()
        {
            if (PreparesWholeTradition())
            {
                return LifeSimCharacterParams.SpellCatalog.GetSpells();
            }

            List<string> ListKnownPath = new List<string>();
            foreach (KnownSpell OwnedSpell in Character.Spells.GetSpells())
            {
                ListKnownPath.Add(OwnedSpell.LearnedSpell.RelativePath);
            }

            return LifeSimCharacterParams.SpellCatalog.GetSpellsAt(ListKnownPath);
        }

        // A slot holds the spells of its list for a slot kept for a list, otherwise the spells on the spell list of the source or the spells the character knows
        // from it, of the rank of the slot or lower. A cantrip slot holds cantrips. A source that prepares the spells it knows, such as a spellbook, also needs to know
        // the spells of a list, such as the curriculum spells of a wizard's school.
        private bool CanHold(PreparedSpellSlot ActiveSlot, Spell CatalogSpell)
        {
            if (!FitsSlotRank(CatalogSpell, ActiveSlot.Rank))
            {
                return false;
            }

            CharacterCombat Combat = Character.Combat;
            SpellcastingSource SlotSource = Combat.GetSpellcastingSource(Combat.SlotSpellcastingSourceName);
            if (ActiveSlot.SpellListName.Length > 0)
            {
                return Combat.IsInSpellList(ActiveSlot.SpellListName, CatalogSpell.RelativePath)
                    && (SlotSource.Preparation != SpellcastingSource.Preparations.FromKnownSpells || IsKnownFromSlotSource(CatalogSpell.RelativePath));
            }

            if (IsKnownFromSlotSource(CatalogSpell.RelativePath))
            {
                return true;
            }

            return SlotSource.Preparation == SpellcastingSource.Preparations.FromTraditionList && IsPreparedFromSpellList(CatalogSpell, SlotSource);
        }

        private static bool FitsSlotRank(Spell CatalogSpell, int SlotRank)
        {
            if (SlotRank == 0)
            {
                return CatalogSpell.SpellType == Spell.SpellTypes.Cantrip;
            }

            return CatalogSpell.SpellType == Spell.SpellTypes.Spell && CatalogSpell.Rank <= SlotRank;
        }

        private bool IsKnownFromSlotSource(string SpellPath)
        {
            foreach (KnownSpell OwnedSpell in Character.Spells.GetSpells())
            {
                if (string.Equals(OwnedSpell.LearnedSpell.RelativePath, SpellPath, StringComparison.OrdinalIgnoreCase)
                    && (OwnedSpell.SourceName.Length == 0 || string.Equals(OwnedSpell.SourceName, Character.Combat.SlotSpellcastingSourceName, StringComparison.OrdinalIgnoreCase)))
                {
                    return true;
                }
            }

            return false;
        }

        // A spell added to the list of the source is prepared even with an excluded trait, such as an uncommon spell a deity gives its clerics.
        private bool IsPreparedFromSpellList(Spell CatalogSpell, SpellcastingSource SlotSource)
        {
            if (Character.Combat.IsInSpellList(Character.Combat.SlotSpellcastingSourceName, CatalogSpell.RelativePath))
            {
                return true;
            }

            return CatalogSpell.IsInTradition(SlotSource.Tradition) && !HasExcludedTrait(CatalogSpell, SlotSource);
        }

        private static bool HasExcludedTrait(Spell CatalogSpell, SpellcastingSource SlotSource)
        {
            foreach (string ExcludedTraitPath in SlotSource.ListExcludedTraitPath)
            {
                if (CatalogSpell.HasTrait(ExcludedTraitPath))
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsPreparable(PreparedSpellSlot ActiveSlot, string SpellPath)
        {
            Spell PlannedSpell = LifeSimCharacterParams.SpellCatalog.GetSpell(SpellPath);
            return PlannedSpell != null && CanHold(ActiveSlot, PlannedSpell);
        }

        // The spell prepared in a slot nobody chose for: a spell whose skills do something before one that has none, a spell no other slot holds,
        // the highest rank, then the name. Empty when the slot can hold nothing.
        private string ChooseSpellAI(PreparedSpellSlot ActiveSlot)
        {
            Spell ChosenSpell = null;
            int ChosenScore = int.MinValue;
            foreach (Spell PreparableSpell in GetPreparableSpells(ActiveSlot))
            {
                int Score = PreparableSpell.Rank;
                if (PreparableSpell.HasSkills())
                {
                    Score += 100;
                }

                if (!IsPlanned(PreparableSpell.RelativePath))
                {
                    Score += 20;
                }

                if (Score > ChosenScore || (Score == ChosenScore && string.CompareOrdinal(PreparableSpell.Name, ChosenSpell.Name) < 0))
                {
                    ChosenSpell = PreparableSpell;
                    ChosenScore = Score;
                }
            }

            if (ChosenSpell == null)
            {
                return string.Empty;
            }

            return ChosenSpell.RelativePath;
        }

        private bool IsPlanned(string SpellPath)
        {
            foreach (PreparedSpellSlot ActiveSlot in ListSlot)
            {
                if (string.Equals(ActiveSlot.PlannedSpellPath, SpellPath, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        // The highest rank of a slot left today where the spell is prepared, or 0 when none is.
        public int GetHighestPreparedRank(string SpellPath)
        {
            int HighestRank = 0;
            foreach (PreparedSpellSlot ActiveSlot in ListSlot)
            {
                if (ActiveSlot.Rank > HighestRank && !ActiveSlot.IsSpent && string.Equals(ActiveSlot.SpellPath, SpellPath, StringComparison.OrdinalIgnoreCase))
                {
                    HighestRank = ActiveSlot.Rank;
                }
            }

            return Math.Max(HighestRank, GetAnySlotRank(SpellPath));
        }

        // The highest rank of an unspent slot any spell can use, for a signature spell of its source, which needs no preparation. 0 for another spell.
        private int GetAnySlotRank(string SpellPath)
        {
            if (!IsSignature(SpellPath))
            {
                return 0;
            }

            int LeastRank = Character.Spells.GetKnownSpell(SpellPath).LearnedSpell.Rank;
            int HighestRank = 0;
            foreach (PreparedSpellSlot ActiveSlot in ListSlot)
            {
                if (!ActiveSlot.IsSpent && ActiveSlot.SpellListName.Length == 0 && ActiveSlot.Rank >= LeastRank && ActiveSlot.Rank > HighestRank)
                {
                    HighestRank = ActiveSlot.Rank;
                }
            }

            return HighestRank;
        }

        private bool IsSignature(string SpellPath)
        {
            return IsKnownFromSlotSource(SpellPath) && Character.Spells.GetKnownSpell(SpellPath).IsSignature;
        }

        public bool HasPreparedCantrip(string SpellPath)
        {
            foreach (PreparedSpellSlot ActiveSlot in ListSlot)
            {
                if (ActiveSlot.Rank == 0 && string.Equals(ActiveSlot.SpellPath, SpellPath, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        // Spends a slot of the rank where the spell is prepared. A slot kept for a list is spent before one any spell can use.
        public void Spend(string SpellPath, int Rank)
        {
            PreparedSpellSlot SpentSlot = null;
            foreach (PreparedSpellSlot ActiveSlot in ListSlot)
            {
                if (ActiveSlot.Rank == Rank && !ActiveSlot.IsSpent && string.Equals(ActiveSlot.SpellPath, SpellPath, StringComparison.OrdinalIgnoreCase)
                    && (SpentSlot == null || ActiveSlot.SpellListName.Length > 0))
                {
                    SpentSlot = ActiveSlot;
                }
            }

            if (SpentSlot == null)
            {
                // A signature spell takes the slot of another one.
                SpendSlotOfRank(Rank);
                return;
            }

            SpentSlot.IsSpent = true;
        }

        // The slot of the lowest rank, no lower than this one, that still holds a spell. Null when none does.
        public PreparedSpellSlot GetWeakestSlot(int MinimumRank)
        {
            PreparedSpellSlot WeakestSlot = null;
            foreach (PreparedSpellSlot ActiveSlot in ListSlot)
            {
                bool IsHeld = ActiveSlot.Rank >= MinimumRank && !ActiveSlot.IsSpent && ActiveSlot.SpellPath.Length > 0;
                if (IsHeld && (WeakestSlot == null || ActiveSlot.Rank < WeakestSlot.Rank))
                {
                    WeakestSlot = ActiveSlot;
                }
            }

            return WeakestSlot;
        }

        public bool HasUnspentSlot(int Rank)
        {
            foreach (PreparedSpellSlot ActiveSlot in ListSlot)
            {
                if (ActiveSlot.Rank == Rank && !ActiveSlot.IsSpent)
                {
                    return true;
                }
            }

            return false;
        }

        // The spells of the spent slots, from the highest rank to the lowest, each with its rank: Fireball (rank 3).
        public List<string> GetSpentSpellNames(int MaximumRank)
        {
            List<string> ListSpentName = new List<string>();
            for (int R = MaximumRank; R > 0; R--)
            {
                foreach (PreparedSpellSlot ActiveSlot in ListSlot)
                {
                    if (ActiveSlot.Rank == R && ActiveSlot.IsSpent && ActiveSlot.SpellPath.Length > 0 && !ListSpentName.Contains(GetSlotName(ActiveSlot)))
                    {
                        ListSpentName.Add(GetSlotName(ActiveSlot));
                    }
                }
            }

            return ListSpentName;
        }

        private string GetSlotName(PreparedSpellSlot NamedSlot)
        {
            return GetPreparedSpell(NamedSlot.SpellPath).Name + " (rank " + NamedSlot.Rank + ")";
        }

        // The prepared spell, loaded for this character the first time.
        private Spell GetPreparedSpell(string PreparedPath)
        {
            Spell PreparedSpell;
            if (!DicPreparedSpellByPath.TryGetValue(PreparedPath, out PreparedSpell))
            {
                PreparedSpell = new Spell(PreparedPath);
                DicPreparedSpellByPath.Add(PreparedPath, PreparedSpell);
            }

            return PreparedSpell;
        }

        // The spent slot with that name (GetSpentSpellNames) can be cast again.
        public void RecoverSlot(string SpentName)
        {
            foreach (PreparedSpellSlot ActiveSlot in ListSlot)
            {
                if (ActiveSlot.IsSpent && ActiveSlot.SpellPath.Length > 0 && GetSlotName(ActiveSlot) == SpentName)
                {
                    ActiveSlot.IsSpent = false;
                    return;
                }
            }
        }

        // How many slots not cast yet hold another spell than the one planned for them.
        public int CountPlannedChanges()
        {
            int PlannedChanges = 0;
            foreach (PreparedSpellSlot ActiveSlot in ListSlot)
            {
                if (IsChangePlanned(ActiveSlot))
                {
                    ++PlannedChanges;
                }
            }

            return PlannedChanges;
        }

        private bool IsChangePlanned(PreparedSpellSlot ActiveSlot)
        {
            return !ActiveSlot.IsSpent && ActiveSlot.Rank > 0 && ActiveSlot.PlannedSpellPath != ActiveSlot.SpellPath && IsPreparable(ActiveSlot, ActiveSlot.PlannedSpellPath);
        }

        // Each slot not cast yet holds the spell planned for it. Returns how many changed.
        public int PreparePlannedSpells()
        {
            int ChangedSlots = 0;
            foreach (PreparedSpellSlot ActiveSlot in ListSlot)
            {
                if (IsChangePlanned(ActiveSlot))
                {
                    ActiveSlot.SpellPath = ActiveSlot.PlannedSpellPath;
                    ++ChangedSlots;
                }
            }

            return ChangedSlots;
        }

        // The same for the slots one of these spells is planned in.
        public int CountPlannedChanges(List<string> ListSpellPath)
        {
            int PlannedChanges = 0;
            foreach (PreparedSpellSlot ActiveSlot in ListSlot)
            {
                if (ListSpellPath.Contains(ActiveSlot.PlannedSpellPath) && IsChangePlanned(ActiveSlot))
                {
                    ++PlannedChanges;
                }
            }

            return PlannedChanges;
        }

        public int PreparePlannedSpells(List<string> ListSpellPath)
        {
            int ChangedSlots = 0;
            foreach (PreparedSpellSlot ActiveSlot in ListSlot)
            {
                if (ListSpellPath.Contains(ActiveSlot.PlannedSpellPath) && IsChangePlanned(ActiveSlot))
                {
                    ActiveSlot.SpellPath = ActiveSlot.PlannedSpellPath;
                    ++ChangedSlots;
                }
            }

            return ChangedSlots;
        }

        // Spends a slot of the rank whatever spell it holds, one any spell can use before one kept for a list.
        public void SpendSlotOfRank(int Rank)
        {
            PreparedSpellSlot SpentSlot = null;
            foreach (PreparedSpellSlot ActiveSlot in ListSlot)
            {
                if (ActiveSlot.Rank == Rank && !ActiveSlot.IsSpent && (SpentSlot == null || SpentSlot.SpellListName.Length > 0))
                {
                    SpentSlot = ActiveSlot;
                }
            }

            SpentSlot.IsSpent = true;
        }

        // A prepared caster can spend one of the slots it just prepared, of the rank it chose, to add as many charges to the staff it prepares.
        // Returns the charges added, 0 when it chose none or has no such slot.
        public int SpendSlotForStaff()
        {
            if (StaffChargeRank == 0)
            {
                return 0;
            }

            foreach (PreparedSpellSlot ActiveSlot in ListSlot)
            {
                if (ActiveSlot.Rank == StaffChargeRank && !ActiveSlot.IsSpent)
                {
                    ActiveSlot.IsSpent = true;
                    return StaffChargeRank;
                }
            }

            return 0;
        }

        // The spell the next daily preparations prepare in the slot.
        public void PlanSpell(PreparedSpellSlot ActiveSlot, string SpellPath)
        {
            ActiveSlot.PlannedSpellPath = SpellPath;
        }

        public List<PreparedSpellSlot> GetSlots()
        {
            return new List<PreparedSpellSlot>(ListSlot);
        }

        private List<string> GetPreparedSpellPaths()
        {
            List<string> ListPreparedPath = new List<string>();
            foreach (PreparedSpellSlot ActiveSlot in ListSlot)
            {
                if (ActiveSlot.SpellPath.Length > 0 && !ListPreparedPath.Contains(ActiveSlot.SpellPath))
                {
                    ListPreparedPath.Add(ActiveSlot.SpellPath);
                }
            }

            foreach (KnownSpell OwnedSpell in Character.Spells.GetSpells())
            {
                if (IsSignature(OwnedSpell.LearnedSpell.RelativePath) && !ListPreparedPath.Contains(OwnedSpell.LearnedSpell.RelativePath))
                {
                    ListPreparedPath.Add(OwnedSpell.LearnedSpell.RelativePath);
                }
            }

            return ListPreparedPath;
        }

        // The spells prepared today, each once, so the character gets what they give, such as their capabilities.
        public List<Spell> GetPreparedSpells()
        {
            List<Spell> ListPreparedSpell = new List<Spell>();
            foreach (string PreparedPath in GetPreparedSpellPaths())
            {
                ListPreparedSpell.Add(GetPreparedSpell(PreparedPath));
            }

            return ListPreparedSpell;
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(StaffChargeRank);
            BW.Write(ListSlot.Count);
            foreach (PreparedSpellSlot ActiveSlot in ListSlot)
            {
                BW.Write(ActiveSlot.Rank);
                BW.Write(ActiveSlot.SpellListName);
                BW.Write(ActiveSlot.SpellPath);
                BW.Write(ActiveSlot.PlannedSpellPath);
                BW.Write(ActiveSlot.IsSpent);
            }
        }

        public void Read(BinaryReader BR)
        {
            StaffChargeRank = BR.ReadInt32();
            ListSlot.Clear();
            int SlotCount = BR.ReadInt32();
            for (int S = 0; S < SlotCount; S++)
            {
                PreparedSpellSlot LoadedSlot = new PreparedSpellSlot(BR.ReadInt32(), BR.ReadString(), string.Empty);
                LoadedSlot.SpellPath = BR.ReadString();
                LoadedSlot.PlannedSpellPath = BR.ReadString();
                LoadedSlot.IsSpent = BR.ReadBoolean();
                ListSlot.Add(LoadedSlot);
            }
        }
    }
}
