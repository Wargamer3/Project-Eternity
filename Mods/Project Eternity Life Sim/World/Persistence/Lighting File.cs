using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics.PackedVector;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a lighting file holds once read: one traced light volume, as the bakers produce it.
    public class LightingVolumeData
    {
        public readonly int Level;
        public readonly Vector3 Origin;
        public readonly float Step;
        public readonly int SizeX;
        public readonly int SizeY;
        public readonly int SizeZ;
        public readonly HalfVector4[] ArrayLight;
        public readonly HalfVector4[] ArrayAim;
        // Null when the volume holds no sun bounce, as underground.
        public readonly HalfVector4[] ArraySun;

        public LightingVolumeData(int Level, Vector3 Origin, float Step, int SizeX, int SizeY, int SizeZ, HalfVector4[] ArrayLight, HalfVector4[] ArrayAim, HalfVector4[] ArraySun)
        {
            this.Level = Level;
            this.Origin = Origin;
            this.Step = Step;
            this.SizeX = SizeX;
            this.SizeY = SizeY;
            this.SizeZ = SizeZ;
            this.ArrayLight = ArrayLight;
            this.ArrayAim = ArrayAim;
            this.ArraySun = ArraySun;
        }
    }

    // Traced light volumes saved in the world slot's Lighting folder, one standard DDS file each: a 3D texture of half floats where the
    // light, aim, and sun volumes follow one another along the depth. The DDS header's reserved words carry what the game needs to trust
    // the file: a tag, the layout version, the trace level, the content fingerprint, the volume's origin and voxel size, and whether a sun
    // volume follows. A file whose fingerprint no longer matches the content is stale and ignored.
    // A Max bake adds two 2D DDS files. The lightmap file holds the light atlas, then the sun atlas, then the tint atlas below them,
    // in half floats. The charts file holds, in rows of LightmapTextures.ChartWidth full floats, the first triangle of each lightmapped
    // piece in the order the bake was given them, in x, then the chart of every triangle. Their reserved words hold the tag, the Max
    // version, the level, the fingerprint, the atlas side, the piece count, and the triangle count.
    // A chunk's ground map is a 2D DDS file of half floats: the light map, then the sun map, then the tint map below them. Its reserved
    // words hold the tag, the Max version, the level, the fingerprint, the map's side, and the world size of a texel.
    public static class LightingFile
    {
        const uint Tag = 0x424C4550;
        const uint Version = 1;
        // The Max files' own version: 2 since they hold the tint atlas.
        const uint MaxVersion = 2;
        const int Texel = 8;
        const int ChartTexel = 16;
        // DXGI_FORMAT_R16G16B16A16_FLOAT, DXGI_FORMAT_R32G32B32A32_FLOAT, D3D10_RESOURCE_DIMENSION_TEXTURE2D and TEXTURE3D.
        const uint HalfFloatFormat = 10;
        const uint FloatFormat = 2;
        const uint FlatDimension = 3;
        const uint VolumeDimension = 4;
        // DDS header flags: caps, height, width, pitch, and pixel format; depth for a volume.
        const uint FlatFlags = 0x1u | 0x2u | 0x4u | 0x8u | 0x1000u;
        const uint DepthFlag = 0x800000u;

        public static string StructurePath(WorldSlot Slot, Structure House)
        {
            return Path.Combine(Slot.LightingFolder, "Structure " + House.Id + ".dds");
        }

        public static string LightmapPath(WorldSlot Slot, Structure House)
        {
            return Path.Combine(Slot.LightingFolder, "Structure " + House.Id + " Lightmap.dds");
        }

        public static string ChartsPath(WorldSlot Slot, Structure House)
        {
            return Path.Combine(Slot.LightingFolder, "Structure " + House.Id + " Charts.dds");
        }

        // A dungeon floor is named by its own layout, which its seed rebuilds the same every time.
        public static string DungeonPath(WorldSlot Slot, ulong Fingerprint)
        {
            return Path.Combine(Slot.LightingFolder, "Dungeon " + Fingerprint.ToString("x16") + ".dds");
        }

        public static string DungeonLightmapPath(WorldSlot Slot, ulong Fingerprint)
        {
            return Path.Combine(Slot.LightingFolder, "Dungeon " + Fingerprint.ToString("x16") + " Lightmap.dds");
        }

        public static string DungeonChartsPath(WorldSlot Slot, ulong Fingerprint)
        {
            return Path.Combine(Slot.LightingFolder, "Dungeon " + Fingerprint.ToString("x16") + " Charts.dds");
        }

        public static string GroundPath(WorldSlot Slot, MapInfo Chunk)
        {
            return Path.Combine(Slot.LightingFolder, "Ground " + Chunk.ChunkX + " " + Chunk.ChunkZ + ".dds");
        }

        // Everything the bake reads from a structure: its pieces, their models, places, sizes, and the furniture that may be a lamp, with
        // the lamp's color, intensity, reach, and schedule, so editing a lamp makes the file stale.
        public static ulong Fingerprint(Structure House)
        {
            return Mix(14695981039346656037UL, House.Buildings, House.Furniture);
        }

        static ulong Mix(ulong Hash, IList<BuildingItem> Buildings, IList<FurnitureItem> Furniture)
        {
            foreach (BuildingItem ActiveBuilding in Buildings)
            {
                Hash = Mix(Hash, Convert.ToInt32(ActiveBuilding.Kind));
                Hash = Mix(Hash, ActiveBuilding.Model);
                Hash = Mix(Hash, ActiveBuilding.Body);
            }

            foreach (FurnitureItem ActiveFurniture in Furniture)
            {
                Hash = Mix(Hash, ActiveFurniture.Interaction);
                Hash = Mix(Hash, ActiveFurniture.Model);
                Hash = Mix(Hash, ActiveFurniture.Body);
                Hash = Mix(Hash, ActiveFurniture.LightColor.X);
                Hash = Mix(Hash, ActiveFurniture.LightColor.Y);
                Hash = Mix(Hash, ActiveFurniture.LightColor.Z);
                Hash = Mix(Hash, ActiveFurniture.LightIntensity);
                Hash = Mix(Hash, ActiveFurniture.LightReach);
                Hash = Mix(Hash, Convert.ToInt32(ActiveFurniture.LightSchedule));
            }

            return Hash;
        }

        // Everything a ground map bake reads: the map's layout, the heights and blends of every ground chunk, their trees, and the pieces
        // around, each with its shift into the chunk's frame.
        public static ulong Fingerprint(GroundMapScene Scene)
        {
            ulong Hash = 14695981039346656037UL;
            Hash = Mix(Hash, Scene.Resolution);
            Hash = Mix(Hash, Scene.TexelUnits);
            for (int G = 0; G < Scene.ListGroundChunk.Count; G++)
            {
                MapInfo GroundChunk = Scene.ListGroundChunk[G];
                HeightField Field = GroundChunk.Heights;
                Hash = Mix(Hash, Scene.ListGroundShift[G].X);
                Hash = Mix(Hash, Scene.ListGroundShift[G].Z);
                Hash = Mix(Hash, Field.SamplesX);
                Hash = Mix(Hash, Field.Spacing);
                for (int S = 0; S < Field.SamplesX * Field.SamplesZ; S++)
                {
                    HeightVertex Vertex = Field.DrawVertices[S];
                    Hash = Mix(Hash, Vertex.Position.Y);
                    Hash = Mix(Hash, Vertex.Blend.X);
                    Hash = Mix(Hash, Vertex.Blend.Y);
                    Hash = Mix(Hash, Vertex.Blend.Z);
                    Hash = Mix(Hash, Vertex.Blend.W);
                }

                if (GroundChunk.Scatter != null)
                {
                    foreach (ScatterSpot PlantedSpot in GroundChunk.Scatter)
                    {
                        Hash = Mix(Hash, PlantedSpot.Model);
                        Hash = Mix(Hash, PlantedSpot.Position.X);
                        Hash = Mix(Hash, PlantedSpot.Position.Y);
                        Hash = Mix(Hash, PlantedSpot.Position.Z);
                        Hash = Mix(Hash, PlantedSpot.Height);
                    }
                }
            }

            foreach (PieceGroup ActiveGroup in Scene.ListPieceGroup)
            {
                Hash = Mix(Hash, ActiveGroup.Shift.X);
                Hash = Mix(Hash, ActiveGroup.Shift.Y);
                Hash = Mix(Hash, ActiveGroup.Buildings, ActiveGroup.Furniture);
            }

            return Hash;
        }

        public static ulong Fingerprint(DungeonFloor Floor)
        {
            ulong Hash = 14695981039346656037UL;
            if (Floor.EntranceId != Guid.Empty)
            {
                Hash = Mix(Hash, Floor.EntranceId.ToString("N"));
            }
            Hash = Mix(Hash, Floor.Width);
            Hash = Mix(Hash, Floor.Height);
            Hash = Mix(Hash, Floor.Index);
            Hash = Mix(Hash, Floor.VisualSeed);
            foreach (DungeonCell ActiveCell in Floor.Cells)
            {
                if (ActiveCell == null)
                {
                    Hash = Mix(Hash, -1);
                    continue;
                }

                Hash = Mix(Hash, Convert.ToInt32(ActiveCell.Role));
                Hash = Mix(Hash, ActiveCell.Height);
                Hash = Mix(Hash, ActiveCell.ModuleId);
                Hash = Mix(Hash, ActiveCell.Rotation);
                Hash = Mix(Hash, ActiveCell.Model);
            }

            // The chests and the props the generation version places get lightmaps too.
            Hash = Mix(Hash, Floor.GenerationVersion);
            foreach (DungeonObject FloorObject in Floor.Objects)
            {
                Hash = Mix(Hash, FloorObject.X);
                Hash = Mix(Hash, FloorObject.Y);
            }

            return Hash;
        }

        static ulong Mix(ulong Hash, int Value)
        {
            byte[] ArrayByte = BitConverter.GetBytes(Value);
            foreach (byte Part in ArrayByte)
            {
                Hash = (Hash ^ Part) * 1099511628211UL;
            }

            return Hash;
        }

        static ulong Mix(ulong Hash, float Value)
        {
            return Mix(Hash, BitConverter.SingleToInt32Bits(Value));
        }

        static ulong Mix(ulong Hash, string Value)
        {
            if (Value == null)
            {
                return Mix(Hash, 0);
            }

            foreach (char Letter in Value)
            {
                Hash = Mix(Hash, Convert.ToInt32(Letter));
            }

            return Mix(Hash, Value.Length);
        }

        static ulong Mix(ulong Hash, BoxVolume Body)
        {
            Hash = Mix(Hash, Body.Position.X);
            Hash = Mix(Hash, Body.Position.Y);
            Hash = Mix(Hash, Body.Position.Z);
            Hash = Mix(Hash, Body.Width);
            Hash = Mix(Hash, Body.Length);
            Hash = Mix(Hash, Body.Height);
            Hash = Mix(Hash, Body.Angle);
            return Mix(Hash, Body.Floor);
        }

        public static void Write(string PathName, ulong Fingerprint, LightingVolumeData Volume)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PathName));
            int VolumeCount = 2;
            if (Volume.ArraySun != null)
            {
                VolumeCount = 3;
            }

            using (BinaryWriter Writer = new BinaryWriter(File.Create(PathName)))
            {
                WriteHeaderStart(Writer, FlatFlags | DepthFlag, Volume.SizeX, Volume.SizeZ, Volume.SizeX * Texel, Volume.SizeY * VolumeCount);
                Writer.Write(Tag);
                Writer.Write(Version);
                Writer.Write(Convert.ToUInt32(Volume.Level));
                Writer.Write(Convert.ToUInt32(Fingerprint & 0xFFFFFFFFUL));
                Writer.Write(Convert.ToUInt32(Fingerprint >> 32));
                Writer.Write(Volume.Origin.X);
                Writer.Write(Volume.Origin.Y);
                Writer.Write(Volume.Origin.Z);
                Writer.Write(Volume.Step);
                Writer.Write(Convert.ToUInt32(VolumeCount));
                Writer.Write(0u);
                // Caps: a texture with more than one surface, and a volume.
                WriteHeaderEnd(Writer, 0x1000u | 0x8u, 0x200000u, HalfFloatFormat, VolumeDimension);
                WriteVolume(Writer, Volume.ArrayLight);
                WriteVolume(Writer, Volume.ArrayAim);
                if (Volume.ArraySun != null)
                {
                    WriteVolume(Writer, Volume.ArraySun);
                }
            }
        }

        // The magic number, the header's size and flags, the size, the pitch, the depth, and one mip level.
        // The eleven reserved words come next, then WriteHeaderEnd.
        static void WriteHeaderStart(BinaryWriter Writer, uint Flags, int Width, int Height, int Pitch, int Depth)
        {
            Writer.Write(0x20534444u);
            Writer.Write(124u);
            Writer.Write(Flags);
            Writer.Write(Convert.ToUInt32(Height));
            Writer.Write(Convert.ToUInt32(Width));
            Writer.Write(Convert.ToUInt32(Pitch));
            Writer.Write(Convert.ToUInt32(Depth));
            Writer.Write(1u);
        }

        // A pixel format that points to the DX10 extension header, the caps, and that header.
        static void WriteHeaderEnd(BinaryWriter Writer, uint Caps, uint Caps2, uint Format, uint Dimension)
        {
            Writer.Write(32u);
            Writer.Write(0x4u);
            Writer.Write(0x30315844u);
            for (int P = 0; P < 5; P++)
            {
                Writer.Write(0u);
            }

            Writer.Write(Caps);
            Writer.Write(Caps2);
            Writer.Write(0u);
            Writer.Write(0u);
            Writer.Write(0u);
            Writer.Write(Format);
            Writer.Write(Dimension);
            Writer.Write(0u);
            Writer.Write(1u);
            Writer.Write(0u);
        }

        // The reserved words of both Max files.
        static void WriteLightmapWords(BinaryWriter Writer, ulong Fingerprint, BakedLightmap Lightmap)
        {
            Writer.Write(Tag);
            Writer.Write(MaxVersion);
            Writer.Write(Convert.ToUInt32(LightTraceSettings.Max.Level));
            Writer.Write(Convert.ToUInt32(Fingerprint & 0xFFFFFFFFUL));
            Writer.Write(Convert.ToUInt32(Fingerprint >> 32));
            Writer.Write(Convert.ToUInt32(Lightmap.Resolution));
            Writer.Write(Convert.ToUInt32(Lightmap.ListTriangleStart.Count));
            Writer.Write(Convert.ToUInt32(Lightmap.ArrayChart.Length));
            Writer.Write(0u);
            Writer.Write(0u);
            Writer.Write(0u);
        }

        public static void WriteLightmap(string LightmapPathName, string ChartsPathName, ulong Fingerprint, BakedLightmap Lightmap)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(LightmapPathName));
            using (BinaryWriter Writer = new BinaryWriter(File.Create(LightmapPathName)))
            {
                WriteHeaderStart(Writer, FlatFlags, Lightmap.Resolution, Lightmap.Resolution * 3, Lightmap.Resolution * Texel, 0);
                WriteLightmapWords(Writer, Fingerprint, Lightmap);
                WriteHeaderEnd(Writer, 0x1000u, 0u, HalfFloatFormat, FlatDimension);
                WriteVolume(Writer, Lightmap.ArrayLight);
                WriteVolume(Writer, Lightmap.ArraySun);
                WriteVolume(Writer, Lightmap.ArrayTint);
            }

            int ChartWidth = LightmapTextures.ChartWidth;
            int PieceCount = Lightmap.ListTriangleStart.Count;
            int RowCount = Math.Max(1, (PieceCount + Lightmap.ArrayChart.Length + ChartWidth - 1) / ChartWidth);
            using (BinaryWriter Writer = new BinaryWriter(File.Create(ChartsPathName)))
            {
                WriteHeaderStart(Writer, FlatFlags, ChartWidth, RowCount, ChartWidth * ChartTexel, 0);
                WriteLightmapWords(Writer, Fingerprint, Lightmap);
                WriteHeaderEnd(Writer, 0x1000u, 0u, FloatFormat, FlatDimension);
                foreach (int TriangleStart in Lightmap.ListTriangleStart)
                {
                    WriteChart(Writer, new Vector4(TriangleStart, 0f, 0f, 0f));
                }

                foreach (Vector4 Chart in Lightmap.ArrayChart)
                {
                    WriteChart(Writer, Chart);
                }

                for (int C = PieceCount + Lightmap.ArrayChart.Length; C < RowCount * ChartWidth; C++)
                {
                    WriteChart(Writer, Vector4.Zero);
                }
            }
        }

        public static void WriteGroundMap(string PathName, GroundMap Map)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PathName));
            using (BinaryWriter Writer = new BinaryWriter(File.Create(PathName)))
            {
                WriteHeaderStart(Writer, FlatFlags, Map.Resolution, Map.Resolution * 3, Map.Resolution * Texel, 0);
                Writer.Write(Tag);
                Writer.Write(MaxVersion);
                Writer.Write(Convert.ToUInt32(LightTraceSettings.Max.Level));
                Writer.Write(Convert.ToUInt32(Map.Fingerprint & 0xFFFFFFFFUL));
                Writer.Write(Convert.ToUInt32(Map.Fingerprint >> 32));
                Writer.Write(Convert.ToUInt32(Map.Resolution));
                Writer.Write(Map.TexelUnits);
                Writer.Write(0u);
                Writer.Write(0u);
                Writer.Write(0u);
                Writer.Write(0u);
                WriteHeaderEnd(Writer, 0x1000u, 0u, HalfFloatFormat, FlatDimension);
                WriteVolume(Writer, Map.ArrayLight);
                WriteVolume(Writer, Map.ArraySun);
                WriteVolume(Writer, Map.ArrayTint);
            }
        }

        // Null when the file is missing, from another layout, or traced from content that has changed since.
        public static GroundMap ReadGroundMap(string PathName, ulong Fingerprint)
        {
            if (!File.Exists(PathName))
            {
                return null;
            }

            using (BinaryReader Reader = new BinaryReader(File.OpenRead(PathName)))
            {
                // The magic number, the header's size and flags, the size, the pitch, the depth, and the mip count.
                Reader.ReadBytes(32);
                uint FileTag = Reader.ReadUInt32();
                uint FileVersion = Reader.ReadUInt32();
                int Level = Convert.ToInt32(Reader.ReadUInt32());
                ulong FileFingerprint = Reader.ReadUInt32();
                FileFingerprint |= Convert.ToUInt64(Reader.ReadUInt32()) << 32;
                int Resolution = Convert.ToInt32(Reader.ReadUInt32());
                float TexelUnits = Reader.ReadSingle();
                // The rest of the reserved words, the pixel format, the caps, and the DX10 header.
                Reader.ReadBytes(16 + 32 + 20 + 20);
                if (FileTag != Tag || FileVersion != MaxVersion || Level != LightTraceSettings.Max.Level || FileFingerprint != Fingerprint)
                {
                    return null;
                }

                GroundMap Map = new GroundMap(Resolution, TexelUnits, Fingerprint);
                for (int T = 0; T < Map.ArrayLight.Length; T++)
                {
                    Map.ArrayLight[T].PackedValue = Reader.ReadUInt64();
                }

                for (int T = 0; T < Map.ArraySun.Length; T++)
                {
                    Map.ArraySun[T].PackedValue = Reader.ReadUInt64();
                }

                for (int T = 0; T < Map.ArrayTint.Length; T++)
                {
                    Map.ArrayTint[T].PackedValue = Reader.ReadUInt64();
                }

                return Map;
            }
        }

        static void WriteChart(BinaryWriter Writer, Vector4 Chart)
        {
            Writer.Write(Chart.X);
            Writer.Write(Chart.Y);
            Writer.Write(Chart.Z);
            Writer.Write(Chart.W);
        }

        // Null when either file is missing, from another layout, traced from content that has changed since, or made for another count
        // of pieces than ExpectedPieceCount.
        public static BakedLightmap ReadLightmap(string LightmapPathName, string ChartsPathName, ulong Fingerprint, int ExpectedPieceCount)
        {
            if (!File.Exists(LightmapPathName) || !File.Exists(ChartsPathName))
            {
                return null;
            }

            using (BinaryReader LightmapReader = new BinaryReader(File.OpenRead(LightmapPathName)))
            {
                using (BinaryReader ChartsReader = new BinaryReader(File.OpenRead(ChartsPathName)))
                {
                    int Resolution;
                    int PieceCount;
                    int TriangleCount;
                    int ChartsResolution;
                    int ChartsPieceCount;
                    int ChartsTriangleCount;
                    if (!ReadLightmapWords(LightmapReader, Fingerprint, out Resolution, out PieceCount, out TriangleCount))
                    {
                        return null;
                    }

                    if (!ReadLightmapWords(ChartsReader, Fingerprint, out ChartsResolution, out ChartsPieceCount, out ChartsTriangleCount))
                    {
                        return null;
                    }

                    if (PieceCount != ExpectedPieceCount || ChartsPieceCount != PieceCount || ChartsTriangleCount != TriangleCount || ChartsResolution != Resolution)
                    {
                        return null;
                    }

                    List<int> ListTriangleStart = new List<int>();
                    for (int P = 0; P < PieceCount; P++)
                    {
                        ListTriangleStart.Add(Convert.ToInt32(ReadChart(ChartsReader).X));
                    }

                    Vector4[] ArrayChart = new Vector4[TriangleCount];
                    for (int T = 0; T < TriangleCount; T++)
                    {
                        ArrayChart[T] = ReadChart(ChartsReader);
                    }

                    BakedLightmap Lightmap = new BakedLightmap(Resolution, ArrayChart, ListTriangleStart);
                    for (int T = 0; T < Lightmap.ArrayLight.Length; T++)
                    {
                        Lightmap.ArrayLight[T].PackedValue = LightmapReader.ReadUInt64();
                    }

                    for (int T = 0; T < Lightmap.ArraySun.Length; T++)
                    {
                        Lightmap.ArraySun[T].PackedValue = LightmapReader.ReadUInt64();
                    }

                    for (int T = 0; T < Lightmap.ArrayTint.Length; T++)
                    {
                        Lightmap.ArrayTint[T].PackedValue = LightmapReader.ReadUInt64();
                    }

                    return Lightmap;
                }
            }
        }

        // Reads a Max file's header up to its data. False when the file is not a matching Max file.
        static bool ReadLightmapWords(BinaryReader Reader, ulong Fingerprint, out int Resolution, out int PieceCount, out int TriangleCount)
        {
            // The magic number, the header's size and flags, the size, the pitch, the depth, and the mip count.
            Reader.ReadBytes(32);
            uint FileTag = Reader.ReadUInt32();
            uint FileVersion = Reader.ReadUInt32();
            int Level = Convert.ToInt32(Reader.ReadUInt32());
            ulong FileFingerprint = Reader.ReadUInt32();
            FileFingerprint |= Convert.ToUInt64(Reader.ReadUInt32()) << 32;
            Resolution = Convert.ToInt32(Reader.ReadUInt32());
            PieceCount = Convert.ToInt32(Reader.ReadUInt32());
            TriangleCount = Convert.ToInt32(Reader.ReadUInt32());
            // The rest of the reserved words, the pixel format, the caps, and the DX10 header.
            Reader.ReadBytes(12 + 32 + 20 + 20);
            return FileTag == Tag && FileVersion == MaxVersion && Level == LightTraceSettings.Max.Level && FileFingerprint == Fingerprint;
        }

        static Vector4 ReadChart(BinaryReader Reader)
        {
            return new Vector4(Reader.ReadSingle(), Reader.ReadSingle(), Reader.ReadSingle(), Reader.ReadSingle());
        }

        static void WriteVolume(BinaryWriter Writer, HalfVector4[] ArrayVoxel)
        {
            foreach (HalfVector4 Voxel in ArrayVoxel)
            {
                Writer.Write(Voxel.PackedValue);
            }
        }

        // Null when the file is missing, from another layout, or traced from content that has changed since.
        // The fingerprint a light volume file was traced for, from its header alone. 0 when there is no such file.
        public static ulong ReadFingerprint(string PathName)
        {
            if (!File.Exists(PathName))
            {
                return 0UL;
            }

            using (BinaryReader Reader = new BinaryReader(File.OpenRead(PathName)))
            {
                // The magic number, then the seven header words before the reserved ones.
                Reader.ReadBytes(32);
                uint FileTag = Reader.ReadUInt32();
                uint FileVersion = Reader.ReadUInt32();
                Reader.ReadUInt32();
                ulong FileFingerprint = Reader.ReadUInt32();
                FileFingerprint |= Convert.ToUInt64(Reader.ReadUInt32()) << 32;
                if (FileTag != Tag || FileVersion != Version)
                {
                    return 0UL;
                }

                return FileFingerprint;
            }
        }

        public static LightingVolumeData Read(string PathName, ulong Fingerprint)
        {
            if (!File.Exists(PathName))
            {
                return null;
            }

            using (BinaryReader Reader = new BinaryReader(File.OpenRead(PathName)))
            {
                Reader.ReadUInt32();
                Reader.ReadUInt32();
                Reader.ReadUInt32();
                int SizeZ = Convert.ToInt32(Reader.ReadUInt32());
                int SizeX = Convert.ToInt32(Reader.ReadUInt32());
                Reader.ReadUInt32();
                int Depth = Convert.ToInt32(Reader.ReadUInt32());
                Reader.ReadUInt32();
                uint FileTag = Reader.ReadUInt32();
                uint FileVersion = Reader.ReadUInt32();
                int Level = Convert.ToInt32(Reader.ReadUInt32());
                ulong FileFingerprint = Reader.ReadUInt32();
                FileFingerprint |= Convert.ToUInt64(Reader.ReadUInt32()) << 32;
                if (FileTag != Tag || FileVersion != Version || FileFingerprint != Fingerprint)
                {
                    return null;
                }

                Vector3 Origin = new Vector3(Reader.ReadSingle(), Reader.ReadSingle(), Reader.ReadSingle());
                float Step = Reader.ReadSingle();
                int VolumeCount = Convert.ToInt32(Reader.ReadUInt32());
                // The rest of the reserved words, the pixel format, the caps, and the DX10 header.
                Reader.ReadBytes(4 + 32 + 20 + 20);
                int SizeY = Depth / VolumeCount;
                int VoxelCount = SizeX * SizeY * SizeZ;
                HalfVector4[] ArrayLight = ReadVolume(Reader, VoxelCount);
                HalfVector4[] ArrayAim = ReadVolume(Reader, VoxelCount);
                HalfVector4[] ArraySun = null;
                if (VolumeCount > 2)
                {
                    ArraySun = ReadVolume(Reader, VoxelCount);
                }

                return new LightingVolumeData(Level, Origin, Step, SizeX, SizeY, SizeZ, ArrayLight, ArrayAim, ArraySun);
            }
        }

        static HalfVector4[] ReadVolume(BinaryReader Reader, int VoxelCount)
        {
            HalfVector4[] ArrayVoxel = new HalfVector4[VoxelCount];
            for (int V = 0; V < VoxelCount; V++)
            {
                ArrayVoxel[V].PackedValue = Reader.ReadUInt64();
            }

            return ArrayVoxel;
        }

        public static void Delete(string PathName)
        {
            if (File.Exists(PathName))
            {
                File.Delete(PathName);
            }
        }
    }
}
