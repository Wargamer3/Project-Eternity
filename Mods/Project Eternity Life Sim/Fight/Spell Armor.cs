using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Armor a spell puts on the creatures it affects, as a ward of shimmering energy: its item bonus to AC and the most Dexterity it lets them add, worn with their
    // unarmored proficiency.
    public sealed class SpellArmor
    {
        public readonly int ItemBonus;
        public readonly int DexterityCap;

        public SpellArmor(int ItemBonus, int DexterityCap)
        {
            this.ItemBonus = ItemBonus;
            this.DexterityCap = DexterityCap;
        }

        // StanceItemBonus and StanceDexterityCap: what the wearer's stance adds to its armor's bonus, and the most Dexterity it lets it add, below 0 for no limit.
        public int GetArmorClass(int Dexterity, int UnarmoredProficiency, int StanceItemBonus, int StanceDexterityCap)
        {
            int Cap = DexterityCap;
            if (StanceDexterityCap >= 0)
            {
                Cap = Math.Min(Cap, StanceDexterityCap);
            }

            return PracticeMath.GearArmorClass(Dexterity, Cap, ItemBonus + StanceItemBonus, UnarmoredProficiency, 0);
        }
    }
}
