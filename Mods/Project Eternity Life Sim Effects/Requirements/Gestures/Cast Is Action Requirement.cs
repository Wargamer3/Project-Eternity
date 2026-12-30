using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid for an action that is not a spell, as a Demoralize, or for a spell.
    public sealed class CastIsActionRequirement : LifeSimRequirement
    {
        private bool _IsAction = true;

        public CastIsActionRequirement()
            : this(null)
        {
        }

        public CastIsActionRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Cast Is Action", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _IsAction = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_IsAction);
        }

        public override bool CanActivatePassive()
        {
            return Params.SpellCastContext.CastSpell.IsAction() == _IsAction;
        }

        public override BaseSkillRequirement Copy()
        {
            CastIsActionRequirement NewRequirement = new CastIsActionRequirement(Params);
            NewRequirement._IsAction = _IsAction;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CastIsActionRequirement CopyRequirement = (CastIsActionRequirement)Copy;
            _IsAction = CopyRequirement._IsAction;
        }

        #region Properties

        [Category("Cast")]
        [Description("True for an action, false for a spell.")]
        [DefaultValue(true)]
        public bool IsAction
        {
            get
            {
                return _IsAction;
            }
            set
            {
                _IsAction = value;
            }
        }

        #endregion
    }
}
