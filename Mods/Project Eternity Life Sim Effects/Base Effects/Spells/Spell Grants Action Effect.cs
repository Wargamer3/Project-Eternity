using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // While the spell lasts, its user can cast another spell through a capability, without a slot, as eating fire grants a breath of smoke: the granted spell can end
    // this one once cast, or be cast at once as part of the reaction once the triggering damage is dealt, as a bottled storm released at once. A new cast of the
    // spell ends the earlier one. Added at the Spell Cast moment.
    public sealed class SpellGrantsActionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Grants Action";

        private string _SpellPath = "";
        private string _CapabilityPath = "";
        private bool _EndsWhenCast = true;
        private bool _UsesAtOnce = false;

        public SpellGrantsActionEffect()
            : base(Name, false)
        {
        }

        public SpellGrantsActionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SpellPath = BR.ReadString();
            _CapabilityPath = BR.ReadString();
            _EndsWhenCast = BR.ReadBoolean();
            _UsesAtOnce = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SpellPath);
            BW.Write(_CapabilityPath);
            BW.Write(_EndsWhenCast);
            BW.Write(_UsesAtOnce);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            ActiveSpell LastingSpell = SpellCastContext.LastingSpell;
            LastingSpell.GrantedSpellPath = _SpellPath;
            LastingSpell.GrantedCapabilityPath = _CapabilityPath;
            LastingSpell.EndsWhenGrantedSpellCast = _EndsWhenCast;
            SpellCastContext.Outcome.UsesGrantedSpellAtOnce |= _UsesAtOnce;

            return "Grants an action";
        }

        protected override BaseEffect DoCopy()
        {
            SpellGrantsActionEffect NewEffect = new SpellGrantsActionEffect(Params);

            NewEffect._SpellPath = _SpellPath;
            NewEffect._CapabilityPath = _CapabilityPath;
            NewEffect._EndsWhenCast = _EndsWhenCast;
            NewEffect._UsesAtOnce = _UsesAtOnce;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellGrantsActionEffect CopyEffect = (SpellGrantsActionEffect)Copy;

            _SpellPath = CopyEffect._SpellPath;
            _CapabilityPath = CopyEffect._CapabilityPath;
            _EndsWhenCast = CopyEffect._EndsWhenCast;
            _UsesAtOnce = CopyEffect._UsesAtOnce;
        }

        #region Properties

        [Category("Granted Action")]
        [Description("The spell granted, as Pathfinder 2e/Spell Actions/Belch Smoke.")]
        [DefaultValue("")]
        public string SpellPath
        {
            get
            {
                return _SpellPath;
            }
            set
            {
                _SpellPath = value;
            }
        }

        [Category("Granted Action")]
        [Description("The capability that casts the granted spell, as Pathfinder 2e/Spell Actions/Belch Smoke.")]
        [DefaultValue("")]
        public string CapabilityPath
        {
            get
            {
                return _CapabilityPath;
            }
            set
            {
                _CapabilityPath = value;
            }
        }

        [Category("Granted Action")]
        [Description("True when casting the granted spell ends this spell.")]
        [DefaultValue(true)]
        public bool EndsWhenCast
        {
            get
            {
                return _EndsWhenCast;
            }
            set
            {
                _EndsWhenCast = value;
            }
        }

        [Category("Granted Action")]
        [Description("True when the granted spell is cast at once, at a creature its user chooses, once the triggering damage is dealt.")]
        [DefaultValue(false)]
        public bool UsesAtOnce
        {
            get
            {
                return _UsesAtOnce;
            }
            set
            {
                _UsesAtOnce = value;
            }
        }

        #endregion
    }
}
