using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The precision dice of the Strike that show less count as this. Runs at the Before Strike Damage moment.
    public sealed class StrikeMinimumPrecisionDieEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Minimum Precision Die";

        private int _Face = 3;

        public StrikeMinimumPrecisionDieEffect()
            : base(Name, false)
        {
        }

        public StrikeMinimumPrecisionDieEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Face = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Face);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            StrikeRoll Roll = Params.BattleContext.Roll;
            Roll.MinimumPrecisionFace = Math.Max(Roll.MinimumPrecisionFace, _Face);
            return "Precision dice of " + _Face + " or more";
        }

        protected override BaseEffect DoCopy()
        {
            StrikeMinimumPrecisionDieEffect NewEffect = new StrikeMinimumPrecisionDieEffect(Params);
            NewEffect._Face = _Face;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeMinimumPrecisionDieEffect CopyEffect = (StrikeMinimumPrecisionDieEffect)Copy;
            _Face = CopyEffect._Face;
        }

        #region Properties

        [Category("Damage")]
        [Description("The least a precision die counts for.")]
        [DefaultValue(3)]
        public int Face
        {
            get
            {
                return _Face;
            }
            set
            {
                _Face = value;
            }
        }

        #endregion
    }
}
