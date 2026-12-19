using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class ChunkFile
    {
        const int UnnamedStructureFormat = 4;
        // Excavations held round bores only.
        const int RoundCutFormat = 5;
        public const int Format = 6;
        // A heightmap with a cut list has its own body type in the native chunk header.
        internal const int ExcavatedHeightmap = 5;

        public static void WriteFlat(WorldSlot Slot, int X, int Z, float Height)
        {
            MapInfo Info = new MapInfo(new MapContainer(X + "_" + Z, null), null, null);
            Info.ChunkX = X;
            Info.ChunkZ = Z;
            Info.Kind = GroundKind.Heightmap;
            Info.Heights = HeightField.Create(Slot.ChunkSize, Slot.Spacing, Height);
            Info.Forest = new ForestRecipe();
            Place(Slot, Info);
            Write(Slot, Info, true);
        }

        public static void Place(WorldSlot Slot, MapInfo Info)
        {
            Info.TerrainSlot = Slot;
            if (Info.MapMapContainer == null)
            {
                Info.MapMapContainer = new MapContainer(Info.ChunkX + "_" + Info.ChunkZ, null);
            }

            Info.MapMapContainer.OffsetX = (long)Math.Round(Info.ChunkX * Slot.ChunkSize);
            Info.MapMapContainer.OffsetY = (long)Math.Round(Info.ChunkZ * Slot.ChunkSize);
            Info.MapMapContainer.SpanX = Slot.ChunkSize;
            Info.MapMapContainer.SpanY = Slot.ChunkSize;
            Info.MapMapContainer.AreaName = Info.ChunkX + "_" + Info.ChunkZ;
        }

        /// <summary>
        /// False when the chunk has no file. A file that exists but cannot be read throws.
        /// </summary>
        public static bool Read(WorldSlot Slot, MapInfo Info, bool Body, bool Props)
        {
            return Read(Slot, Info, Body, Props, false);
        }

        internal static MapInfo ReadPropIndex(WorldSlot Slot, Point Cell)
        {
            MapInfo Detached = new MapInfo(null, null, null) { ChunkX = Cell.X, ChunkZ = Cell.Y };
            Place(Slot, Detached);
            new StructureWorld().Attach(Detached);
            if (!Read(Slot, Detached, true, true, true))
            {
                throw new FileNotFoundException("Cannot read furniture in chunk " + Cell, Slot.ChunkPath(Cell.X, Cell.Y));
            }
            return Detached;
        }

        static bool Read(WorldSlot Slot, MapInfo Info, bool Body, bool Props, bool SkipTerrain)
        {
            string PathName = Slot.ChunkPath(Info.ChunkX, Info.ChunkZ);
            if (!File.Exists(PathName))
            {
                return false;
            }
        
        
            using (FileStream Stream = new FileStream(PathName, FileMode.Open, FileAccess.Read))
            {
                using (BinaryReader BR = new BinaryReader(Stream))
                {
                    byte[] ArrayMagic = BR.ReadBytes(4);
                    if (ArrayMagic.Length < 4 || ArrayMagic[0] != (byte)'L' || ArrayMagic[1] != (byte)'S' || ArrayMagic[2] != (byte)'C' || ArrayMagic[3] != (byte)'1')
                    {
                        throw new InvalidDataException(PathName + " is not a chunk file.");
                    }
        
        
                    int Version = BR.ReadInt32();
                    if (Version != Format && Version != RoundCutFormat && Version != UnnamedStructureFormat)
                    {
                        throw new InvalidDataException(PathName + " is chunk format " + Version + ", this build reads " + Format + ".");
                    }
        
        
                    Info.ChunkX = BR.ReadInt32();
                    Info.ChunkZ = BR.ReadInt32();
                    float Size = BR.ReadSingle();
                    int GroundType = BR.ReadInt32();
                    Info.HasStoredExcavation = GroundType == ExcavatedHeightmap;
                    if (Info.HasStoredExcavation)
                    {
                        Info.Kind = GroundKind.Heightmap;
                    }
                    else
                    {
                        Info.Kind = (GroundKind)GroundType;
                    }
                    int BodyLength = BR.ReadInt32();
                    Place(Slot, Info);
                    if (Size > 1f)
                    {
                        Info.MapMapContainer.SpanX = Size;
                    }
                    else
                    {
                        Info.MapMapContainer.SpanX = Slot.ChunkSize;
                    }
                    Info.MapMapContainer.SpanY = Info.MapMapContainer.SpanX;
                    ReadLandmarks(BR, Info, Props);
                    long BodyAt = BR.BaseStream.Position;
                    if (BodyLength < 0 || BodyLength != BR.BaseStream.Length - BodyAt)
                    {
                        throw new InvalidDataException(PathName + " declares a body length of " + BodyLength + " bytes but has " + (BR.BaseStream.Length - BodyAt) + " bytes after its header.");
                    }
        
        
                    Info.GroundBodyOffset = BodyAt;
                    Info.StoredChunkFormat = Version;
                    Info.HeaderReady = true;
                    if (!Body)
                    {
                        return true;
                    }
        
        
                    ReadBody(BR, Info, Slot, Version, SkipTerrain);
                    CheckBodyLength(PathName, BodyAt, BodyLength, BR.BaseStream.Position);
                    Info.BodyReady = true;
                }
            }
        
        
            return true;
        }

        static void CheckBodyLength(string PathName, long BodyAt, long BodyLength, long Position)
        {
            if (Position != BodyAt + BodyLength)
            {
                throw new InvalidDataException(PathName + " body is " + BodyLength + " bytes but " + (Position - BodyAt) + " were read.");
            }
        }

        public static void Write(WorldSlot Slot, MapInfo Info, bool Props, bool Snapshot = false)
        {
            WorldStream.BeforeWrite(Slot, Info);
            if (Props && Info.Landmarks != null)
            {
                foreach (LandmarkHeader Landmark in Info.Landmarks)
                {
                    foreach (RoomHeader Room in Landmark.Rooms)
                    {
                        LoadRoomFurniture(Info.TerrainSlot, Info, Room);
                    }
                }
            }
            Directory.CreateDirectory(Slot.ChunkFolder);
            Info.HasStoredExcavation = Info.Heights != null && Info.Heights.Excavation != null && Info.Heights.Excavation.ListCuts.Count > 0;
            MemoryStream Body = new MemoryStream();
            using (BinaryWriter BodyWriter = new BinaryWriter(Body, System.Text.Encoding.UTF8, true))
            {
                WriteBody(BodyWriter, Info);
            }
        
        
            byte[] ArrayBodyBytes = Body.ToArray();
            using (FileStream Stream = new FileStream(Slot.ChunkPath(Info.ChunkX, Info.ChunkZ), FileMode.Create, FileAccess.Write))
            {
                using (BinaryWriter BW = new BinaryWriter(Stream))
                {
                    BW.Write((byte)'L');
                    BW.Write((byte)'S');
                    BW.Write((byte)'C');
                    BW.Write((byte)'1');
                    BW.Write(Format);
                    BW.Write(Info.ChunkX);
                    BW.Write(Info.ChunkZ);
                    BW.Write(Slot.ChunkSize);
                    if (Info.HasStoredExcavation)
                    {
                        BW.Write(ExcavatedHeightmap);
                    }
                    else
                    {
                        BW.Write((int)Info.Kind);
                    }
                    BW.Write(ArrayBodyBytes.Length);
                    WriteLandmarks(BW, Info, Props);
                    if (!Snapshot)
                    {
                        Info.GroundBodyOffset = Stream.Position;
                        Info.StoredChunkFormat = Format;
                    }
                    BW.Write(ArrayBodyBytes);
                }
            }
        
        
            if (!Snapshot)
            {
                Info.HeaderReady = true;
                Info.BodyReady = true;
            }
        }

        static void WriteLandmarks(BinaryWriter BW, MapInfo Info, bool Props)
        {
            List<LandmarkHeader> ListLandmarks;

            if (Info.Landmarks != null)
            {
                ListLandmarks = Info.Landmarks;
            }
            else
            {
                ListLandmarks = new List<LandmarkHeader>();
            }
            BW.Write(ListLandmarks.Count);
            for (int L = 0; L < ListLandmarks.Count; L++)
            {
                LandmarkHeader Landmark = ListLandmarks[L];
                string Name2 = Landmark.Name;

                string NameOrDefault;

                if (Name2 != null)
                {
                    NameOrDefault = Name2;
                }
                else
                {
                    NameOrDefault = string.Empty;
                }

                BW.Write(NameOrDefault);
                string Mesh2 = Landmark.Mesh;

                string MeshOrDefault;

                if (Mesh2 != null)
                {
                    MeshOrDefault = Mesh2;
                }
                else
                {
                    MeshOrDefault = string.Empty;
                }

                BW.Write(MeshOrDefault);
                WriteVector(BW, Landmark.Min);
                WriteVector(BW, Landmark.Max);
                int Rooms;
                if (Landmark.Rooms == null)
                {
                    Rooms = 0;
                }
                else
                {
                    Rooms = Landmark.Rooms.Count;
                }
                BW.Write(Rooms);
                for (int R = 0; R < Rooms; R++)
                {
                    RoomHeader Room = Landmark.Rooms[R];
                    WriteVector(BW, Room.Min);
                    WriteVector(BW, Room.Max);
                    if (!Props || Room.Props == null || Room.Props.Count == 0)
                    {
                        BW.Write(0);
                        continue;
                    }

                    MemoryStream Blob = new MemoryStream();
                    using (BinaryWriter BlobWriter = new BinaryWriter(Blob, System.Text.Encoding.UTF8, true))
                    {
                        WriteFurniture(BlobWriter, Room.Props);
                    }

                    byte[] ArrayBytes = Blob.ToArray();
                    BW.Write(ArrayBytes.Length);
                    BW.Write(ArrayBytes);
                }
            }
        }

        static void ReadLandmarks(BinaryReader BR, MapInfo Info, bool Props)
        {
            int Count = BR.ReadInt32();
            Info.Landmarks = new List<LandmarkHeader>(Count);
            for (int I = 0; I < Count; I++)
            {
                LandmarkHeader Landmark = new LandmarkHeader();
                Landmark.Name = BR.ReadString();
                Landmark.Mesh = BR.ReadString();
                Landmark.Min = ReadVector(BR);
                Landmark.Max = ReadVector(BR);
                int Rooms = BR.ReadInt32();
                for (int R = 0; R < Rooms; R++)
                {
                    RoomHeader Room = new RoomHeader();
                    Room.Min = ReadVector(BR);
                    Room.Max = ReadVector(BR);
                    int Length = BR.ReadInt32();
                    if (Length < 0)
                    {
                        throw new InvalidDataException("Chunk " + Info.ChunkX + "_" + Info.ChunkZ + " has a room prop blob with a negative length.");
                    }
        
        
                    if (Length > BR.BaseStream.Length - BR.BaseStream.Position)
                    {
                        throw new InvalidDataException("Chunk " + Info.ChunkX + "_" + Info.ChunkZ + " has a room prop blob longer than the remaining file.");
                    }
        
        
                    if (Props && Length > 0)
                    {
                        byte[] ArrayBytes = BR.ReadBytes(Length);
                        if (ArrayBytes.Length != Length)
                        {
                            throw new InvalidDataException("Chunk " + Info.ChunkX + "_" + Info.ChunkZ + " has a truncated room prop blob.");
                        }
        
        
                        using (MemoryStream Blob = new MemoryStream(ArrayBytes))
                        {
                            using (BinaryReader BlobReader = new BinaryReader(Blob))
                            {
                                Room.Props = ReadFurniture(BlobReader);
                            }
                        }
        
        
                        MarkRoomProps(Room.Props);
                        Room.PropsOpen = true;
                    }
                    else if (Length > 0)
                    {
                        Room.PropOffset = BR.BaseStream.Position;
                        Room.PropLength = Length;
                        BR.BaseStream.Position += Length;
                    }
        
        
                    Landmark.Rooms.Add(Room);
                }
        
        
                Info.Landmarks.Add(Landmark);
            }
        }

        public static void ReadRoomProps(WorldSlot Slot, MapInfo Info, RoomHeader Room)
        {
            if (Room == null)
            {
                return;
            }
        
        
            LoadRoomFurniture(Slot, Info, Room);
            Room.PropsOpen = true;
        }

        internal static void LoadRoomFurniture(WorldSlot Slot, MapInfo Info, RoomHeader Room)
        {
            if (Room.PropsOpen || Room.PropLength <= 0 || Room.Props.Count > 0)
            {
                return;
            }
        
        
            string PathName = Slot.ChunkPath(Info.ChunkX, Info.ChunkZ);
            using (FileStream Stream = new FileStream(PathName, FileMode.Open, FileAccess.Read))
            {
                using (BinaryReader BR = new BinaryReader(Stream))
                {
                    if (Room.PropOffset < 0 || Room.PropLength > BR.BaseStream.Length - Room.PropOffset)
                    {
                        throw new InvalidDataException(PathName + " has a room prop blob outside the file.");
                    }
        
        
                    BR.BaseStream.Position = Room.PropOffset;
                    byte[] ArrayBytes = BR.ReadBytes(Room.PropLength);
                    if (ArrayBytes.Length != Room.PropLength)
                    {
                        throw new InvalidDataException(PathName + " has a truncated room prop blob.");
                    }
        
        
                    using (MemoryStream Blob = new MemoryStream(ArrayBytes))
                    {
                        using (BinaryReader BlobReader = new BinaryReader(Blob))
                        {
                            Room.Props = ReadFurniture(BlobReader);
                        }
                    }
                }
            }
        
        
            MarkRoomProps(Room.Props);
        }

        static void MarkRoomProps(List<FurnitureItem> Props)
        {
            foreach (FurnitureItem RoomProp in Props)
            {
                RoomProp.RoomProp = true;
            }
        }

        static void WriteBody(BinaryWriter BW, MapInfo Info)
        {
            if (Info.Kind == GroundKind.Grid)
            {
                string GridPath2 = Info.GridPath;

                string GridPathOrDefault;

                if (GridPath2 != null)
                {
                    GridPathOrDefault = GridPath2;
                }
                else
                {
                    GridPathOrDefault = string.Empty;
                }

                BW.Write(GridPathOrDefault);
                return;
            }

            if (Info.Kind == GroundKind.Mesh)
            {
                WriteMesh(BW, Info);
                WriteLists(BW, Info);
                return;
            }

            if (Info.Kind != GroundKind.Heightmap && Info.Kind != GroundKind.None)
            {
                throw new InvalidDataException("Chunk " + Info.ChunkX + "_" + Info.ChunkZ + " has ground kind " + Info.Kind + ", which has no body format.");
            }

            if (Info.Kind == GroundKind.Heightmap && Info.Heights == null)
            {
                throw new InvalidDataException("Chunk " + Info.ChunkX + "_" + Info.ChunkZ + " is a heightmap but has no height field.");
            }

            HeightField Field = Info.Heights;
            if (Field == null)
            {
                BW.Write(0);
                BW.Write(0);
                BW.Write(0f);
            }
            else
            {
                BW.Write(Field.SamplesX);
                BW.Write(Field.SamplesZ);
                BW.Write(Field.Spacing);
                for (int H = 0; H < Field.Heights.Length; H++)
                {
                    BW.Write(Field.Heights[H]);
                }

                for (int B = 0; B < Field.Blends.Length; B++)
                {
                    BW.Write(Field.Blends[B].X);
                    BW.Write(Field.Blends[B].Y);
                    BW.Write(Field.Blends[B].Z);
                    BW.Write(Field.Blends[B].W);
                }
                if (Info.HasStoredExcavation)
                {
                    Field.Excavation.Write(BW);
                }
            }

            WriteLists(BW, Info);
        }

        static void ReadBody(BinaryReader BR, MapInfo Info, WorldSlot Slot, int Version, bool SkipTerrain)
        {
            if (Info.Kind == GroundKind.Grid)
            {
                Info.GridPath = BR.ReadString();
                return;
            }

            if (Info.Kind == GroundKind.Mesh)
            {
                ReadMesh(BR, Info);
                ReadLists(BR, Info, Version);
                return;
            }

            if (Info.Kind != GroundKind.Heightmap && Info.Kind != GroundKind.None)
            {
                throw new InvalidDataException("Chunk " + Info.ChunkX + "_" + Info.ChunkZ + " has ground kind " + Info.Kind + ", which has no body format.");
            }

            ReadHeight(BR, Info, Slot, Version, SkipTerrain);
            ReadLists(BR, Info, Version);
        }

        static void ReadHeight(BinaryReader BR, MapInfo Info, WorldSlot Slot, int Version, bool SkipTerrain)
        {
            int SamplesX = BR.ReadInt32();
            int SamplesZ = BR.ReadInt32();
            float Spacing = BR.ReadSingle();
            if (Info.Kind == GroundKind.Heightmap && (SamplesX < 2 || SamplesZ < 2))
            {
                throw new InvalidDataException("Chunk " + Info.ChunkX + "_" + Info.ChunkZ + " has an invalid height field size of " + SamplesX + " by " + SamplesZ + ".");
            }

            if (Info.Kind == GroundKind.None && (SamplesX != 0 || SamplesZ != 0))
            {
                throw new InvalidDataException("Chunk " + Info.ChunkX + "_" + Info.ChunkZ + " has height samples but no ground.");
            }

            if (SamplesX >= 2 && SamplesZ >= 2)
            {
                long SampleCount = (long)SamplesX * SamplesZ;
                long BytesRequired = SampleCount * 20L;
                if (SampleCount > int.MaxValue || BytesRequired > BR.BaseStream.Length - BR.BaseStream.Position)
                {
                    throw new InvalidDataException("Chunk " + Info.ChunkX + "_" + Info.ChunkZ + " declares a height field larger than its remaining body.");
                }

                if (SkipTerrain)
                {
                    BR.BaseStream.Position += BytesRequired;
                    if (Info.HasStoredExcavation)
                    {
                        TerrainExcavation.Read(BR, Version >= Format);
                    }
                    return;
                }
                HeightField Field = new HeightField();
                Field.SamplesX = SamplesX;
                Field.SamplesZ = SamplesZ;
                if (Spacing > 0.01f)
                {
                    Field.Spacing = Spacing;
                }
                else
                {
                    Field.Spacing = Slot.Spacing;
                }
                int Count = (int)SampleCount;
                Field.Heights = new float[Count];
                Field.Blends = new Vector4[Count];
                for (int H = 0; H < Count; H++)
                {
                    Field.Heights[H] = BR.ReadSingle();
                }

                for (int B = 0; B < Count; B++)
                {
                    Field.Blends[B] = new Vector4(BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle());
                }

                if (Info.HasStoredExcavation)
                {
                    Field.Excavation = TerrainExcavation.Read(BR, Version >= Format);
                }
                Field.Rebuild();
                Info.Heights = Field;
                Info.Kind = GroundKind.Heightmap;
            }

        }

        // Only the worker owns the decoded field and the unread object records.
        internal sealed class GroundRead
        {
            internal readonly MapInfo Target;
            readonly WorldSlot Source;
            readonly long Offset;
            readonly int Version;
            readonly MapInfo Detached;
            byte[] ArrayObjects;
            List<WaterVolume> ListWater;
            List<WaterSheet> ListSheets;
            internal readonly System.Threading.Tasks.Task Reading;

            internal GroundRead(WorldSlot Source, MapInfo Target)
            {
                this.Source = Source;
                this.Target = Target;
                Offset = Target.GroundBodyOffset;
                Version = Target.StoredChunkFormat;
                Detached = new MapInfo(null, null, null);
                Detached.ChunkX = Target.ChunkX;
                Detached.ChunkZ = Target.ChunkZ;
                Detached.Kind = GroundKind.Heightmap;
                Detached.HasStoredExcavation = Target.HasStoredExcavation;
                Reading = System.Threading.Tasks.Task.Run(ReadGround);
            }

            void ReadGround()
            {
                string PathName = Source.ChunkPath(Detached.ChunkX, Detached.ChunkZ);
                using (FileStream Stream = File.OpenRead(PathName))
                using (BinaryReader Reader = new BinaryReader(Stream))
                {
                    Stream.Position = Offset;
                    ReadHeight(Reader, Detached, Source, Version, false);
                    ListWater = ReadWater(Reader, Source.ChunkSize);
                    ArrayObjects = Reader.ReadBytes(Convert.ToInt32(Stream.Length - Stream.Position));
                }
                ListSheets = WaterMesh.Build(ListWater, Detached.Heights);
            }

            internal void Publish()
            {
                Reading.GetAwaiter().GetResult();
                using (MemoryStream Objects = new MemoryStream(ArrayObjects, false))
                using (BinaryReader Reader = new BinaryReader(Objects))
                {
                    ReadObjects(Reader, Target, Version, ListWater);
                    CheckBodyLength(Source.ChunkPath(Target.ChunkX, Target.ChunkZ), 0, Objects.Length, Objects.Position);
                }
                Target.Heights = Detached.Heights;
                WaterDraw.StorePrepared(Target.Water, Target.Heights, ListSheets);
                Target.BodyReady = true;
            }
        }

        static void WriteMesh(BinaryWriter BW, MapInfo Info)
        {
            string MeshPath2 = Info.MeshPath;

            string MeshPathOrDefault;

            if (MeshPath2 != null)
            {
                MeshPathOrDefault = MeshPath2;
            }
            else
            {
                MeshPathOrDefault = string.Empty;
            }

            BW.Write(MeshPathOrDefault);
            int Bands;
            if (Info.Bands == null)
            {
                Bands = 0;
            }
            else
            {
                Bands = Info.Bands.Count;
            }
            BW.Write(Bands);
            for (int B = 0; B < Bands; B++)
            {
                MeshBand Band = Info.Bands[B];
                BW.Write(Band.MinY);
                BW.Write(Band.MaxY);
                string Model2 = Band.Model;

                string ModelOrDefault;

                if (Model2 != null)
                {
                    ModelOrDefault = Model2;
                }
                else
                {
                    ModelOrDefault = string.Empty;
                }

                BW.Write(ModelOrDefault);
                BW.Write(Band.Scale);
            }
        }

        static void ReadMesh(BinaryReader BR, MapInfo Info)
        {
            Info.MeshPath = BR.ReadString();
            int Bands = BR.ReadInt32();
            Info.Bands = new List<MeshBand>(Bands);
            for (int I = 0; I < Bands; I++)
            {
                MeshBand Band = new MeshBand();
                Band.MinY = BR.ReadSingle();
                Band.MaxY = BR.ReadSingle();
                Band.Model = BR.ReadString();
                Band.Scale = BR.ReadSingle();
                Info.Bands.Add(Band);
            }

            if (Info.Bands.Count == 0 && !string.IsNullOrEmpty(Info.MeshPath))
            {
                MeshBand Whole = new MeshBand();
                Whole.Model = Info.MeshPath;
                Info.Bands.Add(Whole);
            }
        }

        static void WriteLists(BinaryWriter BW, MapInfo Info)
        {
            WriteWater(BW, Info.Water);
            WriteRecipe(BW, Info.Forest);
            WriteBuildings(BW, Info.LooseBuildings);
            WriteFurniture(BW, PersistedLooseFurniture(Info.LooseFurniture));
            WriteWildStructures(BW, Info);
            if (Info.Forest != null && Info.Forest.TreeEdits.Count > 0)
            {
                BW.Write(Info.Forest.TreeEdits.Count);
                foreach (KeyValuePair<Vector2, ScatterSpot> Entry in Info.Forest.TreeEdits)
                {
                    BW.Write(Entry.Key.X);
                    BW.Write(Entry.Key.Y);
                    BW.Write(Entry.Value.Model ?? string.Empty);
                    BW.Write(Entry.Value.Height);
                }
            }
        }

        static void ReadLists(BinaryReader BR, MapInfo Info, int Version)
        {
            ReadObjects(BR, Info, Version, ReadWater(BR, Convert.ToSingle(Info.MapMapContainer.SpanX)));
        }

        static void ReadObjects(BinaryReader BR, MapInfo Info, int Version, List<WaterVolume> ListWater)
        {
            ForestRecipe Forest = ReadRecipe(BR);
            Info.Water.Clear();
            Info.Water.AddRange(ListWater);
            Info.Forest = Forest;
            Info.LooseBuildings.Clear();
            Info.LooseBuildings.AddRange(ReadBuildings(BR));
            Info.LooseFurniture.Clear();
            Info.LooseFurniture.AddRange(ReadFurniture(BR));
            if (Version >= UnnamedStructureFormat)
            {
                ReadWildStructures(BR, Info, Version);
                if (BR.BaseStream.Position < BR.BaseStream.Length)
                {
                    int Count = BR.ReadInt32();
                    if (Count <= 0 || Count > (BR.BaseStream.Length - BR.BaseStream.Position) / 13)
                    {
                        throw new InvalidDataException("Invalid forest edit count.");
                    }
                    for (int Index = 0; Index < Count; Index++)
                    {
                        Vector2 Site = new Vector2(BR.ReadSingle(), BR.ReadSingle());
                        string Model = BR.ReadString();
                        float Height = BR.ReadSingle();
                        Forest.TreeEdits.Add(Site, new ScatterSpot { Model = Model, Height = Height });
                    }
                }
            }
        }

        static void WriteWildStructures(BinaryWriter BW, MapInfo Info)
        {
            List<Structure> ListSavedStructures = new List<Structure>();
            StructureWorld World = Info.Structures;
            if (World != null)
            {
                foreach (Structure ActiveStructure in World.Structures)
                {
                    if (ActiveStructure.Lot == null && ActiveStructure.StorageChunkX == Info.ChunkX && ActiveStructure.StorageChunkZ == Info.ChunkZ && HasPersistedPieces(ActiveStructure))
                    {
                        ListSavedStructures.Add(ActiveStructure);
                    }
                }
            }

            BW.Write(ListSavedStructures.Count);
            foreach (Structure ActiveStructure in ListSavedStructures)
            {
                BW.Write(ActiveStructure.Id);
                BW.Write(ActiveStructure.OriginX);
                BW.Write(ActiveStructure.OriginY);
                BW.Write(ActiveStructure.Name);
                WriteBuildings(BW, ActiveStructure.Buildings);
                WriteFurniture(BW, PersistedFurniture(ActiveStructure));
            }
        }

        static void ReadWildStructures(BinaryReader BR, MapInfo Info, int Version)
        {
            int Count = BR.ReadInt32();
            if (Count > 0 && Info.Structures == null)
            {
                throw new InvalidDataException("Chunk " + Info.ChunkX + "_" + Info.ChunkZ + " contains structures but has no structure world.");
            }

            for (int I = 0; I < Count; I++)
            {
                int Id = BR.ReadInt32();
                double OriginX = BR.ReadDouble();
                double OriginY = BR.ReadDouble();
                string Name = string.Empty;
                if (Version > UnnamedStructureFormat)
                {
                    Name = BR.ReadString();
                }
                List<BuildingItem> ListBuildings = ReadBuildings(BR);
                List<FurnitureItem> ListFurniture = ReadFurniture(BR);
                Info.Structures.RestoreWild(Id, Info, OriginX, OriginY, ListBuildings, ListFurniture, Name);
            }
        }

        static bool HasPersistedPieces(Structure Owner)
        {
            if (Owner.Buildings.Count > 0)
            {
                return true;
            }

            foreach (FurnitureItem ActiveFurniture in Owner.Furniture)
            {
                if (!ActiveFurniture.RoomProp)
                {
                    return true;
                }
            }

            return false;
        }

        static List<FurnitureItem> PersistedFurniture(Structure Owner)
        {
            List<FurnitureItem> ListPersisted = new List<FurnitureItem>();
            foreach (FurnitureItem ActiveFurniture in Owner.Furniture)
            {
                if (!ActiveFurniture.RoomProp)
                {
                    ListPersisted.Add(ActiveFurniture);
                }
            }

            return ListPersisted;
        }

        static List<FurnitureItem> PersistedLooseFurniture(List<FurnitureItem> Furniture)
        {
            List<FurnitureItem> ListPersisted = new List<FurnitureItem>(Furniture.Count);
            foreach (FurnitureItem ActiveFurniture in Furniture)
            {
                if (!ActiveFurniture.RoomProp)
                {
                    ListPersisted.Add(ActiveFurniture);
                }
            }

            return ListPersisted;
        }

        static void WriteWater(BinaryWriter BW, List<WaterVolume> Volumes)
        {
            int Count;
            if (Volumes == null)
            {
                Count = 0;
            }
            else
            {
                Count = Volumes.Count;
            }
            BW.Write(Count);
            for (int V = 0; V < Count; V++)
            {
                WaterVolume Volume = Volumes[V];
                BW.Write((int)Volume.Kind);
                BW.Write((int)Volume.Look);
                WriteVector(BW, Volume.Start);
                WriteVector(BW, Volume.End);
                BW.Write(Volume.Radius);
                BW.Write(Volume.Width);
                BW.Write(Volume.Depth);
                BW.Write(Volume.Speed);
                BW.Write(Volume.Cell);
                int Cells;
                if (Volume.LakeCells == null)
                {
                    Cells = 0;
                }
                else
                {
                    Cells = Volume.LakeCells.Length;
                }
                BW.Write(Cells);
                for (int L = 0; L < Cells; L++)
                {
                    BW.Write(Volume.LakeCells[L]);
                }
                if (Volume.Kind == WaterKind.RiverPath)
                {
                    Volume.Course.Write(BW);
                }
            }
        }

        static List<WaterVolume> ReadWater(BinaryReader BR, float ChunkSize)
        {
            int Count = BR.ReadInt32();
            List<WaterVolume> ListVolumes = new List<WaterVolume>(Count);
            for (int I = 0; I < Count; I++)
            {
                WaterVolume Volume = new WaterVolume();
                Volume.Kind = (WaterKind)BR.ReadInt32();
                Volume.Look = (WaterLook)BR.ReadInt32();
                Volume.Start = ReadVector(BR);
                Volume.End = ReadVector(BR);
                Volume.Radius = BR.ReadSingle();
                Volume.Width = BR.ReadSingle();
                Volume.Depth = BR.ReadSingle();
                Volume.Speed = BR.ReadSingle();
                Volume.Cell = BR.ReadSingle();
                int Cells = BR.ReadInt32();
                if (Cells > 0)
                {
                    Volume.LakeCells = new int[Cells];
                    for (int L = 0; L < Cells; L++)
                    {
                        Volume.LakeCells[L] = BR.ReadInt32();
                    }
                }

                if (Volume.Kind == WaterKind.RiverPath)
                {
                    Volume.Course = RiverCourse.Read(BR, ChunkSize, Volume.Width * .5f);
                }
                ListVolumes.Add(Volume);
            }

            return ListVolumes;
        }

        internal static void WriteBuildings(BinaryWriter BW, IList<BuildingItem> Buildings)
        {
            int Count;
            if (Buildings == null)
            {
                Count = 0;
            }
            else
            {
                Count = Buildings.Count;
            }
            bool Linked = false;
            bool HasPaint = false;
            for (int B = 0; B < Count; B++)
            {
                Linked |= Buildings[B].CatalogMemberId != Guid.Empty;
                HasPaint |= Buildings[B].Paint != Vector3.One;
            }
            // The block header names the optional data its pieces carry: -1 catalog links, -2 paint as well.
            if (HasPaint)
            {
                Linked = true;
                BW.Write(-2);
            }
            else if (Linked)
            {
                BW.Write(-1);
            }
            BW.Write(Count);
            for (int B = 0; B < Count; B++)
            {
                BuildingItem Item = Buildings[B];
                if (Linked)
                {
                    BW.Write(Item.CatalogMemberId.ToByteArray());
                }
                BW.Write((int)Item.Kind);
                string Interaction2 = Item.Interaction;

                string InteractionOrDefault;

                if (Interaction2 != null)
                {
                    InteractionOrDefault = Interaction2;
                }
                else
                {
                    InteractionOrDefault = string.Empty;
                }

                BW.Write(InteractionOrDefault);
                string Model3 = Item.Model;

                string ModelOrDefault2;

                if (Model3 != null)
                {
                    ModelOrDefault2 = Model3;
                }
                else
                {
                    ModelOrDefault2 = string.Empty;
                }

                BW.Write(ModelOrDefault2);
                WriteVector(BW, Item.Position);
                WriteVector(BW, Item.Swatch);
                WriteVector(BW, Item.ModelShift);
                BW.Write(Item.Width);
                BW.Write(Item.Height);
                BW.Write(Item.Length);
                BW.Write(Item.Angle);
                BW.Write(Item.ModelMeters);
                BW.Write(Item.Floor);
                BW.Write(Item.Price);
                if (HasPaint)
                {
                    WriteVector(BW, Item.Paint);
                }
            }
        }

        internal static List<BuildingItem> ReadBuildings(BinaryReader BR)
        {
            int Count = BR.ReadInt32();
            bool HasPaint = Count == -2;
            bool Linked = Count == -1 || HasPaint;
            if (Linked)
            {
                Count = BR.ReadInt32();
            }
            List<BuildingItem> ListBuildings = new List<BuildingItem>(Count);
            for (int I = 0; I < Count; I++)
            {
                BuildingItem Item = new BuildingItem();
                if (Linked)
                {
                    Item.CatalogMemberId = new Guid(BR.ReadBytes(16));
                }
                Item.Kind = (BuildingKind)BR.ReadInt32();
                Item.Interaction = BR.ReadString();
                Item.Model = BR.ReadString();
                Item.Position = ReadVector(BR);
                Item.Swatch = ReadVector(BR);
                Item.ModelShift = ReadVector(BR);
                Item.Width = BR.ReadSingle();
                Item.Height = BR.ReadSingle();
                Item.Length = BR.ReadSingle();
                Item.Angle = BR.ReadSingle();
                Item.ModelMeters = BR.ReadSingle();
                Item.Floor = BR.ReadInt32();
                Item.Price = BR.ReadInt32();
                if (HasPaint)
                {
                    Item.Paint = ReadVector(BR);
                }
                ListBuildings.Add(Item);
            }

            return ListBuildings;
        }

        internal static void WriteFurniture(BinaryWriter BW, IList<FurnitureItem> Furniture)
        {
            int Count;
            if (Furniture == null)
            {
                Count = 0;
            }
            else
            {
                Count = Furniture.Count;
            }
            bool Tagged = false;
            bool Linked = false;
            bool HasEmitters = false;
            bool HasTilts = false;
            bool HasPaint = false;
            bool HasLocks = false;
            for (int I = 0; I < Count; I++)
            {
                Tagged |= Furniture[I].PlaytestId != Guid.Empty;
                Linked |= Furniture[I].CatalogMemberId != Guid.Empty;
                HasEmitters |= Furniture[I].HasEmitterSettings();
                HasTilts |= Furniture[I].Body.HasTilt();
                HasPaint |= Furniture[I].Paint != Vector3.One;
                HasLocks |= Furniture[I].Locked;
            }
            // The block header names the optional data its pieces carry: -2 playtest ids, -3 catalog links as well, -4 light and
            // sound emitters as well, -5 model pitch and roll as well, -6 paint as well, -7 door locks as well.
            if (HasLocks)
            {
                HasPaint = true;
            }
            if (HasPaint)
            {
                HasTilts = true;
            }
            if (HasTilts)
            {
                HasEmitters = true;
            }
            int Version = -1;
            if (Tagged)
            {
                Version = -2;
            }
            if (Linked || HasEmitters)
            {
                Version = -3;
                Tagged = true;
                Linked = true;
            }
            if (HasEmitters)
            {
                Version = -4;
            }
            if (HasTilts)
            {
                Version = -5;
            }
            if (HasPaint)
            {
                Version = -6;
            }
            if (HasLocks)
            {
                Version = -7;
            }
            BW.Write(Version);
            BW.Write(Count);
            for (int F = 0; F < Count; F++)
            {
                FurnitureItem Item = Furniture[F];
                if (Linked)
                {
                    BW.Write(Item.CatalogMemberId.ToByteArray());
                }
                BW.Write((int)Item.Kind);
                BW.Write(Item.Upright);
                BW.Write(Item.Open);
                string Interaction3 = Item.Interaction;

                string InteractionOrDefault2;

                if (Interaction3 != null)
                {
                    InteractionOrDefault2 = Interaction3;
                }
                else
                {
                    InteractionOrDefault2 = string.Empty;
                }

                BW.Write(InteractionOrDefault2);
                if (Tagged)
                {
                    BW.Write(Item.PlaytestId != Guid.Empty);
                    if (Item.PlaytestId != Guid.Empty)
                    {
                        BW.Write(Item.PlaytestId.ToByteArray());
                    }
                }
                if (Item.Interaction == "Dungeon Gate")
                {
                    BW.Write(Item.EntranceId.ToByteArray());
                }
                string Model4 = Item.Model;

                string ModelOrDefault3;

                if (Model4 != null)
                {
                    ModelOrDefault3 = Model4;
                }
                else
                {
                    ModelOrDefault3 = string.Empty;
                }

                BW.Write(ModelOrDefault3);
                WriteVector(BW, Item.Position);
                WriteVector(BW, Item.Swatch);
                WriteVector(BW, Item.ModelShift);
                BW.Write(Item.Width);
                BW.Write(Item.Height);
                BW.Write(Item.Length);
                BW.Write(Item.Angle);
                BW.Write(Item.ModelMeters);
                BW.Write(Item.Floor);
                BW.Write(Item.Price);
                int Brushes;
                if (Item.Brushes == null)
                {
                    Brushes = 0;
                }
                else
                {
                    Brushes = Item.Brushes.Count;
                }
                BW.Write(Brushes);
                for (int B = 0; B < Brushes; B++)
                {
                    ConvexBrush Brush = Item.Brushes[B];
                    int Planes;
                    if (Brush.Planes == null)
                    {
                        Planes = 0;
                    }
                    else
                    {
                        Planes = Brush.Planes.Count;
                    }
                    BW.Write(Planes);
                    for (int P = 0; P < Planes; P++)
                    {
                        Vector4 Plane = Brush.Planes[P];
                        BW.Write(Plane.X);
                        BW.Write(Plane.Y);
                        BW.Write(Plane.Z);
                        BW.Write(Plane.W);
                    }
                }
                if (HasEmitters)
                {
                    WriteVector(BW, Item.LightColor);
                    BW.Write(Item.LightIntensity);
                    BW.Write(Item.LightReach);
                    BW.Write(Convert.ToInt32(Item.LightSchedule));
                    BW.Write(Item.SoundFile);
                    BW.Write(Item.SoundRadius);
                    BW.Write(Item.SoundVolume);
                }
                if (HasTilts)
                {
                    BW.Write(Item.Pitch);
                    BW.Write(Item.Roll);
                }
                if (HasPaint)
                {
                    WriteVector(BW, Item.Paint);
                }
                if (HasLocks)
                {
                    BW.Write(Item.Locked);
                }
            }
        }

        internal static List<FurnitureItem> ReadFurniture(BinaryReader BR)
        {
            int Count = BR.ReadInt32();
            bool HasLocks = Count == -7;
            bool HasPaint = Count == -6 || HasLocks;
            bool HasTilts = Count == -5 || HasPaint;
            bool HasEmitters = Count == -4 || HasTilts;
            bool Linked = Count == -3 || HasEmitters;
            bool Tagged = Count == -2 || Linked;
            bool HasEntranceIds = Count == -1 || Tagged;
            if (HasEntranceIds)
            {
                Count = BR.ReadInt32();
            }
            List<FurnitureItem> ListFurniture = new List<FurnitureItem>(Count);
            for (int I = 0; I < Count; I++)
            {
                FurnitureItem Item = new FurnitureItem();
                if (Linked)
                {
                    Item.CatalogMemberId = new Guid(BR.ReadBytes(16));
                }
                Item.Kind = (BoxKind)BR.ReadInt32();
                Item.Upright = BR.ReadBoolean();
                Item.Open = BR.ReadBoolean();
                Item.Interaction = BR.ReadString();
                if (Tagged && BR.ReadBoolean())
                {
                    Item.PlaytestId = new Guid(BR.ReadBytes(16));
                }
                if (HasEntranceIds && Item.Interaction == "Dungeon Gate")
                {
                    Item.EntranceId = new Guid(BR.ReadBytes(16));
                }
                Item.Model = BR.ReadString();
                Item.Position = ReadVector(BR);
                Item.Swatch = ReadVector(BR);
                Item.ModelShift = ReadVector(BR);
                Item.Width = BR.ReadSingle();
                Item.Height = BR.ReadSingle();
                Item.Length = BR.ReadSingle();
                Item.Angle = BR.ReadSingle();
                Item.ModelMeters = BR.ReadSingle();
                Item.Floor = BR.ReadInt32();
                Item.Price = BR.ReadInt32();
                int Brushes = BR.ReadInt32();
                if (Brushes > 0)
                {
                    Item.Brushes = new List<ConvexBrush>(Brushes);
                    for (int B = 0; B < Brushes; B++)
                    {
                        ConvexBrush Brush = new ConvexBrush();
                        int Planes = BR.ReadInt32();
                        for (int P = 0; P < Planes; P++)
                        {
                            Brush.Planes.Add(new Vector4(BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle()));
                        }

                        Item.Brushes.Add(Brush);
                    }
                }
                if (HasEmitters)
                {
                    Item.LightColor = ReadVector(BR);
                    Item.LightIntensity = BR.ReadSingle();
                    Item.LightReach = BR.ReadSingle();
                    Item.LightSchedule = FurnitureItem.LampSchedules.Always;
                    if (BR.ReadInt32() == Convert.ToInt32(FurnitureItem.LampSchedules.Night))
                    {
                        Item.LightSchedule = FurnitureItem.LampSchedules.Night;
                    }
                    Item.SoundFile = BR.ReadString();
                    Item.SoundRadius = BR.ReadSingle();
                    Item.SoundVolume = BR.ReadSingle();
                }
                if (HasTilts)
                {
                    Item.Pitch = BR.ReadSingle();
                    Item.Roll = BR.ReadSingle();
                }
                if (HasPaint)
                {
                    Item.Paint = ReadVector(BR);
                }
                if (HasLocks)
                {
                    Item.Locked = BR.ReadBoolean();
                }

                ListFurniture.Add(Item);
            }

            return ListFurniture;
        }

        static void WriteRecipe(BinaryWriter BW, ForestRecipe Recipe)
        {
            if (Recipe == null)
            {
                BW.Write(string.Empty);
                BW.Write(0);
                BW.Write(0f);
                BW.Write(0.7f);
                BW.Write(-1000f);
                BW.Write(1000f);
                return;
            }

            string SetName2 = Recipe.SetName;

            string SetNameOrDefault;

            if (SetName2 != null)
            {
                SetNameOrDefault = SetName2;
            }
            else
            {
                SetNameOrDefault = string.Empty;
            }

            BW.Write(SetNameOrDefault);
            BW.Write(Recipe.Seed);
            BW.Write(Recipe.Density);
            BW.Write(Recipe.MaxSlope);
            BW.Write(Recipe.MinHeight);
            BW.Write(Recipe.MaxHeight);
        }

        static ForestRecipe ReadRecipe(BinaryReader BR)
        {
            ForestRecipe Recipe = new ForestRecipe();
            Recipe.SetName = BR.ReadString();
            Recipe.Seed = BR.ReadInt32();
            Recipe.Density = BR.ReadSingle();
            Recipe.MaxSlope = BR.ReadSingle();
            Recipe.MinHeight = BR.ReadSingle();
            Recipe.MaxHeight = BR.ReadSingle();
            return Recipe;
        }

        static void WriteVector(BinaryWriter BW, Vector3 Value)
        {
            BW.Write(Value.X);
            BW.Write(Value.Y);
            BW.Write(Value.Z);
        }

        static Vector3 ReadVector(BinaryReader BR)
        {
            return new Vector3(BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle());
        }
    }
}
