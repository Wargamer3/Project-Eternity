using ProjectEternity.Core.Effects;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    // Locks target player's die roll to 6-8 for 2 rounds.
    public sealed class EnchantHasteEffect : DiceEnchantEffect
    {
        public static string Name = "Sorcerer Street Enchant Haste";

        public EnchantHasteEffect()
            : this(null)
        {
        }

        public EnchantHasteEffect(SorcererStreetBattleParams Params)
            : base(Name, "Haste", Params, 6, 8, SkillEffect.LifetimeTypeTurns, 2)
        {
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantHasteEffect(Params);
        }
    }
}
