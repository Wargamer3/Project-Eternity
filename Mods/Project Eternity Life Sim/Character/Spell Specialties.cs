using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The kinds of spells a character specializes in, given again by its traits and feats each time its statistics are updated.
    public sealed class SpellSpecialties
    {
        private const string PersistentDamage = "Persistent";

        private readonly List<SpellSpecialty> ListSpecialty;

        public SpellSpecialties()
        {
            ListSpecialty = new List<SpellSpecialty>();
        }

        public void Clear()
        {
            ListSpecialty.Clear();
        }

        public void Add(SpellSpecialty ReceivedSpecialty)
        {
            ListSpecialty.Add(ReceivedSpecialty);
        }

        public int GetDifficultyBonus(Spell CastSpell)
        {
            int DifficultyBonus = 0;
            foreach (SpellSpecialty KnownSpecialty in ListSpecialty)
            {
                if (CastSpell.HasTrait(KnownSpecialty.TraitPath))
                {
                    DifficultyBonus += KnownSpecialty.DifficultyBonus;
                }
            }

            return DifficultyBonus;
        }

        // A spell deals its damage in packets by type: the first one it deals at once takes the bonus.
        public void RaiseDamage(Spell CastSpell, List<DamagePacket> ListDamage)
        {
            int DamageBonus = GetDamageBonus(CastSpell);
            if (DamageBonus == 0)
            {
                return;
            }

            foreach (DamagePacket SpellDamage in ListDamage)
            {
                if (SpellDamage.When != PersistentDamage)
                {
                    SpellDamage.Flat += DamageBonus;
                    return;
                }
            }
        }

        private int GetDamageBonus(Spell CastSpell)
        {
            int DamageBonus = 0;
            foreach (SpellSpecialty KnownSpecialty in ListSpecialty)
            {
                if (CastSpell.HasTrait(KnownSpecialty.TraitPath))
                {
                    DamageBonus += KnownSpecialty.DamageBonus;
                }
            }

            return DamageBonus;
        }
    }
}
