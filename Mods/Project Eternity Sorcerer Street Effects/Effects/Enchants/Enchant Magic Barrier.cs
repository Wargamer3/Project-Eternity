using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The creature neutralizes every attack except scrolls, but its owner pays the opponent at the end of each battle.
    /// </summary>
    public sealed class EnchantMagicBarrierEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Magic Barrier";

        private int _Gold = 100;

        public EnchantMagicBarrierEffect()
            : this(null)
        {
        }

        public EnchantMagicBarrierEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Gold = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Gold);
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
            ExpectedCreatureState.SetEnchantmentGoldEstimate(Name, Protection - _Gold / 2);
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            NeutralizeDamageEffect Protection = new NeutralizeDamageEffect(Params);
            Protection.ArrayNeutralizeType = new[] { ActionPanelBattleAttackDamagePhase.AttackTypes.NonScrolls };
            Protection.SignOperator = Core.Operators.NumberTypes.Relative;
            Protection.Value = "100";

            PayOpponentGoldEffect Payment = new PayOpponentGoldEffect(Params);
            Payment.Gold = _Gold;
            Enchant NewEnchant = EnchantHelper.CreateEnchant(Name, new SorcererStreetCreatureBattleModifierRequirement(Params), Protection, IconHolder.Icons.sprCreatureSimulacrum);
            Enchant BattleEnd = EnchantHelper.CreateEnchant(Name, new SorcererStreetBattleEndRequirement(Params), Payment);
            NewEnchant.Skill.CurrentSkillLevel.ListActivation.AddRange(BattleEnd.Skill.CurrentSkillLevel.ListActivation);
            LocalContext.SelfCreature.Creature.Enchant = NewEnchant;
            return "Magic Barrier";
        }

        protected override BaseEffect DoCopy()
        {
            EnchantMagicBarrierEffect NewEffect = new EnchantMagicBarrierEffect(Params);
            NewEffect.DoCopyMembers(this);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            EnchantMagicBarrierEffect Source = (EnchantMagicBarrierEffect)Copy;
            _Gold = Source._Gold;
        }

        #region Properties

        [Category("Enchant")]
        [Description("The gold paid to the opponent at the end of each battle.")]
        [DefaultValue(100)]
        public int Gold
        {
            get
            {
                return _Gold;
            }
            set
            {
                _Gold = value;
            }
        }

        #endregion
    }
}
