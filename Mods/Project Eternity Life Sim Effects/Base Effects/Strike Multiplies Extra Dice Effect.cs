using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The extra dice of a critical hit, as those of the deadly trait, count several times. The highest multiplier counts. Runs before the damage of the Strike (Before
    // Strike Damage).
    public sealed class StrikeMultipliesExtraDiceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Multiplies Extra Dice";

        private int _Multiplier = 2;

        public StrikeMultipliesExtraDiceEffect()
            : base(Name, false)
        {
        }

        public StrikeMultipliesExtraDiceEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Multiplier = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Multiplier);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            StrikeRoll Roll = Params.BattleContext.Roll;
            Roll.ExtraDiceMultiplier = Math.Max(Roll.ExtraDiceMultiplier, _Multiplier);
            return "Extra dice x" + _Multiplier;
        }

        protected override BaseEffect DoCopy()
        {
            StrikeMultipliesExtraDiceEffect NewEffect = new StrikeMultipliesExtraDiceEffect(Params);
            NewEffect._Multiplier = _Multiplier;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeMultipliesExtraDiceEffect CopyEffect = (StrikeMultipliesExtraDiceEffect)Copy;
            _Multiplier = CopyEffect._Multiplier;
        }

        #region Properties

        [Category("Damage")]
        [Description("How many times the dice count.")]
        [DefaultValue(2)]
        public int Multiplier
        {
            get
            {
                return _Multiplier;
            }

            set
            {
                _Multiplier = value;
            }
        }

        #endregion
    }
}
