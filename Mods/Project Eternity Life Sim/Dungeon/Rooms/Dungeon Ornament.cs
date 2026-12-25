using System;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Something that only stands along the walls of the rooms of a dungeon, for its look.
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public sealed class DungeonOrnament
    {
        private string _Name;
        private int _WallCells;
        private bool _HasBack;
        private bool _IsFaced;
        private int _MostPerRoom;

        public DungeonOrnament()
        {
            _Name = string.Empty;
            _WallCells = 1;
            _MostPerRoom = 1;
        }

        public DungeonOrnament(BinaryReader BR)
        {
            _Name = BR.ReadString();
            _WallCells = BR.ReadInt32();
            _HasBack = BR.ReadBoolean();
            _IsFaced = BR.ReadBoolean();
            _MostPerRoom = BR.ReadInt32();
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(_Name);
            BW.Write(_WallCells);
            BW.Write(_HasBack);
            BW.Write(_IsFaced);
            BW.Write(_MostPerRoom);
        }

        public override string ToString()
        {
            if (_Name.Length == 0)
            {
                return "Nothing yet";
            }

            return _Name + " (" + _MostPerRoom + " at most)";
        }

        #region Properties

        [Category("Ornament"),
        Description("What stands there, by its name in the build catalog."),
        DefaultValue(""),
        TypeConverter(typeof(DungeonFurnitureConverter))]
        public string Name
        {
            get
            {
                return _Name;
            }
            set
            {
                _Name = value;
            }
        }

        [Category("Ornament"),
        Description("How many cells of ground it takes along a wall, 1 or 2. A cell is 1.5 m wide."),
        DefaultValue(1)]
        public int WallCells
        {
            get
            {
                return _WallCells;
            }
            set
            {
                _WallCells = Math.Clamp(value, 1, 2);
            }
        }

        [Category("Ornament"),
        Description("Whether its back goes against a straight wall. The others stand anywhere along the edge of a room, turned any way."),
        DefaultValue(false)]
        public bool HasBack
        {
            get
            {
                return _HasBack;
            }
            set
            {
                _HasBack = value;
            }
        }

        [Category("Ornament"),
        Description("Whether it stands at the middle of the wall the room faces, and nowhere else, like the idol of a chapel."),
        DefaultValue(false)]
        public bool IsFaced
        {
            get
            {
                return _IsFaced;
            }
            set
            {
                _IsFaced = value;
            }
        }

        [Category("Ornament"),
        Description("How many of them a room has at most."),
        DefaultValue(1)]
        public int MostPerRoom
        {
            get
            {
                return _MostPerRoom;
            }
            set
            {
                _MostPerRoom = Math.Max(1, value);
            }
        }

        #endregion
    }
}
