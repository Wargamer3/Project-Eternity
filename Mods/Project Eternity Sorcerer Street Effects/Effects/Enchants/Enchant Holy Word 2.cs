using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class EnchantHolyWord2Effect : DiceEnchantEffect
    {
        public static string Name = "Sorcerer Street Enchant Holy Word 2";

        public EnchantHolyWord2Effect()
            : this(null)
        {
        }

        public EnchantHolyWord2Effect(SorcererStreetBattleParams Params)
            : base(Name, "Holy Word 2", Params, 2, 2, EnchantHelper.NextMoveLifetimeType, 1)
        {
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantHolyWord2Effect(Params);
        }
    }
}
