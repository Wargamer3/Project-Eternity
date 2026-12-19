using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A condition of an affliction's stage: the creature has it, with its value, while it stays at the stage. A floor keeps its value from dropping lower,
    // as a sickened value that can't be reduced below 1.
    public class AfflictionCondition
    {
        // The clock of a condition the stage holds: nothing ends it but the stage.
        public const string StageClock = "Affliction";

        private string _ConditionName;
        private int _Value;
        private int _Floor;

        public AfflictionCondition()
        {
            _ConditionName = "Sickened";
            _Value = 1;
        }

        public AfflictionCondition(BinaryReader BR)
            : this()
        {
            _ConditionName = BR.ReadString();
            _Value = BR.ReadInt32();
            _Floor = BR.ReadInt32();
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(_ConditionName);
            BW.Write(_Value);
            BW.Write(_Floor);
        }

        public RollCondition CreateCondition()
        {
            RollCondition StageCondition = new RollCondition();
            StageCondition.Name = _ConditionName;
            StageCondition.Value = _Value;
            StageCondition.Floor = _Floor;
            StageCondition.When = "Always";
            StageCondition.Clock = StageClock;
            return StageCondition;
        }

        public override string ToString()
        {
            return _ConditionName + " " + _Value;
        }

        #region Properties

        [Category("Condition")]
        [Description("The name of the condition, as the content of the conditions names it.")]
        [DefaultValue("Sickened")]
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

        [Category("Condition")]
        [Description("The value of the condition.")]
        [DefaultValue(1)]
        public int Value
        {
            get
            {
                return _Value;
            }
            set
            {
                _Value = value;
            }
        }

        [Category("Condition")]
        [Description("The value the condition can't drop below while the stage lasts. 0 for none.")]
        [DefaultValue(0)]
        public int Floor
        {
            get
            {
                return _Floor;
            }
            set
            {
                _Floor = value;
            }
        }

        #endregion
    }
}
