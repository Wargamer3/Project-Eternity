using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid while the spell being cast is cast with this many actions.
    public sealed class SpellActionsSpentRequirement : LifeSimRequirement
    {
        private int _Actions = 2;

        public SpellActionsSpentRequirement()
            : this(null)
        {
        }

        public SpellActionsSpentRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Spell Actions Spent", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Actions = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Actions);
        }

        public override bool CanActivatePassive()
        {
            return Params.SpellCastContext.ActionsSpent == _Actions;
        }

        public override BaseSkillRequirement Copy()
        {
            SpellActionsSpentRequirement NewRequirement = new SpellActionsSpentRequirement(Params);
            NewRequirement._Actions = _Actions;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SpellActionsSpentRequirement CopyRequirement = (SpellActionsSpentRequirement)Copy;
            _Actions = CopyRequirement._Actions;
        }

        #region Properties

        [Category("Spell")]
        [Description("Actions spent on the spell.")]
        [DefaultValue(2)]
        public int Actions
        {
            get
            {
                return _Actions;
            }
            set
            {
                _Actions = value;
            }
        }

        #endregion
    }
}
