using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent has a condition the character itself gave it, as a weak point it studied.
    public sealed class OpponentConditionFromCharacterRequirement : LifeSimRequirement
    {
        private string _ConditionName = "";

        public OpponentConditionFromCharacterRequirement()
            : this(null)
        {
        }

        public OpponentConditionFromCharacterRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Condition From Character", Params)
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
            LifeSimBattleContext BattleContext = Params.BattleContext;
            return BattleContext.Opponent != null && BattleContext.Opponent.Combat.FindConditionFrom(_ConditionName, BattleContext.Self) != null;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentConditionFromCharacterRequirement NewRequirement = new OpponentConditionFromCharacterRequirement(Params);
            NewRequirement._ConditionName = _ConditionName;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentConditionFromCharacterRequirement CopyRequirement = (OpponentConditionFromCharacterRequirement)Copy;
            _ConditionName = CopyRequirement._ConditionName;
        }

        #region Properties

        [Category("Condition")]
        [Description("The name of the condition.")]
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
