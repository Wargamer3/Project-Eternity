using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Scripts;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Checks the time of day. A range whose first hour is after its last hour runs past midnight.
    public class HourBetweenCondition : WorldCondition
    {
        private int _FirstHour;
        private int _LastHour;

        public HourBetweenCondition(WorldLogic Logic)
            : base(Logic, "Hour between", new string[] { "Check" }, new string[] { "Yes", "No" })
        {
            _FirstHour = 8;
            _LastHour = 20;
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(_FirstHour);
            BW.Write(_LastHour);
        }

        public override void Load(BinaryReader BR)
        {
            _FirstHour = BR.ReadInt32();
            _LastHour = BR.ReadInt32();
        }

        public override void Update(int Index)
        {
            if (IsInRange(Logic.GetHour()))
            {
                Logic.ExecuteFollowingScripts(this, 0);
            }
            else
            {
                Logic.ExecuteFollowingScripts(this, 1);
            }
        }

        bool IsInRange(double Hour)
        {
            if (_FirstHour <= _LastHour)
            {
                return Hour >= _FirstHour && Hour < _LastHour;
            }
            return Hour >= _FirstHour || Hour < _LastHour;
        }

        public override MapScript CopyScript()
        {
            HourBetweenCondition NewCondition = new HourBetweenCondition(Logic);
            NewCondition._FirstHour = _FirstHour;
            NewCondition._LastHour = _LastHour;
            return NewCondition;
        }

        #region Properties

        [CategoryAttribute("Time"),
        DescriptionAttribute("The hour the range starts at, from 0 to 23."),
        DefaultValueAttribute(8)]
        public int FirstHour
        {
            get
            {
                return _FirstHour;
            }
            set
            {
                _FirstHour = value;
            }
        }

        [CategoryAttribute("Time"),
        DescriptionAttribute("The hour the range ends at, not included, from 0 to 24."),
        DefaultValueAttribute(20)]
        public int LastHour
        {
            get
            {
                return _LastHour;
            }
            set
            {
                _LastHour = value;
            }
        }

        #endregion
    }
}
