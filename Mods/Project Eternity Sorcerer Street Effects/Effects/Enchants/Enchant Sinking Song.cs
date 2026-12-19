using System;
using System.IO;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Effects;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{//Protection: Deals only 1/2 damage to all creatures for 3 rounds.
    public sealed class EnchantSinkingSongEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Sinking Song";

        public EnchantSinkingSongEffect()
            : base(Name, false)
        {
        }

        public EnchantSinkingSongEffect(SorcererStreetBattleParams Params)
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
            long BoardGoldValue = SpellBoardValue.GetTargetGoldEstimateForSpellUser(SpellContext, -SpellBoardValue.EstimatePlayerBattleStatChangeInGold(Params.Map, SpellContext.Target, 0, 20));
            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(BoardGoldValue);
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            ChangeDamageEffect NewChangeDamageEffect = new ChangeDamageEffect(Params);
            NewChangeDamageEffect.Target = ChangeDamageEffect.Targets.Self;
            NewChangeDamageEffect.Value = "50";
            NewChangeDamageEffect.Lifetime[0].LifetimeType = SkillEffect.LifetimeTypeTurns;
            NewChangeDamageEffect.Lifetime[0].LifetimeTypeValue = 3;
            NewChangeDamageEffect.SignOperator = Core.Operators.NumberTypes.Relative;

            Params.GlobalPlayerContext.ActivePlayer.Enchant = EnchantHelper.CreateEnchant(Name, new SorcererStreetPlayerEnchantModifierRequirement(Params), NewChangeDamageEffect, IconHolder.Icons.sprPlayerSinkingSong);
            return "Sinking Song";
        }

        protected override BaseEffect DoCopy()
        {
            EnchantSinkingSongEffect NewEffect = new EnchantSinkingSongEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
