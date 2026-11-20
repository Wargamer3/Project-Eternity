using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public partial class WorldGenerator
    {
        public enum Phase { Height, Water, Forest, City, Write, Done, }

        public static readonly WorldSize[] Sizes;

        public int Chunks = 24;
        public int MinChunk = -12;

        public WorldSlot Slot;
        public Phase StepPhase;
        public int Cursor;
        public string Status = "Starting";
        public bool PictureDirty = true;
        float LandScale = 1f;

        int Samples;
        int Global;
        float[,] Heights;
        float[,] Moisture;
        Color[] Picture;
        bool WaterReady;
        List<WaterVolume>[] ChunkWater;
        bool[] WaterCells;
        float[] WaterSurface;
        List<BuildingItem>[] ChunkBuildings;
        ForestRecipe[] ChunkForest;
        readonly StructureWorld Structures;
        readonly LotWorld Lots;
        int Seed;

        Texture2D Live;

        public readonly struct WorldSize
        {
            public readonly string Name;
            public readonly int Chunks;
            public readonly float ChunkSize;
            public readonly float Spacing;

            public string Label
            {
                get
                {
                    float Meters = Chunks * ChunkSize / PracticeMath.UnitsPerMeter;
                    string Span;
                    if (Meters >= 1000f)
                    {
                        Span = (Meters / 1000f).ToString("0.#") + " km";
                    }
                    else
                    {
                        Span = ((int)Math.Round(Meters)).ToString() + " m";
                    }
                    string Line = Chunks.ToString() + "x" + Chunks.ToString() + "  " + Span;
                    if (Spacing > 16.01f)
                    {
                        float Step = Spacing / PracticeMath.UnitsPerMeter;
                        Line += "  -  " + Step.ToString("0.#") + " m ground";
                    }

                    return Line;
                }
            }

            public WorldSize(string Name, int Chunks, float ChunkSize, float Spacing)
            {
                this.Name = Name;
                this.Chunks = Chunks;
                this.ChunkSize = ChunkSize;
                this.Spacing = Spacing;
            }
        }

        static WorldGenerator()
        {
            Sizes = new WorldSize[]
            {
                new WorldSize("Pocket", 9, 256f, 16f),
                new WorldSize("Current", 24, 256f, 16f),
                new WorldSize("Fields", 48, 256f, 16f),
                new WorldSize("Valley", 96, 256f, 16f),
                new WorldSize("Island", 64, 4096f, 128f),
                new WorldSize("Panau", 128, 8192f, 512f),
            };
        }


        public static WorldSize FromSlot(WorldSlot Slot)
        {
            if (Slot == null || Slot.ChunkMaxX < Slot.ChunkMinX || Slot.ChunkSize < 1f || Slot.Spacing < 0.5f)
            {
                return Sizes[1];
            }

            int Count = Slot.ChunkMaxX - Slot.ChunkMinX + 1;
            return new WorldSize("Replay", Count, Slot.ChunkSize, Slot.Spacing);
        }

        public static WorldGenerator Begin()
        {
            return Begin(Environment.TickCount);
        }

        public static WorldGenerator Begin(int Seed)
        {
            return Begin(Seed, Sizes[1]);
        }

        public static WorldGenerator Begin(WorldSize Size)
        {
            return Begin(Environment.TickCount, Size);
        }

        public static WorldGenerator Begin(int Seed, WorldSize Size)
        {
            WorldGenerator Generator = new WorldGenerator();
            Generator.Seed = Seed;
            Generator.Chunks = Size.Chunks;
            Generator.MinChunk = -Size.Chunks / 2;
            Generator.Slot = WorldSlot.CreateEmpty(WorldSlot.NextIndex());
            Generator.Slot.Seed = Seed;
            Generator.Slot.ChunkSize = Size.ChunkSize;
            Generator.Slot.Spacing = Size.Spacing;
            float Span = Size.Chunks * Size.ChunkSize;
            if (Span <= 24f * 256f)
            {
                Generator.LandScale = 1f;
            }
            else
            {
                Generator.LandScale = (24f * 256f) / Span;
            }
            Generator.Slot.ElevationScale = 1f / Generator.LandScale;
            Generator.Slot.ChunkMinX = Generator.MinChunk;
            Generator.Slot.ChunkMinZ = Generator.MinChunk;
            Generator.Slot.ChunkMaxX = Generator.MinChunk + Generator.Chunks - 1;
            Generator.Slot.ChunkMaxZ = Generator.MinChunk + Generator.Chunks - 1;
            Generator.Samples = Math.Max(2, (int)Math.Round(Generator.Slot.ChunkSize / Generator.Slot.Spacing) + 1);
            Generator.Global = Generator.Chunks * (Generator.Samples - 1) + 1;
            Generator.Heights = new float[Generator.Global, Generator.Global];
            Generator.Moisture = new float[Generator.Global, Generator.Global];
            Generator.Picture = new Color[Generator.Global * Generator.Global];
            for (int P = 0; P < Generator.Picture.Length; P++)
            {
                Generator.Picture[P] = new Color(20, 24, 18);
            }

            int Count = Generator.Chunks * Generator.Chunks;
            Generator.ChunkWater = new List<WaterVolume>[Count];
            Generator.ChunkBuildings = new List<BuildingItem>[Count];
            Generator.ChunkForest = new ForestRecipe[Count];
            for (int C = 0; C < Count; C++)
            {
                Generator.ChunkWater[C] = new List<WaterVolume>();
                Generator.ChunkBuildings[C] = new List<BuildingItem>();
                Generator.ChunkForest[C] = new ForestRecipe();
            }

            return Generator;
        }

        public bool Step()
        {
            if (StepPhase == Phase.Done)
            {
                return true;
            }

            if (StepPhase == Phase.Height)
            {
                FillChunk(Cursor);
                Status = "Land " + (Cursor + 1).ToString() + "/" + (Chunks * Chunks).ToString();
                Cursor++;
                NotePicture();
                if (Cursor >= Chunks * Chunks)
                {
                    StepPhase = Phase.Water;
                    Cursor = 0;
                }

                return false;
            }

            if (StepPhase == Phase.Water)
            {
                if (!WaterReady)
                {
                    BuildWater();
                    WaterReady = true;
                    Status = "Water";
                    PictureDirty = true;
                    return false;
                }

                PaintWater(Cursor);
                Status = "Water " + (Cursor + 1).ToString() + "/" + (Chunks * Chunks).ToString();
                Cursor++;
                NotePicture();
                if (Cursor >= Chunks * Chunks)
                {
                    StepPhase = Phase.Forest;
                    Cursor = 0;
                }

                return false;
            }

            if (StepPhase == Phase.Forest)
            {
                FillForest(Cursor);
                Status = "Forest " + (Cursor + 1).ToString() + "/" + (Chunks * Chunks).ToString();
                Cursor++;
                if (Cursor >= Chunks * Chunks)
                {
                    StepPhase = Phase.City;
                    Cursor = 0;
                }

                return false;
            }

            if (StepPhase == Phase.City)
            {
                BuildCities();
                Status = "Cities";
                StepPhase = Phase.Write;
                Cursor = 0;
                PictureDirty = true;
                Slot.Write();
                return false;
            }

            WriteChunk(Cursor);
            Status = "Save " + (Cursor + 1).ToString() + "/" + (Chunks * Chunks).ToString();
            Cursor++;
            if (Cursor >= Chunks * Chunks)
            {
                StructureFile.Save(Slot, Structures, null);
                LotFile.Save(Slot, Lots);
                HorizonSheet.Write(Slot, Heights, Global, MinChunk * Slot.ChunkSize, Slot.Spacing, Chunks * Slot.ChunkSize);
                WritePicture();
                StepPhase = Phase.Done;
                Status = "Save " + Slot.Index.ToString() + "  " + Seed.ToString();
            }

            return StepPhase == Phase.Done;
        }

        public Texture2D Preview(GraphicsDevice Device)
        {
            if (Device == null || Picture == null)
            {
                return null;
            }

            if (Live == null || Live.Width != Global || Live.GraphicsDevice != Device)
            {
                Live = new Texture2D(Device, Global, Global, false, SurfaceFormat.Color);
                PictureDirty = true;
            }

            if (PictureDirty)
            {
                Live.SetData(Picture);
                PictureDirty = false;
            }

            return Live;
        }

        void NotePicture()
        {
            if (Chunks <= 48 || (Cursor & 15) == 0 || Cursor >= Chunks * Chunks)
            {
                PictureDirty = true;
            }
        }

        int ChunkXOf(int Index)
        {
            return MinChunk + Index % Chunks;
        }

        int ChunkZOf(int Index)
        {
            return MinChunk + Index / Chunks;
        }

        bool Holds(int ChunkX, int ChunkZ)
        {
            return ChunkX >= MinChunk && ChunkZ >= MinChunk && ChunkX < MinChunk + Chunks && ChunkZ < MinChunk + Chunks;
        }

        int Pack(int ChunkX, int ChunkZ)
        {
            return (ChunkZ - MinChunk) * Chunks + (ChunkX - MinChunk);
        }

        int Cell(int Chunk, int Local)
        {
            return (Chunk - MinChunk) * (Samples - 1) + Local;
        }

        float ToWorld(int CellIndex)
        {
            return MinChunk * Slot.ChunkSize + CellIndex * Slot.Spacing;
        }

        int FromWorld(float World)
        {
            int Index = (int)Math.Round((World - MinChunk * Slot.ChunkSize) / Slot.Spacing);
            if (Index < 0)
            {
                return 0;
            }

            if (Index > Global - 1)
            {
                return Global - 1;
            }

            return Index;
        }

        int ChunkOf(float World)
        {
            int Chunk = (int)Math.Floor(World / Slot.ChunkSize);
            if (Chunk < MinChunk)
            {
                return MinChunk;
            }

            int Last = MinChunk + Chunks - 1;
            if (Chunk > Last)
            {
                return Last;
            }

            return Chunk;
        }

        void FillChunk(int Index)
        {
            int ChunkX = ChunkXOf(Index);
            int ChunkZ = ChunkZOf(Index);
            // Each shared sample belongs to the chunk on its positive side.
            // Only the world's last row and column include the outer boundary.
            int SampleCountX = Samples - 1;
            int SampleCountZ = Samples - 1;
            if (ChunkX == MinChunk + Chunks - 1)
            {
                SampleCountX++;
            }
            if (ChunkZ == MinChunk + Chunks - 1)
            {
                SampleCountZ++;
            }
            for (int Z = 0; Z < SampleCountZ; Z++)
            {
                for (int X = 0; X < SampleCountX; X++)
                {
                    int GX = Cell(ChunkX, X);
                    int GZ = Cell(ChunkZ, Z);
                    float WorldX = ToWorld(GX);
                    float WorldZ = ToWorld(GZ);
                    float Height;
                    float Wet;
                    SampleClimate(WorldX, WorldZ, out Height, out Wet);
                    Heights[GX, GZ] = Height;
                    Moisture[GX, GZ] = Wet;
                    Picture[GZ * Global + GX] = LandColor(Height, Wet, 0f);
                }
            }
        }

        void FillForest(int Index)
        {
            ForestRecipe Recipe = ChunkForest[Index];
            Recipe.Seed = Seed + Index * 17;
            Recipe.Density = 0.7f;
            Recipe.MaxSlope = 0.62f;
            Recipe.MinHeight = -20f;
            Recipe.MaxHeight = Ocean.Level + (64f - Ocean.Level) * Slot.ElevationScale;
            Recipe.SetName = "CommonTree";
        }

        void EaseSeams()
        {
            int Step = Samples - 1;
            for (int E = Step; E < Global - 1; E += Step)
            {
                for (int Z = 1; Z < Global - 1; Z++)
                {
                    EaseSample(E, Z, -1, 0, 1, 0);
                }

                for (int X = 1; X < Global - 1; X++)
                {
                    EaseSample(X, E, 0, -1, 0, 1);
                }
            }
        }

        void EaseSample(int EX, int EZ, int LX, int LZ, int RX, int RZ)
        {
            float Here = Heights[EX + LX, EZ + LZ];
            float Edge = Heights[EX, EZ];
            float There = Heights[EX + RX, EZ + RZ];
            float Jump = (Edge - Here) - (There - Edge);
            if (Math.Abs(Jump) < 0.05f || Math.Abs(Jump) > 2.5f)
            {
                return;
            }

            float Mid = (There - Here) * 0.5f;
            Heights[EX + LX, EZ + LZ] = Edge - Mid;
            Heights[EX + RX, EZ + RZ] = Edge + Mid;
        }

        void WriteChunk(int Index)
        {
            int ChunkX = ChunkXOf(Index);
            int ChunkZ = ChunkZOf(Index);
            MapInfo Info = new MapInfo(new MapContainer(ChunkX + "_" + ChunkZ, null), null, null);
            Info.ChunkX = ChunkX;
            Info.ChunkZ = ChunkZ;
            Info.Kind = GroundKind.Heightmap;
            Info.Heights = TakeField(ChunkX, ChunkZ);
            Info.Water.AddRange(ChunkWater[Index]);
            Info.Forest = ChunkForest[Index];
            Info.Landmarks = new List<LandmarkHeader>();
            ChunkFile.Place(Slot, Info);
            Structures.Attach(Info);
            foreach (BuildingItem ActiveBuilding in ChunkBuildings[Index])
            {
                double OriginX = Info.MapMapContainer.OffsetX + ActiveBuilding.Position.X;
                double OriginY = Info.MapMapContainer.OffsetY + ActiveBuilding.Position.Y;
                Structure Owner = Structures.CreateWild(Info, OriginX, OriginY);
                ActiveBuilding.Position = new Vector3(0f, 0f, ActiveBuilding.Position.Z);
                Structures.Add(Owner, ActiveBuilding);
            }

            ChunkFile.Write(Slot, Info, true);
        }

        HeightField TakeField(int ChunkX, int ChunkZ)
        {
            // Allocate the final field once; Create would rebuild a flat mesh
            // immediately before this method replaces all of its samples.
            HeightField Field = new HeightField
            {
                SamplesX = Samples, SamplesZ = Samples, Spacing = Slot.Spacing,
                Heights = new float[Samples * Samples], Blends = new Vector4[Samples * Samples]
            };
            for (int Z = 0; Z < Field.SamplesZ; Z++)
            {
                for (int X = 0; X < Field.SamplesX; X++)
                {
                    int GX = Cell(ChunkX, X);
                    int GZ = Cell(ChunkZ, Z);
                    int At = Field.Index(X, Z);
                    float Height = Heights[GX, GZ];
                    float Wet = Moisture[GX, GZ];
                    float Slope = SlopeAt(GX, GZ);
                    Field.Heights[At] = Height;
                    Field.Blends[At] = Blend(Height, Wet, Slope);
                }
            }

            Field.Rebuild();
            return Field;
        }

        Vector4 Blend(float Height, float Wet, float Slope)
        {
            Height = Ocean.Level + (Height - Ocean.Level) / Slot.ElevationScale;
            float Snow = Fade(Height, 26f, 46f);
            float Rock = Fade(Slope, 0.22f, 0.7f) * (1f - Snow);
            float Dry = 1f - Fade(Wet, 0.3f, 0.62f);
            float Cover = 1f - Snow - Rock;
            if (Cover < 0f)
            {
                Cover = 0f;
            }

            float Dirt = Cover * Dry;
            float Grass = Cover * (1f - Dry);
            float Beach = (1f - Fade(Height, Ocean.Level + 0.3f, Ocean.Level + 4.5f)) * (1f - Fade(Slope, 0.1f, 0.38f));
            Beach *= 1f - Snow;
            Grass *= 1f - Beach;
            Dirt = Dirt * (1f - Beach) + Cover * Beach;
            float Sum = Grass + Dirt + Rock + Snow;
            if (Sum < 0.001f)
            {
                return new Vector4(1f, 0f, 0f, 0f);
            }

            return new Vector4(Grass / Sum, Dirt / Sum, Rock / Sum, Snow / Sum);
        }

        Color LandColor(float Height, float Wet, float Slope)
        {
            Vector4 Ink = Blend(Height, Wet, Slope);
            float Red = 62f * Ink.X + 150f * Ink.Y + 120f * Ink.Z + 236f * Ink.W;
            float Green = 130f * Ink.X + 118f * Ink.Y + 122f * Ink.Z + 240f * Ink.W;
            float Blue = 54f * Ink.X + 64f * Ink.Y + 118f * Ink.Z + 244f * Ink.W;
            return new Color((int)Red, (int)Green, (int)Blue);
        }

        Vector3 WorldAt(int X, int Z)
        {
            return new Vector3(ToWorld(X), ToWorld(Z), Heights[X, Z]);
        }

        float SampleWorld(float X, float Y)
        {
            float GX = MathHelper.Clamp((X - MinChunk * Slot.ChunkSize) / Slot.Spacing, 0f, Global - 1);
            float GZ = MathHelper.Clamp((Y - MinChunk * Slot.ChunkSize) / Slot.Spacing, 0f, Global - 1);
            int IX = Math.Min((int)GX, Global - 2), IZ = Math.Min((int)GZ, Global - 2);
            float TX = GX - IX, TZ = GZ - IZ;
            if (TX + TZ <= 1f)
            {
                return Heights[IX, IZ] + (Heights[IX + 1, IZ] - Heights[IX, IZ]) * TX + (Heights[IX, IZ + 1] - Heights[IX, IZ]) * TZ;
            }
        
            return Heights[IX + 1, IZ + 1] + (Heights[IX, IZ + 1] - Heights[IX + 1, IZ + 1]) * (1f - TX) + (Heights[IX + 1, IZ] - Heights[IX + 1, IZ + 1]) * (1f - TZ);
        }

        float SlopeAt(int X, int Z)
        {
            float Left = Heights[Math.Max(0, X - 1), Z];
            float Right = Heights[Math.Min(Global - 1, X + 1), Z];
            float Down = Heights[X, Math.Max(0, Z - 1)];
            float Up = Heights[X, Math.Min(Global - 1, Z + 1)];
            return (float)Math.Sqrt((Right - Left) * (Right - Left) + (Up - Down) * (Up - Down)) / (Slot.Spacing * 2f);
        }

        void SampleClimate(float WorldX, float WorldZ, out float Height, out float Wet)
        {
            float Ox = (Seed & 4095) * 0.37f;
            float Oz = ((Seed >> 12) & 4095) * 0.37f;
            float X = WorldX * LandScale + Ox;
            float Z = WorldZ * LandScale + Oz;
            float WarpX = Simplex.Noise(X * 0.00028f, Z * 0.00028f);
            float WarpZ = Simplex.Noise(X * 0.00028f + 40f, Z * 0.00028f + 11f);
            float SX = X + WarpX * 420f;
            float SZ = Z + WarpZ * 420f;
            float Broad = Simplex.Noise(SX * 0.00016f, SZ * 0.00016f);
            float Isles = Simplex.Noise(SX * 0.00055f + 19f, SZ * 0.00055f);
            float Land = Fade(Broad * 0.75f + Isles * 0.25f, -0.18f, 0.4f);
            float Hills = Fbm(SX, SZ, 5, 0.0007f);
            float RidgeMask = Fade(Simplex.Noise(SX * 0.00036f + 17f, SZ * 0.00036f), 0.05f, 0.62f);
            float Peaks = Ridged(SX + 25f, SZ - 13f, 4, 0.00105f);
            float Detail = Fbm(SX + 90f, SZ + 15f, 3, 0.0034f);
            float Inland = Math.Max(Ocean.Level + 1.4f, 16f + Hills * 30f + Detail * 7f + RidgeMask * Peaks * 38f);
            float Open = 1f - Land;
            float Bed = Ocean.Level - 1.8f - Open * 16f;
            float Shore = Fade(Land, 0.46f, 0.72f);
            Height = Bed + (Inland - Bed) * Shore;
            Height = Ocean.Level + (Height - Ocean.Level) * Slot.ElevationScale;
            float Rain = Fbm(SX + 220f, SZ - 80f, 4, 0.00042f) * 0.5f + 0.5f;
            Wet = Rain * (0.4f + 0.6f * Land) * (1f - RidgeMask * 0.45f);
            if (Wet < 0f)
            {
                Wet = 0f;
            }

            if (Wet > 1f)
            {
                Wet = 1f;
            }
        }

        static float Fade(float Value, float Edge0, float Edge1)
        {
            float Span = Edge1 - Edge0;
            if (Span < 0.0001f)
            {
                if (Value >= Edge1)
                {
                    return 1f;
                }
                else
                {
                    return 0f;
                }
            }

            float T = (Value - Edge0) / Span;
            if (T < 0f)
            {
                T = 0f;
            }

            if (T > 1f)
            {
                T = 1f;
            }

            return T * T * (3f - 2f * T);
        }

        static float Fbm(float X, float Z, int Octaves, float Frequency)
        {
            float Sum = 0f;
            float Amp = 1f;
            float Norm = 0f;
            for (int I = 0; I < Octaves; I++)
            {
                Sum += Simplex.Noise(X * Frequency, Z * Frequency) * Amp;
                Norm += Amp;
                Amp *= 0.5f;
                Frequency *= 2.03f;
            }

            if (Norm > 0f)
            {
                return Sum / Norm;
            }
            else
            {
                return 0f;
            }
        }

        static float Ridged(float X, float Z, int Octaves, float Frequency)
        {
            float Sum = 0f;
            float Amp = 1f;
            float Norm = 0f;
            for (int I = 0; I < Octaves; I++)
            {
                float N = 1f - Math.Abs(Simplex.Noise(X * Frequency, Z * Frequency));
                N *= N;
                Sum += N * Amp;
                Norm += Amp;
                Amp *= 0.5f;
                Frequency *= 2.07f;
            }

            if (Norm > 0f)
            {
                return Sum / Norm;
            }
            else
            {
                return 0f;
            }
        }

        void Relax()
        {
            float[] ArrayNext = new float[Global * Global];
            float Limit = Slot.Spacing * 0.42f;
            for (int P = 0; P < 4; P++)
            {
                for (int Z = 0; Z < Global; Z++)
                {
                    for (int X = 0; X < Global; X++)
                    {
                        int At = Z * Global + X;
                        if (WaterCells != null && WaterCells[At])
                        {
                            ArrayNext[At] = Heights[X, Z];
                            continue;
                        }

                        float Height = Heights[X, Z];
                        if (X > 0)
                        {
                            Height = Math.Min(Height, Heights[X - 1, Z] + Limit);
                        }

                        if (X + 1 < Global)
                        {
                            Height = Math.Min(Height, Heights[X + 1, Z] + Limit);
                        }

                        if (Z > 0)
                        {
                            Height = Math.Min(Height, Heights[X, Z - 1] + Limit);
                        }

                        if (Z + 1 < Global)
                        {
                            Height = Math.Min(Height, Heights[X, Z + 1] + Limit);
                        }

                        ArrayNext[Z * Global + X] = Height;
                    }
                }

                for (int Z = 0; Z < Global; Z++)
                {
                    for (int X = 0; X < Global; X++)
                    {
                        Heights[X, Z] = ArrayNext[Z * Global + X];
                    }
                }
            }
        }

        void Recolor()
        {
            for (int Z = 0; Z < Global; Z++)
            {
                for (int X = 0; X < Global; X++)
                {
                    int At = Z * Global + X;
                    if (Heights[X, Z] < Ocean.Level)
                    {
                        Picture[At] = new Color(28, 78, 148);
                    }
                    else if (WaterCells != null && WaterCells[At])
                    {
                        Picture[At] = new Color(40, 90, 170);
                    }
                    else
                    {
                        Picture[At] = LandColor(Heights[X, Z], Moisture[X, Z], SlopeAt(X, Z));
                    }
                }
            }
        }

        void WritePicture()
        {
            Png.Write(Slot.MinimapPath, Global, Global, Picture);
        }

        static int Hash(int A, int B)
        {
            int N = A * 374761393 + B * 668265263;
            N = (N ^ (N >> 13)) * 1274126177;
            return N & int.MaxValue;
        }
    }

}
