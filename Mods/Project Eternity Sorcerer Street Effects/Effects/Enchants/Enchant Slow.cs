using ProjectEternity.Core.Effects;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    // Locks target player's die roll to 1-3 for 2 rounds.
    public sealed class EnchantSlowEffect : DiceEnchantEffect
    {
        public static string Name = "Sorcerer Street Enchant Slow";

        public EnchantSlowEffect()
            : this(null)
        {
        }

        public EnchantSlowEffect(SorcererStreetBattleParams Params)
            : base(Name, "Slow", Params, 1, 3, SkillEffect.LifetimeTypeTurns, 2)
        {
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantSlowEffect(Params);
        }
    }
}
