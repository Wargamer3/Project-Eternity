using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class EnchantHolyWord5Effect : DiceEnchantEffect
    {
        public static string Name = "Sorcerer Street Enchant Holy Word 5";

        public EnchantHolyWord5Effect()
            : this(null)
        {
        }

        public EnchantHolyWord5Effect(SorcererStreetBattleParams Params)
            : base(Name, "Holy Word 5", Params, 5, 5, EnchantHelper.NextMoveLifetimeType, 1)
        {
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantHolyWord5Effect(Params);
        }
    }
}
