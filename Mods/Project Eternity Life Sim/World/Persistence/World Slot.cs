using System;
using System.Collections.Generic;
using System.IO;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public enum GroundKind { None = 0, Grid = 1, Heightmap = 2, Mesh = 3, Cubes = 4, }

    public class WorldSlot
    {
        public const float DefaultChunkSize = 256f;
        public const float DefaultSpacing = 16f;
        public const float DefaultGroundRadius = 800f;
        public const float DefaultLandmarkReach = 2400f;
        public const float TileMeters = 8f;
        public const int Format = 6;

        public int Index;
        public string Folder;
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

        public string ChunkPath(int X, int Z)
        {
            return Path.Combine(ChunkFolder, X.ToString() + "_" + Z.ToString() + ".bin");
        }

        public static string WorldsRoot()
        {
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

            WorldSlot Created = new WorldSlot();
            Created.Index = 1;
            Created.Folder = Path.Combine(WorldsRoot(), "Save 1", "Overworld");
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

        public static WorldSlot CreateEmpty(int Index)
        {
            WorldSlot Slot = new WorldSlot();
            Slot.Index = Index;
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
            WorldSlot Slot = new WorldSlot();
            Slot.Folder = Folder;
            string PathName = Path.Combine(Slot.Folder, "world.bin");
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
                    if (Version != 5 && Version != Format)
                    {
                        throw new InvalidDataException(PathName + " is world format " + Version + "; this build reads formats 5 and " + Format + ".");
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
                    if (Version >= 6)
                    {
                        Slot.ElevationScale = BR.ReadSingle();
                    }
        
                    if (!float.IsFinite(Slot.ElevationScale) || Slot.ElevationScale < 1f)
                    {
                        throw new InvalidDataException(PathName + " has an invalid terrain elevation scale.");
                    }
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

        public void Write()
        {
            Directory.CreateDirectory(Folder);
            string PathName = Path.Combine(Folder, "world.bin");
            using (FileStream Stream = new FileStream(PathName, FileMode.Create, FileAccess.Write))
            {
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
