using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Effects;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //For 3 rounds, the player's creatures and items cost half their price and the player cannot use spells.
    public sealed class EnchantLifeForceEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Life Force";

        public EnchantLifeForceEffect()
            : base(Name, false)
        {
        }

        public EnchantLifeForceEffect(SorcererStreetBattleParams Params)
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
            if (Params.AIEffectPreview.SpellContext == null)
            {
                return false;
            }

            SpellActivationContext SpellContext = Params.AIEffectPreview.SpellContext;
            long CreatureHandCost = SpellBoardValue.GetHandCost(SpellContext.Target, SpellContext.CastingCard, CreatureCard.CreatureCardType);
            long ItemHandCost = SpellBoardValue.GetHandCost(SpellContext.Target, SpellContext.CastingCard, ItemCard.ItemCardType);
            long SpellHandCost = SpellBoardValue.GetHandCost(SpellContext.Target, SpellContext.CastingCard, SpellCard.SpellCardType);
            long CostChange = (CreatureHandCost + ItemHandCost) / 2 - SpellHandCost;
            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(SpellBoardValue.GetTargetGoldEstimateForSpellUser(SpellContext, CostChange));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SetCreatureCostEffect CreatureCost = new SetCreatureCostEffect(Params, 0.5f);
            CreatureCost.Lifetime[0].LifetimeType = SkillEffect.LifetimeTypeTurns;
            CreatureCost.Lifetime[0].LifetimeTypeValue = 3;

            SetItemCostEffect ItemCost = new SetItemCostEffect(Params, 0.5f);
            ItemCost.Lifetime[0].LifetimeType = SkillEffect.LifetimeTypeTurns;
            ItemCost.Lifetime[0].LifetimeTypeValue = 3;

            SpellCardUseLimitEffect SpellLimit = new SpellCardUseLimitEffect(Params);
            SpellLimit.Lifetime[0].LifetimeType = SkillEffect.LifetimeTypeTurns;
            SpellLimit.Lifetime[0].LifetimeTypeValue = 3;

            List<BaseEffect> ListEffect = new List<BaseEffect>() { CreatureCost, ItemCost, SpellLimit };
            Params.GlobalPlayerContext.ActivePlayer.Enchant = EnchantHelper.CreatePassiveEnchant(Name, ListEffect, IconHolder.Icons.sprPlayerInnocence);
            return "Life Force";
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantLifeForceEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
