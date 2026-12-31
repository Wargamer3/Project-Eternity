using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public enum GroundKind { None = 0, Grid = 1, Heightmap = 2, Mesh = 3, Cubes = 4, }

    internal sealed class CameraBookmark
    {
        internal readonly string Name;
        internal readonly Vector3 Focus;
        internal readonly float Yaw;
        internal readonly float Pitch;
        internal readonly float Distance;
        internal readonly int Floor;
        internal readonly bool CutFloors;

        internal CameraBookmark(string Name, Vector3 Focus, float Yaw, float Pitch, float Distance, int Floor, bool CutFloors)
        {
            this.Name = Name;
            this.Focus = Focus;
            this.Yaw = Yaw;
            this.Pitch = Pitch;
            this.Distance = Distance;
            this.Floor = Floor;
            this.CutFloors = CutFloors;
        }

        internal static CameraBookmark Read(BinaryReader Reader)
        {
            string Name = Reader.ReadString();
            Vector3 Focus = new Vector3(Reader.ReadSingle(), Reader.ReadSingle(), Reader.ReadSingle());
            return new CameraBookmark(Name, Focus, Reader.ReadSingle(), Reader.ReadSingle(), Reader.ReadSingle(), Reader.ReadInt32(), Reader.ReadBoolean());
        }

        internal void Write(BinaryWriter Writer)
        {
            Writer.Write(Name);
            Writer.Write(Focus.X);
            Writer.Write(Focus.Y);
            Writer.Write(Focus.Z);
            Writer.Write(Yaw);
            Writer.Write(Pitch);
            Writer.Write(Distance);
            Writer.Write(Floor);
            Writer.Write(CutFloors);
        }
    }

    public class WorldSlot
    {
        public const float DefaultChunkSize = 256f;
        public const float DefaultSpacing = 16f;
        public const float DefaultGroundRadius = 800f;
        public const float DefaultLandmarkReach = 2400f;
        public const float TileMeters = 8f;
        // Format 18 stores the hour, day and weather each saved playtest runs in. Format 19 adds the world logic, format 20 the sea and sky looks,
        // format 21 the world's weather forecast, format 22 the sea's own colors in place of its look, format 23 the damage type a dropped weapon is set to,
        // format 24 the shape it has, format 25 the variables of the logic, format 26 how long a dropped weapon still can't be released to fight on its own,
        // format 27 the dungeons drawn by hand, format 28 the rules the world plays with, format 29 the zones where the grass has its own look,
        // format 30 the ground those zones are made of, format 31 the pictures and the colors of the grounds, the waters and the roads, the snow and the sea of the
        // zones, and the paint of the ground.
        public const int Format = 32;
        internal readonly List<CatalogPlacement> CatalogPlacements;
        internal readonly List<SavedNpcPlaytest> Playtests = new List<SavedNpcPlaytest>();
        internal readonly List<CameraBookmark> ListBookmarks;
        // The asset browser's favorites, and the assets placed last, most recent first.
        internal readonly List<string> ListFavoriteAssets;
        internal readonly List<string> ListRecentAssets;
        internal readonly DungeonEntrances Entrances;
        internal readonly WorldWeather Weather;
        public readonly WorldMeadows Meadows;
        public readonly WorldGrounds Grounds;
        public readonly WorldWater Waters;
        public readonly WorldRoads Roads;
        public readonly WorldLogic Logic;

        private readonly Dictionary<long, List<DroppedWeapon>> DicDroppedWeaponsByChunk;
        internal readonly HashSet<MapInfo> SetEditedChunk;
        internal bool LotsNeedSave;
        internal bool RoadsNeedSave;
        // A Catalog link changed without a piece edit, such as an override or a variant switch. The links are saved in world.bin.
        internal bool CatalogLinksNeedSave;
        // The logic areas or graph, saved in world.bin, or the reputation groups, saved with the towns, changed in the editor.
        public bool LogicNeedsSave;
        // The sea or sky look changed in the editor. They are saved in world.bin.
        internal bool LooksNeedSave;
        // The weather revision written last, so a zone, forecast or global weather edit shows as unsaved.
        internal int SavedWeatherRevision;
        // Set when reading the world found a save that stopped partway and put the files of the save before it back.
        internal bool RestoredInterruptedSave;

        internal string Title = string.Empty;
        internal string CharacterKey = string.Empty;
        // The rules file the world plays with, without its folder and extension. Empty for the printed rules.
        public string RulesPath = string.Empty;
        // The open sea's and the daytime sky's colors. Worlds saved before format 20 keep the sea and sky they were drawn with. Worlds
        // saved before format 22 start the sea from the look they saved.
        internal readonly SeaColors Sea;
        internal SkyLooks SkyLook = SkyLooks.Temperate;

        internal string StorageName
        {
            get
            {
                return Path.GetFileName(Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(Folder)));
            }
        }

        internal string DisplayName
        {
            get
            {
                if (string.IsNullOrEmpty(Title))
                {
                    return StorageName;
                }
                return Title;
            }
        }

        public int Index;
        public string Folder;
        // The world a saved game was started from. The folder of the saved game only holds the files that differ from it. Empty for a world that
        // holds all its files.
        public readonly string OriginalFolder;
        public float ChunkSize = DefaultChunkSize;
        public float Spacing = DefaultSpacing;
        public float GroundRadius = DefaultGroundRadius;
        public float LandmarkReach = DefaultLandmarkReach;
        public float TimeStart = 12f;
        public float HoursInDay = 24f;
        public float TimeMultiplier = 1f;
        public EnvironmentManager.TimeLoopTypes TimeLoop = EnvironmentManager.TimeLoopTypes.FirstDay;
        public EnvironmentManager.TimePeriods TimePeriod = EnvironmentManager.TimePeriods.RealTime;
        public int Seed;
        public float ElevationScale = 1f;
        public int ChunkMinX;
        public int ChunkMinZ;
        public int ChunkMaxX = -1;
        public int ChunkMaxZ = -1;
        // The clock of the world while it is open. Null for a world no game plays.
        public WorldClock Clock;

        public WorldSlot()
            : this(string.Empty)
        {
        }

        private WorldSlot(string OriginalFolder)
        {
            this.OriginalFolder = OriginalFolder;
            DicDroppedWeaponsByChunk = new Dictionary<long, List<DroppedWeapon>>();
            ListBookmarks = new List<CameraBookmark>();
            ListFavoriteAssets = new List<string>();
            ListRecentAssets = new List<string>();
            CatalogPlacements = new List<CatalogPlacement>();
            Weather = new WorldWeather();
            Meadows = new WorldMeadows();
            Grounds = new WorldGrounds();
            Waters = new WorldWater();
            Roads = new WorldRoads();
            Logic = new WorldLogic();
            Entrances = new DungeonEntrances();
            SetEditedChunk = new HashSet<MapInfo>();
            Sea = new SeaColors(SeaLooks.Northern);
        }

        public string ChunkFolder
        {
            get
            {
                return Path.Combine(Folder, "Chunks");
            }
        }

        public string StructureFolder
        {
            get
            {
                return Path.Combine(Folder, "Structures");
            }
        }

        // Traced light bakes. Deleting it loses nothing but the time to trace them again.
        public string LightingFolder
        {
            get
            {
                return Path.Combine(Folder, "Lighting");
            }
        }

        // The files a save in progress replaces, as they were before it. WorldSaveJournal keeps and restores them.
        public string LastGoodFolder
        {
            get
            {
                return Path.Combine(Folder, "Last Good");
            }
        }

        public string StructureIndexPath
        {
            get
            {
                return Path.Combine(StructureFolder, "index.bin");
            }
        }

        public string LotsPath
        {
            get
            {
                return Path.Combine(Folder, "lots.bin");
            }
        }

        public string MinimapPath
        {
            get
            {
                return Path.Combine(Folder, "minimap.png");
            }
        }

        public string HorizonPath
        {
            get
            {
                return Path.Combine(Folder, "horizon.bin");
            }
        }

        public string CitiesPath
        {
            get
            {
                return Path.Combine(Folder, "cities.bin");
            }
        }

        public string RoadsPath
        {
            get
            {
                return Path.Combine(Folder, "roads.bin");
            }
        }

        public string CanopyPath
        {
            get
            {
                return Path.Combine(Folder, "canopy.bin");
            }
        }

        // Where to read one of the files of this world: its own, or the one of the world it was started from.
        public string GetReadPath(string PathName)
        {
            if (OriginalFolder.Length == 0 || File.Exists(PathName))
            {
                return PathName;
            }

            return Path.Combine(OriginalFolder, Path.GetRelativePath(Folder, PathName));
        }

        internal bool HasChunkFiles()
        {
            return Directory.Exists(ChunkFolder) || Directory.Exists(GetOriginalPath(ChunkFolder));
        }

        // The files of every chunk, its own first. A chunk that differs from the world it was started from is listed twice.
        internal List<string> GetChunkFiles()
        {
            List<string> ListChunkPath = new List<string>();
            if (Directory.Exists(ChunkFolder))
            {
                ListChunkPath.AddRange(Directory.GetFiles(ChunkFolder, "*.bin"));
            }

            if (OriginalFolder.Length > 0)
            {
                ListChunkPath.AddRange(Directory.GetFiles(GetOriginalPath(ChunkFolder), "*.bin"));
            }

            return ListChunkPath;
        }

        private string GetOriginalPath(string PathName)
        {
            if (OriginalFolder.Length == 0)
            {
                return PathName;
            }

            return Path.Combine(OriginalFolder, Path.GetRelativePath(Folder, PathName));
        }

        // Has the distant forest gathered again from the chunks the next time the world opens.
        internal void DropCanopy()
        {
            if (OriginalFolder.Length == 0)
            {
                File.Delete(CanopyPath);
                return;
            }

            // Without a file here, the forest of the world it was started from would be read.
            File.WriteAllBytes(CanopyPath, Array.Empty<byte>());
        }

        // The world a saved game was started from can grow after it. What the saved game drew from it before is gathered again.
        private void DropOutdatedPictures()
        {
            if (IsOlderThanOriginal(CanopyPath))
            {
                DropCanopy();
            }

            if (IsOlderThanOriginal(HorizonPath))
            {
                File.Delete(HorizonPath);
            }
        }

        private bool IsOlderThanOriginal(string PathName)
        {
            string OriginalPath = GetOriginalPath(PathName);
            return OriginalFolder.Length > 0 && File.Exists(PathName) && File.Exists(OriginalPath)
                && File.GetLastWriteTimeUtc(PathName) < File.GetLastWriteTimeUtc(OriginalPath);
        }

        // Takes out of a saved game the files that are the same as those of the world it was started from.
        internal void DropUnchangedFiles(List<string> ListPath)
        {
            if (OriginalFolder.Length == 0)
            {
                return;
            }

            foreach (string PathName in ListPath)
            {
                if (File.Exists(PathName) && IsSameAsOriginal(PathName))
                {
                    File.Delete(PathName);
                }
            }
        }

        private bool IsSameAsOriginal(string PathName)
        {
            string OriginalPath = GetOriginalPath(PathName);
            if (!File.Exists(OriginalPath) || new FileInfo(PathName).Length != new FileInfo(OriginalPath).Length)
            {
                return false;
            }

            return File.ReadAllBytes(PathName).AsSpan().SequenceEqual(File.ReadAllBytes(OriginalPath));
        }

        public string StructurePath(int Id)
        {
            return Path.Combine(StructureFolder, Id.ToString() + ".bin");
        }

        /// <summary>
        /// Chunks the world was generated with. Their files must exist; anything outside is open, empty ground.
        /// </summary>
        public bool Holds(int X, int Z)
        {
            return X >= ChunkMinX && Z >= ChunkMinZ && X <= ChunkMaxX && Z <= ChunkMaxZ;
        }

        // Terrain, structures stored in chunks, lots or roads edited since the last save, which WorldStream.SaveWorld writes and clears.
        internal bool HasUnsavedEdits()
        {
            return SetEditedChunk.Count > 0 || LotsNeedSave || RoadsNeedSave || CatalogLinksNeedSave || LogicNeedsSave || LooksNeedSave || Weather.ZoneRevision != SavedWeatherRevision;
        }

        public string ChunkPath(int X, int Z)
        {
            return Path.Combine(ChunkFolder, X.ToString() + "_" + Z.ToString() + ".bin");
        }

        public static string WorldsRoot()
        {
            if (ScenePlaySession.InPreview)
            {
                return Path.Combine(ScenePlaySession.ChildRoot, "Worlds");
            }
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Content", "Life Sim", "Worlds");
        }

        public static string ModelsRoot()
        {
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Content", "Life Sim", "Assets", "Models");
        }

        public static WorldSlot OpenOrCreate()
        {
            string SelectedWorld = Environment.GetEnvironmentVariable("LIFE_SIM_WORLD");
            if (!string.IsNullOrWhiteSpace(SelectedWorld))
            {
                return ReadFolder(Path.Combine(WorldsRoot(), Path.GetFileName(SelectedWorld), "Overworld"));
            }

            int Latest = LatestIndex();
            if (Latest > 0)
            {
                return Read(Latest);
            }

            WorldSlot Created = CreateGenerated();
            Created.ChunkMaxX = 0;
            Created.ChunkMaxZ = 0;
            Directory.CreateDirectory(Created.ChunkFolder);
            Created.Write();
            ChunkFile.WriteFlat(Created, 0, 0, 8f);
            StructureFile.Save(Created, new StructureWorld(), null);
            LotFile.Save(Created, new LotWorld());
            return Created;
        }

        public static int LatestIndex()
        {
            string Root = WorldsRoot();
            if (!Directory.Exists(Root))
            {
                return 0;
            }

            int Latest = 0;
            string[] ArrayFolders = Directory.GetDirectories(Root);
            for (int F = 0; F < ArrayFolders.Length; F++)
            {
                string Name = Path.GetFileName(ArrayFolders[F]);
                if (Name == null || !Name.StartsWith("Save "))
                {
                    continue;
                }

                int Index;
                if (!int.TryParse(Name.Substring(5), out Index))
                {
                    continue;
                }

                string World = Path.Combine(ArrayFolders[F], "Overworld", "world.bin");
                if (Index > Latest && File.Exists(World))
                {
                    Latest = Index;
                }
            }

            return Latest;
        }

        public static int NextIndex()
        {
            return Math.Max(1, LatestIndex() + 1);
        }

        // Reserve a fresh save directory before generating. Only a completed world publishes world.bin.
        internal static WorldSlot CreateGenerated()
        {
            string Root = WorldsRoot();
            string Reservation = Path.Combine(Root, Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Reservation);
            int Index = NextIndex();
            try
            {
                while (true)
                {
                    string Destination = Path.Combine(Root, "Save " + Index);
                    try
                    {
                        Directory.Move(Reservation, Destination);
                        return CreateEmpty(Index);
                    }
                    catch (IOException) when (Directory.Exists(Reservation) && Directory.Exists(Destination))
                    {
                        Index++;
                    }
                }
            }
            finally
            {
                if (Directory.Exists(Reservation))
                {
                    Directory.Delete(Reservation);
                }
            }
        }

        public static WorldSlot CreateEmpty(int Index)
        {
            WorldSlot Slot = new WorldSlot();
            Slot.Index = Index;
            Slot.CharacterKey = "world:" + Guid.NewGuid().ToString("N");
            Slot.Folder = Path.Combine(WorldsRoot(), "Save " + Index.ToString(), "Overworld");
            Directory.CreateDirectory(Slot.ChunkFolder);
            return Slot;
        }

        public static WorldSlot Read(int Index)
        {
            WorldSlot Slot = ReadFolder(Path.Combine(WorldsRoot(), "Save " + Index.ToString(), "Overworld"));
            Slot.Index = Index;
            return Slot;
        }

        public static WorldSlot ReadFolder(string Folder)
        {
            return ReadFolder(Folder, false);
        }

        internal static WorldSlot ReadFolder(string Folder, bool HeaderOnly)
        {
            return ReadFolder(Folder, string.Empty, HeaderOnly);
        }

        // Opens a saved game that only holds the files that differ from those of the world it was started from.
        public static WorldSlot ReadSavedGame(string Folder, string OriginalFolder)
        {
            return ReadFolder(Folder, OriginalFolder, false);
        }

        private static WorldSlot ReadFolder(string Folder, string OriginalFolder, bool HeaderOnly)
        {
            WorldSlot Slot = new WorldSlot(OriginalFolder);
            Slot.Folder = Folder;
            if (!HeaderOnly)
            {
                Slot.RestoredInterruptedSave = WorldSaveJournal.RestoreInterruptedSave(Slot);
                Slot.DropOutdatedPictures();
            }
            string WorldName = Slot.StorageName;
            if (WorldName.StartsWith("Save ", StringComparison.OrdinalIgnoreCase))
            {
                int.TryParse(WorldName.Substring(5), out Slot.Index);
            }
            string PathName = Slot.GetReadPath(Path.Combine(Slot.Folder, "world.bin"));
            using (FileStream Stream = new FileStream(PathName, FileMode.Open, FileAccess.Read))
            {
                using (BinaryReader BR = new BinaryReader(Stream))
                {
                    byte[] ArrayMagic = BR.ReadBytes(4);
                    if (ArrayMagic.Length < 4 || ArrayMagic[0] != (byte)'L' || ArrayMagic[1] != (byte)'S' || ArrayMagic[2] != (byte)'W' || ArrayMagic[3] != (byte)'1')
                    {
                        throw new InvalidDataException(PathName + " is not a world file.");
                    }
        
        
                    int Version = BR.ReadInt32();
                    if (Version != Format)
                    {
                        throw new InvalidDataException(PathName + " is world format " + Version + "; this build reads format " + Format + ".");
                    }
        
        
                    Slot.ChunkSize = BR.ReadSingle();
                    Slot.Spacing = BR.ReadSingle();
                    Slot.GroundRadius = BR.ReadSingle();
                    Slot.LandmarkReach = BR.ReadSingle();
                    Slot.TimeStart = BR.ReadSingle();
                    Slot.HoursInDay = BR.ReadSingle();
                    Slot.TimeMultiplier = BR.ReadSingle();
                    Slot.TimeLoop = (EnvironmentManager.TimeLoopTypes)BR.ReadByte();
                    Slot.TimePeriod = (EnvironmentManager.TimePeriods)BR.ReadByte();
                    Slot.Seed = BR.ReadInt32();
                    Slot.ChunkMinX = BR.ReadInt32();
                    Slot.ChunkMinZ = BR.ReadInt32();
                    Slot.ChunkMaxX = BR.ReadInt32();
                    Slot.ChunkMaxZ = BR.ReadInt32();
                    Slot.ElevationScale = BR.ReadSingle();
        
                    if (!float.IsFinite(Slot.ElevationScale) || Slot.ElevationScale < 1f)
                    {
                        throw new InvalidDataException(PathName + " has an invalid terrain elevation scale.");
                    }
                    Slot.Title = BR.ReadString();
                    Slot.CharacterKey = BR.ReadString();
                    Slot.RulesPath = BR.ReadString();
                    if (HeaderOnly)
                    {
                        return Slot;
                    }
                    Slot.ReadDroppedWeapons(BR);
                    Slot.Weather.Read(BR);
                    Slot.Entrances.Read(BR);
                    int BookmarkCount = BR.ReadInt32();
                    for (int B = 0; B < BookmarkCount; B++)
                    {
                        Slot.ListBookmarks.Add(CameraBookmark.Read(BR));
                    }
                    int PlaytestCount = BR.ReadInt32();
                    for (int I = 0; I < PlaytestCount; I++)
                    {
                        Slot.Playtests.Add(SavedNpcPlaytest.Read(BR));
                    }
                    int PlacementCount = BR.ReadInt32();
                    if (PlacementCount < 0 || PlacementCount > (BR.BaseStream.Length - BR.BaseStream.Position) / 41)
                    {
                        throw new InvalidDataException("Invalid Catalog placement count.");
                    }
                    for (int P = 0; P < PlacementCount; P++)
                    {
                        Slot.CatalogPlacements.Add(CatalogPlacement.Read(BR));
                    }
                    ReadNames(BR, Slot.ListFavoriteAssets);
                    ReadNames(BR, Slot.ListRecentAssets);
                    Slot.Logic.Read(BR);
                    Slot.Logic.ReadVariables(BR);
                    Slot.Sea.Read(BR);
                    Slot.SkyLook = (SkyLooks)BR.ReadByte();
                    Slot.Grounds.Read(BR);
                    Slot.Waters.Read(BR);
                    Slot.Roads.Read(BR);
                    Slot.Meadows.Read(BR, Slot.ChunkSize);
                }
            }
        
        
            if (Slot.ChunkSize < 1f)
            {
                Slot.ChunkSize = DefaultChunkSize;
            }
        
        
            if (Slot.Spacing < 1f)
            {
                Slot.Spacing = DefaultSpacing;
            }
        
        
            return Slot;
        }

        static void ReadNames(BinaryReader BR, List<string> ListNames)
        {
            int Count = BR.ReadInt32();
            for (int N = 0; N < Count; N++)
            {
                ListNames.Add(BR.ReadString());
            }
        }

        static void WriteNames(BinaryWriter BW, List<string> ListNames)
        {
            BW.Write(ListNames.Count);
            foreach (string SavedName in ListNames)
            {
                BW.Write(SavedName);
            }
        }

        public void Write()
        {
            WriteTo(Folder);
        }

        internal void WriteTo(string Folder)
        {
            Directory.CreateDirectory(Folder);
            string PathName = Path.Combine(Folder, "world.bin");
            string TemporaryPath = PathName + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (FileStream Stream = new FileStream(TemporaryPath, FileMode.CreateNew, FileAccess.Write))
                using (BinaryWriter BW = new BinaryWriter(Stream))
                {
                    BW.Write((byte)'L');
                    BW.Write((byte)'S');
                    BW.Write((byte)'W');
                    BW.Write((byte)'1');
                    BW.Write(Format);
                    BW.Write(ChunkSize);
                    BW.Write(Spacing);
                    BW.Write(GroundRadius);
                    BW.Write(LandmarkReach);
                    BW.Write(TimeStart);
                    BW.Write(HoursInDay);
                    BW.Write(TimeMultiplier);
                    BW.Write((byte)TimeLoop);
                    BW.Write((byte)TimePeriod);
                    BW.Write(Seed);
                    BW.Write(ChunkMinX);
                    BW.Write(ChunkMinZ);
                    BW.Write(ChunkMaxX);
                    BW.Write(ChunkMaxZ);
                    BW.Write(ElevationScale);
                    BW.Write(Title);
                    BW.Write(CharacterKey);
                    BW.Write(RulesPath);
                    WriteDroppedWeapons(BW);
                    Weather.Save(BW);
                    Entrances.Write(BW);
                    BW.Write(ListBookmarks.Count);
                    foreach (CameraBookmark SavedView in ListBookmarks)
                    {
                        SavedView.Write(BW);
                    }
                    BW.Write(Playtests.Count);
                    foreach (SavedNpcPlaytest Test in Playtests)
                    {
                        Test.Write(BW);
                    }
                    BW.Write(CatalogPlacements.Count);
                    foreach (CatalogPlacement Placement in CatalogPlacements)
                    {
                        Placement.Write(BW);
                    }
                    WriteNames(BW, ListFavoriteAssets);
                    WriteNames(BW, ListRecentAssets);
                    Logic.Write(BW);
                    Logic.WriteVariables(BW);
                    Sea.Write(BW);
                    BW.Write((byte)SkyLook);
                    Grounds.Write(BW);
                    Waters.Write(BW);
                    Roads.Write(BW);
                    Meadows.Write(BW);
                    BW.Flush();
                    Stream.Flush(true);
                }
                File.Move(TemporaryPath, PathName, true);
            }
            finally
            {
                if (File.Exists(TemporaryPath))
                {
                    try
                    {
                        File.Delete(TemporaryPath);
                    }
                    catch (IOException)
                    {
                    }
                    catch (UnauthorizedAccessException)
                    {
                    }
                }
            }
        }

        internal void LoadDroppedWeapons(MapInfo Chunk)
        {
            if (DicDroppedWeaponsByChunk.TryGetValue(WorldStream.Key(Chunk.ChunkX, Chunk.ChunkZ), out List<DroppedWeapon> ListSavedWeapon))
            {
                foreach (DroppedWeapon SavedWeapon in ListSavedWeapon)
                {
                    Chunk.ListDroppedWeapon.Add(new DroppedWeapon(SavedWeapon.Weapon, SavedWeapon.Position, null));
                }
            }
        }

        internal void UpdateDroppedWeapons(MapInfo Chunk)
        {
            long ChunkKey = WorldStream.Key(Chunk.ChunkX, Chunk.ChunkZ);
            if (Chunk.ListDroppedWeapon.Count == 0)
            {
                DicDroppedWeaponsByChunk.Remove(ChunkKey);
            }
            else
            {
                DicDroppedWeaponsByChunk[ChunkKey] = new List<DroppedWeapon>(Chunk.ListDroppedWeapon);
            }
        }

        // The clock of a world starts from 0 as it opens: a wait ends as many hours later.
        private void ReadDroppedWeapons(BinaryReader BR)
        {
            int ChunkCount = BR.ReadInt32();
            for (int C = 0; C < ChunkCount; C++)
            {
                long ChunkKey = BR.ReadInt64();
                int WeaponCount = BR.ReadInt32();
                List<DroppedWeapon> ListSavedWeapon = new List<DroppedWeapon>();
                for (int W = 0; W < WeaponCount; W++)
                {
                    Vector3 Position = new Vector3(BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle());
                    Weapon SavedWeapon = CharacterSave.ReadWeapon(BR, null);
                    SavedWeapon.FreedWaitEndHour = BR.ReadDouble();

                    ListSavedWeapon.Add(new DroppedWeapon(SavedWeapon, Position, null));
                }
                DicDroppedWeaponsByChunk.Add(ChunkKey, ListSavedWeapon);
            }
        }

        private void WriteDroppedWeapons(BinaryWriter BW)
        {
            double WorldHour = 0d;
            if (Clock != null)
            {
                WorldHour = Clock.HoursPassed;
            }

            BW.Write(DicDroppedWeaponsByChunk.Count);
            foreach (KeyValuePair<long, List<DroppedWeapon>> SavedChunk in DicDroppedWeaponsByChunk)
            {
                BW.Write(SavedChunk.Key);
                BW.Write(SavedChunk.Value.Count);
                foreach (DroppedWeapon SavedWeapon in SavedChunk.Value)
                {
                    BW.Write(SavedWeapon.Position.X);
                    BW.Write(SavedWeapon.Position.Y);
                    BW.Write(SavedWeapon.Position.Z);
                    CharacterSave.WriteWeapon(BW, SavedWeapon.Weapon);
                    BW.Write(SavedWeapon.Weapon.GetFreedWaitHours(WorldHour));
                }
            }
        }

        public void ApplyClock(LifeSimMap Map)
        {
            if (Map == null || Map.MapEnvironment == null)
            {
                return;
            }

            Map.MapEnvironment.TimeStart = TimeStart;
            Map.MapEnvironment.HoursInDay = HoursInDay;
            Map.MapEnvironment.TimeMultiplier = TimeMultiplier;
            Map.MapEnvironment.TimeLoopType = TimeLoop;
            Map.MapEnvironment.TimePeriodType = TimePeriod;
        }
    }

    public class ForestRecipe
    {
        // A missing model suppresses a generated tree at the same local coordinates.
        internal readonly Dictionary<Vector2, ScatterSpot> TreeEdits = new Dictionary<Vector2, ScatterSpot>();
        internal bool CanopyChanged;
        public string SetName = string.Empty;
        public int Seed;
        public float Density;
        public float MaxSlope = 0.7f;
        public float MinHeight = -1000f;
        public float MaxHeight = 1000f;

        public bool HasTrees
        {
            get
            {
                return !string.IsNullOrEmpty(SetName) && Density > 0f;
            }
        }
    }

    public class MeshBand
    {
        public float MinY = float.MinValue;
        public float MaxY = float.MaxValue;
        public string Model = string.Empty;
        public float Scale = 16f;
    }

    public class RoomHeader
    {
        public Microsoft.Xna.Framework.Vector3 Min;
        public Microsoft.Xna.Framework.Vector3 Max;
        public long PropOffset;
        public int PropLength;
        public bool PropsOpen;
        public List<FurnitureItem> Props;

        public RoomHeader()
        {
            Props = new List<FurnitureItem>();
        }

    }

    public class LandmarkHeader
    {
        public string Name = string.Empty;
        public string Mesh = string.Empty;
        public Microsoft.Xna.Framework.Vector3 Min;
        public Microsoft.Xna.Framework.Vector3 Max;
        public List<RoomHeader> Rooms;
        public bool MeshOpen;

        public LandmarkHeader()
        {
            Rooms = new List<RoomHeader>();
        }

    }

    public struct ScatterSpot
    {
        public Microsoft.Xna.Framework.Vector3 Position;
        public string Model;
        public float Meters;
        public float Height;
    }
}
