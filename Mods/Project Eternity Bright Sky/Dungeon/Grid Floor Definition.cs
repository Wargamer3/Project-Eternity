using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A floor of a Dark Cloud 2 dungeon as the game's tables give it: its title, its two medals, its Spheda, its monsters and which groups its
    /// treasure boxes draw from.
    /// </summary>
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public class GridFloorDefinition
    {
        /// <summary>
        /// DNGMAP_SEAL: what the floor forbids before its seal is broken. The red one keeps Max and the Ridepod out, the blue one Monica and her
        /// monster forms, the white one stops everything that heals.
        /// </summary>
        public enum SealTypes { None, Red, Blue, White }

        /// <summary>
        /// DNGMAP_SPHEDA_PRIZE_NUM.
        /// </summary>
        private const int PrizeCount = 3;

        private int _Number;
        private string _Title;
        private bool _HasGeostone;
        private int _ClearTime;
        private ActionFloorRecord.TaskTypes _TaskType;
        private int _TaskParameter;
        private bool _HasFishing;
        private int _FishingRecord;
        private SealTypes _SealType;
        private bool _HasSpheda;
        private readonly List<GridFloorPrize> _ListPrize;
        private readonly List<GridFloorMonster> _ListMonster;
        private readonly List<int> _ListTreasureGroupNumber;

        public GridFloorDefinition()
            : this(1)
        {
        }

        public GridFloorDefinition(int Number)
        {
            _Number = Number;
            _Title = string.Empty;
            _HasGeostone = false;
            _ClearTime = 0;
            _TaskType = ActionFloorRecord.TaskTypes.None;
            _TaskParameter = 0;
            _HasFishing = false;
            _FishingRecord = 0;
            _SealType = SealTypes.None;
            _HasSpheda = false;
            _ListPrize = new List<GridFloorPrize>();
            for (int P = 0; P < PrizeCount; ++P)
            {
                _ListPrize.Add(new GridFloorPrize());
            }

            _ListMonster = new List<GridFloorMonster>();
            _ListTreasureGroupNumber = new List<int>();
        }

        public override string ToString()
        {
            return _Number + ". " + _Title;
        }

        #region Properties

        [Category("Floor"),
        Description("The number of the floor in the game. 0 is the place in front of the dungeon."),
        DefaultValue(1)]
        public int Number
        {
            get
            {
                return _Number;
            }
            set
            {
                _Number = value;
            }
        }

        [Category("Floor"),
        Description("The name shown when the party comes to the floor and on the board of the floors."),
        DefaultValue("")]
        public string Title
        {
            get
            {
                return _Title;
            }
            set
            {
                _Title = value;
            }
        }

        [Category("Floor"),
        Description("Whether a geostone lies on the floor."),
        DefaultValue(false)]
        public bool HasGeostone
        {
            get
            {
                return _HasGeostone;
            }
            set
            {
                _HasGeostone = value;
            }
        }

        [Category("Floor"),
        Description("What the floor forbids until its monsters are beaten or the seal is broken: red keeps Max and the Ridepod out, blue keeps"
            + " Monica and her monster forms out, white stops everything that heals."),
        DefaultValue(SealTypes.None)]
        public SealTypes SealType
        {
            get
            {
                return _SealType;
            }
            set
            {
                _SealType = value;
            }
        }

        [Category("Medals"),
        Description("The time to beat all the monsters in for a medal, in 60ths of a second: 9000 is two minutes and a half."),
        DefaultValue(0)]
        public int ClearTime
        {
            get
            {
                return _ClearTime;
            }
            set
            {
                _ClearTime = value;
            }
        }

        [Category("Medals"),
        Description("What gives the floor's second medal."),
        DefaultValue(ActionFloorRecord.TaskTypes.None)]
        public ActionFloorRecord.TaskTypes TaskType
        {
            get
            {
                return _TaskType;
            }
            set
            {
                _TaskType = value;
            }
        }

        [Category("Medals"),
        Description("For a time, how many 30ths of a second. For a task with one weapon, which: 0 items, 1 Max's wrench, 2 his gun, 3 Monica's sword, 4 her"
            + " magic, 5 the Ridepod, 6 a monster form."),
        DefaultValue(0)]
        public int TaskParameter
        {
            get
            {
                return _TaskParameter;
            }
            set
            {
                _TaskParameter = value;
            }
        }

        [Category("Spheda and fishing"),
        Description("Whether Spheda can be played on the floor once its monsters are beaten."),
        DefaultValue(false)]
        public bool HasSpheda
        {
            get
            {
                return _HasSpheda;
            }
            set
            {
                _HasSpheda = value;
            }
        }

        [Category("Spheda and fishing"),
        DisplayName("Spheda prizes"),
        Description("The three prizes of the floor's Spheda.")]
        public List<GridFloorPrize> ListPrize
        {
            get
            {
                return _ListPrize;
            }
        }

        [Category("Spheda and fishing"),
        Description("Whether a fish caught on the floor gives a medal."),
        DefaultValue(false)]
        public bool HasFishing
        {
            get
            {
                return _HasFishing;
            }
            set
            {
                _HasFishing = value;
            }
        }

        [Category("Spheda and fishing"),
        Description("The size the fish must have, as the game's table gives it."),
        DefaultValue(0)]
        public int FishingRecord
        {
            get
            {
                return _FishingRecord;
            }
            set
            {
                _FishingRecord = value;
            }
        }

        [Category("Monsters"),
        DisplayName("Monsters"),
        Description("The monsters of the floor, one line for each that stands on it. The game holds 24.")]
        public List<GridFloorMonster> ListMonster
        {
            get
            {
                return _ListMonster;
            }
        }

        [Category("Treasure boxes"),
        Description("The groups of items the floor's boxes draw from. A group written twice comes out twice as often.")]
        public List<int> ListTreasureGroupNumber
        {
            get
            {
                return _ListTreasureGroupNumber;
            }
        }

        #endregion
    }
}
