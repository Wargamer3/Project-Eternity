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

        /// <summary>
        /// Writes changed lot-owned structures and structures intersecting Touched.
        /// Files of lot structures that no longer exist are deleted.
        /// </summary>
        public static void Save(WorldSlot Slot, StructureWorld World, MapInfo Touched)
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
                ActiveStructure.SavedRevision = ActiveStructure.Revision;
                World.Saved.Add(ActiveStructure.Id);
            }

            List<int> ListDeleted = new List<int>(World.Deleted);
            foreach (int ActiveId in ListDeleted)
            {
                File.Delete(Slot.StructurePath(ActiveId));
                World.Deleted.Remove(ActiveId);
            }

            WriteIndex(Slot, World, ListIndexed);
        }

        /// <summary>
        /// Loads each structure under its saved lot and indexes its world-space origin.
        /// </summary>
        public static void Load(WorldSlot Slot, StructureWorld World, LotWorld Lots)
        {
            string IndexPath = Slot.StructureIndexPath;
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
        
        
                        string PathName = Slot.StructurePath(Id);
                        if (!File.Exists(PathName))
                        {
                            throw new FileNotFoundException("Structure index references missing structure " + Id + ".", PathName);
                        }
        
        
                        World.RestoreProxy(Id, Lot, OriginX, OriginY, new BoundingBox(new Vector3((float)MinX, (float)MinY, 0f), new Vector3((float)MaxX, (float)MaxY, 0f)));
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
            string PathName = Slot.StructurePath(Id);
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
                    return ChunkFile.ReadBuildings(BR);
                }
            }
        }

        public static float PeekRise(WorldSlot Slot, int Id)
        {
            if (Slot == null || Id <= 0)
            {
                return 0f;
            }
        
        
            string PathName = Slot.StructurePath(Id);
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

        public static void LoadPieces(WorldSlot Slot, StructureWorld World, Structure Target)
        {
            if (Target == null || Target.World != World || Target.PiecesLoaded)
            {
                return;
            }
        
        
            string PathName = Slot.StructurePath(Target.Id);
            using (FileStream Stream = new FileStream(PathName, FileMode.Open, FileAccess.Read))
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
                    WriteHeader(BW, (byte)'S');
                    BW.Write(Target.Id);
                    int Selectedvalue;

                    if (Target.Lot == null)
                    {
                        Selectedvalue = -1;
                    }
                    else
                    {
                        Selectedvalue = Target.Lot.Id;
                    }

                    BW.Write(Selectedvalue);
                    BW.Write(Target.OriginX);
                    BW.Write(Target.OriginY);
                    ChunkFile.WriteBuildings(BW, Target.Buildings);
                    ChunkFile.WriteFurniture(BW, Furniture);
                }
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
                    foreach (Structure ActiveStructure in Indexed)
                    {
                        BoundingBox Box = ActiveStructure.Bounds;
                        BW.Write(ActiveStructure.Id);
                        BW.Write(ActiveStructure.Lot.Id);
                        BW.Write(ActiveStructure.OriginX);
                        BW.Write(ActiveStructure.OriginY);
                        BW.Write((double)Box.Min.X);
                        BW.Write((double)Box.Min.Y);
                        BW.Write((double)Box.Max.X);
                        BW.Write((double)Box.Max.Y);
                    }
                }
            }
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
            BW.Write(Format);
        }

        static int ReadHeader(BinaryReader BR, string PathName, byte Kind)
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
            if (Version != Format)
            {
                throw new InvalidDataException(PathName + " is structure format " + Version + ", this build reads " + Format + ".");
            }

            return Version;
        }
    }
}
