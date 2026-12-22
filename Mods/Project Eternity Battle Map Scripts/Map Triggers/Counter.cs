using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Scripts;

namespace ProjectEternity.GameScreens.BattleMapScreen
{
    public sealed class CounterTrigger : BattleTrigger
    {
        private int _StartingValue;
        private int _MaximumValue;

        public CounterTrigger()
            : this(null)
        {
        }

        public CounterTrigger(BattleMap Map)
            : base(Map, 140, 70, "Counter", new string[] { "Increment Counter", "Reset Counter" }, new string[] { "Counter changed", "Counter reset", "Counter maxed" })
        {
            _StartingValue = 0;
            _MaximumValue = 5;
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(StartingValue);
            BW.Write(MaximumValue);
        }

        public override void Load(BinaryReader BR)
        {
            StartingValue = BR.ReadInt32();
            MaximumValue = BR.ReadInt32();
        }

        public override void Update(int Index)
        {
            switch (Index)
            {//Increment.
                case 0:
                    //Counter maxed.
                    int PreviousValue = GetValue();
                    SetValue(PreviousValue + 1);
                    if (PreviousValue >= MaximumValue)
                        Map.ExecuteFollowingScripts(this, 2);
                    else
                        Map.ExecuteFollowingScripts(this, 0);
                    break;

                //Reset.
                case 1:
                    if (GetValue() > StartingValue)
                    {
                        SetValue(StartingValue);
                        Map.ExecuteFollowingScripts(this, 0);
                        Map.ExecuteFollowingScripts(this, 1);
                    }
                    break;
            }
        }

        private string GetVariableName()
        {
            return "Counter " + Map.ListMapScript.IndexOf(this);
        }

        private int GetValue()
        {
            double Value;
            if (Map.DicMapVariables.TryGetValue(GetVariableName(), out Value))
            {
                return Convert.ToInt32(Value);
            }

            return 0;
        }

        private void SetValue(int NewValue)
        {
            Map.DicMapVariables[GetVariableName()] = NewValue;
        }

        public override MapScript CopyScript()
        {
            return new CounterTrigger(Map);
        }

        #region Properties

        [CategoryAttribute("Trigger values"),
        DescriptionAttribute("."),
        DefaultValueAttribute(1)]
        public int StartingValue
        {
            get
            {
                return _StartingValue;
            }
            set
            {
                _StartingValue = value;
            }
        }

        [CategoryAttribute("Trigger values"),
        DescriptionAttribute("."),
        DefaultValueAttribute(1)]
        public int MaximumValue
        {
            get
            {
                return _MaximumValue;
            }
            set
            {
                _MaximumValue = value;
            }
        }

        #endregion
    }
}
