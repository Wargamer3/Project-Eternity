using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class EnchantHolyWord8Effect : DiceEnchantEffect
    {
        public static string Name = "Sorcerer Street Enchant Holy Word 8";

        public EnchantHolyWord8Effect()
            : this(null)
        {
        }

        public EnchantHolyWord8Effect(SorcererStreetBattleParams Params)
            : base(Name, "Holy Word 8", Params, 8, 8, EnchantHelper.NextMoveLifetimeType, 1)
        {
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantHolyWord8Effect(Params);
        }
    }
}
