using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// One file per lot-owned structure plus an index of saved structures.
    /// Wild structures are persisted with their storage chunk.
    /// </summary>
    public static class StructureFile
    {
        public const int Format = 3;
        // The index stores each lot building's name, room roles and covered ground after its bounds.
        const int IndexFormat = 6;

        /// <summary>
        /// Writes changed lot-owned structures and structures intersecting Touched.
        /// Files of lot structures that no longer exist are deleted.
        /// </summary>
        public static void Save(WorldSlot Slot, StructureWorld World, MapInfo Touched, bool Snapshot = false)
        {
            Directory.CreateDirectory(Slot.StructureFolder);
            World.Settle();
            List<Structure> ListIndexed = new List<Structure>();
            foreach (Structure ActiveStructure in World.Structures)
            {
                if (ActiveStructure.Lot == null)
                {
                    continue;
                }

                if (!ActiveStructure.PiecesLoaded)
                {
                    ListIndexed.Add(ActiveStructure);
                    continue;
                }

                List<FurnitureItem> ListFurniture = LiveFurniture(ActiveStructure);
                if (ActiveStructure.Buildings.Count == 0 && ListFurniture.Count == 0)
                {
                    if (World.Saved.Contains(ActiveStructure.Id))
                    {
                        throw new InvalidOperationException("Saved structure " + ActiveStructure.Id + " has no pieces and must be removed through StructureWorld.");
                    }

                    if (ActiveStructure.Lot.Structure == ActiveStructure)
                    {
                        ActiveStructure.Lot.Structure = null;
                        ActiveStructure.Lot.StructureId = 0;
                    }
                    continue;
                }

                ListIndexed.Add(ActiveStructure);
                if (ActiveStructure.SavedRevision == ActiveStructure.Revision && !Touches(ActiveStructure, Touched) && World.Saved.Contains(ActiveStructure.Id))
                {
                    continue;
                }

                Write(Slot, ActiveStructure, ListFurniture);
                if (!Snapshot)
                {
                    ActiveStructure.SavedRevision = ActiveStructure.Revision;
                    World.Saved.Add(ActiveStructure.Id);
                }
            }

            List<int> ListDeletedStructureId = new List<int>(World.Deleted);
            foreach (int DeletedStructureId in ListDeletedStructureId)
            {
                File.Delete(Slot.StructurePath(DeletedStructureId));
                if (!Snapshot)
                {
                    World.Deleted.Remove(DeletedStructureId);
                }
            }

            WriteIndex(Slot, World, ListIndexed);
        }

        /// <summary>
        /// Loads each structure under its saved lot and indexes its world-space origin.
        /// </summary>
        public static void Load(WorldSlot Slot, StructureWorld World, LotWorld Lots)
        {
            string IndexPath = Slot.GetReadPath(Slot.StructureIndexPath);
            using (FileStream Stream = new FileStream(IndexPath, FileMode.Open, FileAccess.Read))
            {
                using (BinaryReader BR = new BinaryReader(Stream))
                {
                    ReadHeader(BR, IndexPath, (byte)'I');
                    int NextId = BR.ReadInt32();
                    int Count = BR.ReadInt32();
                    const int RecordSize = 56;
                    if (NextId < 1 || Count < 0 || Count > (Stream.Length - Stream.Position) / RecordSize)
                    {
                        throw new InvalidDataException(IndexPath + " has invalid next id " + NextId + " or structure count " + Count + ".");
                    }
        
        
                    HashSet<int> Seen = new HashSet<int>();
                    int HighestId = 0;
                    for (int I = 0; I < Count; I++)
                    {
                        int Id = BR.ReadInt32();
                        int LotId = BR.ReadInt32();
                        double OriginX = BR.ReadDouble();
                        double OriginY = BR.ReadDouble();
                        double MinX = BR.ReadDouble();
                        double MinY = BR.ReadDouble();
                        double MaxX = BR.ReadDouble();
                        double MaxY = BR.ReadDouble();
                        if (Id <= 0 || !Seen.Add(Id))
                        {
                            throw new InvalidDataException(IndexPath + " has invalid or duplicate structure id " + Id + ".");
                        }
        
        
                        if (double.IsNaN(MinX) || double.IsInfinity(MinX) || double.IsNaN(MinY) || double.IsInfinity(MinY) || double.IsNaN(MaxX) || double.IsInfinity(MaxX) || double.IsNaN(MaxY)
                            || double.IsInfinity(MaxY) || MinX > MaxX || MinY > MaxY)
                        {
                            throw new InvalidDataException(IndexPath + " has invalid bounds for structure " + Id + ".");
                        }
        
        
                        HighestId = Math.Max(HighestId, Id);
                        if (!Finite(OriginX) || !Finite(OriginY))
                        {
                            throw new InvalidDataException(IndexPath + " has invalid origin for structure " + Id + ".");
                        }
        
        
                        BuildingZone Lot = Lots.Find(LotId);
                        if (Lot == null || Lot.StructureId != Id)
                        {
                            throw new InvalidDataException(IndexPath + " structure " + Id + " does not match lot " + LotId + ".");
                        }
        
        
                        string PathName = Slot.GetReadPath(Slot.StructurePath(Id));
                        if (!File.Exists(PathName))
                        {
                            throw new FileNotFoundException("Structure index references missing structure " + Id + ".", PathName);
                        }
        
        
                        Structure House = World.RestoreProxy(Id, Lot, OriginX, OriginY, new BoundingBox(new Vector3((float)MinX, (float)MinY, 0f), new Vector3((float)MaxX, (float)MaxY, 0f)));
                        House.Name = BR.ReadString();
                        ReadRoomRoles(BR, House);
                        ReadCoveredGround(BR, House);
                    }
        
        
                    if (Stream.Position != Stream.Length || NextId <= HighestId)
                    {
                        throw new InvalidDataException(IndexPath + " has trailing data or next id " + NextId + " does not follow structure id " + HighestId + ".");
                    }
        
        
                    if (NextId > World.NextId)
                    {
                        World.NextId = NextId;
                    }
                }
            }
        }

        /// <summary>
        /// Tallest saved piece, without attaching it to the live structure.
        /// </summary>
        public static List<BuildingItem> ReadProxyBuildings(WorldSlot Slot, int Id)
        {
            ReadProxyPieces(Slot, Id, out List<BuildingItem> ListBuilding, out _);
            return ListBuilding;
        }

        // The saved pieces of a structure that stays unloaded.
        internal static void ReadProxyPieces(WorldSlot Slot, int Id, out List<BuildingItem> ListBuilding, out List<FurnitureItem> ListFurniture)
        {
            string PathName = Slot.GetReadPath(Slot.StructurePath(Id));
            using (FileStream Stream = new FileStream(PathName, FileMode.Open, FileAccess.Read))
            {
                using (BinaryReader BR = new BinaryReader(Stream))
                {
                    ReadHeader(BR, PathName, (byte)'S');
                    if (BR.ReadInt32() != Id)
                    {
                        throw new InvalidDataException("Structure proxy id does not match " + PathName);
                    }
        
                    BR.ReadInt32();
                    BR.ReadDouble();
                    BR.ReadDouble();
                    ListBuilding = ChunkFile.ReadBuildings(BR);
                    ListFurniture = ChunkFile.ReadFurniture(BR);
                }
            }
        }

        public static float PeekRise(WorldSlot Slot, int Id)
        {
            if (Slot == null || Id <= 0)
            {
                return 0f;
            }
        
        
            string PathName = Slot.GetReadPath(Slot.StructurePath(Id));
            if (!File.Exists(PathName))
            {
                return 0f;
            }
        
        
            try
            {
                using (FileStream Stream = new FileStream(PathName, FileMode.Open, FileAccess.Read))
                {
                    using (BinaryReader BR = new BinaryReader(Stream))
                    {
                        ReadHeader(BR, PathName, (byte)'S');
                        BR.ReadInt32();
                        BR.ReadInt32();
                        BR.ReadDouble();
                        BR.ReadDouble();
                        List<BuildingItem> ListBuildings = ChunkFile.ReadBuildings(BR);
                        float Rise = 0f;
                        for (int B = 0; B < ListBuildings.Count; B++)
                        {
                            if (ListBuildings[B] == null)
                            {
                                continue;
                            }
        
        
                            Rise = Math.Max(Rise, TownMass.Rise(ListBuildings[B]));
                        }
        
        
                        return Rise;
                    }
                }
            }
            catch (Exception)
            {
                return 0f;
            }
        }

        internal static void BeginPieceRead(WorldSlot Slot, Structure Target)
        {
            if (Target.PieceRead == null)
            {
                string PathName = Slot.GetReadPath(Slot.StructurePath(Target.Id));
                Target.PieceRead = System.Threading.Tasks.Task.Run(() => File.ReadAllBytes(PathName));
            }
        }

        public static void LoadPieces(WorldSlot Slot, StructureWorld World, Structure Target)
        {
            if (Target == null || Target.World != World || Target.PiecesLoaded)
            {
                return;
            }
        
        
            string PathName = Slot.GetReadPath(Slot.StructurePath(Target.Id));
            Stream PieceSource;
            if (Target.PieceRead == null)
            {
                PieceSource = File.OpenRead(PathName);
            }
            else
            {
                System.Threading.Tasks.Task<byte[]> PendingRead = Target.PieceRead;
                Target.PieceRead = null;
                PieceSource = new MemoryStream(PendingRead.GetAwaiter().GetResult(), false);
            }

            using (Stream Stream = PieceSource)
            {
                using (BinaryReader BR = new BinaryReader(Stream))
                {
                    ReadHeader(BR, PathName, (byte)'S');
        
                    int SavedId = BR.ReadInt32();
                    if (SavedId != Target.Id)
                    {
                        throw new InvalidDataException(PathName + " holds structure " + SavedId + " instead of " + Target.Id + ".");
                    }
        
        
                    int LotId = BR.ReadInt32();
                    double OriginX = BR.ReadDouble();
                    double OriginY = BR.ReadDouble();
                    List<BuildingItem> ListBuildings = ChunkFile.ReadBuildings(BR);
                    List<FurnitureItem> ListFurniture = ChunkFile.ReadFurniture(BR);
                    if (Stream.Position != Stream.Length)
                    {
                        throw new InvalidDataException(PathName + " has " + (Stream.Length - Stream.Position) + " bytes left after its pieces.");
                    }
        
        
                    if (Target.Lot == null || Target.Lot.Id != LotId)
                    {
                        throw new InvalidDataException(PathName + " belongs to lot " + LotId + " instead of the indexed lot.");
                    }
        
        
                    if (Target.OriginX != OriginX || Target.OriginY != OriginY)
                    {
                        throw new InvalidDataException(PathName + " has an origin that does not match the structure index.");
                    }
        
        
                    World.RestorePieces(Target, ListBuildings, ListFurniture);
                }
            }
        }

        static void Write(WorldSlot Slot, Structure Target, List<FurnitureItem> Furniture)
        {
            using (FileStream Stream = new FileStream(Slot.StructurePath(Target.Id), FileMode.Create, FileAccess.Write))
            {
                using (BinaryWriter BW = new BinaryWriter(Stream))
                {
                    int LotId = -1;
                    if (Target.Lot != null)
                    {
                        LotId = Target.Lot.Id;
                    }
                    WritePieces(BW, Target.Id, LotId, Target.OriginX, Target.OriginY, Target.Buildings, Furniture);
                }
            }
        }

        static void WritePieces(BinaryWriter Writer, int Id, int LotId, double OriginX, double OriginY, IList<BuildingItem> Buildings, IList<FurnitureItem> Furniture)
        {
            WriteHeader(Writer, (byte)'S');
            Writer.Write(Id);
            Writer.Write(LotId);
            Writer.Write(OriginX);
            Writer.Write(OriginY);
            ChunkFile.WriteBuildings(Writer, Buildings);
            ChunkFile.WriteFurniture(Writer, Furniture);
        }

        internal static void WriteGroup(string PathName, BuildResult Group)
        {
            using (FileStream Stream = new FileStream(PathName, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                WriteGroup(Stream, Group);
            }
        }

        // Writes the group into a stream the caller owns, such as a package entry.
        internal static void WriteGroup(Stream Output, BuildResult Group)
        {
            using (BinaryWriter Writer = new BinaryWriter(Output, System.Text.Encoding.UTF8, true))
            {
                WritePieces(Writer, 1, -1, 0d, 0d, Group.AddBuilding, Group.AddFurniture);
            }
        }

        internal static BuildResult ReadGroup(string PathName, bool KeepCatalogIds = false)
        {
            using (FileStream Stream = File.OpenRead(PathName))
            {
                return ReadGroup(Stream, PathName, KeepCatalogIds);
            }
        }

        // Reads a group from a seekable stream the caller owns, such as a package entry copied to memory. SourceName names it in errors.
        internal static BuildResult ReadGroup(Stream Stream, string SourceName, bool KeepCatalogIds)
        {
            using (BinaryReader Reader = new BinaryReader(Stream, System.Text.Encoding.UTF8, true))
            {
                ReadHeader(Reader, SourceName, (byte)'S');
                Reader.ReadInt32(); // Source structure and lot IDs do not belong to the placed copy.
                Reader.ReadInt32();
                Reader.ReadDouble(); // Saved group coordinates are relative to their placement pivot.
                Reader.ReadDouble();
                BuildResult Group = new BuildResult();
                Group.AddBuilding.AddRange(ChunkFile.ReadBuildings(Reader));
                Group.AddFurniture.AddRange(ChunkFile.ReadFurniture(Reader));
                if (Stream.Position != Stream.Length || Group.AddBuilding.Count + Group.AddFurniture.Count == 0)
                {
                    return null;
                }
                if (!KeepCatalogIds)
                {
                    foreach (BuildingItem Building in Group.AddBuilding)
                    {
                        Building.CatalogMemberId = Guid.Empty;
                    }
                }
                foreach (FurnitureItem Furnishing in Group.AddFurniture)
                {
                    if (!KeepCatalogIds)
                    {
                        Furnishing.CatalogMemberId = Guid.Empty;
                    }
                    Furnishing.PlaytestId = Guid.Empty;
                    if (Furnishing.Interaction == "Dungeon Gate")
                    {
                        Furnishing.EntranceId = Guid.NewGuid();
                    }
                }
                Group.Valid = true;
                return Group;
            }
        }

        static void WriteIndex(WorldSlot Slot, StructureWorld World, List<Structure> Indexed)
        {
            using (FileStream Stream = new FileStream(Slot.StructureIndexPath, FileMode.Create, FileAccess.Write))
            {
                using (BinaryWriter BW = new BinaryWriter(Stream))
                {
                    WriteHeader(BW, (byte)'I');
                    BW.Write(World.NextId);
                    BW.Write(Indexed.Count);
                    foreach (Structure IndexedStructure in Indexed)
                    {
                        BoundingBox Box = IndexedStructure.Bounds;
                        BW.Write(IndexedStructure.Id);
                        BW.Write(IndexedStructure.Lot.Id);
                        BW.Write(IndexedStructure.OriginX);
                        BW.Write(IndexedStructure.OriginY);
                        BW.Write((double)Box.Min.X);
                        BW.Write((double)Box.Min.Y);
                        BW.Write((double)Box.Max.X);
                        BW.Write((double)Box.Max.Y);
                        BW.Write(IndexedStructure.Name);
                        WriteRoomRoles(BW, IndexedStructure);
                        WriteCoveredGround(BW, IndexedStructure);
                    }
                }
            }
        }

        static void WriteRoomRoles(BinaryWriter BW, Structure House)
        {
            BW.Write(House.ListRoomRoles.Count);
            foreach (RoomRoleMark ActiveMark in House.ListRoomRoles)
            {
                BW.Write(ActiveMark.Point.X);
                BW.Write(ActiveMark.Point.Y);
                BW.Write(ActiveMark.Point.Z);
                BW.Write(RoomRoleMark.ListRoleOrder.IndexOf(ActiveMark.Role));
            }
        }

        static void ReadRoomRoles(BinaryReader BR, Structure House)
        {
            int Count = BR.ReadInt32();
            House.ListRoomRoles.Clear();
            for (int M = 0; M < Count; M++)
            {
                Vector3 Point = new Vector3(BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle());
                House.ListRoomRoles.Add(new RoomRoleMark(Point, RoomRoleMark.ListRoleOrder[BR.ReadInt32()]));
            }
        }

        static void WriteCoveredGround(BinaryWriter BW, Structure House)
        {
            List<CoveredGround> ListCoveredGround = House.GetCoveredGround();
            BW.Write(ListCoveredGround.Count);
            foreach (CoveredGround PieceGround in ListCoveredGround)
            {
                PieceGround.Write(BW);
            }
        }

        static void ReadCoveredGround(BinaryReader BR, Structure House)
        {
            int Count = BR.ReadInt32();
            List<CoveredGround> ListCoveredGround = new List<CoveredGround>();
            for (int P = 0; P < Count; P++)
            {
                ListCoveredGround.Add(new CoveredGround(BR));
            }

            House.RestoreCoveredGround(ListCoveredGround);
        }

        static List<FurnitureItem> LiveFurniture(Structure Owner)
        {
            List<FurnitureItem> ListLive = new List<FurnitureItem>(Owner.Furniture.Count);
            foreach (FurnitureItem ActiveFurniture in Owner.Furniture)
            {
                if (!ActiveFurniture.RoomProp)
                {
                    ListLive.Add(ActiveFurniture);
                }
            }

            return ListLive;
        }

        static bool Touches(Structure Target, MapInfo Touched)
        {
            if (Touched == null)
            {
                return false;
            }

            float MinX;
            float MinY;
            float MaxX;
            float MaxY;
            if (!StructureWorld.RectOf(Touched, 0f, out MinX, out MinY, out MaxX, out MaxY))
            {
                return false;
            }

            BoundingBox Bounds = Target.Bounds;
            return Bounds.Min.X <= MaxX && Bounds.Max.X >= MinX && Bounds.Min.Y <= MaxY && Bounds.Max.Y >= MinY;
        }

        static bool Finite(double Value)
        {
            return !double.IsNaN(Value) && !double.IsInfinity(Value);
        }

        static void WriteHeader(BinaryWriter BW, byte Kind)
        {
            BW.Write((byte)'L');
            BW.Write((byte)'S');
            BW.Write(Kind);
            BW.Write((byte)'1');
            if (Kind == (byte)'I')
            {
                BW.Write(IndexFormat);
            }
            else
            {
                BW.Write(Format);
            }
        }

        static void ReadHeader(BinaryReader BR, string PathName, byte Kind)
        {
            byte[] ArrayMagic = BR.ReadBytes(4);
            if (ArrayMagic.Length < 4 || ArrayMagic[0] != (byte)'L' || ArrayMagic[1] != (byte)'S' || ArrayMagic[2] != Kind || ArrayMagic[3] != (byte)'1')
            {
                string FileKind = "file.";
                if (Kind == (byte)'I')
                {
                    FileKind = "index.";
                }
                throw new InvalidDataException(PathName + " is not a structure " + FileKind);
            }

            int Version = BR.ReadInt32();
            int Expected = Format;
            if (Kind == (byte)'I')
            {
                Expected = IndexFormat;
            }
            if (Version != Expected)
            {
                throw new InvalidDataException(PathName + " is structure format " + Version + ", this build reads " + Expected + ".");
            }
        }
    }
}
