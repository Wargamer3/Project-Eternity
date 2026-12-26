using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The treatment cures the most serious affliction of some types its patient has on the degree of the check of the action.
    public sealed class SpellCuresAfflictionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Cures Affliction";

        private string _When = "Hit";
        private string _AfflictionTypes = "Disease";

        public SpellCuresAfflictionEffect()
            : base(Name, false)
        {
        }

        public SpellCuresAfflictionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _When = BR.ReadString();
            _AfflictionTypes = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_When);
            BW.Write(_AfflictionTypes);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.Treatment.CuresWhen = _When;
            Params.SpellCastContext.Outcome.Treatment.CuredAfflictionTypes = _AfflictionTypes;
            return "Can cure";
        }

        protected override BaseEffect DoCopy()
        {
            SpellCuresAfflictionEffect NewEffect = new SpellCuresAfflictionEffect(Params);
            NewEffect._When = _When;
            NewEffect._AfflictionTypes = _AfflictionTypes;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellCuresAfflictionEffect CopyEffect = (SpellCuresAfflictionEffect)Copy;
            _When = CopyEffect._When;
            _AfflictionTypes = CopyEffect._AfflictionTypes;
        }

        #region Properties

        [Category("Treatment")]
        [Description("The degrees of the check that cure it: Always, Hit for any success, Success for one that isn't critical, Critical, Failure for any, FailureOnly, CriticalFailure, or several separated by |.")]
        [DefaultValue("Hit")]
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

        [Category("Treatment")]
        [Description("The types of affliction, separated by |: Curse, Disease or Poison.")]
        [DefaultValue("Disease")]
        public string AfflictionTypes
        {
            get
            {
                return _AfflictionTypes;
            }

            set
            {
                _AfflictionTypes = value;
            }
        }

        #endregion
    }
}
