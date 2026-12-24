using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Scripts;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Adds the step to a variable each run. Continues through Reached when the variable gets to the target, and through Counting
    // before that, so a chain can run on the third visit only. Continues through Refused when the variable belongs to a player and none set off the event.
    public class CounterTrigger : WorldTrigger
    {
        private string _Variable;
        private WorldLogic.VariableOwners _VariableOwner;
        private int _Step;
        private int _Target;

        public CounterTrigger(WorldLogic Logic)
            : base(Logic, "Counter", new string[] { "Count" }, new string[] { "Counting", "Reached", "Refused" })
        {
            _Variable = string.Empty;
            _VariableOwner = WorldLogic.VariableOwners.World;
            _Step = 1;
            _Target = 3;
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(_Variable);
            BW.Write(System.Convert.ToByte(_VariableOwner));
            BW.Write(_Step);
            BW.Write(_Target);
        }

        public override void Load(BinaryReader BR)
        {
            _Variable = BR.ReadString();
            _VariableOwner = System.Enum.GetValues<WorldLogic.VariableOwners>()[BR.ReadByte()];
            _Step = BR.ReadInt32();
            _Target = BR.ReadInt32();
        }

        public override void Update(int Index)
        {
            if (!Logic.HasVariables(_VariableOwner))
            {
                Logic.ExecuteRefusedScripts(this, 2, "No player set this off.");
                return;
            }

            int Count = Logic.GetVariable(_VariableOwner, _Variable) + _Step;
            Logic.SetVariable(_VariableOwner, _Variable, Count);
            if (Count == _Target)
            {
                Logic.ExecuteFollowingScripts(this, 1);
            }
            else
            {
                Logic.ExecuteFollowingScripts(this, 0);
            }
        }

        public override MapScript CopyScript()
        {
            CounterTrigger NewTrigger = new CounterTrigger(Logic);
            NewTrigger._Variable = _Variable;
            NewTrigger._VariableOwner = _VariableOwner;
            NewTrigger._Step = _Step;
            NewTrigger._Target = _Target;
            return NewTrigger;
        }

        #region Properties

        [CategoryAttribute("Variable"),
        DescriptionAttribute("The name of the variable that counts."),
        DefaultValueAttribute("")]
        public string Variable
        {
            get
            {
                return _Variable;
            }
            set
            {
                _Variable = value;
            }
        }

        [CategoryAttribute("Variable"),
        DescriptionAttribute("Whether the variable belongs to the world, or to the player's character who set off the event."),
        DefaultValueAttribute(WorldLogic.VariableOwners.World)]
        public WorldLogic.VariableOwners VariableOwner
        {
            get
            {
                return _VariableOwner;
            }
            set
            {
                _VariableOwner = value;
            }
        }

        [CategoryAttribute("Variable"),
        DescriptionAttribute("What each run adds to the variable. A negative step counts down."),
        DefaultValueAttribute(1)]
        public int Step
        {
            get
            {
                return _Step;
            }
            set
            {
                _Step = value;
            }
        }

        [CategoryAttribute("Variable"),
        DescriptionAttribute("The value that continues through Reached, once, on the run that gets there."),
        DefaultValueAttribute(3)]
        public int Target
        {
            get
            {
                return _Target;
            }
            set
            {
                _Target = value;
            }
        }

        #endregion
    }
}
