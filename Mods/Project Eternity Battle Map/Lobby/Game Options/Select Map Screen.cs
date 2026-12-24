using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.BattleMapScreen
{
    public class GameOptionsSelectMapScreen : GameScreen
    {
        private class MapCache
        {
            public readonly string GameMode;
            public static ContentManager Content;

            public Dictionary<string, MapInfo> DicMapInfoByPath;

            public MapCache(string GameMode)
            {
                this.GameMode = GameMode;

                DicMapInfoByPath = new Dictionary<string, MapInfo>();
            }

            public void PopulateMaps(string ContentRootDirectory, string ActiveModName)
            {
                DicMapInfoByPath.Clear();
                ContentRootDirectory = ContentPaths.GetReadPath(ContentRootDirectory);

                string RootDirectory = ContentRootDirectory + "/Maps/";

                IEnumerable<string> ListMapFolder;
                if (!string.IsNullOrEmpty(ActiveModName))
                {
                    RootDirectory = ContentRootDirectory + "/" + ActiveModName + "/Maps/";
                }

                ListMapFolder = Directory.EnumerateDirectories(RootDirectory, "Multiplayer", SearchOption.AllDirectories);

                foreach (string ActiveMultiplayerFolder in ListMapFolder)
                {
                    foreach (string ActiveCampaignFolder in Directory.EnumerateDirectories(ActiveMultiplayerFolder, GameMode, SearchOption.AllDirectories))
                    {
                        List<string> ListMapFile = new List<string>();
                        foreach (string ActiveFile in Directory.EnumerateFiles(ActiveCampaignFolder, "*.pem", SearchOption.AllDirectories))
                        {
                            ListMapFile.Add(ActiveFile.Substring(0, ActiveFile.Length - 4));
                        }
                        ListMapFile.Sort(StringComparer.OrdinalIgnoreCase);

                        foreach (string ActiveFile in ListMapFile)
                        {
                            string MapFolder = ActiveMultiplayerFolder.Substring(ContentRootDirectory.Length + 1);
                            MapFolder = MapFolder.Substring(0, MapFolder.Length - "Maps/Multiplayer/".Length);
                            string FilePath = ActiveFile.Substring(RootDirectory.Length + "Multiplayer/".Length).Replace('\\', '/');
                            string FileName = ActiveFile.Substring(ActiveCampaignFolder.Length + 1);

                            MapInfo NewMapInfo = MapInfo.MapInfoTemplate.Clone(Path.GetFileName(FileName), MapFolder, FilePath);
                            NewMapInfo.FolderName = Path.GetDirectoryName(FileName);

                            DicMapInfoByPath.Add(FilePath, NewMapInfo);
                        }
                    }
                }
            }
        }

        private class MapFolderCache
        {
            private Dictionary<string, MapCache> DicMapCacheByFolder;
            private MapCache CampaignMapsForArcade;//Kept apart from the Campaign maps because each map holds the settings of its game mode

            public MapFolderCache()
            {
                DicMapCacheByFolder = new Dictionary<string, MapCache>();
            }

            public Dictionary<string, MapInfo> GetCampaignMaps(string ContentRootDirectory, string ActiveModName, string GameMode, List<MissionInfo> ListUnlockedMission)
            {
                MapCache FoundMapCache;

                if (!DicMapCacheByFolder.TryGetValue(GameMode, out FoundMapCache))
                {
                    FoundMapCache = new MapCache(GameMode);
                    FoundMapCache.PopulateMaps(ContentRootDirectory, ActiveModName);
                    DicMapCacheByFolder.Add(GameMode, FoundMapCache);
                }

                List<string> ListLockedMission = new List<string>();

                foreach (string ActiveMission in FoundMapCache.DicMapInfoByPath.Keys)
                {
                    bool MissionFound = false;
                    foreach (MissionInfo UnlockedMission in ListUnlockedMission)
                    {
                        if (ActiveMission == UnlockedMission.MapPath)
                        {
                            MissionFound = true;
                        }
                    }
                    if (!MissionFound)
                    {
                        ListLockedMission.Add(ActiveMission);
                    }
                }

                foreach (string LockedMission in ListLockedMission)
                {
                    FoundMapCache.DicMapInfoByPath.Remove(LockedMission);
                }

                return FoundMapCache.DicMapInfoByPath;
            }

            /// <summary>
            /// Arcade missions the player unlocked and Campaign missions the player already completed.
            /// </summary>
            public Dictionary<string, MapInfo> GetArcadeMaps(string ContentRootDirectory, string ActiveModName, string ArcadeGameMode, string CampaignGameMode, OnlinePlayerBase LocalPlayer)
            {
                Dictionary<string, MapInfo> DicArcadeMapInfoByPath = new Dictionary<string, MapInfo>();

                if (CampaignMapsForArcade == null)
                {
                    CampaignMapsForArcade = new MapCache(CampaignGameMode);
                    CampaignMapsForArcade.PopulateMaps(ContentRootDirectory, ActiveModName);
                }

                foreach (KeyValuePair<string, MapInfo> CampaignMap in CampaignMapsForArcade.DicMapInfoByPath)
                {
                    if (LocalPlayer.Records.DicCampaignLevelInformation.ContainsKey("Multiplayer/" + CampaignMap.Key))
                    {
                        DicArcadeMapInfoByPath.Add(CampaignMap.Key, CampaignMap.Value);
                    }
                }

                foreach (KeyValuePair<string, MapInfo> ArcadeMap in GetCampaignMaps(ContentRootDirectory, ActiveModName, ArcadeGameMode, LocalPlayer.GetUnlockedMissions()))
                {
                    DicArcadeMapInfoByPath.Add(ArcadeMap.Key, ArcadeMap.Value);
                }

                return DicArcadeMapInfoByPath;
            }

            public Dictionary<string, MapInfo> GetMaps(string ContentRootDirectory, string ActiveModName, string GameMode)
            {
                MapCache FoundMapCache;

                if (!DicMapCacheByFolder.TryGetValue(GameMode, out FoundMapCache))
                {
                    FoundMapCache = new MapCache(GameMode);
                    FoundMapCache.PopulateMaps(ContentRootDirectory, ActiveModName);
                    DicMapCacheByFolder.Add(GameMode, FoundMapCache);
                }

                return FoundMapCache.DicMapInfoByPath;
            }
        }

        public class MapInfo
        {
            public static MapInfo MapInfoTemplate;

            public bool IsLoaded;
            public readonly string MapName;
            public readonly string MapModName;
            public readonly string MapPath;
            public string FolderName;//Folder of the map inside its game mode, empty when the map is directly in it
            public uint OrderNumber;
            public Point MapSize;
            public List<Color> ListMapTeam;
            public byte MinNumberOfPlayer;
            public byte MaxNumberOfPlayer;
            public byte MaxSquadPerPlayer;
            public string MapDescription;
            public Texture2D MapImage;
            public GameModeInfo GameInfo;
            public List<string> ListMandatoryMutator;

            public MapInfo()
            {
                MapName = string.Empty;
                MapModName = string.Empty;
                MapPath = string.Empty;
                FolderName = string.Empty;
                MapImage = null;
                MapSize = Point.Zero;
                ListMapTeam = new List<Color>();
                MinNumberOfPlayer = 0;
                MaxNumberOfPlayer = 0;
                MaxSquadPerPlayer = 0;
                MapDescription = string.Empty;
                ListMandatoryMutator = new List<string>();
                GameInfo = null;
                IsLoaded = false;
            }

            protected MapInfo(string MapName, string MapModName, string MapPath)
            {
                this.MapName = MapName;
                this.MapModName = MapModName;
                this.MapPath = MapPath;
                FolderName = string.Empty;
                this.MapImage = null;
                MapSize = Point.Zero;
                ListMapTeam = new List<Color>();
                MinNumberOfPlayer = 0;
                MaxNumberOfPlayer = 0;
                MaxSquadPerPlayer = 0;
                MapDescription = string.Empty;
                ListMandatoryMutator = new List<string>();
                GameInfo = null;
                IsLoaded = false;
            }

            public virtual void ReadInfo(BinaryReader BR, string GameMode)
            {

                OrderNumber = BR.ReadUInt32();

                MapSize.X = BR.ReadInt32();
                MapSize.Y = BR.ReadInt32();

                MinNumberOfPlayer = BR.ReadByte();
                MaxNumberOfPlayer = BR.ReadByte();
                MaxSquadPerPlayer = BR.ReadByte();

                MapDescription = BR.ReadString();
                string sndBattleThemePath = BR.ReadString();

                ListMandatoryMutator.Clear();
                int ListMandatoryMutatorCount = BR.ReadByte();
                for (int M = 0; M < ListMandatoryMutatorCount; M++)
                {
                    ListMandatoryMutator.Add(BR.ReadString());
                }

                int NumberOfTeams = BR.ReadByte();
                ListMapTeam = new List<Color>(NumberOfTeams);
                //Deathmatch colors
                for (int D = 0; D < NumberOfTeams; D++)
                {
                    ListMapTeam.Add(Color.FromNonPremultiplied(BR.ReadByte(), BR.ReadByte(), BR.ReadByte(), 255));
                }

                Dictionary<string, GameModeInfo> DicAvailableGameType = BattleMap.DicBattmeMapType[MapModName].GetAvailableGameModes();

                int ListGameTypeCount = BR.ReadByte();
                for (int G = 0; G < ListGameTypeCount; G++)
                {
                    string GameTypeCategoryName = BR.ReadString();
                    string GameTypeName = BR.ReadString();
                    GameModeInfo LoadedGameInfo = DicAvailableGameType[GameTypeName].Copy();
                    LoadedGameInfo.Load(BR);
                    if (GameMode == GameTypeCategoryName)
                    {
                        GameInfo = LoadedGameInfo;
                        break;
                    }
                }

                if (GameInfo == null && DicAvailableGameType.ContainsKey(GameMode))
                {
                    GameInfo = DicAvailableGameType[GameMode];
                }
            }

            public virtual MapInfo Clone(string MapName, string MapModName, string MapPath)
            {
                return new MapInfo(MapName, MapModName, MapPath);
            }
        }

        private SpriteFont fntText;
        private SpriteFont fntOxanimumRegular;
        private SpriteFont fntOxanimumBold;

        private Texture2D sprHighlight;

        private Texture2D sprFrameTop;
        private Texture2D sprFrameDescription;
        private Texture2D sprScrollbarBackground;
        private Texture2D sprScrollbar;

        private Scrollbar MapScrollbar;

        private const int ListBottomY = 2060;
        private const int ScrollbarX = 1741;
        private const int MapsPerWheelNotch = 3;
        private const string CampaignGameMode = "Campaign";
        private const string ArcadeGameMode = "Arcade";
        private const string RootFolder = "";

        private readonly RoomInformations Room;
        private readonly GameOptionsScreen OptionsScreen;
        private readonly GamePreparationScreen Owner;

        private MapFolderCache DicCacheByFolderName;

        private Dictionary<string, MapInfo> DicMapInfoByPath;
        private readonly List<string> ListFolderName;//Folders that can be opened from the active one, listed above its maps
        private readonly List<MapInfo> ListMapInfo;
        private MapInfo ActiveMapInfo;
        private string ActiveFolderName;
        private int CursorRowIndex;
        private bool IsPointerUsed;//False while the list is browsed with the direction keys, so the pointer left over a row doesn't take the choice
        private int FirstVisibleRowIndex;
        private int VisibleRowCount;
        private Rectangle MapListArea;

        int PanelY;
        int PanelWidth;

        int LeftPanelX;
        int FirstLineOffsetY;
        int LineOffsetY;

        public GameOptionsSelectMapScreen(RoomInformations Room, GameOptionsScreen OptionsScreen, GamePreparationScreen Owner)
        {
            this.Room = Room;
            this.OptionsScreen = OptionsScreen;
            this.Owner = Owner;

            DicCacheByFolderName = new MapFolderCache();

            DicMapInfoByPath = new Dictionary<string, MapInfo>();
            ListFolderName = new List<string>();
            ListMapInfo = new List<MapInfo>();
            ActiveFolderName = RootFolder;
            IsPointerUsed = true;
        }

        public override void Load()
        {
            fntText = Content.Load<SpriteFont>("Fonts/Arial10");
            fntOxanimumRegular = Content.Load<SpriteFont>("Fonts/Oxanium Regular");
            fntOxanimumBold = Content.Load<SpriteFont>("Fonts/Oxanium Bold");

            sprHighlight = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Room/Select Highlight");

            sprFrameTop = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Room/Frame Top Large");
            sprFrameDescription = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Extra Frame");
            sprScrollbarBackground = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Room/Scrollbar Background");
            sprScrollbar = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Room/Scrollbar Bar");

            float Ratio = Constants.Height / 2160f;
            PanelY = (int)(510 * Ratio);
            PanelWidth = (int)(sprFrameTop.Width * Ratio);

            LeftPanelX = (int)(390 * Ratio);

            FirstLineOffsetY = (int)(30 * Ratio);
            LineOffsetY = (int)(76 * Ratio);

            if (MapCache.Content == null)
            {
                MapCache.Content = new ContentManager(serviceProvider);
                MapCache.Content.RootDirectory = "Content";
            }

            float ListHeight = (ListBottomY - sprFrameTop.Height * 2) * Ratio - PanelY - FirstLineOffsetY;
            VisibleRowCount = (int)(ListHeight / LineOffsetY);
            MapListArea = new Rectangle(LeftPanelX, PanelY + FirstLineOffsetY, (int)(ScrollbarX * Ratio) - LeftPanelX, VisibleRowCount * LineOffsetY);
            MapScrollbar = new Scrollbar(sprScrollbarBackground, sprScrollbar, new Vector2(ScrollbarX * Ratio, MapListArea.Y), Ratio, MapListArea.Height, 0, OnMapScrollbarChange);
        }

        private void OnMapScrollbarChange(float ScrollbarValue)
        {
            FirstVisibleRowIndex = (int)Math.Round(ScrollbarValue);
        }

        public override void Update(GameTime gameTime)
        {
            MapScrollbar.Update(gameTime);
            MapScrollbar.UpdateMouseWheel(MapListArea, MapsPerWheelNotch);

            if (MouseHelper.MouseStateCurrent.Position != MouseHelper.MouseStateLast.Position)
            {
                IsPointerUsed = true;
            }
            else if (MouseHelper.InputLeftButtonPressed() && !KeyboardHelper.InputConfirmPressed())
            {
                IsPointerUsed = true;
            }

            int HoveredRowIndex = GetRowIndexUnderMouse();
            if (HoveredRowIndex >= 0 && InputHelper.InputConfirmPressed())
            {
                ConfirmRow(HoveredRowIndex);
            }
            else if (KeyboardHelper.InputConfirmPressed() && IsFolderRow(CursorRowIndex))
            {
                ConfirmRow(CursorRowIndex);
            }
            else if (InputHelper.InputUpPressed())
            {
                MoveCursor(-1);
            }
            else if (InputHelper.InputDownPressed())
            {
                MoveCursor(1);
            }
        }

        private int GetRowCount()
        {
            return ListFolderName.Count + ListMapInfo.Count;
        }

        private bool IsFolderRow(int RowIndex)
        {
            return RowIndex >= 0 && RowIndex < ListFolderName.Count;
        }

        private void ConfirmRow(int RowIndex)
        {
            if (IsFolderRow(RowIndex))
            {
                OpenFolder(ListFolderName[RowIndex]);
            }
            else
            {
                SelectMap(ListMapInfo[RowIndex - ListFolderName.Count]);
            }
        }

        private void OpenFolder(string FolderName)
        {
            string PreviousFolderName = ActiveFolderName;
            ActiveFolderName = FolderName;
            ListFolderName.Clear();
            ListMapInfo.Clear();

            if (ActiveFolderName != RootFolder)
            {
                ListFolderName.Add(RootFolder);
            }

            foreach (MapInfo AvailableMap in DicMapInfoByPath.Values)
            {
                if (AvailableMap.FolderName == ActiveFolderName)
                {
                    ListMapInfo.Add(AvailableMap);
                }
                else if (ActiveFolderName == RootFolder && !ListFolderName.Contains(AvailableMap.FolderName))
                {
                    ListFolderName.Add(AvailableMap.FolderName);
                }
            }

            CursorRowIndex = ListFolderName.IndexOf(PreviousFolderName);
            FirstVisibleRowIndex = 0;
            MapScrollbar.ChangeMaxValue(GetRowCount() - VisibleRowCount);
            MapScrollbar.SetValue(FirstVisibleRowIndex);
        }

        private int GetRowIndexUnderMouse()
        {
            if (!IsPointerUsed || !MapListArea.Contains(MouseHelper.MouseStateCurrent.X, MouseHelper.MouseStateCurrent.Y))
            {
                return -1;
            }

            int RowIndex = FirstVisibleRowIndex + (MouseHelper.MouseStateCurrent.Y - MapListArea.Y) / LineOffsetY;
            if (RowIndex >= GetRowCount())
            {
                return -1;
            }

            return RowIndex;
        }

        private void MoveCursor(int Offset)
        {
            IsPointerUsed = false;

            int RowCount = GetRowCount();
            if (RowCount == 0)
            {
                return;
            }

            int NewRowIndex = CursorRowIndex + Offset;
            if (NewRowIndex < 0)
            {
                NewRowIndex = RowCount - 1;
            }
            else if (NewRowIndex >= RowCount)
            {
                NewRowIndex = 0;
            }

            if (IsFolderRow(NewRowIndex))
            {
                ShowRow(NewRowIndex);
            }
            else
            {
                SelectMap(ListMapInfo[NewRowIndex - ListFolderName.Count]);
            }
        }

        private void ShowRow(int RowIndex)
        {
            CursorRowIndex = RowIndex;
            if (CursorRowIndex < FirstVisibleRowIndex)
            {
                FirstVisibleRowIndex = CursorRowIndex;
                MapScrollbar.SetValue(FirstVisibleRowIndex);
            }
            else if (CursorRowIndex >= FirstVisibleRowIndex + VisibleRowCount)
            {
                FirstVisibleRowIndex = CursorRowIndex - VisibleRowCount + 1;
                MapScrollbar.SetValue(FirstVisibleRowIndex);
            }
        }

        private void SelectMap(MapInfo MapInfoToSelect)
        {
            ActiveMapInfo = MapInfoToSelect;
            if (ActiveMapInfo.FolderName != ActiveFolderName)
            {
                OpenFolder(ActiveMapInfo.FolderName);
            }

            ShowRow(ListFolderName.Count + ListMapInfo.IndexOf(ActiveMapInfo));
            LoadMapInfo(MapInfoToSelect, Room.GameMode);
            Owner.UpdateSelectedMap(ActiveMapInfo);
            OptionsScreen.OnMapUpdate();
        }

        public void SelectMap(string MapInfoToSelect)
        {
            ActiveMapInfo = DicMapInfoByPath[MapInfoToSelect];
            SelectMap(ActiveMapInfo);
        }

        private static void LoadMapInfo(MapInfo MapInfoToSelect, string GameMode)
        {
            if (MapInfoToSelect.IsLoaded)
                return;

            string MapPath = MapInfoToSelect.MapModName + "/Maps/Multiplayer/" + MapInfoToSelect.MapPath;
            Texture2D MapImage = null;

            if (File.Exists(ProjectEternity.Core.ContentPaths.GetReadPath("Content/" + MapPath + ".xnb")))
            {
                MapImage = MapCache.Content.Load<Texture2D>(MapPath);
            }

            MapInfoToSelect.MapImage = MapImage;

            FileStream FS = new FileStream(ProjectEternity.Core.ContentPaths.GetReadPath("Content/" + MapPath + ".pem"), FileMode.Open, FileAccess.Read);
            BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);
            BR.BaseStream.Seek(0, SeekOrigin.Begin);

            MapInfoToSelect.ReadInfo(BR, GameMode);

            FS.Close();
            BR.Close();

            MapInfoToSelect.IsLoaded = true;
        }

        public void UpdateMaps()
        {
            OnlinePlayerBase LocalPlayer = PlayerManager.ListLocalPlayer[0];
            switch (Room.GameMode)
            {
                case CampaignGameMode:
                    DicMapInfoByPath = DicCacheByFolderName.GetCampaignMaps(Content.RootDirectory, Room.MapModName, Room.GameMode, LocalPlayer.GetUnlockedMissions());
                    break;

                case ArcadeGameMode:
                    DicMapInfoByPath = DicCacheByFolderName.GetArcadeMaps(Content.RootDirectory, Room.MapModName, Room.GameMode, CampaignGameMode, LocalPlayer);
                    break;

                default:
                    DicMapInfoByPath = DicCacheByFolderName.GetMaps(Content.RootDirectory, Room.MapModName, Room.GameMode);
                    break;
            }

            ActiveFolderName = RootFolder;
            if (ActiveMapInfo != null && DicMapInfoByPath.ContainsValue(ActiveMapInfo))
            {
                OpenFolder(ActiveMapInfo.FolderName);
                ShowRow(ListFolderName.Count + ListMapInfo.IndexOf(ActiveMapInfo));
            }
            else
            {
                OpenFolder(RootFolder);
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 2160f;
            Color ColorBox = Color.FromNonPremultiplied(204, 204, 204, 255);
            Color ColorText = Color.FromNonPremultiplied(65, 70, 65, 255);

            int RightPanelContentWidth = (int)(sprFrameDescription.Width * Ratio);
            int RightPanelX = (int)(2280 * Ratio);
            int RightPanelContentX = RightPanelX + RightPanelContentWidth / 2;
            float DrawY = PanelY;

            g.Draw(sprFrameDescription, new Vector2(RightPanelX, DrawY + 78 * Ratio), null, Color.White, 0f, Vector2.Zero, Ratio, SpriteEffects.None, 0.9f);

            int LastVisibleRowIndex = Math.Min(GetRowCount(), FirstVisibleRowIndex + VisibleRowCount);
            int BoxHeight = (LastVisibleRowIndex - FirstVisibleRowIndex) * LineOffsetY + FirstLineOffsetY;

            g.Draw(sprFrameTop, new Vector2(364 * Ratio, DrawY), null, Color.White, 0f, Vector2.Zero, Ratio, SpriteEffects.None, 0.9f);
            g.Draw(sprPixel, new Rectangle((int)(364 * Ratio), (int)(DrawY + sprFrameTop.Height * Ratio), (int)(sprFrameTop.Width * Ratio), BoxHeight), null, ColorBox, 0f, Vector2.Zero, SpriteEffects.None, 0.9f);
            g.Draw(sprFrameTop, new Vector2(364 * Ratio, DrawY + sprFrameTop.Height * Ratio + BoxHeight), null, Color.White, 0f, Vector2.Zero, Ratio, SpriteEffects.FlipVertically, 0.9f);

            DrawY += FirstLineOffsetY;

            int HoveredRowIndex = GetRowIndexUnderMouse();
            for (int R = FirstVisibleRowIndex; R < LastVisibleRowIndex; R++)
            {
                if (R == CursorRowIndex || (R == HoveredRowIndex && OptionsScreen.IsOnTop))
                {
                    g.Draw(sprHighlight, new Vector2(400 * Ratio, DrawY), null, Color.White, 0f, Vector2.Zero, Ratio, SpriteEffects.None, 0.8f);
                }

                if (!IsFolderRow(R))
                {
                    g.DrawString(fntOxanimumRegular, ListMapInfo[R - ListFolderName.Count].MapName, new Vector2(LeftPanelX + 5, DrawY), ColorText);
                }
                else if (ListFolderName[R] == RootFolder)
                {
                    g.DrawString(fntOxanimumRegular, "< Back", new Vector2(LeftPanelX + 5, DrawY), ColorText);
                }
                else
                {
                    g.DrawString(fntOxanimumRegular, "> " + ListFolderName[R], new Vector2(LeftPanelX + 5, DrawY), ColorText);
                }

                DrawY += LineOffsetY;
            }

            MapScrollbar.Draw(g);

            if (ActiveMapInfo != null && ActiveMapInfo.MapName != null)
            {
                string MapPlayers;
                if (ActiveMapInfo.MinNumberOfPlayer != ActiveMapInfo.MaxNumberOfPlayer)
                {
                    MapPlayers = ActiveMapInfo.MinNumberOfPlayer + "-" + ActiveMapInfo.MaxNumberOfPlayer + " Players";
                }
                else
                {
                    MapPlayers = ActiveMapInfo.MinNumberOfPlayer + " Players";
                }

                if (ActiveMapInfo.MapImage != null)
                {
                    g.DrawUnstretched(ActiveMapInfo.MapImage, RightPanelContentX, (int)(700 * Ratio), (int)(600 * Ratio), (int)(340 * Ratio), new Vector2(ActiveMapInfo.MapImage.Width / 2, 0));
                }

                DrawY = (int)(1120 * Ratio);
                g.DrawStringCentered(fntOxanimumRegular, MapPlayers,
                    new Vector2(RightPanelContentX,
                        DrawY), ColorText);

                DrawY += (int)(70 * Ratio);
                g.DrawStringCentered(fntOxanimumRegular, "Size: " + ActiveMapInfo.MapSize.X + " x " + ActiveMapInfo.MapSize.Y,
                    new Vector2(RightPanelContentX,
                        DrawY ), ColorText);

                int DescriptionBoxNameWidth = (int)(RightPanelContentWidth * 0.9f);
                DrawY += (int)(70 * Ratio);
                foreach (string ActiveLine in TextHelper.FitToWidth(fntOxanimumRegular, ActiveMapInfo.MapName, DescriptionBoxNameWidth))
                {
                    g.DrawStringCentered(fntOxanimumRegular, ActiveLine, new Vector2(RightPanelContentX, DrawY), ColorText);
                    DrawY += (int)(70 * Ratio);
                }

                foreach (string ActiveLine in TextHelper.FitToWidth(fntOxanimumRegular, ActiveMapInfo.MapDescription, DescriptionBoxNameWidth))
                {
                    g.DrawStringCentered(fntOxanimumRegular, ActiveLine, new Vector2(RightPanelContentX, DrawY), ColorText);
                    DrawY += (int)(70 * Ratio);
                }
            }
        }

        public override string ToString()
        {
            return "Select Map";
        }
    }
}
