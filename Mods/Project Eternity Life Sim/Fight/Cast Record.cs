using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a character cast last, for what it does right after: the context of the cast is reused by the next one.
    public sealed class CastRecord
    {
        public readonly bool IsCantrip;
        public readonly int CastRank;
        public readonly List<string> ListDamageType;

        public CastRecord(Spell CastSpell, int CastRank, List<DamagePacket> ListDamage)
        {
            this.CastRank = CastRank;
            IsCantrip = CastSpell.SpellType == Spell.SpellTypes.Cantrip;
            ListDamageType = new List<string>();
            foreach (DamagePacket SpellDamage in ListDamage)
            {
                ListDamageType.Add(SpellDamage.Type);
            }
        }
    }
}
