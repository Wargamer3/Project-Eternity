using System.IO;
using System.Text;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What a dungeon's random floors put in their treasure boxes and where boxes and monsters can stand: the item lists of the floors
    /// (ItemPutListTbl), the chance each item is turned down (ItemSetRateTbl), the floor dividing the early lists from the late ones
    /// (floorNum), the items the first two small boxes of a floor always hold, and the rectangles of each map part (ItemFreeArea). The back
    /// floors' boxes draw from lists of their own (ItemPutListPtr 7 and on), split the same way.
    /// Its event script (dun/script/d01/event) runs the trapped large boxes; the items that script names by number, the Happy Clown's presents
    /// and the characters it loads come with it.
    /// Its Atla (AtraAppearData) are spread over its floors on the first visit (BtAtraListMake): the fixed ones on their floor, the others on
    /// floors of their half, the halves split at the centre floor (CenterFloorTbl) and ending before the last floor (MaxFloorTbl), never on
    /// the floors noEntryTbl names.
    /// Its random floors may hold trap circles, drawn as trap01.chr of dun/pack/maindat.pac, whose texture animations (TEX_ANIME of its info.cfg)
    /// come with the dungeon.
    /// Each floor, and each back floor, has the list of the monsters it can hold (BtEnemyLayoutList, BtUraEnemyLayoutList); the boss's floor
    /// takes its own from DungeonBossFloor.
    /// </summary>
    public class DungeonDefinition
    {
        public const string ContentPath = "Content/Bright Sky/Dungeons/";
        public const string FileExtension = ".bsd";

        public readonly string RelativePath;

        private string _Name;
        private int _MapNumber;
        private int _DividingFloor;
        private List<DungeonBoxItemSet> _ListBoxItemSet;
        private List<DungeonBoxItem> _ListFirstSmallBoxItem;
        private List<DungeonBoxArea> _ListBoxArea;
        private string _EventScriptPath;
        private List<DungeonScriptItem> _ListScriptItem;
        private List<DungeonClownItemSet> _ListClownItemSet;
        private List<DungeonEventModel> _ListEventModel;
        private int _AtlaCenterFloor;
        private int _AtlaLastFloor;
        private List<int> _ListNoAtlaFloor;
        private List<DungeonAtla> _ListAtla;
        private List<MonsterTextureGroup> _ListTrapCircleTextureGroup;
        private List<DungeonBoxItemSet> _ListBackFloorBoxItemSet;
        private List<DungeonShop> _ListShop;
        private List<DungeonMonsterSet> _ListFloorMonsterSet;
        private List<DungeonMonsterSet> _ListBackFloorMonsterSet;

        public DungeonDefinition()
        {
            RelativePath = string.Empty;
            _Name = string.Empty;
            _MapNumber = 0;
            _DividingFloor = 1;
            _EventScriptPath = string.Empty;
            _ListBoxItemSet = new List<DungeonBoxItemSet>();
            _ListFirstSmallBoxItem = new List<DungeonBoxItem>();
            _ListBoxArea = new List<DungeonBoxArea>();
            _ListScriptItem = new List<DungeonScriptItem>();
            _ListClownItemSet = new List<DungeonClownItemSet>();
            _ListEventModel = new List<DungeonEventModel>();
            _AtlaCenterFloor = 1;
            _AtlaLastFloor = 1;
            _ListNoAtlaFloor = new List<int>();
            _ListAtla = new List<DungeonAtla>();
            _ListTrapCircleTextureGroup = new List<MonsterTextureGroup>();
            _ListBackFloorBoxItemSet = new List<DungeonBoxItemSet>();
            _ListShop = new List<DungeonShop>();
            _ListFloorMonsterSet = new List<DungeonMonsterSet>();
            _ListBackFloorMonsterSet = new List<DungeonMonsterSet>();
        }

        /// <summary>
        /// DungeonPath is relative to Content/Bright Sky/Dungeons, without the extension.
        /// </summary>
        public DungeonDefinition(string DungeonPath)
        {
            RelativePath = DungeonPath;
            _ListBoxItemSet = new List<DungeonBoxItemSet>();
            _ListFirstSmallBoxItem = new List<DungeonBoxItem>();
            _ListBoxArea = new List<DungeonBoxArea>();
            _ListScriptItem = new List<DungeonScriptItem>();
            _ListClownItemSet = new List<DungeonClownItemSet>();
            _ListEventModel = new List<DungeonEventModel>();
            _ListNoAtlaFloor = new List<int>();
            _ListAtla = new List<DungeonAtla>();
            _ListTrapCircleTextureGroup = new List<MonsterTextureGroup>();
            _ListBackFloorBoxItemSet = new List<DungeonBoxItemSet>();
            _ListShop = new List<DungeonShop>();
            _ListFloorMonsterSet = new List<DungeonMonsterSet>();
            _ListBackFloorMonsterSet = new List<DungeonMonsterSet>();

            FileStream FS = new FileStream(ContentPath + DungeonPath + FileExtension, FileMode.Open, FileAccess.Read);
            BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);
            Load(BR);
            BR.Close();
            FS.Close();
        }

        public DungeonDefinition(BinaryReader BR)
        {
            RelativePath = string.Empty;
            _ListBoxItemSet = new List<DungeonBoxItemSet>();
            _ListFirstSmallBoxItem = new List<DungeonBoxItem>();
            _ListBoxArea = new List<DungeonBoxArea>();
            _ListScriptItem = new List<DungeonScriptItem>();
            _ListClownItemSet = new List<DungeonClownItemSet>();
            _ListEventModel = new List<DungeonEventModel>();
            _ListNoAtlaFloor = new List<int>();
            _ListAtla = new List<DungeonAtla>();
            _ListTrapCircleTextureGroup = new List<MonsterTextureGroup>();
            _ListBackFloorBoxItemSet = new List<DungeonBoxItemSet>();
            _ListShop = new List<DungeonShop>();
            _ListFloorMonsterSet = new List<DungeonMonsterSet>();
            _ListBackFloorMonsterSet = new List<DungeonMonsterSet>();
            Load(BR);
        }

        private void Load(BinaryReader BR)
        {
            _Name = BR.ReadString();
            _MapNumber = BR.ReadInt32();
            _DividingFloor = BR.ReadInt32();

            int ListBoxItemSetCount = BR.ReadInt32();
            for (int S = 0; S < ListBoxItemSetCount; ++S)
            {
                _ListBoxItemSet.Add(new DungeonBoxItemSet(BR));
            }

            int ListFirstSmallBoxItemCount = BR.ReadInt32();
            for (int I = 0; I < ListFirstSmallBoxItemCount; ++I)
            {
                _ListFirstSmallBoxItem.Add(new DungeonBoxItem(BR));
            }

            int ListBoxAreaCount = BR.ReadInt32();
            for (int A = 0; A < ListBoxAreaCount; ++A)
            {
                _ListBoxArea.Add(new DungeonBoxArea(BR));
            }

            _EventScriptPath = BR.ReadString();

            int ListScriptItemCount = BR.ReadInt32();
            for (int I = 0; I < ListScriptItemCount; ++I)
            {
                _ListScriptItem.Add(new DungeonScriptItem(BR));
            }

            int ListClownItemSetCount = BR.ReadInt32();
            for (int S = 0; S < ListClownItemSetCount; ++S)
            {
                _ListClownItemSet.Add(new DungeonClownItemSet(BR));
            }

            int ListEventModelCount = BR.ReadInt32();
            for (int M = 0; M < ListEventModelCount; ++M)
            {
                _ListEventModel.Add(new DungeonEventModel(BR));
            }

            _AtlaCenterFloor = BR.ReadInt32();
            _AtlaLastFloor = BR.ReadInt32();
            int ListNoAtlaFloorCount = BR.ReadInt32();
            for (int F = 0; F < ListNoAtlaFloorCount; ++F)
            {
                _ListNoAtlaFloor.Add(BR.ReadInt32());
            }

            int ListAtlaCount = BR.ReadInt32();
            for (int A = 0; A < ListAtlaCount; ++A)
            {
                _ListAtla.Add(new DungeonAtla(BR));
            }

            int ListTrapCircleTextureGroupCount = BR.ReadInt32();
            for (int G = 0; G < ListTrapCircleTextureGroupCount; ++G)
            {
                _ListTrapCircleTextureGroup.Add(new MonsterTextureGroup(BR));
            }

            int ListBackFloorBoxItemSetCount = BR.ReadInt32();
            for (int S = 0; S < ListBackFloorBoxItemSetCount; ++S)
            {
                _ListBackFloorBoxItemSet.Add(new DungeonBoxItemSet(BR));
            }

            int ListShopCount = BR.ReadInt32();
            for (int S = 0; S < ListShopCount; ++S)
            {
                _ListShop.Add(new DungeonShop(BR));
            }

            int ListFloorMonsterSetCount = BR.ReadInt32();
            for (int S = 0; S < ListFloorMonsterSetCount; ++S)
            {
                _ListFloorMonsterSet.Add(new DungeonMonsterSet(BR));
            }

            int ListBackFloorMonsterSetCount = BR.ReadInt32();
            for (int S = 0; S < ListBackFloorMonsterSetCount; ++S)
            {
                _ListBackFloorMonsterSet.Add(new DungeonMonsterSet(BR));
            }
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_Name);
            BW.Write(_MapNumber);
            BW.Write(_DividingFloor);

            BW.Write(_ListBoxItemSet.Count);
            foreach (DungeonBoxItemSet ActiveSet in _ListBoxItemSet)
            {
                ActiveSet.Save(BW);
            }

            BW.Write(_ListFirstSmallBoxItem.Count);
            foreach (DungeonBoxItem ActiveItem in _ListFirstSmallBoxItem)
            {
                ActiveItem.Save(BW);
            }

            BW.Write(_ListBoxArea.Count);
            foreach (DungeonBoxArea ActiveArea in _ListBoxArea)
            {
                ActiveArea.Save(BW);
            }

            BW.Write(_EventScriptPath);

            BW.Write(_ListScriptItem.Count);
            foreach (DungeonScriptItem ActiveItem in _ListScriptItem)
            {
                ActiveItem.Save(BW);
            }

            BW.Write(_ListClownItemSet.Count);
            foreach (DungeonClownItemSet ActiveSet in _ListClownItemSet)
            {
                ActiveSet.Save(BW);
            }

            BW.Write(_ListEventModel.Count);
            foreach (DungeonEventModel ActiveModel in _ListEventModel)
            {
                ActiveModel.Save(BW);
            }

            BW.Write(_AtlaCenterFloor);
            BW.Write(_AtlaLastFloor);
            BW.Write(_ListNoAtlaFloor.Count);
            foreach (int ActiveFloor in _ListNoAtlaFloor)
            {
                BW.Write(ActiveFloor);
            }

            BW.Write(_ListAtla.Count);
            foreach (DungeonAtla ActiveAtla in _ListAtla)
            {
                ActiveAtla.Save(BW);
            }

            BW.Write(_ListTrapCircleTextureGroup.Count);
            foreach (MonsterTextureGroup ActiveGroup in _ListTrapCircleTextureGroup)
            {
                ActiveGroup.Save(BW);
            }

            BW.Write(_ListBackFloorBoxItemSet.Count);
            foreach (DungeonBoxItemSet ActiveSet in _ListBackFloorBoxItemSet)
            {
                ActiveSet.Save(BW);
            }

            BW.Write(_ListShop.Count);
            foreach (DungeonShop ActiveShop in _ListShop)
            {
                ActiveShop.Save(BW);
            }

            BW.Write(_ListFloorMonsterSet.Count);
            foreach (DungeonMonsterSet ActiveSet in _ListFloorMonsterSet)
            {
                ActiveSet.Save(BW);
            }

            BW.Write(_ListBackFloorMonsterSet.Count);
            foreach (DungeonMonsterSet ActiveSet in _ListBackFloorMonsterSet)
            {
                ActiveSet.Save(BW);
            }
        }

        /// <summary>
        /// chkAtraFloor: whether an Atla may lie on a floor counted from 1.
        /// </summary>
        public bool IsAtlaFloor(int FloorNumber)
        {
            return _ListAtla.Count > 0 && !_ListNoAtlaFloor.Contains(FloorNumber);
        }

        /// <summary>
        /// The Atla of that number (its line in the table), or null.
        /// </summary>
        public DungeonAtla GetAtla(int AtlaNumber)
        {
            if (AtlaNumber < 0 || AtlaNumber >= _ListAtla.Count)
            {
                return null;
            }

            return _ListAtla[AtlaNumber];
        }

        /// <summary>
        /// PresetSmallItemNo_Get's list for a floor counted from 1: the floor's own list, otherwise the early list before the dividing floor
        /// and the late list from it on. Null when the dungeon has none.
        /// </summary>
        public DungeonBoxItemSet GetBoxItemSet(int FloorNumber)
        {
            return GetBoxItemSet(_ListBoxItemSet, FloorNumber);
        }

        /// <summary>
        /// The same for the floor's back floor (PresetSmallItemNo_Get with special 1), from the back floors' lists.
        /// </summary>
        public DungeonBoxItemSet GetBackFloorBoxItemSet(int FloorNumber)
        {
            return GetBoxItemSet(_ListBackFloorBoxItemSet, FloorNumber);
        }

        private DungeonBoxItemSet GetBoxItemSet(List<DungeonBoxItemSet> ListSet, int FloorNumber)
        {
            foreach (DungeonBoxItemSet ActiveSet in ListSet)
            {
                if (ActiveSet.Floors == DungeonBoxItemSet.BoxItemSetFloors.OneFloor && ActiveSet.Floor == FloorNumber)
                {
                    return ActiveSet;
                }
            }

            DungeonBoxItemSet.BoxItemSetFloors DefaultFloors = DungeonBoxItemSet.BoxItemSetFloors.LateFloors;
            if (FloorNumber - 1 < _DividingFloor)
            {
                DefaultFloors = DungeonBoxItemSet.BoxItemSetFloors.EarlyFloors;
            }

            foreach (DungeonBoxItemSet ActiveSet in ListSet)
            {
                if (ActiveSet.Floors == DefaultFloors)
                {
                    return ActiveSet;
                }
            }

            return null;
        }

        /// <summary>
        /// The monsters a floor counted from 1 can hold, or null when the dungeon lists none for it.
        /// </summary>
        public DungeonMonsterSet GetFloorMonsterSet(int FloorNumber)
        {
            return GetMonsterSet(_ListFloorMonsterSet, FloorNumber);
        }

        /// <summary>
        /// The same for the floor's back floor.
        /// </summary>
        public DungeonMonsterSet GetBackFloorMonsterSet(int FloorNumber)
        {
            return GetMonsterSet(_ListBackFloorMonsterSet, FloorNumber);
        }

        private static DungeonMonsterSet GetMonsterSet(List<DungeonMonsterSet> ListSet, int FloorNumber)
        {
            foreach (DungeonMonsterSet ActiveSet in ListSet)
            {
                if (ActiveSet.Floor == FloorNumber)
                {
                    return ActiveSet;
                }
            }

            return null;
        }

        /// <summary>
        /// Every monster of the dungeon's floors, then of its back floors, each once.
        /// </summary>
        public List<string> GetAllMonsterPaths()
        {
            List<string> ListMonsterPath = new List<string>();
            List<DungeonMonsterSet> ListAllSet = new List<DungeonMonsterSet>(_ListFloorMonsterSet);
            ListAllSet.AddRange(_ListBackFloorMonsterSet);
            foreach (DungeonMonsterSet ActiveSet in ListAllSet)
            {
                foreach (DungeonMonsterChoice ActiveMonster in ActiveSet.ListMonster)
                {
                    if (!ListMonsterPath.Contains(ActiveMonster.Path))
                    {
                        ListMonsterPath.Add(ActiveMonster.Path);
                    }
                }
            }

            return ListMonsterPath;
        }

        /// <summary>
        /// The clown's set for a floor counted from 1: the early one before the dividing floor, the late one from it on. Null when the dungeon
        /// has none.
        /// </summary>
        public DungeonClownItemSet GetClownItemSet(int FloorNumber)
        {
            DungeonBoxItemSet.BoxItemSetFloors Floors = DungeonBoxItemSet.BoxItemSetFloors.LateFloors;
            if (FloorNumber - 1 < _DividingFloor)
            {
                Floors = DungeonBoxItemSet.BoxItemSetFloors.EarlyFloors;
            }

            foreach (DungeonClownItemSet ActiveSet in _ListClownItemSet)
            {
                if (ActiveSet.Floors == Floors)
                {
                    return ActiveSet;
                }
            }

            return null;
        }

        /// <summary>
        /// The item shop of a number, or null.
        /// </summary>
        public DungeonShop GetShop(int Number)
        {
            foreach (DungeonShop ActiveShop in _ListShop)
            {
                if (ActiveShop.Number == Number)
                {
                    return ActiveShop;
                }
            }

            return null;
        }

        /// <summary>
        /// The item the event script names by its game number, or null.
        /// </summary>
        public DungeonBoxItem GetScriptItem(int ItemNumber)
        {
            foreach (DungeonScriptItem ActiveItem in _ListScriptItem)
            {
                if (ActiveItem.Number == ItemNumber)
                {
                    return ActiveItem.Item;
                }
            }

            return null;
        }

        /// <summary>
        /// An item of that kind and path in one of the dungeon's lists, which tells the model the game shows for it, or null.
        /// </summary>
        public DungeonBoxItem GetItemOfPath(DungeonBoxItem.BoxItemKinds Kind, string ItemPath)
        {
            List<DungeonBoxItem> ListKnownItem = new List<DungeonBoxItem>(_ListFirstSmallBoxItem);
            foreach (DungeonScriptItem ActiveItem in _ListScriptItem)
            {
                ListKnownItem.Add(ActiveItem.Item);
            }

            foreach (DungeonBoxItemSet ActiveSet in _ListBoxItemSet)
            {
                ListKnownItem.AddRange(ActiveSet.ListItem);
            }

            foreach (DungeonBoxItemSet ActiveSet in _ListBackFloorBoxItemSet)
            {
                ListKnownItem.AddRange(ActiveSet.ListItem);
            }

            foreach (DungeonShop ActiveShop in _ListShop)
            {
                ListKnownItem.AddRange(ActiveShop.ListGoods);
            }

            foreach (DungeonBoxItem KnownItem in ListKnownItem)
            {
                if (KnownItem.Kind == Kind && KnownItem.Path == ItemPath)
                {
                    return KnownItem;
                }
            }

            return null;
        }

        /// <summary>
        /// The character an event script loads from a pack's cfg, or null.
        /// </summary>
        public DungeonEventModel GetEventModel(string PackPath, string ConfigName)
        {
            foreach (DungeonEventModel ActiveModel in _ListEventModel)
            {
                if (ActiveModel.IsNamed(PackPath, ConfigName))
                {
                    return ActiveModel;
                }
            }

            return null;
        }

        #region Properties

        [Category("General"),
        Description("Name of the dungeon."),
        DefaultValue("")]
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

        [DisplayName("Map number"),
        Category("General"),
        Description("The dungeon's number in the game (selectMapNo), from 0 for the Divine Beast Cave. A trap's explosion hurts 20 more in each"
            + " later dungeon."),
        DefaultValue(0)]
        public int MapNumber
        {
            get
            {
                return _MapNumber;
            }
            set
            {
                _MapNumber = value;
            }
        }

        [Category("Treasure boxes"),
        Description("Floors before this one (counted from 0, as the game counts them) use the early item list, the others the late one, unless"
            + " a floor has its own list."),
        DefaultValue(1)]
        public int DividingFloor
        {
            get
            {
                return _DividingFloor;
            }
            set
            {
                _DividingFloor = value;
            }
        }

        [Browsable(false),
        DisplayName("Box item lists"),
        Category("Treasure boxes"),
        Description("What the boxes of each floor can hold.")]
        public List<DungeonBoxItemSet> ListBoxItemSet
        {
            get
            {
                return _ListBoxItemSet;
            }
            set
            {
                _ListBoxItemSet = value;
            }
        }

        [Browsable(false),
        DisplayName("Floor monsters"),
        Category("Monsters"),
        Description("The monsters each floor can hold. The boss's floor is not here. On the floors the game plays on a fixed map, the event script"
            + " places the monsters: removing one it needs leaves it out of the scene.")]
        public List<DungeonMonsterSet> ListFloorMonsterSet
        {
            get
            {
                return _ListFloorMonsterSet;
            }
            set
            {
                _ListFloorMonsterSet = value;
            }
        }

        [Browsable(false),
        DisplayName("Back floor monsters"),
        Category("Monsters"),
        Description("The monsters each floor's back floor can hold.")]
        public List<DungeonMonsterSet> ListBackFloorMonsterSet
        {
            get
            {
                return _ListBackFloorMonsterSet;
            }
            set
            {
                _ListBackFloorMonsterSet = value;
            }
        }

        [Browsable(false),
        DisplayName("Shops"),
        Category("Town"),
        Description("The game's item shops by number (ItemShopList2), which its towns' talks open.")]
        public List<DungeonShop> ListShop
        {
            get
            {
                return _ListShop;
            }
            set
            {
                _ListShop = value;
            }
        }

        [Browsable(false),
        DisplayName("Back floor box item lists"),
        Category("Treasure boxes"),
        Description("What the boxes of each floor's back floor can hold.")]
        public List<DungeonBoxItemSet> ListBackFloorBoxItemSet
        {
            get
            {
                return _ListBackFloorBoxItemSet;
            }
            set
            {
                _ListBackFloorBoxItemSet = value;
            }
        }

        [Browsable(false),
        DisplayName("First small box items"),
        Category("Treasure boxes"),
        Description("What the first small boxes put on a floor hold, in order, before the others draw from the floor's list.")]
        public List<DungeonBoxItem> ListFirstSmallBoxItem
        {
            get
            {
                return _ListFirstSmallBoxItem;
            }
            set
            {
                _ListFirstSmallBoxItem = value;
            }
        }

        [Browsable(false),
        DisplayName("Box areas"),
        Category("Placement"),
        Description("Where treasure boxes and monsters can stand on each map part.")]
        public List<DungeonBoxArea> ListBoxArea
        {
            get
            {
                return _ListBoxArea;
            }
            set
            {
                _ListBoxArea = value;
            }
        }

        [DisplayName("Event script"),
        Category("Events"),
        Description("The dungeon's event script, relative to the game data and without the extension, such as dun/script/d01/event. Its program 15"
            + " asks how to open a trapped large box, its program 16 plays the Happy Clown."),
        DefaultValue("")]
        public string EventScriptPath
        {
            get
            {
                return _EventScriptPath;
            }
            set
            {
                _EventScriptPath = value;
            }
        }

        [Browsable(false),
        DisplayName("Script items"),
        Category("Events"),
        Description("The items the event script names by their game number.")]
        public List<DungeonScriptItem> ListScriptItem
        {
            get
            {
                return _ListScriptItem;
            }
            set
            {
                _ListScriptItem = value;
            }
        }

        [Browsable(false),
        DisplayName("Happy Clown items"),
        Category("Events"),
        Description("What the Happy Clown's presents can hold, before and from the dividing floor.")]
        public List<DungeonClownItemSet> ListClownItemSet
        {
            get
            {
                return _ListClownItemSet;
            }
            set
            {
                _ListClownItemSet = value;
            }
        }

        [Browsable(false),
        DisplayName("Event models"),
        Category("Events"),
        Description("The characters the event script loads, with their motions.")]
        public List<DungeonEventModel> ListEventModel
        {
            get
            {
                return _ListEventModel;
            }
            set
            {
                _ListEventModel = value;
            }
        }

        [DisplayName("Atla centre floor"),
        Category("Atla"),
        Description("Floors before this one (counted from 0) take the upper half's Atla, the others the lower half's (CenterFloorTbl)."),
        DefaultValue(1)]
        public int AtlaCenterFloor
        {
            get
            {
                return _AtlaCenterFloor;
            }
            set
            {
                _AtlaCenterFloor = value;
            }
        }

        [DisplayName("Atla last floor"),
        Category("Atla"),
        Description("The lower half's Atla lie on floors before this one, counted from 0 (MaxFloorTbl)."),
        DefaultValue(1)]
        public int AtlaLastFloor
        {
            get
            {
                return _AtlaLastFloor;
            }
            set
            {
                _AtlaLastFloor = value;
            }
        }

        [DisplayName("Floors without Atla"),
        Category("Atla"),
        Description("Floors, counted from 1, that never hold an Atla of the draw (noEntryTbl), such as the fixed maps.")]
        public List<int> ListNoAtlaFloor
        {
            get
            {
                return _ListNoAtlaFloor;
            }
            set
            {
                _ListNoAtlaFloor = value;
            }
        }

        [Browsable(false),
        DisplayName("Atla"),
        Category("Atla"),
        Description("The dungeon's Atla table (AtraAppearData); an Atla's number is its line, which the event script goes by:"
            + " removing or moving one shifts the numbers of those after it.")]
        public List<DungeonAtla> ListAtla
        {
            get
            {
                return _ListAtla;
            }
            set
            {
                _ListAtla = value;
            }
        }

        [Browsable(false),
        DisplayName("Trap circle texture animations"),
        Category("Trap circles"),
        Description("The TEX_ANIME groups of the trap circle's info.cfg (trap01.chr): the flickering curtain and the scrolling band.")]
        public List<MonsterTextureGroup> ListTrapCircleTextureGroup
        {
            get
            {
                return _ListTrapCircleTextureGroup;
            }
            set
            {
                _ListTrapCircleTextureGroup = value;
            }
        }

        #endregion
    }
}
