using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //In battle, the creature attacks first and gains ST+20.
    public sealed class EnchantWingEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Wing";

        public EnchantWingEffect()
            : base(Name, false)
        {
        }

        public EnchantWingEffect(SorcererStreetBattleParams Params)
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

            //Attacking first is worth about 10 more ST.
            ExpectedCreatureState.SetEnchantmentGoldEstimate(Name, ExpectedCreatureState.EstimateBattleStatChangeInGold(Params.Map, 0, 30));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            AttackFirstEffect AttackFirst = new AttackFirstEffect(Params);
            ChangeStatsEffect IncreaseST = new ChangeStatsEffect(Params);
            IncreaseST.Target = ChangeStatsEffect.Targets.Self;
            IncreaseST.Stat = ChangeStatsEffect.Stats.FinalST;
            IncreaseST.SignOperator = Core.Operators.SignOperators.PlusEqual;
            IncreaseST.Value = "20";

            Enchant NewEnchant = EnchantHelper.CreateEnchant(Name, new SorcererStreetAttackOrderRequirement(Params), AttackFirst, IconHolder.Icons.sprCreatureSpiritWalk);
            Enchant BattleBonus = EnchantHelper.CreateEnchant(Name, new SorcererStreetCreatureBattleModifierRequirement(Params), IncreaseST);
            NewEnchant.Skill.CurrentSkillLevel.ListActivation.AddRange(BattleBonus.Skill.CurrentSkillLevel.ListActivation);
            LocalContext.SelfCreature.Creature.Enchant = NewEnchant;
            return "Wing";
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantWingEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
