using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Effects;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{//Prevents changing the level of the target territory.
    public sealed class EnchantDesertStormEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Desert Storm";

        private int _Turns = 2;

        public EnchantDesertStormEffect()
            : base(Name, false)
        {
        }

        public EnchantDesertStormEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Turns = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Turns);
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

            ExpectedCreatureState.SetEnchantmentGoldEstimate(Name, -SpellBoardValue.GetLandUpgradeValue(ExpectedCreatureState.Owner) / 2);
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            LandLevelLockEffect NewLandLevelLock = new LandLevelLockEffect(Params);
            if (_Turns > 0)
            {
                NewLandLevelLock.Lifetime[0].LifetimeType = SkillEffect.LifetimeTypeTurns;
                NewLandLevelLock.Lifetime[0].LifetimeTypeValue = _Turns;
            }

            LocalContext.SelfCreature.Creature.Enchant = EnchantHelper.CreatePassiveEnchant(Name, NewLandLevelLock, IconHolder.Icons.sprCreatureDrought);

            return "Desert Storm";
        }

        protected override BaseEffect DoCopy()
        {
            EnchantDesertStormEffect NewEffect = new EnchantDesertStormEffect(Params);
            NewEffect._Turns = _Turns;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            EnchantDesertStormEffect SourceEffect = (EnchantDesertStormEffect)Copy;
            _Turns = SourceEffect._Turns;
        }

        #region Properties

        [Category("Effects")]
        [Description("The number of rounds the enchantment lasts. 0 keeps it until it is removed.")]
        [DefaultValue(2)]
        public int Turns
        {
            get
            {
                return _Turns;
            }
            set
            {
                _Turns = value;
            }
        }

        #endregion
    }
}
