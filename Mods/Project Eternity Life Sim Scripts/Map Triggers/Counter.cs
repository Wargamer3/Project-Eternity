using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Scripts;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Adds the step to a variable each run. Continues through Reached when the variable gets to the target, and through Counting
    // before that, so a chain can run on the third visit only.
    public class CounterTrigger : WorldTrigger
    {
        private string _Variable;
        private int _Step;
        private int _Target;

        public CounterTrigger(WorldLogic Logic)
            : base(Logic, "Counter", new string[] { "Count" }, new string[] { "Counting", "Reached" })
        {
            _Variable = string.Empty;
            _Step = 1;
            _Target = 3;
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(_Variable);
            BW.Write(_Step);
            BW.Write(_Target);
        }

        public override void Load(BinaryReader BR)
        {
            _Variable = BR.ReadString();
            _Step = BR.ReadInt32();
            _Target = BR.ReadInt32();
        }

        public override void Update(int Index)
        {
            int Count = Logic.GetVariable(_Variable) + _Step;
            Logic.SetVariable(_Variable, Count);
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
