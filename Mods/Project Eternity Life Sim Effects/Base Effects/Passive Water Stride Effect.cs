using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Strides of the character in a straight line cross level water. It falls in when one ends there.
    public sealed class PassiveWaterStrideEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Water Stride";

        private int _GroundPercent = 50;

        public PassiveWaterStrideEffect()
            : base(Name, false)
        {
        }

        public PassiveWaterStrideEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _GroundPercent = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_GroundPercent);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.LowerWaterStrideGround(_GroundPercent);
            return "Runs over water";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveWaterStrideEffect NewEffect = new PassiveWaterStrideEffect(Params);
            NewEffect._GroundPercent = _GroundPercent;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveWaterStrideEffect CopyEffect = (PassiveWaterStrideEffect)Copy;
            _GroundPercent = CopyEffect._GroundPercent;
        }

        #region Properties

        [Category("Stride")]
        [Description("How much of its Speed must be over the ground for it, in percent. 0 for any Stride that starts on the ground. The lowest one counts.")]
        [DefaultValue(50)]
        public int GroundPercent
        {
            get
            {
                return _GroundPercent;
            }

            set
            {
                _GroundPercent = value;
            }
        }

        #endregion
    }
}
