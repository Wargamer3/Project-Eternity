using System;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Something that stands in the open in the rooms of one kind, and that people walk around: a table, a nest, an altar.
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public sealed class DungeonCenterpiece
    {
        private string _Name;
        private int _CellsAcross;
        private int _CellsAlong;
        private float _Place;
        private bool _LooksBack;
        private int _MostPerRoom;

        public DungeonCenterpiece()
        {
            _Name = string.Empty;
            _CellsAcross = 1;
            _CellsAlong = 1;
            _MostPerRoom = 1;
        }

        public DungeonCenterpiece(BinaryReader BR)
        {
            _Name = BR.ReadString();
            _CellsAcross = BR.ReadInt32();
            _CellsAlong = BR.ReadInt32();
            _Place = BR.ReadSingle();
            _LooksBack = BR.ReadBoolean();
            _MostPerRoom = BR.ReadInt32();
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(_Name);
            BW.Write(_CellsAcross);
            BW.Write(_CellsAlong);
            BW.Write(_Place);
            BW.Write(_LooksBack);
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

        [Category("Centerpiece"),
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

        [Category("Centerpiece"),
        Description("How many cells of ground it takes from side to side, for someone who looks the way the room faces. A cell is 1.5 m wide."),
        DefaultValue(1)]
        public int CellsAcross
        {
            get
            {
                return _CellsAcross;
            }
            set
            {
                _CellsAcross = Math.Max(1, value);
            }
        }

        [Category("Centerpiece"),
        Description("How many cells of ground it takes from front to back."),
        DefaultValue(1)]
        public int CellsAlong
        {
            get
            {
                return _CellsAlong;
            }
            set
            {
                _CellsAlong = Math.Max(1, value);
            }
        }

        [Category("Centerpiece"),
        Description("Where it stands best: 1 against the wall the room faces, 0 in the middle, -1 against the wall behind."),
        DefaultValue(0f)]
        public float Place
        {
            get
            {
                return _Place;
            }
            set
            {
                _Place = Math.Clamp(value, -1f, 1f);
            }
        }

        [Category("Centerpiece"),
        Description("Whether its front looks back into the room, rather than the way the room faces."),
        DefaultValue(false)]
        public bool LooksBack
        {
            get
            {
                return _LooksBack;
            }
            set
            {
                _LooksBack = value;
            }
        }

        [Category("Centerpiece"),
        Description("How many of them a room has at most. A small room has fewer."),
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
