using ProjectEternity.Core.Effects;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    // Locks target player's die roll to 5-6 for 3 rounds.
    public sealed class EnchantMagicDiceEffect : DiceEnchantEffect
    {
        public static string Name = "Sorcerer Street Enchant Magic Dice";

        public EnchantMagicDiceEffect()
            : this(null)
        {
        }

        public EnchantMagicDiceEffect(SorcererStreetBattleParams Params)
            : base(Name, "Magic Dice", Params, 5, 6, SkillEffect.LifetimeTypeTurns, 3)
        {
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantMagicDiceEffect(Params);
        }
    }
}
