using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The creatures and the items of the player are free until they use a spell, which has no effect.
    /// </summary>
    public sealed class EnchantFreeCardsEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Free Cards";

        public EnchantFreeCardsEffect()
            : this(null)
        {
        }

        public EnchantFreeCardsEffect(SorcererStreetBattleParams Params)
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
            return true;
        }

        public override bool PreviewForAI()
        {
            SpellActivationContext SpellContext = Params.AIEffectPreview.SpellContext;
            if (SpellContext == null)
            {
                return false;
            }

            long CreatureHandCost = SpellBoardValue.GetHandCost(SpellContext.Target, SpellContext.CastingCard, CreatureCard.CreatureCardType);
            long ItemHandCost = SpellBoardValue.GetHandCost(SpellContext.Target, SpellContext.CastingCard, ItemCard.ItemCardType);
            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(SpellBoardValue.GetTargetGoldEstimateForSpellUser(SpellContext, CreatureHandCost + ItemHandCost));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            List<BaseEffect> ListEffect = new List<BaseEffect>() { new SetCreatureCostEffect(Params, 0f), new SetItemCostEffect(Params, 0f), new LoseNextSpellEffect(Params) };
            Params.GlobalPlayerContext.ActivePlayer.Enchant = EnchantHelper.CreatePassiveEnchant(Name, ListEffect, IconHolder.Icons.sprPlayerInnocence);
            return "Free Cards";
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantFreeCardsEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
