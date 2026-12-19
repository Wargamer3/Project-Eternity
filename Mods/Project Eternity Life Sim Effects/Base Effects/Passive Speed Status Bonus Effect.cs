using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Gives a status bonus to the Speed of the character from a level, growing with its level.
    public sealed class PassiveSpeedStatusBonusEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Speed Status Bonus";

        private byte _MinimumLevel = 1;
        private byte _BonusFeet;
        private byte _LevelsPerIncrease;
        private byte _IncreaseFeet;

        public PassiveSpeedStatusBonusEffect()
            : base(Name, false)
        {
        }

        public PassiveSpeedStatusBonusEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MinimumLevel = BR.ReadByte();
            _BonusFeet = BR.ReadByte();
            _LevelsPerIncrease = BR.ReadByte();
            _IncreaseFeet = BR.ReadByte();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_MinimumLevel);
            BW.Write(_BonusFeet);
            BW.Write(_LevelsPerIncrease);
            BW.Write(_IncreaseFeet);
        }

        public override bool CanActivate()
        {
            return Params.BattleContext.Self.Level >= _MinimumLevel;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter TraitOwner = Params.BattleContext.Self;
            int BonusFeet = _BonusFeet;
            if (_LevelsPerIncrease > 0)
            {
                BonusFeet += (TraitOwner.Level - _MinimumLevel) / _LevelsPerIncrease * _IncreaseFeet;
            }

            TraitOwner.Combat.RaiseStatusSpeedBonus(BonusFeet);

            return "Speed status bonus +" + BonusFeet + " feet";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveSpeedStatusBonusEffect NewEffect = new PassiveSpeedStatusBonusEffect(Params);

            NewEffect._MinimumLevel = _MinimumLevel;
            NewEffect._BonusFeet = _BonusFeet;
            NewEffect._LevelsPerIncrease = _LevelsPerIncrease;
            NewEffect._IncreaseFeet = _IncreaseFeet;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveSpeedStatusBonusEffect CopyEffect = (PassiveSpeedStatusBonusEffect)Copy;

            _MinimumLevel = CopyEffect._MinimumLevel;
            _BonusFeet = CopyEffect._BonusFeet;
            _LevelsPerIncrease = CopyEffect._LevelsPerIncrease;
            _IncreaseFeet = CopyEffect._IncreaseFeet;
        }

        #region Properties

        [Category("Speed")]
        [Description("First character level that receives this bonus.")]
        [DefaultValue(typeof(byte), "1")]
        public byte MinimumLevel
        {
            get
            {
                return _MinimumLevel;
            }

            set
            {
                _MinimumLevel = value;
            }
        }

        [Category("Speed")]
        [Description("Status bonus to Speed in feet at the minimum level.")]
        [DefaultValue(typeof(byte), "0")]
        public byte BonusFeet
        {
            get
            {
                return _BonusFeet;
            }

            set
            {
                _BonusFeet = value;
            }
        }

        [Category("Speed")]
        [Description("Number of levels after the minimum level between increases. Use zero for a fixed bonus.")]
        [DefaultValue(typeof(byte), "0")]
        public byte LevelsPerIncrease
        {
            get
            {
                return _LevelsPerIncrease;
            }

            set
            {
                _LevelsPerIncrease = value;
            }
        }

        [Category("Speed")]
        [Description("Additional feet gained at each increase.")]
        [DefaultValue(typeof(byte), "0")]
        public byte IncreaseFeet
        {
            get
            {
                return _IncreaseFeet;
            }

            set
            {
                _IncreaseFeet = value;
            }
        }

        #endregion
    }
}
