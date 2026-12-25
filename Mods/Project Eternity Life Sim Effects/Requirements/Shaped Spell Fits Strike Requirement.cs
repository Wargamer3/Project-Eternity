using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the Shapes Spell moment, valid for a spell a Strike can deliver: cast with actions, with a spell attack or a save, and without a Strike or a barrier of its own.
    public sealed class ShapedSpellFitsStrikeRequirement : LifeSimRequirement
    {
        private bool _ReachesSeveral = false;
        private bool _DealsDamage = false;

        public ShapedSpellFitsStrikeRequirement()
            : this(null)
        {
        }

        public ShapedSpellFitsStrikeRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Shaped Spell Fits Strike", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ReachesSeveral = BR.ReadBoolean();
            _DealsDamage = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_ReachesSeveral);
            BW.Write(_DealsDamage);
        }

        public override bool CanActivatePassive()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            bool HasDefense = SpellCastContext.Defense != Spell.Defenses.None;
            if (!HasDefense || SpellCastContext.CastSpell.CastingTime != Spell.CastingTimes.Actions || SpellCastContext.ListStrike.Count > 0 || SpellCastContext.Barrier.IsPlacedByUser())
            {
                return false;
            }

            if (_DealsDamage && SpellCastContext.ListDamage.Count == 0)
            {
                return false;
            }

            return !_ReachesSeveral || CastableSpell.HasArea(SpellCastContext.Area) || SpellCastContext.MaxTargets > 1 || SpellCastContext.Spread.SecondTargetFeet > 0;
        }

        public override BaseSkillRequirement Copy()
        {
            ShapedSpellFitsStrikeRequirement NewRequirement = new ShapedSpellFitsStrikeRequirement(Params);
            NewRequirement._ReachesSeveral = _ReachesSeveral;
            NewRequirement._DealsDamage = _DealsDamage;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            ShapedSpellFitsStrikeRequirement CopyRequirement = (ShapedSpellFitsStrikeRequirement)Copy;
            _ReachesSeveral = CopyRequirement._ReachesSeveral;
            _DealsDamage = CopyRequirement._DealsDamage;
        }

        #region Properties

        [Category("Spell")]
        [Description("Only for a spell with an area or several targets.")]
        [DefaultValue(false)]
        public bool ReachesSeveral
        {
            get
            {
                return _ReachesSeveral;
            }

            set
            {
                _ReachesSeveral = value;
            }
        }

        [Category("Spell")]
        [Description("Only for a spell that deals damage.")]
        [DefaultValue(false)]
        public bool DealsDamage
        {
            get
            {
                return _DealsDamage;
            }

            set
            {
                _DealsDamage = value;
            }
        }

        #endregion
    }
}
