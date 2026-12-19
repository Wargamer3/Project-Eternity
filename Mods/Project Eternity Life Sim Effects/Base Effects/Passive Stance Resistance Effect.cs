using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Gives resistance to all damage until the character leaves its stance. The resistance grows with the level of the character.
    public sealed class PassiveStanceResistanceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Stance Resistance";

        private int _BaseResistance = 2;
        private int _FirstIncreaseLevel = 12;
        private int _LevelsPerIncrease = 4;
        private int _MaximumResistance = 5;

        public PassiveStanceResistanceEffect()
            : base(Name, false)
        {
        }

        public PassiveStanceResistanceEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _BaseResistance = BR.ReadInt32();
            _FirstIncreaseLevel = BR.ReadInt32();
            _LevelsPerIncrease = BR.ReadInt32();
            _MaximumResistance = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_BaseResistance);
            BW.Write(_FirstIncreaseLevel);
            BW.Write(_LevelsPerIncrease);
            BW.Write(_MaximumResistance);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter TraitOwner = Params.BattleContext.Self;
            int Resistance = _BaseResistance;
            if (_LevelsPerIncrease > 0 && TraitOwner.Level >= _FirstIncreaseLevel)
            {
                Resistance += 1 + (TraitOwner.Level - _FirstIncreaseLevel) / _LevelsPerIncrease;
            }

            TraitOwner.Combat.StanceResistance = Math.Max(TraitOwner.Combat.StanceResistance, Math.Min(Resistance, _MaximumResistance));

            return "Stance resistance " + Math.Min(Resistance, _MaximumResistance);
        }

        protected override BaseEffect DoCopy()
        {
            PassiveStanceResistanceEffect NewEffect = new PassiveStanceResistanceEffect(Params);

            NewEffect._BaseResistance = _BaseResistance;
            NewEffect._FirstIncreaseLevel = _FirstIncreaseLevel;
            NewEffect._LevelsPerIncrease = _LevelsPerIncrease;
            NewEffect._MaximumResistance = _MaximumResistance;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveStanceResistanceEffect CopyEffect = (PassiveStanceResistanceEffect)Copy;

            _BaseResistance = CopyEffect._BaseResistance;
            _FirstIncreaseLevel = CopyEffect._FirstIncreaseLevel;
            _LevelsPerIncrease = CopyEffect._LevelsPerIncrease;
            _MaximumResistance = CopyEffect._MaximumResistance;
        }

        #region Properties

        [Category("Resistance")]
        [Description("Initial resistance to all damage while the stance is active.")]
        [DefaultValue(2)]
        public int BaseResistance
        {
            get
            {
                return _BaseResistance;
            }
            set
            {
                _BaseResistance = value;
            }
        }

        [Category("Resistance")]
        [Description("Level at which resistance first increases by 1.")]
        [DefaultValue(12)]
        public int FirstIncreaseLevel
        {
            get
            {
                return _FirstIncreaseLevel;
            }
            set
            {
                _FirstIncreaseLevel = value;
            }
        }

        [Category("Resistance")]
        [Description("Number of levels between increases after the first. Use 0 for a fixed amount.")]
        [DefaultValue(4)]
        public int LevelsPerIncrease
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

        [Category("Resistance")]
        [Description("Highest resistance granted by level scaling.")]
        [DefaultValue(5)]
        public int MaximumResistance
        {
            get
            {
                return _MaximumResistance;
            }
            set
            {
                _MaximumResistance = value;
            }
        }

        #endregion
    }
}
