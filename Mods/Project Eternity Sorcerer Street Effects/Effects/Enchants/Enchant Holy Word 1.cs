using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class EnchantHolyWord1Effect : DiceEnchantEffect
    {
        public static string Name = "Sorcerer Street Enchant Holy Word 1";

        public EnchantHolyWord1Effect()
            : this(null)
        {
        }

        public EnchantHolyWord1Effect(SorcererStreetBattleParams Params)
            : base(Name, "Holy Word 1", Params, 1, 1, EnchantHelper.NextMoveLifetimeType, 1)
        {
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantHolyWord1Effect(Params);
        }
    }
}
