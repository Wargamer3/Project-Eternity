using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The damage of the Strike ignores a part of the Hardness of the thing it hits, as a wall. The highest amount is kept. Runs at the Before Strike Damage moment.
    public sealed class StrikeIgnoresHardnessEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Ignores Hardness";

        private int _Hardness = 5;
        private int _Divisor = 1;

        public StrikeIgnoresHardnessEffect()
            : base(Name, false)
        {
        }

        public StrikeIgnoresHardnessEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Hardness = BR.ReadInt32();
            _Divisor = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Hardness);
            BW.Write(_Divisor);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            StrikeRoll Roll = Params.BattleContext.Roll;
            Roll.RaiseIgnoredObjectHardness(_Hardness);
            Roll.HardnessDivisor = Math.Max(Roll.HardnessDivisor, _Divisor);
            return "Ignores " + _Hardness + " Hardness";
        }

        protected override BaseEffect DoCopy()
        {
            StrikeIgnoresHardnessEffect NewEffect = new StrikeIgnoresHardnessEffect(Params);
            NewEffect._Hardness = _Hardness;
            NewEffect._Divisor = _Divisor;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeIgnoresHardnessEffect CopyEffect = (StrikeIgnoresHardnessEffect)Copy;
            _Hardness = CopyEffect._Hardness;
            _Divisor = CopyEffect._Divisor;
        }

        #region Properties

        [Category("Hardness")]
        [Description("How much of the Hardness is ignored.")]
        [DefaultValue(5)]
        public int Hardness
        {
            get
            {
                return _Hardness;
            }
            set
            {
                _Hardness = value;
            }
        }

        [Category("Strike")]
        [Description("The Hardness of the creature the Strike hits is divided by it, as 2 for half its Hardness. 1 for all of it.")]
        [DefaultValue(1)]
        public int Divisor
        {
            get
            {
                return _Divisor;
            }
            set
            {
                _Divisor = value;
            }
        }

        #endregion
    }
}
