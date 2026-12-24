using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the character has the condition, as one a spell left it the last time it cast it.
    public sealed class CharacterHasConditionRequirement : LifeSimRequirement
    {
        private string _ConditionName = "";

        public CharacterHasConditionRequirement()
            : this(null)
        {
        }

        public CharacterHasConditionRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Has Condition", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ConditionName = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_ConditionName);
        }

        public override bool CanActivatePassive()
        {
            return Params.BattleContext.Self.Combat.FindCondition(_ConditionName) != null;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterHasConditionRequirement NewRequirement = new CharacterHasConditionRequirement(Params);

            NewRequirement._ConditionName = _ConditionName;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterHasConditionRequirement CopyRequirement = (CharacterHasConditionRequirement)Copy;

            _ConditionName = CopyRequirement._ConditionName;
        }

        #region Properties

        [Category("Character")]
        [Description("Name of the condition the character must have.")]
        [DefaultValue("")]
        public string ConditionName
        {
            get
            {
                return _ConditionName;
            }
            set
            {
                _ConditionName = value;
            }
        }

        #endregion
    }
}
