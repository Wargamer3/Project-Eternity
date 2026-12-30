using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A spell being cast, as the reactions to it see it and change it: its user, the spell, its traits, the rank it is cast at and its own lowest rank, the DC a counteract
    // check against it is rolled against, the tradition it is cast in, the actions spent and the creatures it targets. A reaction can counteract it, lower its rank,
    // give its targets a status bonus to their defenses against it, or turn it back on its user. A spell whose save or attack starts without a cast, as the moment of
    // a lasting spell, has no spell, tradition or targets.
    public sealed class TriggeringSpell
    {
        public readonly PlayerCharacter SpellUser;
        // The spell cast. Null for a spell whose save or attack starts without a cast.
        public readonly Spell CastSpell;
        public readonly string SpellName;
        public readonly IReadOnlyList<string> ListTraitPath;
        public readonly int MinimumRank;
        public readonly int DifficultyClass;
        // The tradition of the source it is cast from, as Arcane. Empty when not cast from a tradition.
        public readonly string Tradition;
        public readonly int ActionsSpent;
        public readonly bool HasArea;
        // The creatures it targets. Empty for a spell with an area or without a target.
        public readonly List<PlayerCharacter> ListTarget;
        // The creatures it reached once it took effect.
        public readonly List<PlayerCharacter> ListReachedCreature;
        // The spells whose zone stopped the part of it that came in (SpellGlobes).
        public readonly List<ActiveSpell> ListStoppingGlobe;
        public int CastRank;
        public bool Counteracted;
        // A status bonus its targets have to their saves and Armor Class against it, as a countermeasure gives. 0 for none.
        public int DefenseStatusBonus;
        // The target it is turned back from: it goes on with its user as the target instead. Null while it isn't.
        public PlayerCharacter TurnedBackFrom;
        // It takes effect on its user alone, whoever it was cast at.
        public bool IsTurnedOnUser;
        // What a spellcaster that cast it with its user adds to its damage. 0 for none.
        public int DamageBonus;
        // The cast as it is seen. Null for a spell that shows nothing.
        public SpellEffect ShownEffect;
        // What its magic looks like. Null for a spell that isn't seen.
        public SpellLook Look;
        // The creatures that tried to recognize it as it was cast, and the circumstance bonus each has to its saves and its Armor Class against it.
        private readonly Dictionary<PlayerCharacter, int> DicRecognitionBonusByWatcher;

        public TriggeringSpell(PlayerCharacter SpellUser, Spell CastSpell, int CastRank, int DifficultyClass, string Tradition, int ActionsSpent, bool HasArea,
            List<PlayerCharacter> ListTarget)
        {
            this.SpellUser = SpellUser;
            this.CastSpell = CastSpell;
            SpellName = CastSpell.Name;
            ListTraitPath = CastSpell.ListTraitsRelativePath;
            MinimumRank = CastSpell.Rank;
            this.CastRank = CastRank;
            this.DifficultyClass = DifficultyClass;
            this.Tradition = Tradition;
            this.ActionsSpent = ActionsSpent;
            this.HasArea = HasArea;
            this.ListTarget = ListTarget;
            DicRecognitionBonusByWatcher = new Dictionary<PlayerCharacter, int>();
            ListReachedCreature = new List<PlayerCharacter>();
            ListStoppingGlobe = new List<ActiveSpell>();
        }

        // A spell whose save or attack starts without a cast, as the moment of a lasting spell.
        public TriggeringSpell(PlayerCharacter SpellUser, string SpellName, IReadOnlyList<string> ListTraitPath, int CastRank, int DifficultyClass)
        {
            this.SpellUser = SpellUser;
            this.SpellName = SpellName;
            this.ListTraitPath = ListTraitPath;
            this.CastRank = CastRank;
            MinimumRank = CastRank;
            this.DifficultyClass = DifficultyClass;
            Tradition = "";
            ListTarget = new List<PlayerCharacter>();
            DicRecognitionBonusByWatcher = new Dictionary<PlayerCharacter, int>();
            ListReachedCreature = new List<PlayerCharacter>();
            ListStoppingGlobe = new List<ActiveSpell>();
        }

        // True when the spell has the trait, compared by name, as Fire.
        public bool HasTrait(string TraitPath)
        {
            return SaveEffect.HasTraitName(ListTraitPath, TraitPath);
        }

        public void NoteRecognition(PlayerCharacter Watcher, int CircumstanceBonus)
        {
            DicRecognitionBonusByWatcher[Watcher] = CircumstanceBonus;
        }

        // The creature already tried to recognize it, whether or not it did.
        public bool WasSeenThrough(PlayerCharacter Watcher)
        {
            return DicRecognitionBonusByWatcher.ContainsKey(Watcher);
        }

        public int GetRecognitionBonus(PlayerCharacter Watcher)
        {
            int CircumstanceBonus;
            DicRecognitionBonusByWatcher.TryGetValue(Watcher, out CircumstanceBonus);
            return CircumstanceBonus;
        }

        // Lowers the rank it is cast at, never below its own rank.
        public void LowerRank(int Ranks)
        {
            CastRank = Math.Max(MinimumRank, CastRank - Ranks);
        }
    }
}
