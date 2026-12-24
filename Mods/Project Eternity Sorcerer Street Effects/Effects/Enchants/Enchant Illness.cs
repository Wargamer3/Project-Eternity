using System;
using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{//In battle, ST & HP-20 to target creature.
    public sealed class EnchantIllnessEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Illness";

        public EnchantIllnessEffect()
            : base(Name, false)
        {
        }

        public EnchantIllnessEffect(SorcererStreetBattleParams Params)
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

            int HPLoss = Math.Min(20, ExpectedCreatureState.HP);
            int STLoss = Math.Min(20, ExpectedCreatureState.ST);
            ExpectedCreatureState.SetEnchantmentGoldEstimate(Name, ExpectedCreatureState.EstimateBattleStatChangeInGold(Params.Map, -HPLoss, -STLoss));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            CreatureCard Target = EnchantHelper.GetCreatureEnchantTarget(LocalContext, false, true);
            if (Target.CurrentHP <= 0)
            {
                return "Cannot inflict Illness";
            }

            ChangeStatsEffect DecreaseSTEffect = new ChangeStatsEffect(Params);
            DecreaseSTEffect.Target = ChangeStatsEffect.Targets.Self;
            DecreaseSTEffect.Stat = ChangeStatsEffect.Stats.FinalST;
            DecreaseSTEffect.SignOperator = Core.Operators.SignOperators.MinusEqual;
            DecreaseSTEffect.Value = "20";

            ChangeStatsEffect DecreaseHPEffect = new ChangeStatsEffect(Params);
            DecreaseHPEffect.Target = ChangeStatsEffect.Targets.Self;
            DecreaseHPEffect.Stat = ChangeStatsEffect.Stats.FinalHP;
            DecreaseHPEffect.SignOperator = Core.Operators.SignOperators.MinusEqual;
            DecreaseHPEffect.Value = "20";

            Target.Enchant = EnchantHelper.CreateEnchant(Name, new SorcererStreetCreatureBattleModifierRequirement(Params),
                new List<BaseEffect>() { DecreaseSTEffect, DecreaseHPEffect }, IconHolder.Icons.sprCreatureIllness);
            return "Illness";
        }

        protected override BaseEffect DoCopy()
        {
            EnchantIllnessEffect NewEffect = new EnchantIllnessEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
