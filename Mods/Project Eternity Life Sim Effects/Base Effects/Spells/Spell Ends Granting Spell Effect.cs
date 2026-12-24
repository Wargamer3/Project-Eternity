using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell that granted this one ends on the degree of the save, as a touch of death once its target survives the word. Runs at the Spell Cast moment of a spell that
    // the Spell Grants Action effect of another one grants, without its EndsWhenCast.
    public sealed class SpellEndsGrantingSpellEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Ends Granting Spell";

        private string _When = "Success";

        public SpellEndsGrantingSpellEffect()
            : base(Name, false)
        {
        }

        public SpellEndsGrantingSpellEffect(LifeSimCharacterParams Params)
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
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            if (SpellCastContext.GrantingSpell == null)
            {
                return "Not granted by a spell";
            }

            SpellCastContext.Outcome.GrantingSpell = SpellCastContext.GrantingSpell;
            SpellCastContext.Outcome.EndsGrantingSpellWhen = _When;
            return "Ends its granting spell";
        }

        protected override BaseEffect DoCopy()
        {
            SpellEndsGrantingSpellEffect NewEffect = new SpellEndsGrantingSpellEffect(Params);
            NewEffect._When = _When;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellEndsGrantingSpellEffect CopyEffect = (SpellEndsGrantingSpellEffect)Copy;
            _When = CopyEffect._When;
        }

        #region Properties

        [Category("Result")]
        [Description("Degree of the save that ends it: CriticalSuccess, Critical, Hit, Success, Failure, FailureOnly or CriticalFailure.")]
        [DefaultValue("Success")]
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
