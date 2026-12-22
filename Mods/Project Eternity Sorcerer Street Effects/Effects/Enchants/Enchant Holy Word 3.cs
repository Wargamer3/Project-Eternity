using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class EnchantHolyWord3Effect : DiceEnchantEffect
    {
        public static string Name = "Sorcerer Street Enchant Holy Word 3";

        public EnchantHolyWord3Effect()
            : this(null)
        {
        }

        public EnchantHolyWord3Effect(SorcererStreetBattleParams Params)
            : base(Name, "Holy Word 3", Params, 3, 3, EnchantHelper.NextMoveLifetimeType, 1)
        {
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantHolyWord3Effect(Params);
        }
    }
}
