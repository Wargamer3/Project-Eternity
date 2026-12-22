using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the degree of its result, a flying target stops flying and falls, as a spell that pushes it to the ground. Its landing follows its conditions, such as one
    // the spell gives that sets the DC to arrest the fall or doubles the damage.
    public sealed class SpellGroundTargetEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Ground Target";

        private string _When = "Failure";
        private bool _LandsGently = false;

        public SpellGroundTargetEffect()
            : base(Name, false)
        {
        }

        public SpellGroundTargetEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _When = BR.ReadString();
            _LandsGently = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_When);
            BW.Write(_LandsGently);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.GroundsWhen = _When;
            Params.SpellCastContext.Outcome.GroundsGently = _LandsGently;
            return "Grounds the target on " + _When;
        }

        protected override BaseEffect DoCopy()
        {
            SpellGroundTargetEffect NewEffect = new SpellGroundTargetEffect(Params);
            NewEffect._When = _When;
            NewEffect._LandsGently = _LandsGently;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellGroundTargetEffect CopyEffect = (SpellGroundTargetEffect)Copy;
            _When = CopyEffect._When;
            _LandsGently = CopyEffect._LandsGently;
        }

        #region Properties

        [Category("Fall")]
        [Description("The degree of the result that makes a flying target fall: Critical, Success, FailureOnly, Failure (both failures), CriticalFailure, Hit or Always.")]
        [DefaultValue("Failure")]
        public string When
        {
            get
            {
                return _When;
            }
            set
            {
                _When = value;
            }
        }

        [Category("Fall")]
        [Description("True when the target reaches the ground without damage from the fall.")]
        [DefaultValue(false)]
        public bool LandsGently
        {
            get
            {
                return _LandsGently;
            }
            set
            {
                _LandsGently = value;
            }
        }

        #endregion
    }
}
