using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent has a condition of that name, or doesn't when it is excluded, such as the creatures still under a spell's despair at the start of their turn.
    public sealed class OpponentConditionRequirement : LifeSimRequirement
    {
        private string _ConditionName = "";
        private bool _Excluded = false;

        public OpponentConditionRequirement()
            : this(null)
        {
        }

        public OpponentConditionRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Condition", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ConditionName = BR.ReadString();
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_ConditionName);
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (Params.BattleContext.Opponent == null)
            {
                return false;
            }

            bool HasCondition = Params.BattleContext.Opponent.Combat.FindCondition(_ConditionName) != null;
            return HasCondition != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentConditionRequirement NewRequirement = new OpponentConditionRequirement(Params);
            NewRequirement._ConditionName = _ConditionName;
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentConditionRequirement CopyRequirement = (OpponentConditionRequirement)Copy;
            _ConditionName = CopyRequirement._ConditionName;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Opponent")]
        [Description("The name of the condition, as the conditions name it or as a spell names its own.")]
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

        [Category("Opponent")]
        [Description("True when the opponent must not have the condition.")]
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
