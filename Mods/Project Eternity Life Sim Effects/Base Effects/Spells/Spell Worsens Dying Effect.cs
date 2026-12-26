using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The dying value of the patient goes up by 1 on the degree of the check of the action.
    public sealed class SpellWorsensDyingEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Worsens Dying";

        private string _When = "CriticalFailure";

        public SpellWorsensDyingEffect()
            : base(Name, false)
        {
        }

        public SpellWorsensDyingEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _When = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_When);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.Treatment.WorsensDyingWhen = _When;
            return "Can worsen dying";
        }

        protected override BaseEffect DoCopy()
        {
            SpellWorsensDyingEffect NewEffect = new SpellWorsensDyingEffect(Params);
            NewEffect._When = _When;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellWorsensDyingEffect CopyEffect = (SpellWorsensDyingEffect)Copy;
            _When = CopyEffect._When;
        }

        #region Properties

        [Category("Treatment")]
        [Description("The degrees of the check that raise it: Always, Hit for any success, Success for one that isn't critical, Critical, Failure for any, FailureOnly, CriticalFailure, or several separated by |.")]
        [DefaultValue("CriticalFailure")]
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

        #endregion
    }
}
