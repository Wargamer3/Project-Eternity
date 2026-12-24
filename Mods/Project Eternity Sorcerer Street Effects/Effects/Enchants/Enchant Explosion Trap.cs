using System.IO;
using System.Collections.Generic;
using System.Globalization;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The next player who stops on the land loses a part of their gold and its creature is damaged.
    /// </summary>
    public sealed class EnchantExplosionTrapEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Explosion Trap";

        private int _GoldPercent = 40;
        private int _Damage = 20;

        public EnchantExplosionTrapEffect()
            : this(null)
        {
        }

        public EnchantExplosionTrapEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _GoldPercent = BR.ReadInt32();
            _Damage = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_GoldPercent);
            BW.Write(_Damage);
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

            AIEffectPreview Preview = Params.AIEffectPreview;
            Preview.ResourceEstimates.AddBoardGoldEstimate(SpellBoardValue.GetWaitingEffectValueForAI(Params.Map, Preview, ExpectedCreatureState.Territory, CreateGoldLoss()));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            DamageLandCreatureEffect Explosion = new DamageLandCreatureEffect(Params);
            Explosion.Damage = _Damage;
            LocalContext.ActiveTerrain.Enchant = EnchantHelper.CreatePassiveEnchant(Name, new List<BaseEffect>() { CreateGoldLoss(), Explosion }, IconHolder.Icons.sprCreatureQuicksand);
            return "Explosion Trap";
        }

        private GainGoldEffect CreateGoldLoss()
        {
            GainGoldEffect GoldLoss = new GainGoldEffect(Params);
            GoldLoss.Target = GainGoldEffect.Targets.SelectedPlayer;
            GoldLoss.Value = "-targetplayer.gold*" + _GoldPercent.ToString(CultureInfo.InvariantCulture) + "/100";
            return GoldLoss;
        }

        protected override BaseEffect DoCopy()
        {
            EnchantExplosionTrapEffect NewEffect = new EnchantExplosionTrapEffect(Params);
            NewEffect.DoCopyMembers(this);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            EnchantExplosionTrapEffect Source = (EnchantExplosionTrapEffect)Copy;
            _GoldPercent = Source._GoldPercent;
            _Damage = Source._Damage;
        }

        #region Properties

        [Category("Enchant")]
        [Description("The percentage of their gold the player loses.")]
        [DefaultValue(40)]
        public int GoldPercent
        {
            get
            {
                return _GoldPercent;
            }
            set
            {
                _GoldPercent = value;
            }
        }

        [Category("Enchant")]
        [Description("The damage the creature of the land receives.")]
        [DefaultValue(20)]
        public int Damage
        {
            get
            {
                return _Damage;
            }
            set
            {
                _Damage = value;
            }
        }

        #endregion
    }
}
