using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the target check is for a creature the spell user chooses as the target of the spell, or, when it is excluded, for one a zone of the spell acts on: fire
    // left behind by a companion, the only creature the spell can be cast on, burns any other.
    public sealed class SpellTargetChosenRequirement : LifeSimRequirement
    {
        private bool _Excluded = false;

        public SpellTargetChosenRequirement()
            : this(null)
        {
        }

        public SpellTargetChosenRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Spell Target Chosen", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            return Params.SpellCastContext.ChoosesTarget != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            SpellTargetChosenRequirement NewRequirement = new SpellTargetChosenRequirement(Params);
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SpellTargetChosenRequirement CopyRequirement = (SpellTargetChosenRequirement)Copy;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Spell")]
        [Description("True for the creatures the zones of the spell act on instead of the target its user chooses.")]
        [DefaultValue(false)]
        public bool Excluded
        {
            get
            {
                return _Excluded;
            }
            set
            {
                _Excluded = value;
            }
        }

        #endregion
    }
}
