using System;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{//	Decreases target territory's toll value by 1/2.
    public sealed class EnchantFogEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Fog";

        public EnchantFogEffect()
            : base(Name, false)
        {
        }

        public EnchantFogEffect(SorcererStreetBattleParams Params)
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
            AIExpectedCreatureState ExpectedCreatureState = Params.AIEffectPreview.ExpectedCreatureState;
            if (ExpectedCreatureState == null)
            {
                return false;
            }

            ExpectedCreatureState.SetEnchantmentGoldEstimate(Name, -ExpectedCreatureState.GetTollValue(Params.Map) / 2);
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            CreatureCard Target = EnchantHelper.GetCreatureEnchantTarget(LocalContext, false, true);
            if (Target.CurrentHP <= 0)
            {
                return "Cannot Fog";
            }

            ChangeTollEffect NewChangeTollEffect = new ChangeTollEffect(Params);
            NewChangeTollEffect.SignOperator = Core.Operators.SignOperators.DividedEqual;
            NewChangeTollEffect.TollModifier = "2";

            Target.Enchant = EnchantHelper.CreateEnchant(Name, new SorcererStreetEnchantPhaseRequirement(Params), NewChangeTollEffect, IconHolder.Icons.sprCreatureFog);
            return "Fog";
        }

        protected override BaseEffect DoCopy()
        {
            EnchantFogEffect NewEffect = new EnchantFogEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
