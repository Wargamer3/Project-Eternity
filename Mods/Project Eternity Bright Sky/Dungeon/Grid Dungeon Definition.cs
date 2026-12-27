using System.IO;
using System.Text;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What fills the floors of a Dark Cloud 2 dungeon, kept in the game's own four tables: menu/dflr (medals and Spheda), menu/flrtitle (titles),
    /// mos_place (monsters) and tbox (treasure boxes).
    /// </summary>
    public class GridDungeonDefinition
    {
        private const string InfoTag = "RF_INFO";
        private const string TaskTag = "RF_INFO2";
        private const string TitleTag = "RI_TITLE";
        private const string FloorMonsterTag = "FLS";
        private const string MonsterTag = "FL";
        private const string FloorMonsterEndTag = "FLE";
        private const string GroupStartTag = "GROUP_START";
        private const string GroupTag = "GROUP";
        private const string ItemTag = "ITEM";
        private const string FloorStartTag = "FLOOR_START";
        private const string FloorTag = "FLOOR";
        private const string LineEnd = ";\r\n";

        private const int FirstPrizeArgument = 7;
        private const int ItemArgumentCount = 3;

        /// <summary>
        /// How many the game's files write on a line: the interpreter's stack is short.
        /// </summary>
        private const int MonstersPerLine = 8;
        private const int ItemsPerLine = 5;

        private readonly int Dungeon;
        private readonly List<GridFloorDefinition> _ListFloor;
        private readonly List<DarkCloud2TreasureGroup> _ListTreasureGroup;

        public GridDungeonDefinition(int Dungeon, List<string> ListLoadError)
        {
            this.Dungeon = Dungeon;
            _ListFloor = new List<GridFloorDefinition>();
            _ListTreasureGroup = new List<DarkCloud2TreasureGroup>();
            ReadFloorStatements(ReadStatements(BrightSky2Content.GetFloorTaskPath(Dungeon), ListLoadError));
            ReadFloorStatements(ReadStatements(BrightSky2Content.GetFloorTitlePath(Dungeon), ListLoadError));
            ReadMonsterStatements(ReadStatements(BrightSky2Content.GetMonsterPlacePath(Dungeon), ListLoadError));
            ReadTreasureStatements(ReadStatements(BrightSky2Content.GetTreasureTablePath(Dungeon), ListLoadError));
        }

        private static List<GridMapStatement> ReadStatements(string FilePath, List<string> ListLoadError)
        {
            if (!File.Exists(FilePath))
            {
                ListLoadError.Add("Missing " + FilePath);
                return new List<GridMapStatement>();
            }

            return GridMapStatement.Split(File.ReadAllText(FilePath, LatinText.Encoding));
        }

        private void ReadFloorStatements(List<GridMapStatement> ListStatement)
        {
            foreach (GridMapStatement ActiveStatement in ListStatement)
            {
                if (ActiveStatement.Tag == InfoTag)
                {
                    ReadFloorInfo(ActiveStatement, GetReadFloor(ActiveStatement));
                }
                else if (ActiveStatement.Tag == TaskTag)
                {
                    GridFloorDefinition TaskFloor = GetReadFloor(ActiveStatement);
                    TaskFloor.TaskType = (ActionFloorRecord.TaskTypes)ActiveStatement.GetInteger(1);
                    TaskFloor.TaskParameter = ActiveStatement.GetInteger(2);
                }
                else if (ActiveStatement.Tag == TitleTag)
                {
                    GetReadFloor(ActiveStatement).Title = ActiveStatement.GetText(1);
                }
            }
        }

        private static void ReadFloorInfo(GridMapStatement InfoStatement, GridFloorDefinition InfoFloor)
        {
            InfoFloor.HasGeostone = InfoStatement.GetInteger(1) != 0;
            InfoFloor.ClearTime = InfoStatement.GetInteger(2);
            InfoFloor.HasFishing = InfoStatement.GetInteger(3) != 0;
            InfoFloor.FishingRecord = InfoStatement.GetInteger(4);
            InfoFloor.SealType = (GridFloorDefinition.SealTypes)InfoStatement.GetInteger(5);
            InfoFloor.HasSpheda = InfoStatement.GetInteger(6) != 0;
            for (int P = 0; P < InfoFloor.ListPrize.Count; ++P)
            {
                InfoFloor.ListPrize[P].ItemNumber = InfoStatement.GetInteger(FirstPrizeArgument + P * 2);
                InfoFloor.ListPrize[P].Count = InfoStatement.GetInteger(FirstPrizeArgument + P * 2 + 1);
            }
        }

        /// <summary>
        /// CreatMonsterFloorInfo: an FLS block for each floor, its monsters in FL pairs of monster and parameter.
        /// </summary>
        private void ReadMonsterStatements(List<GridMapStatement> ListStatement)
        {
            GridFloorDefinition MonsterFloor = null;
            foreach (GridMapStatement ActiveStatement in ListStatement)
            {
                if (ActiveStatement.Tag == FloorMonsterTag)
                {
                    MonsterFloor = GetReadFloor(ActiveStatement);
                    MonsterFloor.ListMonster.Clear();
                }
                else if (ActiveStatement.Tag == MonsterTag && MonsterFloor != null)
                {
                    for (int M = 0; M + 1 < ActiveStatement.ListArgument.Count; M += 2)
                    {
                        MonsterFloor.ListMonster.Add(new GridFloorMonster(ActiveStatement.GetInteger(M), ActiveStatement.GetInteger(M + 1)));
                    }
                }
            }
        }

        /// <summary>
        /// TRESURE_BOX_FLOOR_INFO: groups of items (GROUP then its ITEM lines of item, rank and count) and the groups of each floor (FLOOR, its
        /// number, its count of groups and the groups).
        /// </summary>
        private void ReadTreasureStatements(List<GridMapStatement> ListStatement)
        {
            DarkCloud2TreasureGroup ReadGroup = null;
            foreach (GridMapStatement ActiveStatement in ListStatement)
            {
                if (ActiveStatement.Tag == GroupTag)
                {
                    ReadGroup = new DarkCloud2TreasureGroup(ActiveStatement.GetInteger(0));
                    _ListTreasureGroup.Add(ReadGroup);
                }
                else if (ActiveStatement.Tag == ItemTag && ReadGroup != null)
                {
                    for (int A = 0; A + ItemArgumentCount <= ActiveStatement.ListArgument.Count; A += ItemArgumentCount)
                    {
                        ReadGroup.ListItem.Add(new DarkCloud2TreasureItem(ActiveStatement.GetInteger(A), ActiveStatement.GetInteger(A + 1),
                            ActiveStatement.GetInteger(A + 2)));
                    }
                }
                else if (ActiveStatement.Tag == FloorTag)
                {
                    GridFloorDefinition TreasureFloor = GetReadFloor(ActiveStatement);
                    TreasureFloor.ListTreasureGroupNumber.Clear();
                    int GroupCount = ActiveStatement.GetInteger(1);
                    for (int G = 0; G < GroupCount && 2 + G < ActiveStatement.ListArgument.Count; ++G)
                    {
                        TreasureFloor.ListTreasureGroupNumber.Add(ActiveStatement.GetInteger(2 + G));
                    }
                }
            }
        }

        /// <summary>
        /// The floor a statement is about, its first argument; the first statement about it adds it.
        /// </summary>
        private GridFloorDefinition GetReadFloor(GridMapStatement FloorStatement)
        {
            int FloorNumber = FloorStatement.GetInteger(0);
            GridFloorDefinition ReadFloor = GetFloor(FloorNumber);
            if (ReadFloor == null)
            {
                ReadFloor = new GridFloorDefinition(FloorNumber);
                _ListFloor.Add(ReadFloor);
            }

            return ReadFloor;
        }

        /// <summary>
        /// Null for a floor no table has.
        /// </summary>
        public GridFloorDefinition GetFloor(int FloorNumber)
        {
            foreach (GridFloorDefinition ActiveFloor in _ListFloor)
            {
                if (ActiveFloor.Number == FloorNumber)
                {
                    return ActiveFloor;
                }
            }

            return null;
        }

        public DarkCloud2TreasureGroup GetTreasureGroup(int GroupNumber)
        {
            foreach (DarkCloud2TreasureGroup ActiveGroup in _ListTreasureGroup)
            {
                if (ActiveGroup.Number == GroupNumber)
                {
                    return ActiveGroup;
                }
            }

            return null;
        }

        /// <summary>
        /// Writes the four tables again.
        /// </summary>
        public void Save()
        {
            File.WriteAllText(BrightSky2Content.GetFloorTaskPath(Dungeon), GetTaskText(), LatinText.Encoding);
            File.WriteAllText(BrightSky2Content.GetFloorTitlePath(Dungeon), GetTitleText(), LatinText.Encoding);
            File.WriteAllText(BrightSky2Content.GetMonsterPlacePath(Dungeon), GetMonsterText(), LatinText.Encoding);
            File.WriteAllText(BrightSky2Content.GetTreasureTablePath(Dungeon), GetTreasureText(), LatinText.Encoding);
        }

        private string GetTaskText()
        {
            StringBuilder Text = new StringBuilder();
            foreach (GridFloorDefinition ActiveFloor in _ListFloor)
            {
                List<int> ListInfo = new List<int>();
                ListInfo.Add(ActiveFloor.Number);
                ListInfo.Add(GetFlag(ActiveFloor.HasGeostone));
                ListInfo.Add(ActiveFloor.ClearTime);
                ListInfo.Add(GetFlag(ActiveFloor.HasFishing));
                ListInfo.Add(ActiveFloor.FishingRecord);
                ListInfo.Add((int)ActiveFloor.SealType);
                ListInfo.Add(GetFlag(ActiveFloor.HasSpheda));
                foreach (GridFloorPrize ActivePrize in ActiveFloor.ListPrize)
                {
                    ListInfo.Add(ActivePrize.ItemNumber);
                    ListInfo.Add(ActivePrize.Count);
                }

                AddStatement(Text, InfoTag, ListInfo);
                AddStatement(Text, TaskTag, new List<int> { ActiveFloor.Number, (int)ActiveFloor.TaskType, ActiveFloor.TaskParameter });
            }

            return Text.ToString();
        }

        /// <summary>
        /// The game's text has no way to write a quotation mark in a title.
        /// </summary>
        private string GetTitleText()
        {
            StringBuilder Text = new StringBuilder();
            foreach (GridFloorDefinition ActiveFloor in _ListFloor)
            {
                Text.Append(TitleTag + " " + ActiveFloor.Number + ",\"" + ActiveFloor.Title.Replace('"', '\'') + "\"" + LineEnd);
            }

            return Text.ToString();
        }

        private string GetMonsterText()
        {
            StringBuilder Text = new StringBuilder();
            foreach (GridFloorDefinition ActiveFloor in _ListFloor)
            {
                if (ActiveFloor.ListMonster.Count == 0)
                {
                    continue;
                }

                AddStatement(Text, FloorMonsterTag, new List<int> { ActiveFloor.Number, ActiveFloor.ListMonster.Count });
                List<int> ListPair = new List<int>();
                foreach (GridFloorMonster ActiveMonster in ActiveFloor.ListMonster)
                {
                    ListPair.Add(ActiveMonster.Number);
                    ListPair.Add(ActiveMonster.TalkNumber);
                }

                AddLines(Text, MonsterTag, ListPair, MonstersPerLine * 2);
                Text.Append(FloorMonsterEndTag + LineEnd);
            }

            return Text.ToString();
        }

        /// <summary>
        /// The two START lines tell the game how much room its tables take: how many groups and items, then how many floors and groups of floors.
        /// </summary>
        private string GetTreasureText()
        {
            StringBuilder Text = new StringBuilder();
            int ItemCount = 0;
            foreach (DarkCloud2TreasureGroup ActiveGroup in _ListTreasureGroup)
            {
                ItemCount += ActiveGroup.ListItem.Count;
            }

            AddStatement(Text, GroupStartTag, new List<int> { _ListTreasureGroup.Count, ItemCount });
            foreach (DarkCloud2TreasureGroup ActiveGroup in _ListTreasureGroup)
            {
                AddStatement(Text, GroupTag, new List<int> { ActiveGroup.Number, ActiveGroup.ListItem.Count });
                List<int> ListItemValue = new List<int>();
                foreach (DarkCloud2TreasureItem ActiveItem in ActiveGroup.ListItem)
                {
                    ListItemValue.Add(ActiveItem.ItemNumber);
                    ListItemValue.Add(ActiveItem.Rank);
                    ListItemValue.Add(ActiveItem.Count);
                }

                AddLines(Text, ItemTag, ListItemValue, ItemsPerLine * ItemArgumentCount);
            }

            int FloorCount = 0;
            int FloorGroupCount = 0;
            foreach (GridFloorDefinition ActiveFloor in _ListFloor)
            {
                if (ActiveFloor.ListTreasureGroupNumber.Count > 0)
                {
                    ++FloorCount;
                    FloorGroupCount += ActiveFloor.ListTreasureGroupNumber.Count;
                }
            }

            AddStatement(Text, FloorStartTag, new List<int> { FloorCount, FloorGroupCount });
            foreach (GridFloorDefinition ActiveFloor in _ListFloor)
            {
                if (ActiveFloor.ListTreasureGroupNumber.Count > 0)
                {
                    List<int> ListFloorValue = new List<int> { ActiveFloor.Number, ActiveFloor.ListTreasureGroupNumber.Count };
                    ListFloorValue.AddRange(ActiveFloor.ListTreasureGroupNumber);
                    AddStatement(Text, FloorTag, ListFloorValue);
                }
            }

            return Text.ToString();
        }

        private static int GetFlag(bool IsSet)
        {
            if (IsSet)
            {
                return 1;
            }

            return 0;
        }

        private static void AddLines(StringBuilder Text, string Tag, List<int> ListValue, int ValuesPerLine)
        {
            for (int V = 0; V < ListValue.Count; V += ValuesPerLine)
            {
                AddStatement(Text, Tag, ListValue.GetRange(V, System.Math.Min(ValuesPerLine, ListValue.Count - V)));
            }
        }

        private static void AddStatement(StringBuilder Text, string Tag, List<int> ListValue)
        {
            Text.Append(Tag + " " + string.Join(",", ListValue) + LineEnd);
        }

        #region Properties

        [Category("Floors"),
        Description("The floors of the dungeon: their titles, medals, monsters and the groups of items of their treasure boxes. Those the story makes a room of"
            + " have no monsters.")]
        public List<GridFloorDefinition> ListFloor
        {
            get
            {
                return _ListFloor;
            }
        }

        [Category("Treasure boxes"),
        Description("The groups of items the treasure boxes draw from. Each floor names its own groups.")]
        public List<DarkCloud2TreasureGroup> ListTreasureGroup
        {
            get
            {
                return _ListTreasureGroup;
            }
        }

        #endregion
    }
}
