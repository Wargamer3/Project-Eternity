using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Hit Points an active spell adds to the healing the creatures it affects receive from some spells, as a halo that strengthens a heal.
    public sealed class ActiveSpellHealingBonus
    {
        public readonly string Kind;
        public readonly int Value;
        // Added for each rank of the healing spell, as twice its rank.
        public readonly int ValuePerHealingRank;
        public readonly string TraitPaths;
        public readonly string SpellPaths;
        // Counts once for each healing spell, however many times it heals the creature.
        public readonly bool OncePerSpell;
        private readonly List<ActiveSpell> ListCountedSpell;

        public ActiveSpellHealingBonus(string Kind, int Value, int ValuePerHealingRank, string TraitPaths, string SpellPaths, bool OncePerSpell)
        {
            this.Kind = Kind;
            this.Value = Value;
            this.ValuePerHealingRank = ValuePerHealingRank;
            this.TraitPaths = TraitPaths;
            this.SpellPaths = SpellPaths;
            this.OncePerSpell = OncePerSpell;
            ListCountedSpell = new List<ActiveSpell>();
        }

        // The Hit Points it adds to the healing. 0 when it doesn't count for it.
        public int GetAmount(HealingSource Source)
        {
            if (!Source.HasOneTrait(TraitPaths) || !Source.IsOneSpell(SpellPaths) || (OncePerSpell && ListCountedSpell.Contains(Source.SourceSpell)))
            {
                return 0;
            }

            return Value + ValuePerHealingRank * Source.SourceSpell.CastRank;
        }

        public void NoteHealing(HealingSource Source)
        {
            if (OncePerSpell && !ListCountedSpell.Contains(Source.SourceSpell))
            {
                ListCountedSpell.Add(Source.SourceSpell);
            }
        }
    }
}
