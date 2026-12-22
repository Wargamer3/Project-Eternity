using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A zone whose ground was evened out: the difficult terrain of the place is normal ground in it, and so is that of the spells whose zones it counteracted.
    public sealed class SpellZoneLeveling
    {
        // The trait of the spells whose terrain it can counteract, as Earth. Empty for none.
        private readonly string CounteractedTrait;
        private readonly List<ActiveSpell> ListCounteractedSpell;

        public SpellZoneLeveling(string CounteractedTrait)
        {
            this.CounteractedTrait = CounteractedTrait;
            ListCounteractedSpell = new List<ActiveSpell>();
        }

        public bool CanCounteract(ActiveSpell TerrainSpell)
        {
            return CounteractedTrait.Length > 0 && TerrainSpell.CastSpell.HasTrait(CounteractedTrait);
        }

        public void CounteractSpell(ActiveSpell CounteractedSpell)
        {
            ListCounteractedSpell.Add(CounteractedSpell);
        }

        public bool Levels(ActiveSpell TerrainSpell)
        {
            return ListCounteractedSpell.Contains(TerrainSpell);
        }
    }
}
