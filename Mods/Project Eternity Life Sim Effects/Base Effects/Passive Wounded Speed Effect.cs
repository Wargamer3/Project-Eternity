using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character has a status bonus to its Speeds while it is badly hurt, as one its pain drives on. Runs at the Refresh Passive Bonuses moment.
    public sealed class PassiveWoundedSpeedEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Wounded Speed";

        private int _Feet = 10;
        private int _Percent = 50;

        public PassiveWoundedSpeedEffect()
            : base(Name, false)
        {
        }

        public PassiveWoundedSpeedEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Feet = BR.ReadInt32();
            _Percent = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Feet);
            BW.Write(_Percent);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            CharacterCombat Combat = Params.BattleContext.Self.Combat;
            Combat.WoundedSpeedBonusFeet = _Feet;
            Combat.WoundedSpeedPercent = _Percent;
            return "+" + _Feet + " feet when hurt";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveWoundedSpeedEffect NewEffect = new PassiveWoundedSpeedEffect(Params);
            NewEffect._Feet = _Feet;
            NewEffect._Percent = _Percent;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveWoundedSpeedEffect CopyEffect = (PassiveWoundedSpeedEffect)Copy;
            _Feet = CopyEffect._Feet;
            _Percent = CopyEffect._Percent;
        }

        #region Properties

        [Category("Speed")]
        [Description("The bonus in feet.")]
        [DefaultValue(10)]
        public int Feet
        {
            get
            {
                return _Feet;
            }

            set
            {
                _Feet = value;
            }
        }

        [Category("Speed")]
        [Description("The most Hit Points it can have for it, in percent of its maximum.")]
        [DefaultValue(50)]
        public int Percent
        {
            get
            {
                return _Percent;
            }

            set
            {
                _Percent = value;
            }
        }

        #endregion
    }
}
