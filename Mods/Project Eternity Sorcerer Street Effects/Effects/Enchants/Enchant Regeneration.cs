using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //In battle, the creature gains HP+20. It regenerates at the end of battle.
    public sealed class EnchantRegenerationEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Regeneration";

        public EnchantRegenerationEffect()
            : base(Name, false)
        {
        }

        public EnchantRegenerationEffect(SorcererStreetBattleParams Params)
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

            //Regenerating is worth about 10 more HP.
            ExpectedCreatureState.SetEnchantmentGoldEstimate(Name, ExpectedCreatureState.EstimateBattleStatChangeInGold(Params.Map, 30, 0));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            RegenerateEffect Regenerate = new RegenerateEffect(Params);
            ChangeStatsEffect IncreaseHP = new ChangeStatsEffect(Params);
            IncreaseHP.Target = ChangeStatsEffect.Targets.Self;
            IncreaseHP.Stat = ChangeStatsEffect.Stats.FinalHP;
            IncreaseHP.SignOperator = Core.Operators.SignOperators.PlusEqual;
            IncreaseHP.Value = "20";

            Enchant NewEnchant = EnchantHelper.CreatePassiveEnchant(Name, Regenerate, IconHolder.Icons.sprCreatureHustle);
            Enchant BattleBonus = EnchantHelper.CreateEnchant(Name, new SorcererStreetCreatureBattleModifierRequirement(Params), IncreaseHP);
            NewEnchant.Skill.CurrentSkillLevel.ListActivation.AddRange(BattleBonus.Skill.CurrentSkillLevel.ListActivation);
            LocalContext.SelfCreature.Creature.Enchant = NewEnchant;
            return "Regeneration";
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantRegenerationEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
