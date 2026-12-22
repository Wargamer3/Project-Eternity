using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // For a reaction spell, valid when the spell that triggered it targets the character, as one turned back on its user, or doesn't when Targeted is false.
    // A spell with an area targets no one.
    public sealed class TriggeringSpellTargetsRequirement : LifeSimRequirement
    {
        private bool _Targeted = true;

        public TriggeringSpellTargetsRequirement()
            : this(null)
        {
        }

        public TriggeringSpellTargetsRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Triggering Spell Targets", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Targeted = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Targeted);
        }

        public override bool CanActivatePassive()
        {
            return Params.SpellCastContext.Trigger.Spell.ListTarget.Contains(Params.BattleContext.Self) == _Targeted;
        }

        public override BaseSkillRequirement Copy()
        {
            TriggeringSpellTargetsRequirement NewRequirement = new TriggeringSpellTargetsRequirement(Params);

            NewRequirement._Targeted = _Targeted;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            TriggeringSpellTargetsRequirement CopyRequirement = (TriggeringSpellTargetsRequirement)Copy;

            _Targeted = CopyRequirement._Targeted;
        }

        #region Properties

        [Category("Spell")]
        [Description("True when the triggering spell must target the character, false when it must not.")]
        [DefaultValue(true)]
        public bool Targeted
        {
            get
            {
                return _Targeted;
            }
            set
            {
                _Targeted = value;
            }
        }

        #endregion
    }
}
