using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the Shapes Spell moment, valid when the spell lasts, or when it does all it does at once when HasDuration is false.
    public sealed class ShapedSpellDurationRequirement : LifeSimRequirement
    {
        private bool _HasDuration = false;

        public ShapedSpellDurationRequirement()
            : this(null)
        {
        }

        public ShapedSpellDurationRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Shaped Spell Duration", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _HasDuration = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_HasDuration);
        }

        public override bool CanActivatePassive()
        {
            bool Lasts = Params.SpellCastContext.CastSpell.Duration != Spell.Durations.Instant;
            return Lasts == _HasDuration;
        }

        public override BaseSkillRequirement Copy()
        {
            ShapedSpellDurationRequirement NewRequirement = new ShapedSpellDurationRequirement(Params);
            NewRequirement._HasDuration = _HasDuration;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            ShapedSpellDurationRequirement CopyRequirement = (ShapedSpellDurationRequirement)Copy;
            _HasDuration = CopyRequirement._HasDuration;
        }

        #region Properties

        [Category("Spell")]
        [Description("True for a spell that lasts, false for one without a duration.")]
        [DefaultValue(false)]
        public bool HasDuration
        {
            get
            {
                return _HasDuration;
            }

            set
            {
                _HasDuration = value;
            }
        }

        #endregion
    }
}
