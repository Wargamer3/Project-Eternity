using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Scripts;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Gives a variable a value. Variables start at 0 when the world starts.
    public class SetVariableTrigger : WorldTrigger
    {
        private string _Variable;
        private int _Value;

        public SetVariableTrigger(WorldLogic Logic)
            : base(Logic, "Set variable", new string[] { "Run" }, new string[] { "Done" })
        {
            _Variable = string.Empty;
            _Value = 0;
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(_Variable);
            BW.Write(_Value);
        }

        public override void Load(BinaryReader BR)
        {
            _Variable = BR.ReadString();
            _Value = BR.ReadInt32();
        }

        public override void Update(int Index)
        {
            Logic.SetVariable(_Variable, _Value);
            Logic.ExecuteFollowingScripts(this, 0);
        }

        public override MapScript CopyScript()
        {
            SetVariableTrigger NewTrigger = new SetVariableTrigger(Logic);
            NewTrigger._Variable = _Variable;
            NewTrigger._Value = _Value;
            return NewTrigger;
        }

        #region Properties

        [CategoryAttribute("Variable"),
        DescriptionAttribute("The name of the variable to set."),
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
        DescriptionAttribute("The value the variable takes."),
        DefaultValueAttribute(0)]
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

        #endregion
    }
}
