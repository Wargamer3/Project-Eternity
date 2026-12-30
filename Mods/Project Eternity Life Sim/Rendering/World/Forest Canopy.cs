using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class ForestCanopy
    {
        // The cache is derived from chunk data. Each record describes an actual planted tree.
        const int Format = 13;
        const int Magic = 0x3143464C;
        // How much a tree darkens the ground of its cell, per squared height. Set so the average tree of real size shades as the
        // smaller trees of the first forest did.
        const float ShadePerSquaredHeight = 0.00000028f;
        public const int TileSize = 4096;
        public const float DefaultRoofStart = 4600f;
        public const float DefaultRoofEnd = 8800f;
        // Where the canopy roof starts to replace the trees' impostors, and where it has replaced them all. The roof is made to be seen from
        // above: a world watched from the ground moves it farther before it opens, and gives the defaults back when it closes.
        public static float RoofStart = DefaultRoofStart;
        public static float RoofEnd = DefaultRoofEnd;
        // The same for the land of an open dungeon floor, where people walk: farther than nearly all of it.
        const float LandRoofStart = 40000f;
        const float LandRoofEnd = 52000f;
        // How deep the scene draws. Past it, the horizon draws the trees and the roofs with its own projection.
        public const float SceneDepth = 9650f;
        const float HorizonReach = 56000f;
        // How many frames a roof stays after the last pass that drew it.
        const int RoofFrames = 1800;
        // The light left on the ground under the densest crowns.
        public const float DeepestGroundShade = 0.54f;
        struct Tree
        {
            public Vector3 Feet;
            public float Height;
            public int Model;
        }

        sealed class ForestTile
        {
            // The tile's place across the ground, in tiles.
            public readonly int TileX;
            public readonly int TileZ;
            public List<Tree> ListTrees;
            public BoundingBox Bounds;
            public ForestRoof Roof;
            public bool Queued;
            public int LastUse;
            public readonly float[] ArrayShade;
            // The tile's trees by model in sets the forest cull draws, built when the trees first come within reach, or null.
            public List<ForestTreeSet> ListTreeSets;

            public ForestTile(int TileX, int TileZ)
            {
                this.TileX = TileX;
                this.TileZ = TileZ;
                ArrayShade = new float[64];
                ListTrees = new List<Tree>();
                Bounds = new BoundingBox(new Vector3(float.MaxValue), new Vector3(float.MinValue));
            }
        }

        sealed class RoofPreparation
        {
            public readonly ForestTile Tile;
            public readonly ForestRoof Roof;
            public readonly List<List<Tree>> ListNeighbors;
            private readonly ForestCrownFrame[] ArrayFrames;
            public Task Work;
            public volatile bool Obsolete;

            public RoofPreparation(ForestTile Tile, int X, int Z, ForestCrownFrame[] ArrayFrames)
            {
                this.Tile = Tile;
                this.ArrayFrames = ArrayFrames;
                Roof = new ForestRoof(new Vector2(X * TileSize, Z * TileSize), TileSize);
                ListNeighbors = new List<List<Tree>>(9);
                for (int R = Z - 1; R <= Z + 1; R++)
                {
                    for (int C = X - 1; C <= X + 1; C++)
                    {
                        if (DicTiles.TryGetValue(WorldStream.Key(C, R), out ForestTile Neighbor))
                        {
                            ListNeighbors.Add(Neighbor.ListTrees);
                        }
                    }
                }
            }

            public void Build()
            {
                if (Obsolete)
                {
                    return;
                }

                // Each list is a snapshot. An edit replaces the list on the render thread.
                RoofBuilder.Clear();
                foreach (List<Tree> Neighbor in ListNeighbors)
                {
                    foreach (Tree Crown in Neighbor)
                    {
                        int Model = Math.Clamp(Crown.Model, 0, ArrayFrames.Length - 1);
                        Roof.AddCrown(RoofBuilder, Crown.Feet, Crown.Height, ArrayFrames[Model].ArrayCrownProfile, ArrayFrames[Model].CrownCenter, Model);
                    }
                }
                Roof.BuildSurface(RoofBuilder, ArrayFrames);
            }
        }

        sealed class SavedPlacements
        {
            public readonly bool SameTrees;

            public SavedPlacements(bool SameTrees)
            {
                this.SameTrees = SameTrees;
            }
        }

        static readonly ConditionalWeakTable<List<ScatterSpot>, SavedPlacements> ComparedPlacements;
        static readonly Dictionary<long, ForestTile> DicTiles;
        static ForestClearance Clearance;
        static WorldSlot Landscape;
        static Effect RoofEffect;
        // Every saved model's front, side and top impostor views, which the roof reads: color, and normals with exposure.
        static RenderTarget2D CrownColor;
        static RenderTarget2D CrownNormal;
        // The models the saved trees name by number, and the ones the views above were copied from.
        static readonly SavedTreeModels SavedModels;
        static string[] ArrayWarmedModels;
        static LifeSimForestModel[] ArrayTreeModels;
        static ForestCrownFrame[] ArrayCrownFrames;
        static readonly List<ForestTile> ListResident;
        // The tiles holding tree sets.
        static readonly List<ForestTile> ListTreeResident;
        static readonly List<ForestTile> ListVisible;
        static readonly List<Tree> ListSortedTrees;
        static readonly Dictionary<int, ForestTreeSet> DicTreeSetByModel;
        static readonly ForestRoof.Builder RoofBuilder;
        static readonly ConcurrentExclusiveSchedulerPair RoofScheduler;
        static readonly Queue<RoofPreparation> PendingRoofs;
        const int MaximumPendingRoofs = 12;
        static int RoofFrame;
        // The ground shade of every tile's cells, for the far ground, with a cell of open ground around them. Built again after a load.
        static Texture2D ShadeTexture;
        static Vector4 ShadeFrame;
        static bool ShadeStale;

        static ForestCanopy()
        {
            ComparedPlacements = new ConditionalWeakTable<List<ScatterSpot>, SavedPlacements>();
            ListResident = new List<ForestTile>();
            ListTreeResident = new List<ForestTile>();
            ListVisible = new List<ForestTile>();
            ListSortedTrees = new List<Tree>();
            DicTreeSetByModel = new Dictionary<int, ForestTreeSet>();
            RoofBuilder = new ForestRoof.Builder();
            RoofScheduler = new ConcurrentExclusiveSchedulerPair(TaskScheduler.Default, 1);
            PendingRoofs = new Queue<RoofPreparation>();
            DicTiles = new Dictionary<long, ForestTile>();
            SavedModels = new SavedTreeModels();
        }

        public static bool Grows(ForestRecipe Recipe, float Height, float Slope)
        {
            return Recipe != null && Recipe.HasTrees && Slope <= Recipe.MaxSlope && Height >= Recipe.MinHeight && Height <= Recipe.MaxHeight && Height >= Ocean.Level + 0.8f;
        }

        static int Cell(float Position, float Size)
        {
            return Convert.ToInt32(Math.Floor(Position / Size));
        }

        internal static void AddBorderTrunks(Vector2 Origin, Vector2 Span, float Reach, List<Vector2> ListTrunks)
        {
            Vector2 Min = Origin - new Vector2(Reach);
            Vector2 Max = Origin + Span + new Vector2(Reach);
            for (int Z = Cell(Min.Y, TileSize); Z <= Cell(Max.Y, TileSize); Z++)
            {
                for (int X = Cell(Min.X, TileSize); X <= Cell(Max.X, TileSize); X++)
                {
                    if (!DicTiles.TryGetValue(WorldStream.Key(X, Z), out ForestTile Tile))
                    {
                        continue;
                    }
                    foreach (Tree Planted in Tile.ListTrees)
                    {
                        Vector2 Local = new Vector2(Planted.Feet.X, Planted.Feet.Z) - Origin;
                        if (Local.X >= 0f && Local.Y >= 0f && Local.X < Span.X && Local.Y < Span.Y)
                        {
                            continue;
                        }
                        if (Vector2.DistanceSquared(Local, Vector2.Clamp(Local, Vector2.Zero, Span)) <= Reach * Reach)
                        {
                            ListTrunks.Add(Local);
                        }
                    }
                }
            }
        }

        static void Store(Tree Planted)
        {
            int TileX = Cell(Planted.Feet.X, TileSize);
            int TileZ = Cell(Planted.Feet.Z, TileSize);
            // Adjacent tiles also own the part of a crown that overhangs their boundary.
            float Margin = Planted.Height + TileSize / 64f;
            Vector3 Extent = new Vector3(Planted.Height);
            for (int Z = Cell(Planted.Feet.Z - Margin, TileSize); Z <= Cell(Planted.Feet.Z + Margin, TileSize); Z++)
            {
                for (int X = Cell(Planted.Feet.X - Margin, TileSize); X <= Cell(Planted.Feet.X + Margin, TileSize); X++)
                {
                    long Key = WorldStream.Key(X, Z);
                    if (!DicTiles.TryGetValue(Key, out ForestTile Tile))
                    {
                        Tile = new ForestTile(X, Z);
                        DicTiles.Add(Key, Tile);
                    }
                    Tile.Bounds.Min = Vector3.Min(Tile.Bounds.Min, Planted.Feet - Extent);
                    Tile.Bounds.Max = Vector3.Max(Tile.Bounds.Max, Planted.Feet + Extent * 2f);
                    if (X == TileX && Z == TileZ)
                    {
                        Tile.ListTrees.Add(Planted);
                        int Column = Cell(Planted.Feet.X - X * TileSize, TileSize / 8);
                        int Row = Cell(Planted.Feet.Z - Z * TileSize, TileSize / 8);
                        Tile.ArrayShade[Row * 8 + Column] += Planted.Height * Planted.Height * ShadePerSquaredHeight;
                    }
                }
            }
        }

        // The trees of a chunk that is not of the map, in its own coordinates.
        public static void AddTrees(Vector2 ChunkCorner, List<ScatterSpot> ListPlanted)
        {
            foreach (ScatterSpot PlantedSpot in ListPlanted)
            {
                Tree Planted = new Tree();
                Planted.Feet = new Vector3(ChunkCorner.X + PlantedSpot.Position.X, PlantedSpot.Position.Z, ChunkCorner.Y + PlantedSpot.Position.Y);
                Planted.Height = PlantedSpot.Height;
                Planted.Model = SavedModels.GetNumber(PlantedSpot.Model);
                Store(Planted);
            }

            ShadeStale = true;
        }

        // Every tree between two corners goes, with those of the tiles their crowns hang over.
        public static void RemoveTiles(Vector2 Min, Vector2 Max)
        {
            for (int P = PendingRoofs.Count; P > 0; P--)
            {
                RoofPreparation Pending = PendingRoofs.Dequeue();
                if (IsTileWithin(Pending.Tile, Min, Max))
                {
                    Pending.Obsolete = true;
                }
                else
                {
                    PendingRoofs.Enqueue(Pending);
                }
            }

            foreach (ForestTile RemovedTile in new List<ForestTile>(DicTiles.Values))
            {
                if (!IsTileWithin(RemovedTile, Min, Max))
                {
                    continue;
                }

                if (ListResident.Remove(RemovedTile))
                {
                    RemovedTile.Roof.Dispose();
                    RemovedTile.Roof = null;
                }

                if (ListTreeResident.Remove(RemovedTile))
                {
                    ReleaseTreeSets(RemovedTile);
                }

                DicTiles.Remove(WorldStream.Key(RemovedTile.TileX, RemovedTile.TileZ));
            }

            ListVisible.Clear();
            ShadeStale = true;
        }

        static bool IsTileWithin(ForestTile Tile, Vector2 Min, Vector2 Max)
        {
            return Tile.TileX >= Cell(Min.X, TileSize) - 1 && Tile.TileX <= Cell(Max.X, TileSize) + 1 && Tile.TileZ >= Cell(Min.Y, TileSize) - 1 && Tile.TileZ <= Cell(Max.Y, TileSize) + 1;
        }

        internal static bool TreeSiteOccupied(MapInfo Chunk, Vector2 Site, float LocalX, float LocalZ)
        {
            if (Chunk.TerrainSlot != null && Chunk.TerrainSlot == Landscape)
            {
                return Clearance.Occupied(Site);
            }

            return StructureWorld.CoversGround(Chunk, LocalX, LocalZ, ForestClearance.TreeMargin);
        }

        // Whether a road tile, a bridge or another piece built outside the lots stands here, read or not. The forest of the open world keeps them all.
        internal static bool IsWildPieceAt(MapInfo Chunk, float LocalX, float LocalZ)
        {
            if (Chunk.TerrainSlot == null || Chunk.TerrainSlot != Landscape)
            {
                return false;
            }

            return Clearance.Occupied(StructureWorld.OriginOf(Chunk) + new Vector2(LocalX, LocalZ));
        }

        internal static void RefreshEditedTrees(MapInfo Chunk)
        {
            if (Landscape == null || Chunk.TerrainSlot != Landscape || Clearance == null)
            {
                return;
            }
            Vector2 Start = new Vector2(Chunk.ChunkX, Chunk.ChunkZ) * Landscape.ChunkSize;
            Vector2 End = Start + new Vector2(Landscape.ChunkSize);
            // Roof workers retain the previous lists while the render thread replaces the tile.
            bool Affected(ForestTile Tile)
            {
                return Tile.TileX >= Cell(Start.X, TileSize) - 1 && Tile.TileX <= Cell(End.X, TileSize) + 1
                    && Tile.TileZ >= Cell(Start.Y, TileSize) - 1 && Tile.TileZ <= Cell(End.Y, TileSize) + 1;
            }
            int PendingCount = PendingRoofs.Count;
            for (int Index = 0; Index < PendingCount; Index++)
            {
                RoofPreparation Pending = PendingRoofs.Dequeue();
                if (Affected(Pending.Tile))
                {
                    Pending.Obsolete = true;
                    Pending.Tile.Queued = false;
                }
                else
                {
                    PendingRoofs.Enqueue(Pending);
                }
            }
            for (int Index = ListResident.Count - 1; Index >= 0; Index--)
            {
                ForestTile Tile = ListResident[Index];
                if (Affected(Tile))
                {
                    Tile.Roof.Dispose();
                    Tile.Roof = null;
                    ListResident.RemoveAt(Index);
                }
            }
            for (int Z = Cell(Start.Y, TileSize); Z < MathF.Ceiling(End.Y / TileSize); Z++)
            {
                for (int X = Cell(Start.X, TileSize); X < MathF.Ceiling(End.X / TileSize); X++)
                {
                    if (!DicTiles.TryGetValue(WorldStream.Key(X, Z), out ForestTile Tile))
                    {
                        continue;
                    }
                    if (Tile.ListTreeSets != null)
                    {
                        ListTreeResident.Remove(Tile);
                        ReleaseTreeSets(Tile);
                    }
                    Tile.ListTrees = Tile.ListTrees.FindAll(Tree => Tree.Feet.X < Start.X || Tree.Feet.X >= End.X || Tree.Feet.Z < Start.Y || Tree.Feet.Z >= End.Y);
                    Array.Clear(Tile.ArrayShade, 0, Tile.ArrayShade.Length);
                    foreach (Tree Remaining in Tile.ListTrees)
                    {
                        int Column = Cell(Remaining.Feet.X - X * TileSize, TileSize / 8);
                        int Row = Cell(Remaining.Feet.Z - Z * TileSize, TileSize / 8);
                        Tile.ArrayShade[Row * 8 + Column] += Remaining.Height * Remaining.Height * ShadePerSquaredHeight;
                    }
                }
            }
            foreach (ScatterSpot Spot in Chunk.Scatter)
            {
                int Model = GetSavedModel(Chunk, Spot);
                if (Model >= 0)
                {
                    Store(new Tree { Feet = new Vector3(Start.X + Spot.Position.X, Spot.Position.Z, Start.Y + Spot.Position.Y), Height = Spot.Height, Model = Model });
                }
            }
            ShadeStale = true;
        }

        // Whether the tree stands where someone planted it. The buildings around a planted tree do not clear it away.
        static bool IsPlantedByHand(MapInfo Chunk, ScatterSpot Spot)
        {
            return Chunk.Forest != null && Chunk.Forest.TreeEdits.ContainsKey(new Vector2(Spot.Position.X, Spot.Position.Y));
        }

        // The number of the model of a chunk's tree, or -1 when the distant forest does not draw it.
        static int GetSavedModel(MapInfo Chunk, ScatterSpot Spot)
        {
            if (IsPlantedByHand(Chunk, Spot))
            {
                return SavedModels.AddPlanted(Spot.Model);
            }

            return SavedModels.GetNumber(Spot.Model);
        }

        // Whether the distant forest draws the trees of this model.
        public static bool IsSavedModel(string Model)
        {
            return SavedModels.GetNumber(Model) >= 0;
        }

        internal static void UpdateSavedClearance(WorldSlot Slot, MapInfo Chunk)
        {
            if (Slot == Landscape && (Clearance.Update(Chunk) || (Chunk.Forest != null && Chunk.Forest.CanopyChanged)))
            {
                Slot.DropCanopy();
                if (Chunk.Forest != null)
                {
                    Chunk.Forest.CanopyChanged = false;
                }
            }
        }

        public static void Load(WorldSlot Slot)
        {
            ComparedPlacements.Clear();
            ReleaseRoofs();
            ReleaseTreeSets();
            DicTiles.Clear();
            ShadeStale = true;
            Landscape = Slot;
            Clearance = new ForestClearance();
            SavedModels.Reset();
            if (Slot == null || string.IsNullOrEmpty(Slot.Folder))
            {
                return;
            }
            string SavedPath = Slot.GetReadPath(Slot.CanopyPath);
            if (File.Exists(SavedPath))
            {
                using (BinaryReader Reader = new BinaryReader(File.OpenRead(SavedPath)))
                {
                    long Length = Reader.BaseStream.Length;
                    if (Length >= 16 && Reader.ReadInt32() == Magic && Reader.ReadInt32() == Format)
                    {
                        int Count = Reader.ReadInt32();
                        int Footprints = Reader.ReadInt32();
                        if (Count >= 0 && Footprints >= 0 && SavedModels.Read(Reader) && Length == Reader.BaseStream.Position + Count * 20L + Footprints * 28L)
                        {
                            for (int T = 0; T < Count; T++)
                            {
                                Tree Planted = new Tree();
                                Planted.Feet = new Vector3(Reader.ReadSingle(), Reader.ReadSingle(), Reader.ReadSingle());
                                Planted.Height = Reader.ReadSingle();
                                Planted.Model = Reader.ReadInt32();
                                Store(Planted);
                            }
                            Clearance.Read(Reader, Footprints);
                            return;
                        }
                    }
                }
            }

            SavedModels.Reset();
            Gather(Slot);
        }

        static void StoreAndWrite(BinaryWriter Writer, Tree Planted)
        {
            Store(Planted);
            Writer.Write(Planted.Feet.X);
            Writer.Write(Planted.Feet.Y);
            Writer.Write(Planted.Feet.Z);
            Writer.Write(Planted.Height);
            Writer.Write(Planted.Model);
        }

        static void Gather(WorldSlot Slot)
        {
            if (Slot.ChunkSize < 1f || !Slot.HasChunkFiles())
            {
                return;
            }

            MapInfo Chunk = new MapInfo(new MapContainer("Canopy", null), null, null);
            int Total = (Slot.ChunkMaxX - Slot.ChunkMinX + 1) * (Slot.ChunkMaxZ - Slot.ChunkMinZ + 1);
            int Done = 0;
            int Count = 0;
            List<Tree> ListTrees = new List<Tree>();
            List<Tree> ListHandPlanted = new List<Tree>();
            LotWorld Lots = new LotWorld();
            if (File.Exists(Slot.GetReadPath(Slot.LotsPath)))
            {
                LotFile.Load(Slot, Lots);
            }
            Chunk.Lots = Lots;
            string Temporary = Slot.CanopyPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (BinaryWriter Writer = new BinaryWriter(File.Create(Temporary)))
                {
                    Writer.Write(Magic);
                    Writer.Write(Format);
                    Writer.Write(Count);
                    Writer.Write(0);
                    for (int Z = Slot.ChunkMinZ; Z <= Slot.ChunkMaxZ; Z++)
                    {
                        for (int X = Slot.ChunkMinX; X <= Slot.ChunkMaxX; X++)
                        {
                            Done++;
                            if ((Done & 63) == 0)
                            {
                                LifeSimLoadScreen.Report("Mapping forest stands", Done, Total);
                            }
                            Chunk.ChunkX = X;
                            Chunk.ChunkZ = Z;
                            Chunk.Heights = null;
                            Chunk.Structures = new StructureWorld();
                            if (!ChunkFile.Read(Slot, Chunk, true, false))
                            {
                                continue;
                            }
                            Clearance.Update(Chunk);
                            ForestScatter.FillTrees(Chunk, Slot.Seed);
                            foreach (ScatterSpot PlantedSpot in Chunk.Scatter)
                            {
                                Tree Planted = new Tree();
                                Planted.Feet = new Vector3(X * Slot.ChunkSize + PlantedSpot.Position.X, PlantedSpot.Position.Z, Z * Slot.ChunkSize + PlantedSpot.Position.Y);
                                Planted.Height = PlantedSpot.Height;
                                Planted.Model = GetSavedModel(Chunk, PlantedSpot);
                                if (Planted.Model < 0)
                                {
                                    continue;
                                }

                                if (IsPlantedByHand(Chunk, PlantedSpot))
                                {
                                    ListHandPlanted.Add(Planted);
                                }
                                else
                                {
                                    ListTrees.Add(Planted);
                                }
                            }
                        }
                    }

                    SavedModels.Write(Writer);
                    // A later file may own a bridge approach or building that extends over this tree.
                    foreach (Tree Planted in ListTrees)
                    {
                        if (Clearance.Occupied(new Vector2(Planted.Feet.X, Planted.Feet.Z)))
                        {
                            continue;
                        }
                        StoreAndWrite(Writer, Planted);
                        Count++;
                    }

                    foreach (Tree Planted in ListHandPlanted)
                    {
                        StoreAndWrite(Writer, Planted);
                        Count++;
                    }

                    Clearance.Write(Writer);
                    Writer.BaseStream.Position = 8;
                    Writer.Write(Count);
                    Writer.Write(Clearance.FootprintCount);
                }
                File.Move(Temporary, Slot.CanopyPath, true);
            }
            finally
            {
                File.Delete(Temporary);
            }
        }

        // Beyond the silhouette distance, tree density still shades the underlying hillside.
        public static float GroundShade(float X, float Z)
        {
            const int Step = TileSize / 8;
            float U = X / Step - 0.5f;
            float V = Z / Step - 0.5f;
            int Column = Convert.ToInt32(MathF.Floor(U));
            int Row = Convert.ToInt32(MathF.Floor(V));
            U -= Column;
            V -= Row;
            float North = MathHelper.Lerp(TileShade(Column, Row), TileShade(Column + 1, Row), U);
            float South = MathHelper.Lerp(TileShade(Column, Row + 1), TileShade(Column + 1, Row + 1), U);
            return MathHelper.Lerp(North, South, V);
        }

        // The texture of the tiles' ground shade, read as GroundShade reads it: a ground position maps to its texture coordinate as
        // (position - Frame.xy) * Frame.zw. Returns null when no tile holds trees.
        public static Texture2D GetShadeTexture(GraphicsDevice Device, out Vector4 Frame)
        {
            if (ShadeStale || (ShadeTexture != null && ShadeTexture.GraphicsDevice != Device))
            {
                BuildShadeTexture(Device);
            }

            Frame = ShadeFrame;
            return ShadeTexture;
        }

        static void BuildShadeTexture(GraphicsDevice Device)
        {
            ShadeStale = false;
            if (ShadeTexture != null)
            {
                ShadeTexture.Dispose();
                ShadeTexture = null;
            }

            if (DicTiles.Count == 0)
            {
                return;
            }

            int LowestX = int.MaxValue;
            int LowestZ = int.MaxValue;
            int HighestX = int.MinValue;
            int HighestZ = int.MinValue;
            foreach (ForestTile ActiveTile in DicTiles.Values)
            {
                LowestX = Math.Min(LowestX, ActiveTile.TileX);
                LowestZ = Math.Min(LowestZ, ActiveTile.TileZ);
                HighestX = Math.Max(HighestX, ActiveTile.TileX);
                HighestZ = Math.Max(HighestZ, ActiveTile.TileZ);
            }

            int Width = (HighestX - LowestX + 1) * 8 + 2;
            int Height = (HighestZ - LowestZ + 1) * 8 + 2;
            float[] ArrayCells = new float[Width * Height];
            Array.Fill(ArrayCells, 1f);
            foreach (ForestTile ActiveTile in DicTiles.Values)
            {
                int FirstColumn = (ActiveTile.TileX - LowestX) * 8 + 1;
                int FirstRow = (ActiveTile.TileZ - LowestZ) * 8 + 1;
                for (int C = 0; C < 64; C++)
                {
                    ArrayCells[(FirstRow + C / 8) * Width + FirstColumn + C % 8] = CellShade(ActiveTile.ArrayShade[C]);
                }
            }

            const float Step = TileSize / 8;
            ShadeTexture = new Texture2D(Device, Width, Height, false, SurfaceFormat.Single);
            ShadeTexture.SetData(ArrayCells);
            ShadeFrame = new Vector4((LowestX * 8 - 1) * Step, (LowestZ * 8 - 1) * Step, 1f / (Width * Step), 1f / (Height * Step));
        }

        internal static float GroundShade(MapInfo Info, float X, float Z)
        {
            if (Landscape == null || Landscape != WorldStream.Slot || Info.Forest == null || !Info.Forest.HasTrees)
            {
                return 1f;
            }
            return GroundShade(X, Z);
        }

        static float TileShade(int X, int Z)
        {
            if (DicTiles.TryGetValue(WorldStream.Key(X >> 3, Z >> 3), out ForestTile Tile))
            {
                return CellShade(Tile.ArrayShade[(Z & 7) * 8 + (X & 7)]);
            }
            return 1f;
        }

        // The light left on the ground under a cell's crowns, from the cell's tree density.
        static float CellShade(float Density)
        {
            return 1f - Math.Min(1f - DeepestGroundShade, Density);
        }

        static void ReleaseRoofs()
        {
            foreach (RoofPreparation Pending in PendingRoofs)
            {
                Pending.Obsolete = true;
                Pending.Tile.Queued = false;
            }
            PendingRoofs.Clear();
            foreach (ForestTile Resident in ListResident)
            {
                Resident.Roof.Dispose();
                Resident.Roof = null;
            }
            ListResident.Clear();
            ListVisible.Clear();
        }

        static void ReleaseTreeSets()
        {
            foreach (ForestTile Resident in ListTreeResident)
            {
                ReleaseTreeSets(Resident);
            }
            ListTreeResident.Clear();
        }

        static void ReleaseTreeSets(ForestTile Tile)
        {
            foreach (ForestTreeSet TileSet in Tile.ListTreeSets)
            {
                TileSet.Dispose();
            }
            Tile.ListTreeSets = null;
        }

        static void UploadPreparedRoofs(GraphicsDevice Device)
        {
            // One upload per forest pass shares the render-thread budget across views.
            if (PendingRoofs.Count == 0 || !PendingRoofs.Peek().Work.IsCompleted)
            {
                return;
            }

            RoofPreparation Prepared = PendingRoofs.Dequeue();
            Prepared.Work.GetAwaiter().GetResult();
            Prepared.Roof.Upload(Device);
            Prepared.Tile.Queued = false;
            Prepared.Tile.Roof = Prepared.Roof;
            Prepared.Tile.LastUse = RoofFrame;
            ListResident.Add(Prepared.Tile);
        }

        public static void Warm(GraphicsDevice Device)
        {
            if (DicTiles.Count == 0 || (CrownColor != null && !CrownColor.IsDisposed && CrownColor.GraphicsDevice == Device && ArrayWarmedModels == SavedModels.ArrayModel))
            {
                return;
            }

            if (CrownColor != null)
            {
                CrownColor.Dispose();
                CrownNormal.Dispose();
                RoofEffect.Dispose();
                ReleaseRoofs();
                ReleaseTreeSets();
            }
            ArrayWarmedModels = SavedModels.ArrayModel;
            int Models = ArrayWarmedModels.Length;
            ArrayTreeModels = new LifeSimForestModel[Models];
            ArrayCrownFrames = new ForestCrownFrame[Models];
            // Each model captures its impostor while it loads.
            for (int M = 0; M < Models; M++)
            {
                LifeSimForestModel TreeModel = ForestScatter.TreeModel(Device, ArrayWarmedModels[M]);
                ArrayTreeModels[M] = TreeModel;
                // A model without views keeps the frame of a tree standing in a sphere as tall as the tree. Its roof stays empty.
                float ModelHeight = ForestScatter.GetModelHeight(ArrayWarmedModels[M]);
                float CrownRadius = 0f;
                Vector3 ViewCenter = new Vector3(0f, ModelHeight * 0.5f, 0f);
                float ViewRadius = ModelHeight * 0.5f;
                if (TreeModel != null)
                {
                    CrownRadius = TreeModel.CrownRadius;
                }

                float[] ArrayCrownProfile = GetCrownProfile(TreeModel, CrownRadius, ModelHeight);
                Vector2 CrownCenter = Vector2.Zero;
                if (TreeModel != null)
                {
                    CrownCenter = TreeModel.CrownCenter / ModelHeight;
                }

                if (TreeModel != null && TreeModel.Impostor != null && TreeModel.Impostor.Ready)
                {
                    ViewCenter = TreeModel.Impostor.Center;
                    ViewRadius = TreeModel.Impostor.Radius;
                }

                ArrayCrownFrames[M] = new ForestCrownFrame(CrownRadius, ArrayCrownProfile, CrownCenter, ViewCenter, ViewRadius, ModelHeight);
            }

            RoofEffect = new Effect(Device, File.ReadAllBytes(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Content", "Life Sim", "Shaders", "ForestRoof.mgfx")));
            int Tile = FoliageImpostor.TileSize;
            CrownColor = new RenderTarget2D(Device, Tile * Models, Tile * 3, true, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            CrownNormal = new RenderTarget2D(Device, Tile * Models, Tile * 3, true, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            RenderTargetBinding[] ArrayPrevious = Device.GetRenderTargets();
            Viewport PreviousViewport = Device.Viewport;
            BlendState PreviousBlend = Device.BlendState;
            DepthStencilState PreviousDepth = Device.DepthStencilState;
            RasterizerState PreviousRasterizer = Device.RasterizerState;
            SamplerState PreviousSampler = Device.SamplerStates[0];
            using (SpriteBatch Copier = new SpriteBatch(Device))
            {
                CopyCrownViews(Device, Copier, CrownColor, false);
                CopyCrownViews(Device, Copier, CrownNormal, true);
            }

            // Unbinding the targets generates their mip chains.
            Device.SetRenderTargets(ArrayPrevious);
            Device.Viewport = PreviousViewport;
            Device.BlendState = PreviousBlend;
            Device.DepthStencilState = PreviousDepth;
            Device.RasterizerState = PreviousRasterizer;
            Device.SamplerStates[0] = PreviousSampler;
        }

        // The roof's crown for a tree model, as radii over the model's height in bands of equal height: the profile its leaves
        // measured, or for an animated model, which measures none, a dome of its footprint over the upper half of its height.
        static float[] GetCrownProfile(LifeSimForestModel TreeModel, float CrownRadius, float ModelHeight)
        {
            if (TreeModel != null && TreeModel.ArrayCrownProfile != null)
            {
                float[] ArrayMeasured = new float[TreeModel.ArrayCrownProfile.Length];
                for (int B = 0; B < ArrayMeasured.Length; B++)
                {
                    ArrayMeasured[B] = TreeModel.ArrayCrownProfile[B] / ModelHeight;
                }

                return ArrayMeasured;
            }

            const int DomeBands = 16;
            float Radius = Math.Clamp(CrownRadius / ModelHeight, 0.22f, 0.85f);
            float[] ArrayDome = new float[DomeBands];
            for (int B = 0; B < DomeBands; B++)
            {
                float Rise = ((B + 0.5f) / DomeBands - 0.45f) / 0.55f;
                if (Rise > 0f)
                {
                    ArrayDome[B] = MathF.Sqrt(Math.Max(0f, 1f - Rise * Rise)) * Radius;
                }
            }

            return ArrayDome;
        }

        // Copies each model's front view (direction 0), side view (direction 2) and top view (elevation 2) into its column.
        static void CopyCrownViews(GraphicsDevice Device, SpriteBatch Copier, RenderTarget2D Target, bool Normals)
        {
            int Tile = FoliageImpostor.TileSize;
            Device.SetRenderTarget(Target);
            Device.Clear(Color.Transparent);
            Copier.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.PointClamp, DepthStencilState.None, RasterizerState.CullNone);
            for (int M = 0; M < ArrayTreeModels.Length; M++)
            {
                LifeSimForestModel TreeModel = ArrayTreeModels[M];
                if (TreeModel == null || TreeModel.Impostor == null || !TreeModel.Impostor.Ready)
                {
                    continue;
                }

                Texture2D Views = TreeModel.Impostor.ColorAtlas;
                if (Normals)
                {
                    Views = TreeModel.Impostor.NormalAtlas;
                }

                Copier.Draw(Views, new Rectangle(M * Tile, 0, Tile, Tile), new Rectangle(0, 0, Tile, Tile), Color.White);
                Copier.Draw(Views, new Rectangle(M * Tile, Tile, Tile, Tile), new Rectangle(2 * Tile, 0, Tile, Tile), Color.White);
                Copier.Draw(Views, new Rectangle(M * Tile, Tile * 2, Tile, Tile), new Rectangle(0, Tile * 2, Tile, Tile), Color.White);
            }
            Copier.End();
        }

        public static void Draw(GraphicsDevice Device, Matrix View, Matrix Projection, Vector3 Origin, float FogStart, float FogSpan, Vector3 FogTint)
        {
            DrawRoofs(Device, View, Projection, Origin, FogStart, FogSpan, FogTint, HorizonReach, true);
        }

        // Where the roofs start to replace the trees and where they have replaced them all, for the eye being drawn.
        public static Vector2 GetRoofRange()
        {
            if (LandscapeView.Landscape != null)
            {
                return new Vector2(LandRoofStart, LandRoofEnd);
            }

            return new Vector2(RoofStart, RoofEnd);
        }

        // The canopy draws its saved trees: the world it saved is the one streaming.
        public static bool DrawsSavedTrees()
        {
            return Landscape != null && Landscape == WorldStream.Slot && DicTiles.Count > 0;
        }

        internal static bool HasSavedTrees(MapInfo Chunk)
        {
            if (!DrawsSavedTrees() || !Chunk.BodyReady || Chunk.Scatter == null || Chunk.Forest == null || (!Chunk.Forest.HasTrees && Chunk.Forest.TreeEdits.Count == 0))
            {
                return false;
            }
            if (!WorldStream.ByCoord.TryGetValue(WorldStream.Key(Chunk.ChunkX, Chunk.ChunkZ), out MapInfo LoadedChunk) || LoadedChunk != Chunk)
            {
                return false;
            }
            // Building and terrain edits repopulate Scatter with a new list. Only hand
            // off to the saved forest when its positions, sizes and species still agree.
            if (!ComparedPlacements.TryGetValue(Chunk.Scatter, out SavedPlacements Comparison))
            {
                Comparison = new SavedPlacements(SameTreesAsCache(Chunk));
                ComparedPlacements.Add(Chunk.Scatter, Comparison);
            }
            return Comparison.SameTrees;
        }

        static bool SameTreesAsCache(MapInfo Chunk)
        {
            Vector2 Origin = new Vector2(Chunk.ChunkX, Chunk.ChunkZ) * Landscape.ChunkSize;
            Vector2 End = Origin + new Vector2(Landscape.ChunkSize);
            Dictionary<Vector3, Tree> DicPlanted = new Dictionary<Vector3, Tree>();
            for (int Z = Cell(Origin.Y, TileSize); Z < MathF.Ceiling(End.Y / TileSize); Z++)
            {
                for (int X = Cell(Origin.X, TileSize); X < MathF.Ceiling(End.X / TileSize); X++)
                {
                    if (DicTiles.TryGetValue(WorldStream.Key(X, Z), out ForestTile Tile))
                    {
                        foreach (Tree Planted in Tile.ListTrees)
                        {
                            if (Planted.Feet.X >= Origin.X && Planted.Feet.X < End.X && Planted.Feet.Z >= Origin.Y && Planted.Feet.Z < End.Y)
                            {
                                DicPlanted.Add(Planted.Feet, Planted);
                            }
                        }
                    }
                }
            }
            foreach (ScatterSpot LiveTree in Chunk.Scatter)
            {
                int Model = SavedModels.GetNumber(LiveTree.Model);
                if (Model >= 0)
                {
                    Vector3 Feet = new Vector3(Origin.X + LiveTree.Position.X, LiveTree.Position.Z, Origin.Y + LiveTree.Position.Y);
                    if (!DicPlanted.Remove(Feet, out Tree Planted) || Planted.Height != LiveTree.Height || Planted.Model != Model)
                    {
                        return false;
                    }
                }
            }
            return DicPlanted.Count == 0;
        }

        // Draws the roofs within the eye's own view, after its trees, so the roofs blend over the trees they replace.
        public static void DrawNear(GraphicsDevice Device, Matrix View, Matrix Projection)
        {
            Vector3 Origin = WorldAnchor.Render(Vector3.Zero);
            DrawRoofs(Device, View, Projection, Origin, SkyDraw.FogStart, SkyDraw.FogSpan, SkyDraw.FogColor, 16000f, false);
        }

        // Adds the saved trees within Reach of Center, across the ground, to the forest pass being gathered.
        public static void AddTreeSets(GraphicsDevice Device, ForestDraw Forest, BoundingFrustum Sight, Vector3 Center, float Reach)
        {
            AddTreeSets(Device, Forest, Sight, Center, Reach, Vector3.Forward, 0f);
        }

        // The same, without the tiles whose trees all stand less than MinimumDepth ahead of Center along Forward.
        public static void AddTreeSets(GraphicsDevice Device, ForestDraw Forest, BoundingFrustum Sight, Vector3 Center, float Reach, Vector3 Forward, float MinimumDepth)
        {
            if (!DrawsSavedTrees() || Reach <= 0f || Device == null)
            {
                return;
            }

            Warm(Device);
            Vector3 Shift = WorldAnchor.Render(Vector3.Zero);
            Vector3 Absolute = WorldAnchor.Absolute(Center);
            Vector2 Ground = new Vector2(Absolute.X, Absolute.Z);
            for (int Z = Cell(Absolute.Z - Reach, TileSize); Z <= Cell(Absolute.Z + Reach, TileSize); Z++)
            {
                for (int X = Cell(Absolute.X - Reach, TileSize); X <= Cell(Absolute.X + Reach, TileSize); X++)
                {
                    if (!DicTiles.TryGetValue(WorldStream.Key(X, Z), out ForestTile Tile) || Tile.ListTrees.Count == 0)
                    {
                        continue;
                    }

                    Vector2 Nearest = Vector2.Clamp(Ground, new Vector2(Tile.Bounds.Min.X, Tile.Bounds.Min.Z), new Vector2(Tile.Bounds.Max.X, Tile.Bounds.Max.Z));
                    if (Vector2.DistanceSquared(Ground, Nearest) > Reach * Reach || Sight.Contains(new BoundingBox(Tile.Bounds.Min + Shift, Tile.Bounds.Max + Shift)) == ContainmentType.Disjoint)
                    {
                        continue;
                    }

                    Vector3 Half = (Tile.Bounds.Max - Tile.Bounds.Min) * 0.5f;
                    if (MinimumDepth > 0f && Vector3.Dot(Tile.Bounds.Min + Half - Absolute, Forward) + Half.Length() < MinimumDepth)
                    {
                        continue;
                    }

                    Vector3 Corner = new Vector3(X * TileSize, 0f, Z * TileSize);
                    if (Tile.ListTreeSets == null)
                    {
                        BuildTreeSets(Device, Tile, Corner);
                    }

                    Vector3 Offset = WorldAnchor.Render(Corner);
                    foreach (ForestTreeSet TileSet in Tile.ListTreeSets)
                    {
                        Forest.AddCanopyTreeSet(TileSet, Offset);
                    }
                }
            }
        }

        // Splits the tile's trees into sets by model, relative to the tile's corner. Rows of 512 units sorted across keep each
        // cluster's trees together.
        static void BuildTreeSets(GraphicsDevice Device, ForestTile Tile, Vector3 Corner)
        {
            ListSortedTrees.Clear();
            ListSortedTrees.AddRange(Tile.ListTrees);
            ListSortedTrees.Sort(CompareCells);
            DicTreeSetByModel.Clear();
            Tile.ListTreeSets = new List<ForestTreeSet>();
            foreach (Tree Planted in ListSortedTrees)
            {
                if (Planted.Model < 0 || Planted.Model >= ArrayTreeModels.Length || ArrayTreeModels[Planted.Model] == null || !ArrayTreeModels[Planted.Model].ClusterReady)
                {
                    continue;
                }

                if (!DicTreeSetByModel.TryGetValue(Planted.Model, out ForestTreeSet TileSet) || TileSet.Full)
                {
                    TileSet = new ForestTreeSet(ArrayTreeModels[Planted.Model], true);
                    DicTreeSetByModel[Planted.Model] = TileSet;
                    Tile.ListTreeSets.Add(TileSet);
                }

                TileSet.Add(Matrix.CreateScale(Planted.Height / ArrayCrownFrames[Planted.Model].ModelHeight) * Matrix.CreateTranslation(Planted.Feet - Corner), Planted.Height);
            }

            foreach (ForestTreeSet TileSet in Tile.ListTreeSets)
            {
                TileSet.Upload(Device);
            }
            ListTreeResident.Add(Tile);
        }

        static int CompareCells(Tree First, Tree Second)
        {
            int Row = Math.Floor(First.Feet.Z / 512f).CompareTo(Math.Floor(Second.Feet.Z / 512f));
            if (Row != 0)
            {
                return Row;
            }
            return First.Feet.X.CompareTo(Second.Feet.X);
        }

        static void DrawRoofs(GraphicsDevice Device, Matrix View, Matrix Projection, Vector3 Origin, float FogStart, float FogSpan, Vector3 FogTint, float Reach, bool Horizon)
        {
            if (Landscape == null || DicTiles.Count == 0 || Device == null)
            {
                return;
            }
            Warm(Device);
            Matrix Camera = Matrix.Invert(View);
            Vector3 Eye = Camera.Translation - Origin;
            BoundingFrustum Sight = new BoundingFrustum(Matrix.CreateTranslation(Origin) * View * Projection);
            ListVisible.Clear();
            Vector2 RoofRange = GetRoofRange();
            RoofFrame++;
            UploadPreparedRoofs(Device);
            int NewRoofs = 0;
            for (int Z = Cell(Eye.Z - Reach, TileSize); Z <= Cell(Eye.Z + Reach, TileSize); Z++)
            {
                for (int X = Cell(Eye.X - Reach, TileSize); X <= Cell(Eye.X + Reach, TileSize); X++)
                {
                    if (!DicTiles.TryGetValue(WorldStream.Key(X, Z), out ForestTile Tile) || Sight.Contains(Tile.Bounds) == ContainmentType.Disjoint)
                    {
                        continue;
                    }
                    Vector3 Nearest = Vector3.Clamp(Eye, Tile.Bounds.Min, Tile.Bounds.Max);
                    if (Vector3.DistanceSquared(Eye, Nearest) > Reach * Reach)
                    {
                        continue;
                    }
                    Vector3 Half = (Tile.Bounds.Max - Tile.Bounds.Min) * 0.5f;
                    float Farthest = Vector3.Distance(Eye, Tile.Bounds.Min + Half) + Half.Length();
                    if (Farthest <= RoofRange.X || (Horizon && Vector3.Dot(Tile.Bounds.Min + Half - Eye, Camera.Forward) + Half.Length() < SceneDepth))
                    {
                        continue;
                    }
                    if (Tile.Roof != null)
                    {
                        Tile.LastUse = RoofFrame;
                        ListVisible.Add(Tile);
                    }
                    else if (!Tile.Queued && NewRoofs < 3 && PendingRoofs.Count < MaximumPendingRoofs)
                    {
                        RoofPreparation Requested = new RoofPreparation(Tile, X, Z, ArrayCrownFrames);
                        Requested.Work = Task.Factory.StartNew(Requested.Build, CancellationToken.None, TaskCreationOptions.None, RoofScheduler.ExclusiveScheduler);
                        PendingRoofs.Enqueue(Requested);
                        Tile.Queued = true;
                        NewRoofs++;
                    }
                }
            }
            if (ListVisible.Count > 0)
            {
                RoofEffect.Parameters["ViewProjection"].SetValue(View * Projection);
                RoofEffect.Parameters["CrownColor"].SetValue(CrownColor);
                RoofEffect.Parameters["CrownNormal"].SetValue(CrownNormal);
                RoofEffect.Parameters["Eye"].SetValue(Eye);
                RoofEffect.Parameters["Origin"].SetValue(Origin);
                RoofEffect.Parameters["Forward"].SetValue(Camera.Forward);
                float MinimumDepth = 0f;
                if (Horizon)
                {
                    MinimumDepth = SceneDepth;
                }
                RoofEffect.Parameters["MinimumDepth"].SetValue(MinimumDepth);
                RoofEffect.Parameters["Reach"].SetValue(HorizonReach);
                RoofEffect.Parameters["Transition"].SetValue(RoofRange);
                // The same light PrepareWind gives the trees' impostors.
                RoofEffect.Parameters["SunDir"].SetValue(SkyDraw.KeyDirection);
                RoofEffect.Parameters["SunColor"].SetValue(SkyDraw.KeyColor);
                RoofEffect.Parameters["Ambient"].SetValue(SkyDraw.SkyAmbient);
                RoofEffect.Parameters["FillColor"].SetValue(SkyDraw.FillColor);
                RoofEffect.Parameters["GroundShare"].SetValue(SkyDraw.GroundShare);
                RoofEffect.Parameters["FogTint"].SetValue(FogTint);
                RoofEffect.Parameters["FogRange"].SetValue(new Vector2(FogStart, Math.Max(1f, FogSpan)));
                RoofEffect.CurrentTechnique.Passes[0].Apply();
                Device.BlendState = BlendState.NonPremultiplied;
                Device.DepthStencilState = DepthStencilState.Default;
                Device.RasterizerState = RasterizerState.CullNone;
                RenderCostFrame Costs = LifeSimRenderResources.Get(Device).Costs;
                foreach (ForestTile VisibleStand in ListVisible)
                {
                    if (Costs.Enabled)
                    {
                        BeginRoofCostGroup(Device, Costs, VisibleStand, Horizon);
                    }
                    VisibleStand.Roof.Draw(Device);
                    Costs.EndGroup(Device, VisibleStand.ListTrees.Count, false);
                }
            }
            if ((RoofFrame & 63) == 0)
            {
                ReleaseUnusedTiles(Eye);
            }
        }

        // Starts the roof tile's render cost group, placed at the middle of its trees' bounds.
        static void BeginRoofCostGroup(GraphicsDevice Device, RenderCostFrame Costs, ForestTile DrawnStand, bool Horizon)
        {
            RenderCostFrame.Categories Category = RenderCostFrame.Categories.Canopy;
            if (Horizon)
            {
                Category = RenderCostFrame.Categories.Horizon;
            }
            Vector3 Center = (DrawnStand.Bounds.Min + DrawnStand.Bounds.Max) * 0.5f;
            Costs.BeginGroup(Device, "Canopy roof " + DrawnStand.TileX + "," + DrawnStand.TileZ, Category, "Canopy roof", null, new Vector3(Center.X, Center.Z, Center.Y));
        }

        // Drops the roofs no pass has drawn for RoofFrames, and the tree sets of the tiles past the trees' reach.
        static void ReleaseUnusedTiles(Vector3 Eye)
        {
            for (int R = ListResident.Count - 1; R >= 0; R--)
            {
                ForestTile Resident = ListResident[R];
                if (RoofFrame - Resident.LastUse > RoofFrames)
                {
                    Resident.Roof.Dispose();
                    Resident.Roof = null;
                    ListResident.RemoveAt(R);
                }
            }

            float Keep = RoofEnd + TileSize;
            for (int R = ListTreeResident.Count - 1; R >= 0; R--)
            {
                ForestTile Resident = ListTreeResident[R];
                if (Vector3.DistanceSquared(Eye, Vector3.Clamp(Eye, Resident.Bounds.Min, Resident.Bounds.Max)) > Keep * Keep)
                {
                    ReleaseTreeSets(Resident);
                    ListTreeResident.RemoveAt(R);
                }
            }
        }

    }
}
