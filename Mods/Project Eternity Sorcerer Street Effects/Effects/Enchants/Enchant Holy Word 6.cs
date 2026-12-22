using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class EnchantHolyWord6Effect : DiceEnchantEffect
    {
        public static string Name = "Sorcerer Street Enchant Holy Word 6";

        public EnchantHolyWord6Effect()
            : this(null)
        {
        }

        public EnchantHolyWord6Effect(SorcererStreetBattleParams Params)
            : base(Name, "Holy Word 6", Params, 6, 6, EnchantHelper.NextMoveLifetimeType, 1)
        {
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantHolyWord6Effect(Params);
        }
    }
}
