namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The protection a creature has from its body when it wears no armor, as scales: its bonus to AC and the most Dexterity it adds.
    public sealed class NaturalArmor
    {
        public readonly int ItemBonus;
        public readonly int DexterityCap;

        public NaturalArmor(int ItemBonus, int DexterityCap)
        {
            this.ItemBonus = ItemBonus;
            this.DexterityCap = DexterityCap;
        }
    }
}
