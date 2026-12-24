using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // While the spell lasts, attacks against each creature it affects ignore its concealment and count its cover some degrees lower, as a trail of light that follows it.
    // Runs at the Spell Cast moment.
    public sealed class SpellExposesCreatureEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Exposes Creature";

        private bool _NegatesConcealment = true;
        private int _CoverDegreesRemoved = 1;

        public SpellExposesCreatureEffect()
            : base(Name, false)
        {
        }

        public SpellExposesCreatureEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _NegatesConcealment = BR.ReadBoolean();
            _CoverDegreesRemoved = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_NegatesConcealment);
            BW.Write(_CoverDegreesRemoved);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.LastingSpell.NegatesConcealment = _NegatesConcealment;
            Params.SpellCastContext.LastingSpell.CoverDegreesRemoved = _CoverDegreesRemoved;
            return "Exposed";
        }

        protected override BaseEffect DoCopy()
        {
            SpellExposesCreatureEffect NewEffect = new SpellExposesCreatureEffect(Params);
            NewEffect._NegatesConcealment = _NegatesConcealment;
            NewEffect._CoverDegreesRemoved = _CoverDegreesRemoved;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellExposesCreatureEffect CopyEffect = (SpellExposesCreatureEffect)Copy;
            _NegatesConcealment = CopyEffect._NegatesConcealment;
            _CoverDegreesRemoved = CopyEffect._CoverDegreesRemoved;
        }

        #region Properties

        [Category("Attacks")]
        [Description("True when attacks against the creature ignore its concealment. A creature hidden from its attacker stays so.")]
        [DefaultValue(true)]
        public bool NegatesConcealment
        {
            get
            {
                return _NegatesConcealment;
            }
            set
            {
                _NegatesConcealment = value;
            }
        }

        [Category("Attacks")]
        [Description("How many degrees lower its cover counts: from greater to standard, to lesser, to none.")]
        [DefaultValue(1)]
        public int CoverDegreesRemoved
        {
            get
            {
                return _CoverDegreesRemoved;
            }
            set
            {
                _CoverDegreesRemoved = value;
            }
        }

        #endregion
    }
}
