using System.IO;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The monsters one floor of a dungeon, or its back floor, can hold (BT_ENEMY_FLOOR), in the order the game loads them, and how many of
    /// them are put on it.
    /// </summary>
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public class DungeonMonsterSet
    {
        /// <summary>
        /// The game arranges 15 monsters on a floor (BtArrengeMonstor).
        /// </summary>
        public const int DefaultMonsterCount = 15;

        /// <summary>
        /// GAME_TASK_URA_SWAP: ArrangementPos lays out 8 monsters on a back floor (and 15 again on the floor it leaves for).
        /// </summary>
        public const int BackFloorMonsterCount = 8;

        private int _Floor;
        private int _MonsterCount;
        private List<DungeonMonsterChoice> _ListMonster;

        public DungeonMonsterSet()
        {
            _Floor = 1;
            _MonsterCount = DefaultMonsterCount;
            _ListMonster = new List<DungeonMonsterChoice>();
        }

        public DungeonMonsterSet(int Floor, int MonsterCount)
        {
            _Floor = Floor;
            _MonsterCount = MonsterCount;
            _ListMonster = new List<DungeonMonsterChoice>();
        }

        public DungeonMonsterSet(BinaryReader BR)
        {
            _ListMonster = new List<DungeonMonsterChoice>();
            _Floor = BR.ReadInt32();
            _MonsterCount = BR.ReadInt32();

            int ListMonsterCount = BR.ReadInt32();
            for (int M = 0; M < ListMonsterCount; ++M)
            {
                _ListMonster.Add(new DungeonMonsterChoice(BR));
            }
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_Floor);
            BW.Write(_MonsterCount);

            BW.Write(_ListMonster.Count);
            foreach (DungeonMonsterChoice ActiveMonster in _ListMonster)
            {
                ActiveMonster.Save(BW);
            }
        }

        public List<string> GetMonsterPaths()
        {
            List<string> ListMonsterPath = new List<string>();
            foreach (DungeonMonsterChoice ActiveMonster in _ListMonster)
            {
                ListMonsterPath.Add(ActiveMonster.Path);
            }

            return ListMonsterPath;
        }

        public override string ToString()
        {
            if (_ListMonster.Count == 0)
            {
                return "Floor " + _Floor + ", no monster";
            }

            string FloorText = "Floor " + _Floor + ", " + _MonsterCount + " monsters of " + _ListMonster.Count;
            if (_ListMonster.Count == 1)
            {
                return FloorText + " kind";
            }

            return FloorText + " kinds";
        }

        #region Properties

        [Category("Floor"),
        Description("The floor, counted from 1. When two lists name the same floor, the first is used."),
        DefaultValue(1)]
        public int Floor
        {
            get
            {
                return _Floor;
            }
            set
            {
                _Floor = value;
            }
        }

        [DisplayName("Monster count"),
        Category("Floor"),
        Description("How many monsters are put on the floor, each drawn from the list with even odds: 15 in the game, 8 on a back floor. A large mimic"
            + " is drawn once at most. Fewer appear when the floor has no room left. Not used on the floors the game plays on a fixed map."),
        DefaultValue(DefaultMonsterCount)]
        public int MonsterCount
        {
            get
            {
                return _MonsterCount;
            }
            set
            {
                _MonsterCount = value;
            }
        }

        [Browsable(false),
        DisplayName("Monsters"),
        Category("Monsters"),
        Description("The monsters the floor can hold.")]
        public List<DungeonMonsterChoice> ListMonster
        {
            get
            {
                return _ListMonster;
            }
            set
            {
                _ListMonster = value;
            }
        }

        #endregion
    }
}
