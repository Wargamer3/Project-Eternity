using System;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{//Target creature reflects all non-scroll attack damage during battle.
    public sealed class EnchantReflectionEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Reflection";

        public EnchantReflectionEffect()
            : base(Name, false)
        {
        }

        public EnchantReflectionEffect(SorcererStreetBattleParams Params)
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

            ExpectedCreatureState.SetEnchantmentGoldEstimate(Name, ExpectedCreatureState.EstimateBattleStatChangeInGold(Params.Map, ExpectedCreatureState.HP, ExpectedCreatureState.HP));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            ReflectDamageEffect NewReflectDamageEffect = new ReflectDamageEffect(Params);
            NewReflectDamageEffect.ReflectionTypes = new ActionPanelBattleAttackDamagePhase.AttackTypes[] {ActionPanelBattleAttackDamagePhase.AttackTypes.NonScrolls };
            NewReflectDamageEffect.SignOperator = Core.Operators.NumberTypes.Relative;
            NewReflectDamageEffect.Value = "100";

            LocalContext.SelfCreature.Creature.Enchant = EnchantHelper.CreateEnchant(Name, new SorcererStreetCreatureBattleModifierRequirement(Params), NewReflectDamageEffect, IconHolder.Icons.sprCreatureReflect);
            return "Reflection";
        }

        protected override BaseEffect DoCopy()
        {
            EnchantReflectionEffect NewEffect = new EnchantReflectionEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
