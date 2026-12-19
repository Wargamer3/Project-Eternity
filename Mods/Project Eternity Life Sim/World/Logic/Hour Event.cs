using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Scripts;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Hour reached: fires when the world clock reaches the start of the chosen hour.
    public class HourEvent : MapEvent
    {
        readonly WorldLogic Logic;
        private int _Hour;

        public HourEvent(WorldLogic Logic)
            : base(140, 70, WorldLogic.EventHourReached, new string[0], new string[] { "Reached" })
        {
            this.Logic = Logic;
            _Hour = 8;
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(_Hour);
        }

        public override void Load(BinaryReader BR)
        {
            _Hour = BR.ReadInt32();
        }

        public override bool IsValid()
        {
            return Logic.EventHour == _Hour;
        }

        public override MapScript CopyScript()
        {
            HourEvent NewEvent = new HourEvent(Logic);
            NewEvent._Hour = _Hour;
            return NewEvent;
        }

        #region Properties

        [CategoryAttribute("Time"),
        DescriptionAttribute("The hour, from 0 to 23, whose start fires the event."),
        DefaultValueAttribute(8)]
        public int Hour
        {
            get
            {
                return _Hour;
            }
            set
            {
                _Hour = value;
            }
        }

        #endregion
    }
}
