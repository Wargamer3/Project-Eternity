using System;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{//Raises target territory's toll value to 1.5x. / In Battle: HP-10
    public sealed class EnchantGreedEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Greed";

        public EnchantGreedEffect()
            : base(Name, false)
        {
        }

        public EnchantGreedEffect(SorcererStreetBattleParams Params)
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

            ExpectedCreatureState.SetEnchantmentGoldEstimate(Name, ExpectedCreatureState.GetTollValue(Params.Map) / 2 + ExpectedCreatureState.EstimateBattleStatChangeInGold(Params.Map, -10, 0));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            ChangeTollEffect Toll = new ChangeTollEffect(Params);
            Toll.SignOperator = Core.Operators.SignOperators.MultiplicatedEqual;
            Toll.TollModifier = "1.5";
            ChangeStatsEffect Health = new ChangeStatsEffect(Params);
            Health.Stat = ChangeStatsEffect.Stats.FinalHP;
            Health.SignOperator = Core.Operators.SignOperators.MinusEqual;
            Health.Value = "10";

            Enchant NewEnchant = EnchantHelper.CreateEnchant(Name, new SorcererStreetEnchantPhaseRequirement(Params), Toll, IconHolder.Icons.sprCreatureGreed);
            Enchant BattlePenalty = EnchantHelper.CreateEnchant(Name, new SorcererStreetCreatureBattleModifierRequirement(Params), Health);
            NewEnchant.Skill.CurrentSkillLevel.ListActivation.AddRange(BattlePenalty.Skill.CurrentSkillLevel.ListActivation);
            LocalContext.SelfCreature.Creature.Enchant = NewEnchant;
            return "Greed";
        }

        protected override BaseEffect DoCopy()
        {
            EnchantGreedEffect NewEffect = new EnchantGreedEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
