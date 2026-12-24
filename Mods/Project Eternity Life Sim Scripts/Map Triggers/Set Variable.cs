using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Scripts;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Gives a variable a value. Continues through Refused when the variable belongs to a player and none set off the event.
    public class SetVariableTrigger : WorldTrigger
    {
        private string _Variable;
        private WorldLogic.VariableOwners _VariableOwner;
        private int _Value;

        public SetVariableTrigger(WorldLogic Logic)
            : base(Logic, "Set variable", new string[] { "Run" }, new string[] { "Done", "Refused" })
        {
            _Variable = string.Empty;
            _VariableOwner = WorldLogic.VariableOwners.World;
            _Value = 0;
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(_Variable);
            BW.Write(System.Convert.ToByte(_VariableOwner));
            BW.Write(_Value);
        }

        public override void Load(BinaryReader BR)
        {
            _Variable = BR.ReadString();
            _VariableOwner = System.Enum.GetValues<WorldLogic.VariableOwners>()[BR.ReadByte()];
            _Value = BR.ReadInt32();
        }

        public override void Update(int Index)
        {
            if (!Logic.HasVariables(_VariableOwner))
            {
                Logic.ExecuteRefusedScripts(this, 1, "No player set this off.");
                return;
            }

            Logic.SetVariable(_VariableOwner, _Variable, _Value);
            Logic.ExecuteFollowingScripts(this, 0);
        }

        public override MapScript CopyScript()
        {
            SetVariableTrigger NewTrigger = new SetVariableTrigger(Logic);
            NewTrigger._Variable = _Variable;
            NewTrigger._VariableOwner = _VariableOwner;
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
