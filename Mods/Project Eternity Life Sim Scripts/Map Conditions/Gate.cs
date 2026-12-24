using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Scripts;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Compares a variable with a value and continues through Open when the comparison holds, Closed otherwise. Closed too when the variable belongs to a
    // player and none set off the event.
    public class GateCondition : WorldCondition
    {
        public enum Comparisons { Equal, NotEqual, Less, LessOrEqual, Greater, GreaterOrEqual }

        private string _Variable;
        private WorldLogic.VariableOwners _VariableOwner;
        private Comparisons _Comparison;
        private int _Value;

        public GateCondition(WorldLogic Logic)
            : base(Logic, "Gate", new string[] { "Check" }, new string[] { "Open", "Closed" })
        {
            _Variable = string.Empty;
            _VariableOwner = WorldLogic.VariableOwners.World;
            _Comparison = Comparisons.Equal;
            _Value = 0;
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(_Variable);
            BW.Write(System.Convert.ToByte(_VariableOwner));
            BW.Write(System.Convert.ToByte(_Comparison));
            BW.Write(_Value);
        }

        public override void Load(BinaryReader BR)
        {
            _Variable = BR.ReadString();
            _VariableOwner = System.Enum.GetValues<WorldLogic.VariableOwners>()[BR.ReadByte()];
            _Comparison = System.Enum.GetValues<Comparisons>()[BR.ReadByte()];
            _Value = BR.ReadInt32();
        }

        public override void Update(int Index)
        {
            if (Logic.HasVariables(_VariableOwner) && IsOpen(Logic.GetVariable(_VariableOwner, _Variable)))
            {
                Logic.ExecuteFollowingScripts(this, 0);
            }
            else
            {
                Logic.ExecuteFollowingScripts(this, 1);
            }
        }

        bool IsOpen(int Current)
        {
            switch (_Comparison)
            {
                case Comparisons.Equal:
                    return Current == _Value;

                case Comparisons.NotEqual:
                    return Current != _Value;

                case Comparisons.Less:
                    return Current < _Value;

                case Comparisons.LessOrEqual:
                    return Current <= _Value;

                case Comparisons.Greater:
                    return Current > _Value;

                default:
                    return Current >= _Value;
            }
        }

        public override MapScript CopyScript()
        {
            GateCondition NewCondition = new GateCondition(Logic);
            NewCondition._Variable = _Variable;
            NewCondition._VariableOwner = _VariableOwner;
            NewCondition._Comparison = _Comparison;
            NewCondition._Value = _Value;
            return NewCondition;
        }

        #region Properties

        [CategoryAttribute("Variable"),
        DescriptionAttribute("The name of the variable to compare."),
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
        DescriptionAttribute("How the variable compares with the value for the gate to be open."),
        DefaultValueAttribute(Comparisons.Equal)]
        public Comparisons Comparison
        {
            get
            {
                return _Comparison;
            }
            set
            {
                _Comparison = value;
            }
        }

        [CategoryAttribute("Variable"),
        DescriptionAttribute("The value the variable is compared with."),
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
