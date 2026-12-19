using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the character does not have the condition.
    public sealed class CharacterWithoutConditionRequirement : LifeSimRequirement
    {
        private string _ConditionName = "";

        public CharacterWithoutConditionRequirement()
            : this(null)
        {
        }

        public CharacterWithoutConditionRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Without Condition", Params)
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
            return Params.BattleContext.Self.Combat.FindCondition(_ConditionName) == null;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterWithoutConditionRequirement NewRequirement = new CharacterWithoutConditionRequirement(Params);

            NewRequirement._ConditionName = _ConditionName;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterWithoutConditionRequirement CopyRequirement = (CharacterWithoutConditionRequirement)Copy;

            _ConditionName = CopyRequirement._ConditionName;
        }

        #region Properties

        [Category("Character")]
        [Description("Name of the condition the character must not have.")]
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
