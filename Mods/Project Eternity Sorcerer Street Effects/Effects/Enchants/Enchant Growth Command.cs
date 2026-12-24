using System.IO;
using System.Globalization;
using System.ComponentModel;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The maximum HP of the creature grows each time its land changes level or element with a territory command.
    /// </summary>
    public sealed class EnchantGrowthCommandEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Growth Command";

        private int _MaxHPGain = 20;

        public EnchantGrowthCommandEffect()
            : this(null)
        {
        }

        public EnchantGrowthCommandEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MaxHPGain = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_MaxHPGain);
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

            ExpectedCreatureState.SetEnchantmentGoldEstimate(Name, ExpectedCreatureState.EstimateBattleStatChangeInGold(Params.Map, _MaxHPGain, 0));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            ChangeStatsEffect Growth = new ChangeStatsEffect(Params);
            Growth.Target = ChangeStatsEffect.Targets.Self;
            Growth.Stat = ChangeStatsEffect.Stats.MaxHP;
            Growth.SignOperator = Core.Operators.SignOperators.PlusEqual;
            Growth.Value = _MaxHPGain.ToString(CultureInfo.InvariantCulture);
            LocalContext.SelfCreature.Creature.Enchant = EnchantHelper.CreateEnchant(Name, new OnLandCommandRequirement(Params), Growth, IconHolder.Icons.sprCreatureHustle);
            return "Growth Command";
        }

        protected override BaseEffect DoCopy()
        {
            EnchantGrowthCommandEffect NewEffect = new EnchantGrowthCommandEffect(Params);
            NewEffect.DoCopyMembers(this);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            EnchantGrowthCommandEffect Source = (EnchantGrowthCommandEffect)Copy;
            _MaxHPGain = Source._MaxHPGain;
        }

        #region Properties

        [Category("Enchant")]
        [Description("The maximum HP gained with each territory command.")]
        [DefaultValue(20)]
        public int MaxHPGain
        {
            get
            {
                return _MaxHPGain;
            }
            set
            {
                _MaxHPGain = value;
            }
        }

        #endregion
    }
}
