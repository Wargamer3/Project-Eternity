using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell the character cast affects nobody but itself, and took it a number of actions.
    public sealed class TriggeringSpellAffectsUserAloneRequirement : LifeSimRequirement
    {
        private int _MinimumActions = 1;
        private int _MaximumActions = 3;

        public TriggeringSpellAffectsUserAloneRequirement()
            : this(null)
        {
        }

        public TriggeringSpellAffectsUserAloneRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Triggering Spell Affects User Alone", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MinimumActions = BR.ReadInt32();
            _MaximumActions = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_MinimumActions);
            BW.Write(_MaximumActions);
        }

        public override bool CanActivatePassive()
        {
            TriggeringSpell CastingSpell = Params.SpellCastContext.Trigger.Spell;
            if (CastingSpell == null || CastingSpell.HasArea || CastingSpell.ActionsSpent < _MinimumActions || CastingSpell.ActionsSpent > _MaximumActions)
            {
                return false;
            }

            foreach (PlayerCharacter SpellTarget in CastingSpell.ListTarget)
            {
                if (SpellTarget != CastingSpell.SpellUser)
                {
                    return false;
                }
            }

            return CastingSpell.ListTarget.Count > 0 || CastingSpell.CastSpell.Range == Spell.Ranges.None;
        }

        public override BaseSkillRequirement Copy()
        {
            TriggeringSpellAffectsUserAloneRequirement NewRequirement = new TriggeringSpellAffectsUserAloneRequirement(Params);
            NewRequirement._MinimumActions = _MinimumActions;
            NewRequirement._MaximumActions = _MaximumActions;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            TriggeringSpellAffectsUserAloneRequirement CopyRequirement = (TriggeringSpellAffectsUserAloneRequirement)Copy;
            _MinimumActions = CopyRequirement._MinimumActions;
            _MaximumActions = CopyRequirement._MaximumActions;
        }

        #region Properties

        [Category("Requirement")]
        [Description("The fewest actions the spell was cast with.")]
        [DefaultValue(1)]
        public int MinimumActions
        {
            get
            {
                return _MinimumActions;
            }

            set
            {
                _MinimumActions = value;
            }
        }

        [Category("Requirement")]
        [Description("The most actions the spell was cast with.")]
        [DefaultValue(3)]
        public int MaximumActions
        {
            get
            {
                return _MaximumActions;
            }

            set
            {
                _MaximumActions = value;
            }
        }

        #endregion
    }
}
