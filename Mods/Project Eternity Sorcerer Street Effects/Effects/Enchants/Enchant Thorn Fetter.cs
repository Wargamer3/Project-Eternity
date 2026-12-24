using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //The creature cannot be moved and loses 20 HP at the end of battle.
    public sealed class EnchantThornFetterEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Thorn Fetter";

        public EnchantThornFetterEffect()
            : base(Name, false)
        {
        }

        public EnchantThornFetterEffect(SorcererStreetBattleParams Params)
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

            ExpectedCreatureState.SetEnchantmentGoldEstimate(Name, ExpectedCreatureState.EstimateBattleStatChangeInGold(Params.Map, -20, 0));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            CreatureMovementLimitEffect MovementLimit = new CreatureMovementLimitEffect(Params);
            ChangeStatsEffect HPLoss = new ChangeStatsEffect(Params);
            HPLoss.Target = ChangeStatsEffect.Targets.Self;
            HPLoss.Stat = ChangeStatsEffect.Stats.BaseHP;
            HPLoss.SignOperator = Core.Operators.SignOperators.MinusEqual;
            HPLoss.Value = "20";

            Enchant NewEnchant = EnchantHelper.CreatePassiveEnchant(Name, MovementLimit, IconHolder.Icons.sprCreatureParalysis);
            Enchant BattlePenalty = EnchantHelper.CreateEnchant(Name, new SorcererStreetBattleEndRequirement(Params), HPLoss);
            NewEnchant.Skill.CurrentSkillLevel.ListActivation.AddRange(BattlePenalty.Skill.CurrentSkillLevel.ListActivation);
            LocalContext.SelfCreature.Creature.Enchant = NewEnchant;
            return "Thorn Fetter";
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantThornFetterEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
