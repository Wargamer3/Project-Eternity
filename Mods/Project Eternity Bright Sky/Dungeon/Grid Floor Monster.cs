using System.ComponentModel;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One monster a floor of Dark Cloud 2 starts with (an FL pair of mos_place).
    /// </summary>
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public class GridFloorMonster
    {
        /// <summary>
        /// The game numbers what a monster says by the monster's own number and a line, up to this many.
        /// </summary>
        private const int LinesPerMonster = 100;

        private int _Number;
        private int _TalkNumber;

        public GridFloorMonster()
        {
            _Number = 0;
            _TalkNumber = 0;
        }

        public GridFloorMonster(int Number, int TalkNumber)
        {
            _Number = Number;
            _TalkNumber = TalkNumber;
        }

        public override string ToString()
        {
            return DarkCloud2Names.GetMonsterText(_Number);
        }

        #region Properties

        [Category("Monster"),
        Description("The monster placed on the floor. A new monster gets the first of its own lines."),
        DefaultValue(0),
        TypeConverter(typeof(DarkCloud2MonsterNumberConverter))]
        public int Number
        {
            get
            {
                return _Number;
            }
            set
            {
                if (_Number != value)
                {
                    _TalkNumber = value * LinesPerMonster;
                }

                _Number = value;
            }
        }

        [Category("Monster"),
        Description("What it says to a Monica changed into its kind: its number times 100 plus the line. -1 when it does not talk."),
        DefaultValue(0)]
        public int TalkNumber
        {
            get
            {
                return _TalkNumber;
            }
            set
            {
                _TalkNumber = value;
            }
        }

        #endregion
    }
}
