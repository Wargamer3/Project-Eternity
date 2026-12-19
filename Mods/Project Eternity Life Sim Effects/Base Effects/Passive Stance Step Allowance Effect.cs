using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Lets the character Step farther when its Speed is high enough, until it leaves its stance, as Tiger Stance does.
    public sealed class PassiveStanceStepAllowanceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Stance Step Allowance";

        private int _MinimumSpeedFeet;
        private int _DistanceFeet;

        public PassiveStanceStepAllowanceEffect()
            : base(Name, false)
        {
        }

        public PassiveStanceStepAllowanceEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MinimumSpeedFeet = BR.ReadInt32();
            _DistanceFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_MinimumSpeedFeet);
            BW.Write(_DistanceFeet);
        }

        public override bool CanActivate()
        {
            return _DistanceFeet > Params.BattleContext.Self.Combat.StanceStepAllowance.DistanceFeet;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.StanceStepAllowance = new StepAllowance(_MinimumSpeedFeet, _DistanceFeet);

            return "Step up to " + _DistanceFeet + " feet";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveStanceStepAllowanceEffect NewEffect = new PassiveStanceStepAllowanceEffect(Params);

            NewEffect._MinimumSpeedFeet = _MinimumSpeedFeet;
            NewEffect._DistanceFeet = _DistanceFeet;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveStanceStepAllowanceEffect CopyEffect = (PassiveStanceStepAllowanceEffect)Copy;

            _MinimumSpeedFeet = CopyEffect._MinimumSpeedFeet;
            _DistanceFeet = CopyEffect._DistanceFeet;
        }

        #region Properties

        [Category("Step")]
        [Description("Minimum land Speed in feet needed for this Step distance.")]
        [DefaultValue(0)]
        public int MinimumSpeedFeet
        {
            get
            {
                return _MinimumSpeedFeet;
            }

            set
            {
                _MinimumSpeedFeet = value;
            }
        }

        [Category("Step")]
        [Description("Maximum Step distance in feet while in the stance.")]
        [DefaultValue(0)]
        public int DistanceFeet
        {
            get
            {
                return _DistanceFeet;
            }

            set
            {
                _DistanceFeet = value;
            }
        }

        #endregion
    }
}
