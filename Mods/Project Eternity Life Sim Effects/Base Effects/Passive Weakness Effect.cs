using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creature takes more damage of some types, as a being of fire from cold.
    public sealed class PassiveWeaknessEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Weakness";

        private string _DamageTypes = "Cold";
        private int _Amount = 0;
        private int _LevelsPerPoint = 0;
        private int _Minimum = 1;

        public PassiveWeaknessEffect()
            : base(Name, false)
        {
        }

        public PassiveWeaknessEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DamageTypes = BR.ReadString();
            _Amount = BR.ReadInt32();
            _LevelsPerPoint = BR.ReadInt32();
            _Minimum = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DamageTypes);
            BW.Write(_Amount);
            BW.Write(_LevelsPerPoint);
            BW.Write(_Minimum);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter WeakCreature = Params.BattleContext.Self;
            int Weakness = _Amount;
            if (_LevelsPerPoint > 0)
            {
                Weakness += WeakCreature.Level / _LevelsPerPoint;
            }

            Weakness = Math.Max(_Minimum, Weakness);
            foreach (string DamageType in _DamageTypes.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                WeakCreature.Combat.RaiseWeakness(DamageType, Weakness);
            }

            return "Weakness " + Weakness + " to " + _DamageTypes;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveWeaknessEffect NewEffect = new PassiveWeaknessEffect(Params);
            NewEffect._DamageTypes = _DamageTypes;
            NewEffect._Amount = _Amount;
            NewEffect._LevelsPerPoint = _LevelsPerPoint;
            NewEffect._Minimum = _Minimum;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveWeaknessEffect CopyEffect = (PassiveWeaknessEffect)Copy;
            _DamageTypes = CopyEffect._DamageTypes;
            _Amount = CopyEffect._Amount;
            _LevelsPerPoint = CopyEffect._LevelsPerPoint;
            _Minimum = CopyEffect._Minimum;
        }

        #region Properties

        [Category("Weakness")]
        [Description("Damage types, separated by |.")]
        [DefaultValue("Cold")]
        public string DamageTypes
        {
            get
            {
                return _DamageTypes;
            }

            set
            {
                _DamageTypes = value;
            }
        }

        [Category("Weakness")]
        [Description("How much more.")]
        [DefaultValue(0)]
        public int Amount
        {
            get
            {
                return _Amount;
            }

            set
            {
                _Amount = value;
            }
        }

        [Category("Weakness")]
        [Description("One more for that many levels: 2 for half the level. 0 for none.")]
        [DefaultValue(0)]
        public int LevelsPerPoint
        {
            get
            {
                return _LevelsPerPoint;
            }

            set
            {
                _LevelsPerPoint = value;
            }
        }

        [Category("Weakness")]
        [Description("At least this much.")]
        [DefaultValue(1)]
        public int Minimum
        {
            get
            {
                return _Minimum;
            }

            set
            {
                _Minimum = value;
            }
        }

        #endregion
    }
}
