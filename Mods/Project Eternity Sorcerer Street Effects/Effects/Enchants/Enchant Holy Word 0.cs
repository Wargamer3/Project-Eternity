using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class EnchantHolyWord0Effect : DiceEnchantEffect
    {
        public static string Name = "Sorcerer Street Enchant Holy Word 0";

        public EnchantHolyWord0Effect()
            : this(null)
        {
        }

        public EnchantHolyWord0Effect(SorcererStreetBattleParams Params)
            : base(Name, "Holy Word 0", Params, 0, 0, EnchantHelper.NextMoveLifetimeType, 1)
        {
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantHolyWord0Effect(Params);
        }
    }
}
