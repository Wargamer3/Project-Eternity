using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Shove of the character pushes its target farther.
    public sealed class ShovePushExtraStepsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Shove Push Extra Steps";

        private int _SuccessExtraSteps = 0;
        private int _CriticalSuccessExtraSteps = 0;

        public ShovePushExtraStepsEffect()
            : base(Name, false)
        {
        }

        public ShovePushExtraStepsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SuccessExtraSteps = BR.ReadInt32();
            _CriticalSuccessExtraSteps = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SuccessExtraSteps);
            BW.Write(_CriticalSuccessExtraSteps);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimShovePushContext PushContext = Params.ShovePushContext;
            if (PushContext.CriticalSuccess)
            {
                PushContext.ExtraSteps += _CriticalSuccessExtraSteps;
            }
            else
            {
                PushContext.ExtraSteps += _SuccessExtraSteps;
            }

            return "Push extended";
        }

        protected override BaseEffect DoCopy()
        {
            ShovePushExtraStepsEffect NewEffect = new ShovePushExtraStepsEffect(Params);

            NewEffect._SuccessExtraSteps = _SuccessExtraSteps;
            NewEffect._CriticalSuccessExtraSteps = _CriticalSuccessExtraSteps;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            ShovePushExtraStepsEffect CopyEffect = (ShovePushExtraStepsEffect)Copy;

            _SuccessExtraSteps = CopyEffect._SuccessExtraSteps;
            _CriticalSuccessExtraSteps = CopyEffect._CriticalSuccessExtraSteps;
        }

        #region Properties

        [Category("Push")]
        [Description("Steps of 5 feet added to the push on a success.")]
        [DefaultValue(0)]
        public int SuccessExtraSteps
        {
            get
            {
                return _SuccessExtraSteps;
            }
            set
            {
                _SuccessExtraSteps = value;
            }
        }

        [Category("Push")]
        [Description("Steps of 5 feet added to the push on a critical success.")]
        [DefaultValue(0)]
        public int CriticalSuccessExtraSteps
        {
            get
            {
                return _CriticalSuccessExtraSteps;
            }
            set
            {
                _CriticalSuccessExtraSteps = value;
            }
        }

        #endregion
    }
}
