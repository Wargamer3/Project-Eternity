using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    // All players' next die roll yields a 1.
    public sealed class EnchantGravityEffect : DiceEnchantEffect
    {
        public static string Name = "Sorcerer Street Enchant Gravity";

        public EnchantGravityEffect()
            : this(null)
        {
        }

        public EnchantGravityEffect(SorcererStreetBattleParams Params)
            : base(Name, "Gravity", Params, 1, 1, EnchantHelper.NextMoveLifetimeType, 1)
        {
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantGravityEffect(Params);
        }
    }
}
