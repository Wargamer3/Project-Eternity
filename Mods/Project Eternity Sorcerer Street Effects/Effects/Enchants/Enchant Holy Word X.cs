using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class EnchantHolyWordXEffect : DiceEnchantEffect
    {
        public static string Name = "Sorcerer Street Enchant Holy Word X";

        public EnchantHolyWordXEffect()
            : this(null)
        {
        }

        public EnchantHolyWordXEffect(SorcererStreetBattleParams Params)
            : base(Name, "Holy Word X", Params, 10, 10, EnchantHelper.NextMoveLifetimeType, 1)
        {
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantHolyWordXEffect(Params);
        }
    }
}
