using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent has a condition at a value or more, as one so clumsy that growths cover its whole body.
    public sealed class OpponentConditionValueRequirement : LifeSimRequirement
    {
        private string _ConditionName = "";
        private int _MinimumValue = 1;

        public OpponentConditionValueRequirement()
            : this(null)
        {
        }

        public OpponentConditionValueRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Condition Value", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ConditionName = BR.ReadString();
            _MinimumValue = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_ConditionName);
            BW.Write(_MinimumValue);
        }

        public override bool CanActivatePassive()
        {
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (Params.BattleContext.Opponent == null)
            {
                return false;
            }

            ActiveCondition HeldCondition = Params.BattleContext.Opponent.Combat.FindCondition(_ConditionName);
            return HeldCondition != null && HeldCondition.Value >= _MinimumValue;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentConditionValueRequirement NewRequirement = new OpponentConditionValueRequirement(Params);
            NewRequirement._ConditionName = _ConditionName;
            NewRequirement._MinimumValue = _MinimumValue;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentConditionValueRequirement CopyRequirement = (OpponentConditionValueRequirement)Copy;
            _ConditionName = CopyRequirement._ConditionName;
            _MinimumValue = CopyRequirement._MinimumValue;
        }

        #region Properties

        [Category("Opponent")]
        [Description("The name of the condition, as Clumsy.")]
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
        [Description("The lowest value it needs.")]
        [DefaultValue(1)]
        public int MinimumValue
        {
            get
            {
                return _MinimumValue;
            }
            set
            {
                _MinimumValue = value;
            }
        }

        #endregion
    }
}
