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
        Vector2 CoastOffset;
        Vector2 HillOffset;
        Vector2 RidgeOffset;
        Vector2 RainOffset;
        GenerationSettings Settings;
        // A preview stops after the water and only marks where the villages and regions would go. It never writes a save.
        bool PreviewOnly;
        // The land and water picture before the preview marked its villages, so changed settings can mark them again.
        Color[] ArrayLandPicture;
        public string PreviewSummary = "";
        // Stops after the villages and keeps everything in memory, so a region of the open world can be rebuilt from it.
        bool KeepsInMemory;
        TownBook GeneratedBook;
        // Where the snow starts on the summits of a great world, and how much higher the ground is all white, before they are scaled to the world.
        const float SnowLine = 44f;
        const float SnowDepthToWhite = 12f;
        // The roads BuildCities laid, copied before the open world's roads are reloaded.
        readonly List<Vector2[]> ListGeneratedRoutes;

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

        public static WorldGenerator Begin(WorldSize Size, GenerationSettings Settings)
        {
            return Begin(Environment.TickCount, Size, Settings);
        }

        // Generates a new save from the seed.
        public static WorldGenerator Begin(int Seed, WorldSize Size, GenerationSettings Settings)
        {
            return Setup(WorldSlot.CreateGenerated(), Seed, Size, Settings);
        }

        // Builds the land and water of the seed in memory and marks the villages and regions the settings would generate.
        public static WorldGenerator BeginPreview(int Seed, WorldSize Size, GenerationSettings Settings)
        {
            WorldGenerator Generator = Setup(new WorldSlot(), Seed, Size, Settings);
            Generator.PreviewOnly = true;
            return Generator;
        }

        // Builds the whole world in memory, villages included, without writing a save.
        public static WorldGenerator BeginInMemory(int Seed, WorldSize Size, GenerationSettings Settings)
        {
            WorldGenerator Generator = Setup(new WorldSlot(), Seed, Size, Settings);
            Generator.KeepsInMemory = true;
            return Generator;
        }

        static WorldGenerator Setup(WorldSlot Slot, int Seed, WorldSize Size, GenerationSettings Settings)
        {
            WorldGenerator Generator = new WorldGenerator();
            Generator.SetSeed(Seed);
            Generator.ChangeSettings(Settings);
            Generator.Chunks = Size.Chunks;
            Generator.MinChunk = -Size.Chunks / 2;
            Generator.Slot = Slot;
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
                if (Cursor == 0 && !PreviewOnly)
                {
                    CheckHousesAhead();
                }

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
                if (Cursor >= Chunks * Chunks && PreviewOnly)
                {
                    MarkPreviewTowns();
                    StepPhase = Phase.Done;
                    Status = "Preview";
                    return true;
                }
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

            if (StepPhase == Phase.City && KeepsInMemory)
            {
                BuildCities();
                ListGeneratedRoutes.AddRange(RoadRibbon.GeneratedRoutes);
                Status = "Done";
                StepPhase = Phase.Done;
                return true;
            }
            if (StepPhase == Phase.City)
            {
                BuildCities();
                Status = "Cities";
                StepPhase = Phase.Write;
                Cursor = 0;
                PictureDirty = true;
                return false;
            }

            WriteChunk(Cursor);
            Status = "Save " + (Cursor + 1).ToString() + "/" + (Chunks * Chunks).ToString();
            Cursor++;
            if (Cursor >= Chunks * Chunks)
            {
                StructureFile.Save(Slot, Structures, null);
                LotFile.Save(Slot, Lots);
                WriteHorizon();
                WritePicture();
                Slot.Write();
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

        // Uses these settings from now on. A finished preview marks its villages again at once.
        public void ChangeSettings(GenerationSettings Settings)
        {
            this.Settings = Settings.Copy();
            HouseSpacing = Settings.LotWidth;
            StreetGap = Settings.Setback;
            if (PreviewOnly && StepPhase == Phase.Done)
            {
                MarkPreviewTowns();
            }
        }

        public bool IsDone()
        {
            return StepPhase == Phase.Done;
        }

        public LotWorld GetLots()
        {
            return Lots;
        }

        public TownBook GetTownBook()
        {
            return GeneratedBook;
        }

        public List<Vector2[]> GetRoutes()
        {
            return ListGeneratedRoutes;
        }

        // The generated ground height and paint at the sample nearest this world point. Returns false outside the generated map.
        public bool GetGround(double WorldX, double WorldY, out float Height, out Vector4 Blend)
        {
            Height = 0f;
            Blend = Vector4.Zero;
            double Left = MinChunk * Slot.ChunkSize;
            double Right = Left + (Global - 1) * Slot.Spacing;
            if (WorldX < Left || WorldY < Left || WorldX > Right || WorldY > Right)
            {
                return false;
            }
            int X = FromWorld(Convert.ToSingle(WorldX));
            int Z = FromWorld(Convert.ToSingle(WorldY));
            Height = Heights[X, Z];
            Blend = GroundPaint(X, Z);
            return true;
        }

        // The loose road tiles, bridge parts and props a save would store as one-piece wild structures, with their world origin.
        public void AddWildPieces(List<GeneratedWildPiece> ListPieces)
        {
            for (int C = 0; C < ChunkBuildings.Length; C++)
            {
                double OffsetX = ChunkXOf(C) * Slot.ChunkSize;
                double OffsetY = ChunkZOf(C) * Slot.ChunkSize;
                foreach (BuildingItem LoosePiece in ChunkBuildings[C])
                {
                    ListPieces.Add(new GeneratedWildPiece(LoosePiece, OffsetX + LoosePiece.Position.X, OffsetY + LoosePiece.Position.Y, RoadTile.IsTile(LoosePiece)));
                }
            }
        }

        public bool IsPreviewReady()
        {
            return PreviewOnly && StepPhase == Phase.Done;
        }

        // Paints the region borders and each village's reach over the land picture, in its region's color.
        void MarkPreviewTowns()
        {
            if (ArrayLandPicture == null)
            {
                ArrayLandPicture = new Color[Picture.Length];
                Array.Copy(Picture, ArrayLandPicture, Picture.Length);
            }
            else
            {
                Array.Copy(ArrayLandPicture, Picture, Picture.Length);
            }

            List<Vector2> ListSites = new List<Vector2>();
            List<float> ListTownRadii = new List<float>();
            PlanTownSites(ListSites, ListTownRadii);
            VillageRegions Regions = new VillageRegions(ListSites, GetMarketTown(ListSites.Count), Settings);
            for (int Z = 0; Z + 1 < Global; Z++)
            {
                for (int X = 0; X + 1 < Global; X++)
                {
                    VillageTheme Here = Regions.At(new Vector2(ToWorld(X), ToWorld(Z)));
                    if (Here != Regions.At(new Vector2(ToWorld(X + 1), ToWorld(Z))) || Here != Regions.At(new Vector2(ToWorld(X), ToWorld(Z + 1))))
                    {
                        Picture[Z * Global + X] = Color.White;
                    }
                }
            }

            List<int> ListTownsByTheme = new List<int>();
            ListTownsByTheme.Add(0);
            ListTownsByTheme.Add(0);
            ListTownsByTheme.Add(0);
            for (int S = 0; S < ListSites.Count; S++)
            {
                VillageTheme Theme = Regions.At(ListSites[S]);
                ListTownsByTheme[Convert.ToInt32(Theme)]++;
                PaintDisc(ListSites[S], ListTownRadii[S], GetThemeColor(Theme));
                PaintDisc(ListSites[S], Math.Max(Slot.Spacing * 2f, ListTownRadii[S] * .25f), Color.Black);
            }
            PreviewSummary = ListSites.Count + " of " + Settings.TownCount + " villages fit: " + ListTownsByTheme[Convert.ToInt32(VillageTheme.Tavern)] + " tavern, "
                + ListTownsByTheme[Convert.ToInt32(VillageTheme.Abandoned)] + " abandoned, " + ListTownsByTheme[Convert.ToInt32(VillageTheme.Demonic)] + " demonic";
            PictureDirty = true;
        }

        static Color GetThemeColor(VillageTheme Theme)
        {
            switch (Theme)
            {
                case VillageTheme.Abandoned:
                    return new Color(214, 182, 96);

                case VillageTheme.Demonic:
                    return new Color(196, 56, 64);

                default:
                    return new Color(96, 168, 230);
            }
        }

        internal void ReleasePreview()
        {
            if (Live != null)
            {
                Live.Dispose();
                Live = null;
            }
        }

        internal void Cancel()
        {
            ReleasePreview();
            if (StepPhase != Phase.Done && Directory.Exists(Slot.Folder))
            {
                Directory.Delete(Slot.Folder, true);
                Directory.Delete(Path.GetDirectoryName(Slot.Folder));
            }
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
                float Ground = ActiveBuilding.Position.Z;
                if (RoadTile.IsTile(ActiveBuilding))
                {
                    Ground = SampleWorld((float)OriginX, (float)OriginY);
                }
                ActiveBuilding.Position = new Vector3(0f, 0f, Ground);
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
                    Field.Heights[At] = Heights[GX, GZ];
                    Field.Blends[At] = GroundPaint(GX, GZ);
                }
            }

            Field.Rebuild();
            return Field;
        }

        void WriteHorizon()
        {
            float Origin = MinChunk * Slot.ChunkSize;
            float Span = Chunks * Slot.ChunkSize;
            float[] ArrayHeights = HorizonSheet.Downsample(Heights, Global, Origin, Slot.Spacing, Span, out int Count, out float Step);
            Color[] ArrayPaint = new Color[ArrayHeights.Length];
            for (int Z = 0; Z < Count; Z++)
            {
                float GridZ = MathHelper.Clamp(Z * Step / Slot.Spacing, 0f, Global - 1);
                int Row = Math.Min(Convert.ToInt32(Math.Floor(GridZ)), Global - 2);
                for (int X = 0; X < Count; X++)
                {
                    float GridX = MathHelper.Clamp(X * Step / Slot.Spacing, 0f, Global - 1);
                    int Column = Math.Min(Convert.ToInt32(Math.Floor(GridX)), Global - 2);
                    Vector4 North = Vector4.Lerp(GroundPaint(Column, Row), GroundPaint(Column + 1, Row), GridX - Column);
                    Vector4 South = Vector4.Lerp(GroundPaint(Column, Row + 1), GroundPaint(Column + 1, Row + 1), GridX - Column);
                    ArrayPaint[Z * Count + X] = new Color(Vector4.Lerp(North, South, GridZ - Row));
                }
            }
            float[] ArrayWater = new float[ArrayHeights.Length];
            byte[] ArrayLook = new byte[ArrayHeights.Length];
            int LastChunk = MinChunk + Chunks - 1;
            for (int Z = 0; Z < Count; Z++)
            {
                float WorldZ = Origin + Z * Step;
                int ChunkZ = Math.Clamp(Convert.ToInt32(Math.Floor(WorldZ / Slot.ChunkSize)), MinChunk, LastChunk);
                for (int X = 0; X < Count; X++)
                {
                    float WorldX = Origin + X * Step;
                    int ChunkX = Math.Clamp(Convert.ToInt32(Math.Floor(WorldX / Slot.ChunkSize)), MinChunk, LastChunk);
                    List<WaterVolume> ListWater = ChunkWater[(ChunkZ - MinChunk) * Chunks + ChunkX - MinChunk];
                    int Sample = Z * Count + X;
                    Vector2 Local = new Vector2(WorldX - ChunkX * Slot.ChunkSize, WorldZ - ChunkZ * Slot.ChunkSize);
                    ArrayWater[Sample] = HorizonSheet.WaterLevelAt(ListWater, Local.X, Local.Y, ArrayHeights[Sample]);
                    ArrayLook[Sample] = Convert.ToByte(HorizonSheet.WaterLookAt(ListWater, Local.X, Local.Y, ArrayHeights[Sample]));
                }
            }

            HorizonSheet.Save(Slot, Count, Count, Origin, Origin, Step, Step, ArrayHeights, ArrayPaint, ArrayWater, ArrayLook, new List<FinerGround>());
        }

        Vector4 GroundPaint(int X, int Z)
        {
            return Blend(Math.Min(Heights[X, Z], GetHighestSnowlessGround(X, Z)), Moisture[X, Z], SlopeAt(X, Z));
        }

        // A village keeps the snow off its ground, and the summits around it whiten over a few meters.
        float GetHighestSnowlessGround(int X, int Z)
        {
            const float WhiteningDistance = 8f * PracticeMath.UnitsPerMeter;
            if (GeneratedBook == null || Heights[X, Z] <= GetSnowLine())
            {
                return float.MaxValue;
            }

            float Whiteness = 1f;
            foreach (TownRecord Town in GeneratedBook.Towns)
            {
                float Distance = Vector2.Distance(new Vector2(ToWorld(X), ToWorld(Z)), new Vector2(Town.X, Town.Z)) - Town.Radius;
                Whiteness = Math.Min(Whiteness, MathHelper.Clamp(Distance / WhiteningDistance, 0f, 1f));
            }

            if (Whiteness == 1f)
            {
                return float.MaxValue;
            }

            return GetSnowLine() + SnowDepthToWhite * Slot.ElevationScale * Whiteness;
        }

        // Where the snow starts. A small world is all lowlands: its highest hills are a few meters high, and stay green.
        float GetSnowLine()
        {
            const float LowestSnow = 40f * PracticeMath.UnitsPerMeter;

            return Ocean.Level + Math.Max(LowestSnow, (SnowLine - Ocean.Level) * Slot.ElevationScale);
        }

        Vector4 Blend(float Height, float Wet, float Slope)
        {
            float Snow = Fade(Height, GetSnowLine(), GetSnowLine() + SnowDepthToWhite * Slot.ElevationScale);
            Height = Ocean.Level + (Height - Ocean.Level) / Slot.ElevationScale;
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

        void SetSeed(int WorldSeed)
        {
            Seed = WorldSeed;
            CoastOffset = TerrainOffset(0);
            HillOffset = TerrainOffset(2);
            RidgeOffset = TerrainOffset(4);
            RainOffset = TerrainOffset(6);
        }

        Vector2 TerrainOffset(int Layer)
        {
            return new Vector2(Hash(Seed, Layer) % 262144 - 131072, Hash(Seed, Layer + 1) % 262144 - 131072);
        }

        void SampleClimate(float WorldX, float WorldZ, out float Height, out float Wet)
        {
            float X = WorldX * LandScale;
            float Z = WorldZ * LandScale;
            float WarpX = Simplex.Noise((X + CoastOffset.X) * 0.00028f, (Z + CoastOffset.Y) * 0.00028f);
            float WarpZ = Simplex.Noise((X + CoastOffset.X) * 0.00028f + 40f, (Z + CoastOffset.Y) * 0.00028f + 11f);
            float SX = X + WarpX * 420f;
            float SZ = Z + WarpZ * 420f;
            float Broad = Simplex.Noise((SX + CoastOffset.X) * 0.00016f, (SZ + CoastOffset.Y) * 0.00016f);
            float Isles = Simplex.Noise((SX + CoastOffset.X) * 0.00055f + 19f, (SZ + CoastOffset.Y) * 0.00055f);
            float Land = Fade(Broad * 0.75f + Isles * 0.25f, -0.18f, 0.4f);
            float Hills = Fbm(SX + HillOffset.X, SZ + HillOffset.Y, 5, 0.0007f);
            float RidgeMask = Fade(Simplex.Noise((SX + RidgeOffset.X) * 0.00036f + 17f, (SZ + RidgeOffset.Y) * 0.00036f), 0.05f, 0.62f);
            float Peaks = Ridged(SX + RidgeOffset.X + 25f, SZ + RidgeOffset.Y - 13f, 4, 0.00105f);
            float Detail = Fbm(SX + HillOffset.X + 90f, SZ + HillOffset.Y + 15f, 3, 0.0034f);
            float Inland = Math.Max(Ocean.Level + 1.4f, 16f + Hills * 30f + Detail * 7f + RidgeMask * Peaks * 38f);
            float Open = 1f - Land;
            float Bed = Ocean.Level - 1.8f - Open * 16f;
            float Shore = Fade(Land, 0.46f, 0.72f);
            Height = Bed + (Inland - Bed) * Shore;
            Height = Ocean.Level + (Height - Ocean.Level) * Slot.ElevationScale;
            float Rain = Fbm(SX + RainOffset.X, SZ + RainOffset.Y, 4, 0.00042f) * 0.5f + 0.5f;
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
