using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The world loses its enchantment.
    /// </summary>
    public sealed class RemoveWorldEnchantEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Remove World Enchant";

        public RemoveWorldEnchantEffect()
            : this(null)
        {
        }

        public RemoveWorldEnchantEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void Save(BinaryWriter BW)
        {
        }

        public override bool CanActivate()
        {
            return Params.Map.ActiveWorldEnchant != null;
        }

        public override bool PreviewForAI()
        {
            SpellActivationContext SpellContext = Params.AIEffectPreview.SpellContext;
            if (SpellContext == null || Params.Map.ActiveWorldEnchant == null)
            {
                return false;
            }

            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(SpellBoardValue.GetWorldEnchantRemovalValueForAI(Params.Map, SpellContext.SpellUser));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            Params.Map.ActiveWorldEnchant = null;
            return "The world lost its enchantment";
        }

        protected override BaseEffect DoCopy()
        {
            return new RemoveWorldEnchantEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
