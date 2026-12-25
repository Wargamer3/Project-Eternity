using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Text;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A kind of room that people know by what stands in it and by who lives there: a library, a nest, a chapel. It may have a shape drawn by hand. Its folder names the theme of the
    // dungeons it belongs to.
    public sealed class DungeonRoomKind
    {
        public const string ContentFolder = "Content/Life Sim/Dungeon Rooms/";
        public const string FileExtension = ".pedr";
        // The one of each theme for the rooms used for something that has no kind of its own.
        public const string PlainName = "Plain";
        const int DefaultCellsPerOrnament = 12;

        // Starts with the theme, such as "Crypt/Library".
        public readonly string RelativePath;
        public readonly string Name;

        private bool _IsGuardRoom;
        private bool _IsTreasureRoom;
        private bool _IsPrison;
        private bool _IsRestRoom;
        private bool _IsLair;
        private int _Chance;
        private int _FirstFloor;
        private int _LastFloor;
        private List<DungeonResident> _ListResident;
        private bool _HoldsTreasure;
        private List<DungeonTreasureChoice> _ListTreasure;
        private int _CellsPerOrnament;
        private bool _IsMixed;
        private List<DungeonCenterpiece> _ListCenterpiece;
        private List<DungeonOrnament> _ListOrnament;
        // Null when the rooms of this kind take the shape the dungeon gives them.
        public DungeonRoomDrawing Drawing;

        // One without anything yet.
        public DungeonRoomKind(string RelativePath)
        {
            this.RelativePath = RelativePath;
            Name = Path.GetFileName(RelativePath);
            _Chance = 1;
            _FirstFloor = 1;
            _CellsPerOrnament = DefaultCellsPerOrnament;
            _ListResident = new List<DungeonResident>();
            _ListTreasure = new List<DungeonTreasureChoice>();
            _ListCenterpiece = new List<DungeonCenterpiece>();
            _ListOrnament = new List<DungeonOrnament>();
        }

        // One like the source, at another path. Both share what is in their lists.
        public DungeonRoomKind(string RelativePath, DungeonRoomKind Source)
            : this(RelativePath)
        {
            _IsGuardRoom = Source._IsGuardRoom;
            _IsTreasureRoom = Source._IsTreasureRoom;
            _IsPrison = Source._IsPrison;
            _IsRestRoom = Source._IsRestRoom;
            _IsLair = Source._IsLair;
            _Chance = Source._Chance;
            _FirstFloor = Source._FirstFloor;
            _LastFloor = Source._LastFloor;
            _ListResident.AddRange(Source._ListResident);
            _HoldsTreasure = Source._HoldsTreasure;
            _ListTreasure.AddRange(Source._ListTreasure);
            _CellsPerOrnament = Source._CellsPerOrnament;
            _IsMixed = Source._IsMixed;
            _ListCenterpiece.AddRange(Source._ListCenterpiece);
            _ListOrnament.AddRange(Source._ListOrnament);
            Drawing = Source.Drawing;
        }

        public static DungeonRoomKind Load(string RelativePath)
        {
            DungeonRoomKind LoadedKind = new DungeonRoomKind(RelativePath);
            using FileStream FS = new FileStream(ContentFolder + RelativePath + FileExtension, FileMode.Open, FileAccess.Read);
            using BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);
            LoadedKind.Read(BR);
            return LoadedKind;
        }

        // Every kind of the theme, by name.
        public static List<DungeonRoomKind> LoadAll(string ThemeName)
        {
            List<string> ListPath = new List<string>(Directory.EnumerateFiles(ContentFolder + ThemeName, "*" + FileExtension, SearchOption.AllDirectories));
            ListPath.Sort(StringComparer.Ordinal);
            List<DungeonRoomKind> ListRoomKind = new List<DungeonRoomKind>();
            foreach (string FilePath in ListPath)
            {
                ListRoomKind.Add(Load(GetRelativePath(FilePath)));
            }

            return ListRoomKind;
        }

        // Without the content folder or the extension.
        public static string GetRelativePath(string FilePath)
        {
            return Path.ChangeExtension(Path.GetRelativePath(ContentFolder, FilePath), null).Replace('\\', '/');
        }

        // Without what nobody named yet.
        public void Save()
        {
            _ListResident.RemoveAll(RoomResident => RoomResident.Name.Length == 0);
            _ListCenterpiece.RemoveAll(RoomCenterpiece => RoomCenterpiece.Name.Length == 0);
            _ListOrnament.RemoveAll(RoomOrnament => RoomOrnament.Name.Length == 0);
            string FilePath = ContentFolder + RelativePath + FileExtension;
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            using FileStream FS = new FileStream(FilePath, FileMode.Create, FileAccess.Write);
            using BinaryWriter BW = new BinaryWriter(FS, Encoding.UTF8);
            Write(BW);
        }

        void Read(BinaryReader BR)
        {
            _IsGuardRoom = BR.ReadBoolean();
            _IsTreasureRoom = BR.ReadBoolean();
            _IsPrison = BR.ReadBoolean();
            _IsRestRoom = BR.ReadBoolean();
            _IsLair = BR.ReadBoolean();
            _Chance = BR.ReadInt32();
            _FirstFloor = BR.ReadInt32();
            _LastFloor = BR.ReadInt32();

            int ListResidentCount = BR.ReadInt32();
            for (int R = 0; R < ListResidentCount; R++)
            {
                _ListResident.Add(new DungeonResident(BR));
            }

            _HoldsTreasure = BR.ReadBoolean();
            int ListTreasureCount = BR.ReadInt32();
            for (int T = 0; T < ListTreasureCount; T++)
            {
                _ListTreasure.Add(new DungeonTreasureChoice(BR));
            }

            _CellsPerOrnament = BR.ReadInt32();
            _IsMixed = BR.ReadBoolean();
            int ListCenterpieceCount = BR.ReadInt32();
            for (int C = 0; C < ListCenterpieceCount; C++)
            {
                _ListCenterpiece.Add(new DungeonCenterpiece(BR));
            }

            int ListOrnamentCount = BR.ReadInt32();
            for (int O = 0; O < ListOrnamentCount; O++)
            {
                _ListOrnament.Add(new DungeonOrnament(BR));
            }

            if (BR.ReadBoolean())
            {
                Drawing = new DungeonRoomDrawing(BR);
            }
        }

        void Write(BinaryWriter BW)
        {
            BW.Write(_IsGuardRoom);
            BW.Write(_IsTreasureRoom);
            BW.Write(_IsPrison);
            BW.Write(_IsRestRoom);
            BW.Write(_IsLair);
            BW.Write(_Chance);
            BW.Write(_FirstFloor);
            BW.Write(_LastFloor);

            BW.Write(_ListResident.Count);
            foreach (DungeonResident RoomResident in _ListResident)
            {
                RoomResident.Write(BW);
            }

            BW.Write(_HoldsTreasure);
            BW.Write(_ListTreasure.Count);
            foreach (DungeonTreasureChoice ChestTreasure in _ListTreasure)
            {
                ChestTreasure.Write(BW);
            }

            BW.Write(_CellsPerOrnament);
            BW.Write(_IsMixed);
            BW.Write(_ListCenterpiece.Count);
            foreach (DungeonCenterpiece RoomCenterpiece in _ListCenterpiece)
            {
                RoomCenterpiece.Write(BW);
            }

            BW.Write(_ListOrnament.Count);
            foreach (DungeonOrnament RoomOrnament in _ListOrnament)
            {
                RoomOrnament.Write(BW);
            }

            BW.Write(Drawing != null);
            if (Drawing != null)
            {
                Drawing.Write(BW);
            }
        }

        // Whether something stands at the middle of the wall the room faces.
        public bool HasFacedOrnament()
        {
            foreach (DungeonOrnament RoomOrnament in _ListOrnament)
            {
                if (RoomOrnament.IsFaced)
                {
                    return true;
                }
            }

            return false;
        }

        // Whether such a room is used for this.
        public bool Suits(DungeonPurpose Purpose)
        {
            switch (Purpose)
            {
                case DungeonPurpose.Guard:
                    return _IsGuardRoom;

                case DungeonPurpose.Treasure:
                    return _IsTreasureRoom;

                case DungeonPurpose.Rescue:
                    return _IsPrison;

                case DungeonPurpose.Rest:
                case DungeonPurpose.Shrine:
                    return _IsRestRoom;

                case DungeonPurpose.Lair:
                    return _IsLair;

                default:
                    return false;
            }
        }

        // Whether it comes by itself on the floor, counted from 1.
        public bool ComesOnFloor(int FloorNumber)
        {
            return _Chance > 0 && FloorNumber >= _FirstFloor && (_LastFloor == 0 || FloorNumber <= _LastFloor);
        }

        public override string ToString()
        {
            return Name;
        }

        #region Properties

        [Category("1. Use"),
        DisplayName("Guard room"),
        Description("Creatures wait in such a room."),
        DefaultValue(false)]
        public bool IsGuardRoom
        {
            get
            {
                return _IsGuardRoom;
            }
            set
            {
                _IsGuardRoom = value;
            }
        }

        [Category("1. Use"),
        DisplayName("Treasure room"),
        Description("Such a room is there for its chest."),
        DefaultValue(false)]
        public bool IsTreasureRoom
        {
            get
            {
                return _IsTreasureRoom;
            }
            set
            {
                _IsTreasureRoom = value;
            }
        }

        [Category("1. Use"),
        DisplayName("Prison"),
        Description("A captive waits in such a room for someone to free them."),
        DefaultValue(false)]
        public bool IsPrison
        {
            get
            {
                return _IsPrison;
            }
            set
            {
                _IsPrison = value;
            }
        }

        [Category("1. Use"),
        DisplayName("Resting place"),
        Description("An explorer rests in such a room."),
        DefaultValue(false)]
        public bool IsRestRoom
        {
            get
            {
                return _IsRestRoom;
            }
            set
            {
                _IsRestRoom = value;
            }
        }

        [Category("1. Use"),
        DisplayName("Lair"),
        Description("The chief of the dungeon waits in such a room, at the end of the last floor, with the best chest."),
        DefaultValue(false)]
        public bool IsLair
        {
            get
            {
                return _IsLair;
            }
            set
            {
                _IsLair = value;
            }
        }

        [Category("2. Where it comes"),
        Description("How often it comes, next to the other rooms with the same use: 2 comes twice as often as 1. With 0 it only comes where someone chooses it for a drawn dungeon."
            + " One with a shape drawn by hand comes once in a dungeon at most."),
        DefaultValue(1)]
        public int Chance
        {
            get
            {
                return _Chance;
            }
            set
            {
                _Chance = Math.Max(0, value);
            }
        }

        [Category("2. Where it comes"),
        DisplayName("First floor"),
        Description("The first floor it comes on, counted from 1."),
        DefaultValue(1)]
        public int FirstFloor
        {
            get
            {
                return _FirstFloor;
            }
            set
            {
                _FirstFloor = Math.Max(1, value);
            }
        }

        [Category("2. Where it comes"),
        DisplayName("Last floor"),
        Description("The last floor it comes on. 0 for all those below the first one."),
        DefaultValue(0)]
        public int LastFloor
        {
            get
            {
                return _LastFloor;
            }
            set
            {
                _LastFloor = Math.Max(0, value);
            }
        }

        [Category("3. Creatures"),
        DisplayName("Residents"),
        Description("Who lives there. Any creature of the theme when the list is empty, or when none of the list is near the level of the group."),
        TypeConverter(typeof(DungeonListConverter))]
        public List<DungeonResident> ListResident
        {
            get
            {
                return _ListResident;
            }
            set
            {
                _ListResident = value;
            }
        }

        [Category("4. Treasure"),
        DisplayName("Holds a chest"),
        Description("Whether one such room of each floor has a chest, whatever it is used for."),
        DefaultValue(false)]
        public bool HoldsTreasure
        {
            get
            {
                return _HoldsTreasure;
            }
            set
            {
                _HoldsTreasure = value;
            }
        }

        [Category("4. Treasure"),
        DisplayName("In the chests"),
        Description("What its chests hold. Anything near the level of the group when the list is empty."),
        TypeConverter(typeof(DungeonListConverter))]
        public List<DungeonTreasureChoice> ListTreasure
        {
            get
            {
                return _ListTreasure;
            }
            set
            {
                _ListTreasure = value;
            }
        }

        [Category("5. Furniture"),
        DisplayName("In the open"),
        Description("What stands in the open. The first ones find their place before the others."),
        TypeConverter(typeof(DungeonListConverter))]
        public List<DungeonCenterpiece> ListCenterpiece
        {
            get
            {
                return _ListCenterpiece;
            }
            set
            {
                _ListCenterpiece = value;
            }
        }

        [Category("5. Furniture"),
        DisplayName("Along the walls"),
        Description("What stands along the walls. The first ones find their place before the others."),
        TypeConverter(typeof(DungeonListConverter))]
        public List<DungeonOrnament> ListOrnament
        {
            get
            {
                return _ListOrnament;
            }
            set
            {
                _ListOrnament = value;
            }
        }

        [Category("5. Furniture"),
        DisplayName("Cells per ornament"),
        Description("The room has one ornament along its walls for this many cells of ground. A cell is 1.5 m wide."),
        DefaultValue(DefaultCellsPerOrnament)]
        public int CellsPerOrnament
        {
            get
            {
                return _CellsPerOrnament;
            }
            set
            {
                _CellsPerOrnament = Math.Max(1, value);
            }
        }

        [Category("5. Furniture"),
        DisplayName("Any order"),
        Description("Whether its ornaments come in any order, apart from each other. Otherwise the first of the list, which tell the room from another, find their place before the others."),
        DefaultValue(false)]
        public bool IsMixed
        {
            get
            {
                return _IsMixed;
            }
            set
            {
                _IsMixed = value;
            }
        }

        #endregion
    }
}
