using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The creature neutralizes every attack except scrolls, but cannot use armor.
    /// </summary>
    public sealed class EnchantMetallizationEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Metallization";

        public EnchantMetallizationEffect()
            : this(null)
        {
        }

        public EnchantMetallizationEffect(SorcererStreetBattleParams Params)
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

            ExpectedCreatureState.SetEnchantmentGoldEstimate(Name, ExpectedCreatureState.EstimateBattleStatChangeInGold(Params.Map, ExpectedCreatureState.HP, 0));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            NeutralizeDamageEffect Protection = new NeutralizeDamageEffect(Params);
            Protection.ArrayNeutralizeType = new[] { ActionPanelBattleAttackDamagePhase.AttackTypes.NonScrolls };
            Protection.SignOperator = Core.Operators.NumberTypes.Relative;
            Protection.Value = "100";

            Enchant NewEnchant = EnchantHelper.CreatePassiveEnchant(Name, new ItemTypeLimitEffect(Params), IconHolder.Icons.sprCreatureReflect);
            Enchant BattleProtection = EnchantHelper.CreateEnchant(Name, new SorcererStreetCreatureBattleModifierRequirement(Params), Protection);
            NewEnchant.Skill.CurrentSkillLevel.ListActivation.AddRange(BattleProtection.Skill.CurrentSkillLevel.ListActivation);
            LocalContext.SelfCreature.Creature.Enchant = NewEnchant;
            return "Metallization";
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantMetallizationEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
