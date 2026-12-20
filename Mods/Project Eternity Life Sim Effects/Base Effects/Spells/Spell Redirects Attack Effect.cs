using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At a degree of its save, the attack that triggered the reaction spell is resolved against the target instead of the spell user, as a creature swapped
    // into its way. Added at the Spell Cast moment of a spell cast as the reaction to an attack.
    public sealed class SpellRedirectsAttackEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Redirects Attack";

        private string _When = "Failure";

        public SpellRedirectsAttackEffect()
            : base(Name, false)
        {
        }

        public SpellRedirectsAttackEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.Outcome.RedirectsAttackWhen = _When;
            return "Attack redirected";
        }

        protected override BaseEffect DoCopy()
        {
            SpellRedirectsAttackEffect NewEffect = new SpellRedirectsAttackEffect(Params);

            NewEffect._When = _When;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellRedirectsAttackEffect CopyEffect = (SpellRedirectsAttackEffect)Copy;

            _When = CopyEffect._When;
        }

        #region Properties

        [Category("Redirect")]
        [Description("Save degree that redirects the attack to the target: Critical, Success, FailureOnly, Failure (both failures) or CriticalFailure.")]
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

        #endregion
    }
}
