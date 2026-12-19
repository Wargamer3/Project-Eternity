using System;
using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Effects;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{//Target Player is exempt from tolls but cannot invade enemy territories for 2 rounds.
    public sealed class EnchantInnocenceEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Innocence";

        public EnchantInnocenceEffect()
            : base(Name, false)
        {
        }

        public EnchantInnocenceEffect(SorcererStreetBattleParams Params)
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
            long AvoidedToll = 2 * SpellBoardValue.GetTollExposure(Params.Map, SpellContext.Target);
            long CreatureHandCost = SpellBoardValue.GetHandCost(SpellContext.Target, SpellContext.CastingCard, CreatureCard.CreatureCardType);
            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(SpellBoardValue.GetTargetGoldEstimateForSpellUser(SpellContext, AvoidedToll - CreatureHandCost));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            TollImmunityEffect NewTollImmunityEffect = new TollImmunityEffect(Params);
            NewTollImmunityEffect.Lifetime[0].LifetimeType = SkillEffect.LifetimeTypeTurns;
            NewTollImmunityEffect.Lifetime[0].LifetimeTypeValue = 2;

            InvasionLimitEffect NewInvasionLimitEffect = new InvasionLimitEffect(Params);
            NewInvasionLimitEffect.Lifetime[0].LifetimeType = SkillEffect.LifetimeTypeTurns;
            NewInvasionLimitEffect.Lifetime[0].LifetimeTypeValue = 2;

            Params.GlobalPlayerContext.ActivePlayer.Enchant = EnchantHelper.CreatePassiveEnchant(Name, new List<BaseEffect>() { NewTollImmunityEffect, NewInvasionLimitEffect }, IconHolder.Icons.sprPlayerInnocence);
            return "Innocence";
        }

        protected override BaseEffect DoCopy()
        {
            EnchantInnocenceEffect NewEffect = new EnchantInnocenceEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
