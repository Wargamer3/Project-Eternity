using System;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{//Target creature neutralizes all non-scroll attack damage in battle. User loses (amount of neutralized damage x3G) magic.
    public sealed class EnchantSimulacrumEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Simulacrum";

        public EnchantSimulacrumEffect()
            : base(Name, false)
        {
        }

        public EnchantSimulacrumEffect(SorcererStreetBattleParams Params)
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

            long Protection = ExpectedCreatureState.EstimateBattleStatChangeInGold(Params.Map, ExpectedCreatureState.HP, 0);
            ExpectedCreatureState.SetEnchantmentGoldEstimate(Name, Protection - ExpectedCreatureState.HP * 3L / 2);
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            NeutralizeDamageEffect Protection = new NeutralizeDamageEffect(Params);
            Protection.ArrayNeutralizeType = new[] { ActionPanelBattleAttackDamagePhase.AttackTypes.NonScrolls };
            Protection.SignOperator = Core.Operators.NumberTypes.Relative;
            Protection.Value = "100";
            GainGoldEffect Payment = new GainGoldEffect(Params);
            Payment.Value = "-opponent.damageneutralized*3";

            Enchant NewEnchant = EnchantHelper.CreateEnchant(Name, new SorcererStreetCreatureBattleModifierRequirement(Params), Protection, IconHolder.Icons.sprCreatureSimulacrum);
            Enchant AfterDefense = EnchantHelper.CreateEnchant(Name, new SorcererStreetAfterDefenseRequirement(Params), Payment);
            NewEnchant.Skill.CurrentSkillLevel.ListActivation.AddRange(AfterDefense.Skill.CurrentSkillLevel.ListActivation);
            LocalContext.SelfCreature.Creature.Enchant = NewEnchant;
            return "Simulacrum";
        }

        protected override BaseEffect DoCopy()
        {
            EnchantSimulacrumEffect NewEffect = new EnchantSimulacrumEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
