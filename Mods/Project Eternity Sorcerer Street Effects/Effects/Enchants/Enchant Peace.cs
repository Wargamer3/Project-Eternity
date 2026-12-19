using System;
using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{//Target territory cannot be invaded. / Target territory's toll value becomes 0.
    public sealed class EnchantPeaceEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Peace";

        public EnchantPeaceEffect()
            : base(Name, false)
        {
        }

        public EnchantPeaceEffect(SorcererStreetBattleParams Params)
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

            long BattleGoldEstimate = ExpectedCreatureState.EstimateBattleStatChangeInGold(Params.Map, ExpectedCreatureState.HP, 0);
            ExpectedCreatureState.SetEnchantmentGoldEstimate(Name, BattleGoldEstimate - ExpectedCreatureState.GetTollValue(Params.Map));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            ChangeTollEffect NewChangeTollEffect = new ChangeTollEffect(Params);
            NewChangeTollEffect.SignOperator = Core.Operators.SignOperators.Equal;
            NewChangeTollEffect.TollModifier = "0";

            LocalContext.SelfCreature.Creature.Enchant = EnchantHelper.CreatePassiveEnchant(Name, new List<BaseEffect>() { NewChangeTollEffect, new InvasionProtectionEffect(Params) }, IconHolder.Icons.sprCreaturePeace);
            return "Peace";
        }

        protected override BaseEffect DoCopy()
        {
            EnchantPeaceEffect NewEffect = new EnchantPeaceEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
