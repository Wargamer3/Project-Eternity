using ProjectEternity.Core.Effects;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    // Target player's die roll yields a 5 for 2 rounds.
    public sealed class EnchantFloatEffect : DiceEnchantEffect
    {
        public static string Name = "Sorcerer Street Enchant Float";

        public EnchantFloatEffect()
            : this(null)
        {
        }

        public EnchantFloatEffect(SorcererStreetBattleParams Params)
            : base(Name, "Float", Params, 5, 5, SkillEffect.LifetimeTypeTurns, 2)
        {
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantFloatEffect(Params);
        }
    }
}
