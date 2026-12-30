using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics.PackedVector;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a lighting file was baked for: the fingerprint of the content, 0 without a file, and the trace level, 0 for the fast bake.
    public class LightingHeader
    {
        public readonly ulong Fingerprint;
        public readonly int Level;

        public LightingHeader(ulong Fingerprint, int Level)
        {
            this.Fingerprint = Fingerprint;
            this.Level = Level;
        }
    }

    /// <summary>
    /// One baked light volume, in eight bits a value. The lamps and the sun's bounce hold the square root of their share of the brightest value of the
    /// volume, as the eye tells the dark shades apart better than the bright ones.
    /// </summary>
    public class LightingVolumeData
    {
        // What a direction of zero length takes in a byte, and how far from it a full one goes.
        private const float AimCenter = 128f;
        private const float AimReach = 127f;

        public readonly int Level;
        public readonly Vector3 Origin;
        public readonly float Step;
        public readonly int SizeX;
        public readonly int SizeY;
        public readonly int SizeZ;
        // The brightest lamp light and the brightest bounce of the sun, which a full byte stands for. SunScale is 0 without a sun bounce, as in a fast bake.
        public readonly float LightScale;
        public readonly float SunScale;
        // Rgb holds the light of the lamps, alpha the share of open sky.
        public readonly Color[] ArrayLight;
        // The color the light of the sky and of the sun takes on the walls, at the brightness of white. A usual one in a fast bake, which sees none come back.
        public readonly Vector3 WallTint;
        // Rgb holds the mean direction toward the lamps, the shorter the more they stand around, and alpha the share of the sky's light that comes back from
        // the walls.
        public readonly Color[] ArrayAim;
        // The sun's bounce at each of BakedSun's hours. Null without one.
        public readonly Color[] ArraySun;

        public LightingVolumeData(int Level, Vector3 Origin, float Step, int SizeX, int SizeY, int SizeZ, float LightScale, float SunScale, Vector3 WallTint,
            Color[] ArrayLight, Color[] ArrayAim, Color[] ArraySun)
        {
            this.Level = Level;
            this.Origin = Origin;
            this.Step = Step;
            this.SizeX = SizeX;
            this.SizeY = SizeY;
            this.SizeZ = SizeZ;
            this.LightScale = LightScale;
            this.SunScale = SunScale;
            this.WallTint = WallTint;
            this.ArrayLight = ArrayLight;
            this.ArrayAim = ArrayAim;
            this.ArraySun = ArraySun;
        }

        // From what a bake gathered: the light with the open sky, the directions toward the lamps weighted by their strength with the sum of the strengths,
        // and in a traced bake the sun's bounce and the share of the sky's light that comes back, null in a fast one. The arrays may be longer than the volume.
        public LightingVolumeData(int Level, Vector3 Origin, float Step, int SizeX, int SizeY, int SizeZ, Vector4[] ArrayGatheredLight, Vector4[] ArrayGatheredAim,
            Vector4[] ArrayGatheredSun, float[] ArrayGatheredSkyReturned, Vector3 WallTint)
        {
            this.WallTint = WallTint;
            this.Level = Level;
            this.Origin = Origin;
            this.Step = Step;
            this.SizeX = SizeX;
            this.SizeY = SizeY;
            this.SizeZ = SizeZ;
            int VoxelCount = SizeX * SizeY * SizeZ;
            for (int V = 0; V < VoxelCount; V++)
            {
                Vector4 Gathered = ArrayGatheredLight[V];
                LightScale = Math.Max(LightScale, Math.Max(Gathered.X, Math.Max(Gathered.Y, Gathered.Z)));
            }

            ArrayLight = new Color[VoxelCount];
            ArrayAim = new Color[VoxelCount];
            for (int V = 0; V < VoxelCount; V++)
            {
                Vector4 Gathered = ArrayGatheredLight[V];
                ArrayLight[V] = new Color(GetRootByte(Gathered.X, LightScale), GetRootByte(Gathered.Y, LightScale), GetRootByte(Gathered.Z, LightScale), GetByte(Gathered.W * byte.MaxValue));
                Vector4 Aim = ArrayGatheredAim[V] / Math.Max(ArrayGatheredAim[V].W, 0.0001f);
                // A fast bake only sees the sky itself: what else lights the inside comes back from the walls.
                float SkyReturned = 1f;
                if (ArrayGatheredSkyReturned != null)
                {
                    SkyReturned = ArrayGatheredSkyReturned[V];
                }

                ArrayAim[V] = new Color(GetByte(Aim.X * AimReach + AimCenter), GetByte(Aim.Y * AimReach + AimCenter), GetByte(Aim.Z * AimReach + AimCenter), GetByte(SkyReturned * byte.MaxValue));
            }

            if (ArrayGatheredSun == null)
            {
                return;
            }

            for (int V = 0; V < VoxelCount; V++)
            {
                Vector4 Bounce = ArrayGatheredSun[V];
                SunScale = Math.Max(SunScale, Math.Max(Math.Max(Bounce.X, Bounce.Y), Math.Max(Bounce.Z, Bounce.W)));
            }

            if (SunScale <= 0f)
            {
                return;
            }

            ArraySun = new Color[VoxelCount];
            for (int V = 0; V < VoxelCount; V++)
            {
                Vector4 Bounce = ArrayGatheredSun[V];
                ArraySun[V] = new Color(GetRootByte(Bounce.X, SunScale), GetRootByte(Bounce.Y, SunScale), GetRootByte(Bounce.Z, SunScale), GetRootByte(Bounce.W, SunScale));
            }
        }

        // The light of the lamps in a voxel, with the share of open sky in w.
        public Vector4 GetLight(int Voxel)
        {
            Vector4 Root = ArrayLight[Voxel].ToVector4();
            return new Vector4(Root.X * Root.X * LightScale, Root.Y * Root.Y * LightScale, Root.Z * Root.Z * LightScale, Root.W);
        }

        private static byte GetRootByte(float Value, float Scale)
        {
            return GetByte(MathF.Sqrt(Value / Math.Max(Scale, 0.0001f)) * byte.MaxValue);
        }

        private static byte GetByte(float Value)
        {
            return Convert.ToByte(MathHelper.Clamp(Value, 0f, byte.MaxValue));
        }
    }

    // Baked light volumes saved in the world slot's Lighting folder, one standard DDS file each, zipped as a standard gzip file: a 3D texture of four
    // bytes a texel where the light, the aim, and in a traced bake the sun volume follow one another along the depth. The DDS header's reserved words carry what the game needs to
    // trust the file: a tag, the layout version, the trace level, the content fingerprint, the volume's origin and voxel size, and the brightest lamp light
    // and sun bounce. A file whose fingerprint no longer matches the content is stale and ignored.
    // A Max bake adds two 2D DDS files. The lightmap file holds the light atlas, then the sun atlas, then the tint atlas below them,
    // in half floats. The charts file holds, in rows of LightmapTextures.ChartWidth full floats, the first triangle of each lightmapped
    // piece in the order the bake was given them, in x, then the chart of every triangle. Their reserved words hold the tag, the Max
    // version, the level, the fingerprint, the atlas side, the piece count, and the triangle count.
    // A chunk's ground map is a 2D DDS file of half floats: the light map, then the sun map, then the tint map below them. Its reserved
    // words hold the tag, the Max version, the level, the fingerprint, the map's side, and the world size of a texel.
    public static class LightingFile
    {
        const uint Tag = 0x424C4550;
        // 3 since the light that comes back from the walls has their color.
        const uint Version = 4;
        // The color of the walls shares a word with the trace level: the level takes the low byte, and red, green and blue one byte each above it.
        const uint ByteMask = 0xFFu;
        // The brightest a color of the walls gets, which its full byte stands for.
        const float TintScale = 4f;
        // The Max files' own version: 2 since they hold the tint atlas.
        const uint MaxVersion = 2;
        const int Texel = 8;
        const int VolumeTexel = 4;
        const int BufferLength = 65536;
        const int ChartTexel = 16;
        // DXGI_FORMAT_R16G16B16A16_FLOAT, DXGI_FORMAT_R32G32B32A32_FLOAT, DXGI_FORMAT_R8G8B8A8_UNORM, D3D10_RESOURCE_DIMENSION_TEXTURE2D and TEXTURE3D.
        const uint HalfFloatFormat = 10;
        const uint FloatFormat = 2;
        const uint ByteFormat = 28;
        const uint FlatDimension = 3;
        const uint VolumeDimension = 4;
        // DDS header flags: caps, height, width, pitch, and pixel format; depth for a volume.
        const uint FlatFlags = 0x1u | 0x2u | 0x4u | 0x8u | 0x1000u;
        const uint DepthFlag = 0x800000u;

        public static string StructurePath(WorldSlot Slot, Structure House)
        {
            return Path.Combine(Slot.LightingFolder, "Structure " + House.Id + ".dds.gz");
        }

        public static string LightmapPath(WorldSlot Slot, Structure House)
        {
            return Path.Combine(Slot.LightingFolder, "Structure " + House.Id + " Lightmap.dds.gz");
        }

        public static string ChartsPath(WorldSlot Slot, Structure House)
        {
            return Path.Combine(Slot.LightingFolder, "Structure " + House.Id + " Charts.dds.gz");
        }

        public static string GroundPath(WorldSlot Slot, MapInfo Chunk)
        {
            return Path.Combine(Slot.LightingFolder, "Ground " + Chunk.ChunkX + " " + Chunk.ChunkZ + ".dds.gz");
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
            using (BinaryWriter Writer = CreateWriter(PathName))
            {
                WriteHeaderStart(Writer, FlatFlags | DepthFlag, Volume.SizeX, Volume.SizeZ, Volume.SizeX * VolumeTexel, Volume.SizeY * GetVolumeCount(Volume.SunScale));
                Writer.Write(Tag);
                Writer.Write(Version);
                Writer.Write(Convert.ToUInt32(Volume.Level) | GetTintWord(Volume.WallTint));
                Writer.Write(Convert.ToUInt32(Fingerprint & 0xFFFFFFFFUL));
                Writer.Write(Convert.ToUInt32(Fingerprint >> 32));
                Writer.Write(Volume.Origin.X);
                Writer.Write(Volume.Origin.Y);
                Writer.Write(Volume.Origin.Z);
                Writer.Write(Volume.Step);
                Writer.Write(Volume.LightScale);
                Writer.Write(Volume.SunScale);
                // Caps: a texture with more than one surface, and a volume.
                WriteHeaderEnd(Writer, 0x1000u | 0x8u, 0x200000u, ByteFormat, VolumeDimension);
                WriteVolume(Writer, Volume.ArrayLight);
                WriteVolume(Writer, Volume.ArrayAim);
                if (Volume.ArraySun != null)
                {
                    WriteVolume(Writer, Volume.ArraySun);
                }
            }
        }

        static uint GetTintWord(Vector3 WallTint)
        {
            Color Packed = new Color(WallTint / TintScale);
            return Convert.ToUInt32(Packed.R) << 8 | Convert.ToUInt32(Packed.G) << 16 | Convert.ToUInt32(Packed.B) << 24;
        }

        static Vector3 GetWallTint(uint LevelWord)
        {
            float Red = Convert.ToSingle((LevelWord >> 8) & ByteMask);
            float Green = Convert.ToSingle((LevelWord >> 16) & ByteMask);
            float Blue = Convert.ToSingle((LevelWord >> 24) & ByteMask);
            return new Vector3(Red, Green, Blue) * (TintScale / byte.MaxValue);
        }

        // The light, the aim, and the sun's bounce, which a fast bake does not have.
        static int GetVolumeCount(float SunScale)
        {
            if (SunScale > 0f)
            {
                return 3;
            }

            return 2;
        }

        static BinaryWriter CreateWriter(string PathName)
        {
            return new BinaryWriter(new BufferedStream(new GZipStream(File.Create(PathName), CompressionLevel.Fastest), BufferLength));
        }

        static BinaryReader OpenReader(string PathName)
        {
            return new BinaryReader(new BufferedStream(new GZipStream(File.OpenRead(PathName), CompressionMode.Decompress), BufferLength));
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
            using (BinaryWriter Writer = CreateWriter(LightmapPathName))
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
            using (BinaryWriter Writer = CreateWriter(ChartsPathName))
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
            using (BinaryWriter Writer = CreateWriter(PathName))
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

            using (BinaryReader Reader = OpenReader(PathName))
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

            using (BinaryReader LightmapReader = OpenReader(LightmapPathName))
            {
                using (BinaryReader ChartsReader = OpenReader(ChartsPathName))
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

        static void WriteVolume(BinaryWriter Writer, Color[] ArrayVoxel)
        {
            foreach (Color Voxel in ArrayVoxel)
            {
                Writer.Write(Voxel.PackedValue);
            }
        }

        // Null when the file is missing, from another layout, or traced from content that has changed since.
        // What a light volume file was baked for, from its header alone.
        public static LightingHeader ReadHeader(string PathName)
        {
            if (!File.Exists(PathName))
            {
                return new LightingHeader(0UL, 0);
            }

            using (BinaryReader Reader = OpenReader(PathName))
            {
                // The magic number, then the seven header words before the reserved ones.
                Reader.ReadBytes(32);
                uint FileTag = Reader.ReadUInt32();
                uint FileVersion = Reader.ReadUInt32();
                int Level = Convert.ToInt32(Reader.ReadUInt32() & ByteMask);
                ulong FileFingerprint = Reader.ReadUInt32();
                FileFingerprint |= Convert.ToUInt64(Reader.ReadUInt32()) << 32;
                if (FileTag != Tag || FileVersion != Version)
                {
                    return new LightingHeader(0UL, 0);
                }

                return new LightingHeader(FileFingerprint, Level);
            }
        }

        public static LightingVolumeData Read(string PathName, ulong Fingerprint)
        {
            if (!File.Exists(PathName))
            {
                return null;
            }

            using (BinaryReader Reader = OpenReader(PathName))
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
                uint LevelWord = Reader.ReadUInt32();
                int Level = Convert.ToInt32(LevelWord & ByteMask);
                ulong FileFingerprint = Reader.ReadUInt32();
                FileFingerprint |= Convert.ToUInt64(Reader.ReadUInt32()) << 32;
                if (FileTag != Tag || FileVersion != Version || FileFingerprint != Fingerprint)
                {
                    return null;
                }

                Vector3 Origin = new Vector3(Reader.ReadSingle(), Reader.ReadSingle(), Reader.ReadSingle());
                float Step = Reader.ReadSingle();
                float LightScale = Reader.ReadSingle();
                float SunScale = Reader.ReadSingle();
                // The pixel format, the caps, and the DX10 header.
                Reader.ReadBytes(32 + 20 + 20);
                int SizeY = Depth / GetVolumeCount(SunScale);
                int VoxelCount = SizeX * SizeY * SizeZ;
                Color[] ArrayLight = ReadVolume(Reader, VoxelCount);
                Color[] ArrayAim = ReadVolume(Reader, VoxelCount);
                Color[] ArraySun = null;
                if (SunScale > 0f)
                {
                    ArraySun = ReadVolume(Reader, VoxelCount);
                }

                return new LightingVolumeData(Level, Origin, Step, SizeX, SizeY, SizeZ, LightScale, SunScale, GetWallTint(LevelWord), ArrayLight, ArrayAim, ArraySun);
            }
        }

        static Color[] ReadVolume(BinaryReader Reader, int VoxelCount)
        {
            Color[] ArrayVoxel = new Color[VoxelCount];
            for (int V = 0; V < VoxelCount; V++)
            {
                ArrayVoxel[V] = new Color(Reader.ReadUInt32());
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
