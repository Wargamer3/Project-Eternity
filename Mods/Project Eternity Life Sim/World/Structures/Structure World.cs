using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A house, castle, or loose prop: pieces that belong together, owned by the world instead of a chunk.
    /// Pieces are stored relative to the structure origin, independently of any chunk.
    /// </summary>
    public sealed class StructureWorld
    {
        public const float CellSize = 128f;
        public const float Touch = 0.5f;

        readonly List<Structure> ListStructure;
        readonly Dictionary<long, List<Structure>> DicCell;
        readonly Dictionary<int, Structure> DicId;
        readonly List<Structure> ListStale;
        readonly List<Structure> ListNear;
        internal readonly HashSet<int> Saved;
        internal readonly HashSet<int> Deleted;
        int Stamp;
        internal int PrivateFurnitureUseCount;

        /// <summary>
        /// The id the next new structure gets. Saved with the world so ids are never reused.
        /// </summary>
        public int NextId { get; internal set; } = 1;

        public IReadOnlyList<Structure> Structures
        {
            get
            {
                return ListStructure;
            }
        }

        public int Count
        {
            get
            {
                return ListStructure.Count;
            }
        }

        public StructureWorld()
        {
            ListStructure = new List<Structure>();
            DicCell = new Dictionary<long, List<Structure>>();
            DicId = new Dictionary<int, Structure>();
            ListStale = new List<Structure>();
            ListNear = new List<Structure>();
            Saved = new HashSet<int>();
            Deleted = new HashSet<int>();
        }


        public void Reset()
        {
            foreach (Structure ActiveStructure in ListStructure)
            {
                if (ActiveStructure.Lot != null && ActiveStructure.Lot.Structure == ActiveStructure)
                {
                    ActiveStructure.Lot.Structure = null;
                    ActiveStructure.Lot.StructureId = 0;
                }

                foreach (FurnitureItem ActiveFurniture in ActiveStructure.Furniture)
                {
                    FurnitureUse.ReleaseAll(ActiveFurniture);
                    ActiveFurniture.Structure = null;
                }

                foreach (BuildingItem ActiveBuilding in ActiveStructure.Buildings)
                {
                    ActiveBuilding.Structure = null;
                }

                ActiveStructure.Gone = true;
                ActiveStructure.Furniture.Clear();
                ActiveStructure.Buildings.Clear();
            }

            ListStructure.Clear();
            DicCell.Clear();
            DicId.Clear();
            ListStale.Clear();
            Saved.Clear();
            Deleted.Clear();
            NextId = 1;
        }

        internal Structure Find(int Id)
        {
            DicId.TryGetValue(Id, out Structure House);
            return House;
        }

        /// <summary>
        /// Rebuilds a saved structure under its saved id.
        /// </summary>
        public Structure Restore(int Id, BuildingZone Lot, double OriginX, double OriginY, IList<BuildingItem> Buildings, IList<FurnitureItem> Furniture)
        {
            return Restore(Id, Lot, OriginX, OriginY, Buildings, Furniture, true, null, null);
        }

        public Structure RestoreWild(int Id, MapInfo StorageChunk, double OriginX, double OriginY, IList<BuildingItem> Buildings, IList<FurnitureItem> Furniture, string Name = "")
        {
            if (StorageChunk == null || StorageChunk.MapMapContainer == null)
            {
                throw new ArgumentNullException(nameof(StorageChunk));
            }

            Attach(StorageChunk);
            Structure Existing;
            if (DicId.TryGetValue(Id, out Existing))
            {
                if (Existing.Lot == null && Existing.StorageChunkX == StorageChunk.ChunkX && Existing.StorageChunkZ == StorageChunk.ChunkZ)
                {
                    return Existing;
                }

                throw new InvalidOperationException("Structure " + Id + " is already loaded.");
            }

            Structure Restored = Restore(Id, null, OriginX, OriginY, Buildings, Furniture, false, StorageChunk.ChunkX, StorageChunk.ChunkZ);
            Restored.Name = Name;
            return Restored;
        }

        // Puts up a structure that no save holds, since it stands in neither a lot nor a chunk's storage.
        public Structure AddUnsaved(double OriginX, double OriginY, IList<BuildingItem> Buildings, IList<FurnitureItem> Furniture, string Name)
        {
            Structure Added = Restore(NextId, null, OriginX, OriginY, Buildings, Furniture, false, null, null);
            Added.Name = Name;
            return Added;
        }

        internal Structure RestoreProxy(int Id, BuildingZone Lot, double OriginX, double OriginY, BoundingBox Bounds)
        {
            if (DicId.ContainsKey(Id))
            {
                throw new InvalidOperationException("Structure " + Id + " is already loaded.");
            }

            if (Lot == null)
            {
                throw new ArgumentNullException(nameof(Lot));
            }

            if (Lot.Structure != null)
            {
                throw new InvalidOperationException("Lot " + Lot.Id + " already has a structure.");
            }

            Settle();
            Structure Proxy = new Structure(this, Id, Lot, OriginX, OriginY, null, null);
            Proxy.PiecesLoaded = false;
            Proxy.Box = Bounds;
            Proxy.Slot = ListStructure.Count;
            ListStructure.Add(Proxy);
            DicId.Add(Id, Proxy);
            Lot.Structure = Proxy;
            Lot.StructureId = Id;
            Refresh(Proxy);
            Proxy.SavedRevision = Proxy.Revision;
            Saved.Add(Id);
            if (Id >= NextId)
            {
                NextId = Id + 1;
            }

            return Proxy;
        }

        internal void RestorePieces(Structure Target, IList<BuildingItem> Buildings, IList<FurnitureItem> Furniture)
        {
            if (Target == null || Target.World != this || Target.PiecesLoaded)
            {
                throw new InvalidOperationException("Structure is not an unloaded member of this world.");
            }

            Target.PiecesLoaded = true;
            foreach (BuildingItem ActiveBuilding in Buildings)
            {
                Target.Take(ActiveBuilding);
            }

            foreach (FurnitureItem ActiveFurniture in Furniture)
            {
                Target.Take(ActiveFurniture);
            }

            Target.Revision = Target.SavedRevision;
            Target.Dirty = false;
            Refresh(Target);
            Target.SavedRevision = Target.Revision;
        }

        public void UnloadPieces(Structure Target)
        {
            if (Target == null || Target.World != this || !Target.PiecesLoaded || Target.Dirty)
            {
                return;
            }

            // Still known once the pieces are gone.
            Target.GetCoveredGround();
            foreach (FurnitureItem ActiveFurniture in Target.Furniture)
            {
                FurnitureUse.ReleaseAll(ActiveFurniture);
                ActiveFurniture.Structure = null;
            }

            foreach (BuildingItem ActiveBuilding in Target.Buildings)
            {
                ActiveBuilding.Structure = null;
            }

            Target.Furniture.Clear();
            Target.Buildings.Clear();
            Target.PiecesLoaded = false;
        }

        Structure Restore(int Id, BuildingZone Lot, double OriginX, double OriginY, IList<BuildingItem> Buildings, IList<FurnitureItem> Furniture, bool SaveGlobally, int? StorageChunkX,
            int? StorageChunkZ)
        {
            if (DicId.ContainsKey(Id))
            {
                throw new InvalidOperationException("Structure " + Id + " is already loaded.");
            }

            Settle();
            Structure Restored = new Structure(this, Id, Lot, OriginX, OriginY, StorageChunkX, StorageChunkZ);
            Restored.Slot = ListStructure.Count;
            ListStructure.Add(Restored);
            DicId.Add(Id, Restored);
            if (Lot != null)
            {
                if (Lot.Structure != null)
                {
                    throw new InvalidOperationException("Lot " + Lot.Id + " already has a structure.");
                }

                Lot.Structure = Restored;
                Lot.StructureId = Id;
            }

            foreach (BuildingItem ActiveBuilding in Buildings)
            {
                Restored.Take(ActiveBuilding);
            }

            foreach (FurnitureItem ActiveFurniture in Furniture)
            {
                Restored.Take(ActiveFurniture);
            }

            Refresh(Restored);
            Restored.SavedRevision = Restored.Revision;
            if (SaveGlobally)
            {
                Saved.Add(Id);
            }

            if (Id >= NextId)
            {
                NextId = Id + 1;
            }

            return Restored;
        }

        public Structure CreateWild(MapInfo StorageChunk, double OriginX, double OriginY)
        {
            if (StorageChunk == null || StorageChunk.MapMapContainer == null)
            {
                throw new ArgumentNullException(nameof(StorageChunk));
            }

            Attach(StorageChunk);
            Structure Fresh = new Structure(this, NextId++, null, OriginX, OriginY, StorageChunk.ChunkX, StorageChunk.ChunkZ);
            Fresh.Slot = ListStructure.Count;
            ListStructure.Add(Fresh);
            DicId.Add(Fresh.Id, Fresh);
            Refresh(Fresh);
            return Fresh;
        }

        public Structure Create(BuildingZone Lot, MapInfo Context)
        {
            if (Lot.Structure != null)
            {
                if (Lot.Structure.World != this || !Lot.Structure.Alive)
                {
                    throw new InvalidOperationException("The lot already belongs to another structure world.");
                }

                return Lot.Structure;
            }

            double OriginX = Lot.OriginX;
            double OriginY = Lot.OriginY;
            Attach(Context);
            Structure Fresh = new Structure(this, NextId++, Lot, OriginX, OriginY, null, null);
            Fresh.Slot = ListStructure.Count;
            ListStructure.Add(Fresh);
            DicId.Add(Fresh.Id, Fresh);
            Lot.Structure = Fresh;
            Lot.StructureId = Fresh.Id;
            Refresh(Fresh);
            return Fresh;
        }

        public void Add(Structure Owner, PlacedPiece Piece)
        {
            if (Owner == null || Owner.World != this || !Owner.Alive)
            {
                throw new ArgumentException("The structure must belong to this world.", nameof(Owner));
            }

            if (Piece == null)
            {
                throw new ArgumentNullException(nameof(Piece));
            }

            if (Piece.Structure == Owner)
            {
                return;
            }

            if (Piece.Structure != null)
            {
                Piece.Structure.World.Remove(Piece);
            }

            Owner.Take(Piece);
            Refresh(Owner);
            WorldStream.QueueWildStructureSave(Owner);
        }

        public void Remove(PlacedPiece Piece)
        {
            if (Piece == null)
            {
                return;
            }

            Structure Owner = Piece.Structure;
            if (Owner == null || Owner.World != this || !Owner.Alive)
            {
                return;
            }

            if (Piece is FurnitureItem Furniture)
            {
                FurnitureUse.ReleaseAll(Furniture);
            }

            WorldStream.QueueWildStructureSave(Owner);
            Owner.Release(Piece);
            if (Owner.Count == 0)
            {
                RemoveEmptyStructure(Owner);
                return;
            }

            Owner.Stale();
        }

        public void Attach(MapInfo Chunk)
        {
            if (Chunk == null || Chunk.Structures == this)
            {
                return;
            }

            Chunk.Structures = this;
        }

        /// <summary>
        /// Structures whose bounds touch the world rectangle (sim X and Y).
        /// </summary>
        public void Overlapping(float MinX, float MinY, float MaxX, float MaxY, List<Structure> Found)
        {
            if (Found == null)
            {
                return;
            }

            Settle();
            Stamp++;
            Gather(MinX, MinY, MaxX, MaxY, Found);
        }

        /// <summary>
        /// Structures touching any of the chunks, each listed once. Pad grows every chunk rectangle.
        /// </summary>
        public void Overlapping(IEnumerable<MapInfo> Chunks, float Pad, List<Structure> Found)
        {
            if (Chunks == null || Found == null)
            {
                return;
            }

            Settle();
            Stamp++;
            foreach (MapInfo ActiveChunk in Chunks)
            {
                float MinX;
                float MinY;
                float MaxX;
                float MaxY;
                if (RectOf(ActiveChunk, Pad, out MinX, out MinY, out MaxX, out MaxY))
                {
                    Gather(MinX, MinY, MaxX, MaxY, Found);
                }
            }
        }

        internal void GatherBuildingView(List<MapInfo> ListTerrain, Vector3 Eye, float Reach, List<Structure> ListVisible, Vector3? EditorFocus = null)
        {
            Overlapping(ListTerrain, 0f, ListVisible);
            if (EditorFocus.HasValue)
            {
                Vector3 Focus = EditorFocus.Value;
                Gather(Focus.X - Reach, Focus.Z - Reach, Focus.X + Reach, Focus.Z + Reach, ListVisible);
            }
            // Retain loaded lot exteriors even when their terrain chunk is still streaming.
            int FirstLot = ListVisible.Count;
            Gather(Eye.X - Reach, Eye.Z - Reach, Eye.X + Reach, Eye.Z + Reach, ListVisible);
            int Kept = FirstLot;
            for (int S = FirstLot; S < ListVisible.Count; S++)
            {
                Structure NearbyLot = ListVisible[S];
                if (NearbyLot.Lot != null && NearbyLot.ShowsPieces())
                {
                    ListVisible[Kept++] = NearbyLot;
                }
            }
            ListVisible.RemoveRange(Kept, ListVisible.Count - Kept);
        }

        public void Around(MapInfo Chunk, float Pad, List<Structure> Found)
        {
            float MinX;
            float MinY;
            float MaxX;
            float MaxY;
            if (Found == null || !RectOf(Chunk, Pad, out MinX, out MinY, out MaxX, out MaxY))
            {
                return;
            }

            Overlapping(MinX, MinY, MaxX, MaxY, Found);
        }

        /// <summary>
        /// The chunk's ground rectangle in world sim space.
        /// </summary>
        public static bool RectOf(MapInfo Chunk, float Pad, out float MinX, out float MinY, out float MaxX, out float MaxY)
        {
            MinX = 0f;
            MinY = 0f;
            MaxX = 0f;
            MaxY = 0f;
            if (Chunk == null || Chunk.MapMapContainer == null)
            {
                return false;
            }

            Vector2 Origin = OriginOf(Chunk);
            float SpanX;
            if (Chunk.MapMapContainer.SpanX > 0f)
            {
                SpanX = Chunk.MapMapContainer.SpanX;
            }
            else
            {
                SpanX = WorldSlot.DefaultChunkSize;
            }
            float SpanY;
            if (Chunk.MapMapContainer.SpanY > 0f)
            {
                SpanY = Chunk.MapMapContainer.SpanY;
            }
            else
            {
                SpanY = WorldSlot.DefaultChunkSize;
            }
            MinX = Origin.X - Pad;
            MinY = Origin.Y - Pad;
            MaxX = Origin.X + SpanX + Pad;
            MaxY = Origin.Y + SpanY + Pad;
            return true;
        }

        /// <summary>
        /// Added to a point local to From, gives the same point local to To.
        /// </summary>
        public static Vector2 Between(MapInfo From, MapInfo To)
        {
            double FromOffsetX = 0d;
            double FromOffsetY = 0d;
            if (From != null && From.MapMapContainer != null)
            {
                FromOffsetX = From.MapMapContainer.OffsetX;
                FromOffsetY = From.MapMapContainer.OffsetY;
            }
            double ToOffsetX = 0d;
            double ToOffsetY = 0d;
            if (To != null && To.MapMapContainer != null)
            {
                ToOffsetX = To.MapMapContainer.OffsetX;
                ToOffsetY = To.MapMapContainer.OffsetY;
            }
            return new Vector2((float)(FromOffsetX - ToOffsetX), (float)(FromOffsetY - ToOffsetY));
        }

        public static Vector2 Between(MapInfo From, Structure To)
        {
            if (To == null)
            {
                return Vector2.Zero;
            }

            double FromX;
            if (From == null || From.MapMapContainer == null)
            {
                FromX = 0d;
            }
            else
            {
                FromX = From.MapMapContainer.OffsetX;
            }
            double FromY;
            if (From == null || From.MapMapContainer == null)
            {
                FromY = 0d;
            }
            else
            {
                FromY = From.MapMapContainer.OffsetY;
            }
            return new Vector2((float)(To.OriginX - FromX), (float)(To.OriginY - FromY));
        }

        /// <summary>
        /// Body-blocking volumes and model hulls, moved by Shift on the ground plane.
        /// </summary>
        public static void Solids(IList<FurnitureItem> Furniture, IList<BuildingItem> Buildings, Vector2 Shift, List<BoxVolume> Into, PlacedPiece Ignore = null)
        {
            Solids(Furniture, Buildings, Shift, Into, Ignore, null);
        }

        internal static void Solids(IList<FurnitureItem> Furniture, IList<BuildingItem> Buildings, Vector2 Shift, List<BoxVolume> Into, PlacedPiece Ignore, FurnitureItem OmittedObstacle)
        {
            if (Into == null)
            {
                return;
            }

            if (Furniture != null)
            {
                foreach (FurnitureItem ActiveFurniture in Furniture)
                {
                    if (ActiveFurniture != null && ActiveFurniture != Ignore && ActiveFurniture != OmittedObstacle && ActiveFurniture.BlocksBody())
                    {
                        if (BuiltDoor.SharesOpening(Ignore, ActiveFurniture))
                        {
                            Into.Add(Moved(BuiltDoor.Swung(ActiveFurniture, 1f), Shift));
                            continue;
                        }
                        foreach (BoxVolume Solid in ActiveFurniture.CollisionVolumes())
                        {
                            Into.Add(Moved(Solid, Shift));
                        }
                    }
                }
            }

            if (Buildings == null)
            {
                return;
            }

            foreach (BuildingItem ActiveBuilding in Buildings)
            {
                if (ActiveBuilding == null || ActiveBuilding == Ignore)
                {
                    continue;
                }

                if (ActiveBuilding.BlocksBody())
                {
                    Into.Add(Moved(ActiveBuilding.Body, Shift));
                }
                if (ActiveBuilding.BlocksWithModel())
                {
                    foreach (BoxVolume Solid in ActiveBuilding.ModelSolids())
                    {
                        Into.Add(Moved(Solid, Shift));
                    }
                }

                BoxVolume Hull;
                if (ActiveBuilding.TryHull(out Hull))
                {
                    Into.Add(Moved(Hull, Shift));
                }
            }
        }

        /// <summary>
        /// Solids of every structure touching the chunk, in that chunk's local frame.
        /// A chunk outside any world only sees its own pieces.
        /// </summary>
        public static void SolidsAround(MapInfo Chunk, float Pad, List<BoxVolume> Into, PlacedPiece Ignore = null)
        {
            SolidsAround(Chunk, Pad, Into, Ignore, null);
        }

        internal static void SolidsAround(MapInfo Chunk, float Pad, List<BoxVolume> Into, PlacedPiece Ignore, FurnitureItem OmittedObstacle)
        {
            if (Chunk == null || Into == null)
            {
                return;
            }

            Solids(Chunk.LooseFurniture, Chunk.LooseBuildings, Vector2.Zero, Into, Ignore, OmittedObstacle);
            StructureSolidsAround(Chunk, Pad, Into, Ignore, OmittedObstacle);
        }

        public static void StructureSolidsAround(MapInfo Chunk, float Pad, List<BoxVolume> Into, PlacedPiece Ignore = null)
        {
            StructureSolidsAround(Chunk, Pad, Into, Ignore, null);
        }

        internal static void StructureSolidsAround(MapInfo Chunk, float Pad, List<BoxVolume> Into, PlacedPiece Ignore, FurnitureItem OmittedObstacle)
        {
            if (Chunk == null || Into == null || Chunk.Structures == null)
            {
                return;
            }

            List<Structure> ListActiveNear = new List<Structure>();
            Chunk.Structures.Around(Chunk, Pad, ListActiveNear);
            foreach (Structure ActiveStructure in ListActiveNear)
            {
                Solids(ActiveStructure.Furniture, ActiveStructure.Buildings, Between(Chunk, ActiveStructure), Into, Ignore, OmittedObstacle);
            }
        }

        /// <summary>
        /// Solids of every structure touching a rectangle local to the chunk, in that chunk's local frame.
        /// </summary>
        public static void SolidsWithin(MapInfo Chunk, float MinX, float MinY, float MaxX, float MaxY, List<BoxVolume> Into, PlacedPiece Ignore = null)
        {
            SolidsWithin(Chunk, MinX, MinY, MaxX, MaxY, Into, Ignore, null);
        }

        internal static void SolidsWithin(MapInfo Chunk, float MinX, float MinY, float MaxX, float MaxY, List<BoxVolume> Into, PlacedPiece Ignore, FurnitureItem OmittedObstacle)
        {
            if (Chunk == null || Into == null)
            {
                return;
            }

            Solids(Chunk.LooseFurniture, Chunk.LooseBuildings, Vector2.Zero, Into, Ignore, OmittedObstacle);
            if (Chunk.Structures == null)
            {
                return;
            }

            Vector2 Origin = OriginOf(Chunk);
            List<Structure> ListFound = new List<Structure>();
            Chunk.Structures.Overlapping(MinX + Origin.X, MinY + Origin.Y, MaxX + Origin.X, MaxY + Origin.Y, ListFound);
            foreach (Structure ActiveStructure in ListFound)
            {
                Solids(ActiveStructure.Furniture, ActiveStructure.Buildings, Between(Chunk, ActiveStructure), Into, Ignore, OmittedObstacle);
            }
        }

        public static void StructureSolidsWithin(MapInfo Chunk, float MinX, float MinY, float MaxX, float MaxY, List<BoxVolume> Into, PlacedPiece Ignore = null)
        {
            StructureSolidsWithin(Chunk, MinX, MinY, MaxX, MaxY, Into, Ignore, null);
        }

        internal static void StructureSolidsWithin(MapInfo Chunk, float MinX, float MinY, float MaxX, float MaxY, List<BoxVolume> Into, PlacedPiece Ignore, FurnitureItem OmittedObstacle)
        {
            if (Chunk == null || Into == null || Chunk.Structures == null)
            {
                return;
            }

            Vector2 Origin = OriginOf(Chunk);
            List<Structure> ListFound = new List<Structure>();
            Chunk.Structures.Overlapping(MinX + Origin.X, MinY + Origin.Y, MaxX + Origin.X, MaxY + Origin.Y, ListFound);
            foreach (Structure ActiveStructure in ListFound)
            {
                Solids(ActiveStructure.Furniture, ActiveStructure.Buildings, Between(Chunk, ActiveStructure), Into, Ignore, OmittedObstacle);
            }
        }

        static BoxVolume Moved(BoxVolume Volume, Vector2 Shift)
        {
            Volume.Position = new Vector3(Volume.Position.X + Shift.X, Volume.Position.Y + Shift.Y, Volume.Position.Z);
            return Volume;
        }

        /// <summary>
        /// Piece lists touching a rectangle local to the chunk. A chunk outside any world only sees its own pieces.
        /// </summary>
        public static void Near(MapInfo Chunk, float MinX, float MinY, float MaxX, float MaxY, List<Structure> Scratch, List<PieceGroup> Into)
        {
            if (Chunk == null || Into == null)
            {
                return;
            }

            Into.Add(new PieceGroup(Chunk.LooseFurniture, Chunk.LooseBuildings, Vector3.Zero));
            if (Chunk.Structures == null)
            {
                return;
            }

            Vector2 Origin = OriginOf(Chunk);
            Scratch.Clear();
            Chunk.Structures.Overlapping(MinX + Origin.X, MinY + Origin.Y, MaxX + Origin.X, MaxY + Origin.Y, Scratch);
            Grouped(Chunk, Scratch, Into);
        }

        public static void Near(MapInfo Chunk, float Pad, List<Structure> Scratch, List<PieceGroup> Into)
        {
            if (Chunk == null || Into == null)
            {
                return;
            }

            Into.Add(new PieceGroup(Chunk.LooseFurniture, Chunk.LooseBuildings, Vector3.Zero));
            if (Chunk.Structures == null)
            {
                return;
            }

            Scratch.Clear();
            Chunk.Structures.Around(Chunk, Pad, Scratch);
            Grouped(Chunk, Scratch, Into);
        }

        static void Grouped(MapInfo Chunk, List<Structure> Found, List<PieceGroup> Into)
        {
            foreach (Structure ActiveStructure in Found)
            {
                Vector2 Shift = Between(Chunk, ActiveStructure);
                Into.Add(new PieceGroup(ActiveStructure.Furniture, ActiveStructure.Buildings, new Vector3(Shift, 0f)));
            }
        }

        // Whether a plant at this place of the chunk, that spreads this far from its foot, would grow into something built. The pieces of the buildings don't need to be read.
        public static bool CoversGround(MapInfo Chunk, float LocalX, float LocalY, float PlantReach)
        {
            foreach (BuildingItem LoosePiece in Chunk.LooseBuildings)
            {
                if (new CoveredGround(LoosePiece).IsReached(LocalX, LocalY, PlantReach))
                {
                    return true;
                }
            }

            if (Chunk.Structures == null)
            {
                return false;
            }

            Vector2 Origin = OriginOf(Chunk);
            return Chunk.Structures.CoversGround(Origin.X + LocalX, Origin.Y + LocalY, PlantReach);
        }

        public bool CoversGround(float WorldX, float WorldY, float PlantReach)
        {
            Settle();
            int LastX = Cell(WorldX + PlantReach);
            int LastY = Cell(WorldY + PlantReach);
            for (int Y = Cell(WorldY - PlantReach); Y <= LastY; Y++)
            {
                for (int X = Cell(WorldX - PlantReach); X <= LastX; X++)
                {
                    if (!DicCell.TryGetValue(Key(X, Y), out List<Structure> ListBucket))
                    {
                        continue;
                    }

                    foreach (Structure NearbyStructure in ListBucket)
                    {
                        if (NearbyStructure.CoversGround(WorldX, WorldY, PlantReach))
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        void Gather(float MinX, float MinY, float MaxX, float MaxY, List<Structure> Found)
        {
            int CellMinX = Cell(MinX);
            int CellMinY = Cell(MinY);
            int CellMaxX = Cell(MaxX);
            int CellMaxY = Cell(MaxY);
            long Cells = (long)(CellMaxX - CellMinX + 1) * (CellMaxY - CellMinY + 1);
            if (Cells > ListStructure.Count)
            {
                foreach (Structure ActiveStructure in ListStructure)
                {
                    Consider(ActiveStructure, MinX, MinY, MaxX, MaxY, Found);
                }

                return;
            }

            for (int Y = CellMinY; Y <= CellMaxY; Y++)
            {
                for (int X = CellMinX; X <= CellMaxX; X++)
                {
                    List<Structure> ListBucket;
                    if (!DicCell.TryGetValue(Key(X, Y), out ListBucket))
                    {
                        continue;
                    }

                    foreach (Structure ActiveStructure in ListBucket)
                    {
                        Consider(ActiveStructure, MinX, MinY, MaxX, MaxY, Found);
                    }
                }
            }
        }

        public void Settle()
        {
            for (int S = 0; S < ListStale.Count; S++)
            {
                Structure Stale = ListStale[S];
                if (Stale.Gone || !Stale.Dirty)
                {
                    continue;
                }

                Refresh(Stale);
            }

            ListStale.Clear();
        }

        internal void Queue(Structure Stale)
        {
            ListStale.Add(Stale);
            WorldStream.QueueWildStructureSave(Stale);
        }

        public static Vector2 OriginOf(MapInfo Home)
        {
            if (Home == null || Home.MapMapContainer == null)
            {
                return Vector2.Zero;
            }

            return new Vector2(Home.MapMapContainer.OffsetX, Home.MapMapContainer.OffsetY);
        }

        internal static void Grow(BoxVolume Volume, Vector2 Shift, float Pad, ref Vector3 Min, ref Vector3 Max)
        {
            float Cose = Math.Abs((float)Math.Cos(Volume.Angle));
            float Sine = Math.Abs((float)Math.Sin(Volume.Angle));
            float HalfX = Cose * Volume.Width * 0.5f + Sine * Volume.Length * 0.5f + Pad;
            float HalfY = Sine * Volume.Width * 0.5f + Cose * Volume.Length * 0.5f + Pad;
            float X = Volume.Position.X + Shift.X;
            float Y = Volume.Position.Y + Shift.Y;
            float Bottom = Math.Min(Volume.Position.Z, Volume.Position.Z + Volume.Height);
            float Top = Math.Max(Volume.Position.Z, Volume.Position.Z + Volume.Height);
            Min = new Vector3(Math.Min(Min.X, X - HalfX), Math.Min(Min.Y, Y - HalfY), Math.Min(Min.Z, Bottom));
            Max = new Vector3(Math.Max(Max.X, X + HalfX), Math.Max(Max.Y, Y + HalfY), Math.Max(Max.Z, Top));
        }

        void Consider(Structure Candidate, float MinX, float MinY, float MaxX, float MaxY, List<Structure> Found)
        {
            if (Candidate.Gone || !Candidate.Indexed || Candidate.Stamp == Stamp)
            {
                return;
            }

            BoundingBox Box = Candidate.Box;
            if (Box.Min.X > MaxX || Box.Max.X < MinX || Box.Min.Y > MaxY || Box.Max.Y < MinY)
            {
                return;
            }

            Candidate.Stamp = Stamp;
            Found.Add(Candidate);
        }

        internal void ChangeLot(Structure House, BuildingZone Lot, Point Storage)
        {
            if (House.Lot != null)
            {
                House.Lot.Structure = null;
                House.Lot.StructureId = 0;
            }
            House.Lot = Lot;
            if (Lot == null)
            {
                House.StorageChunkX = Storage.X;
                House.StorageChunkZ = Storage.Y;
                if (Saved.Remove(House.Id))
                {
                    Deleted.Add(House.Id);
                }
            }
            else
            {
                House.StorageChunkX = null;
                House.StorageChunkZ = null;
                Deleted.Remove(House.Id);
                Lot.Structure = House;
                Lot.StructureId = House.Id;
            }
            House.SavedRevision = -1;
            WorldStream.QueueChunkSave(WorldStream.ChunkAt(Storage.X, Storage.Y, true));
        }

        internal void RemoveLotHouse(Structure House)
        {
            foreach (FurnitureItem Furnishing in House.Furniture)
            {
                FurnitureUse.ReleaseAll(Furnishing);
            }
            Drop(House);
            House.Lot.Structure = null;
            House.Lot.StructureId = 0;
        }

        internal void RemoveEmptyStructure(Structure House)
        {
            Drop(House);
            if (House.Lot != null && House.Lot.Structure == House)
            {
                House.Lot.Structure = null;
                House.Lot.StructureId = 0;
            }
        }

        internal void ReturnLotHouse(Structure House)
        {
            ReturnStructure(House);
        }

        internal void ReturnStructure(Structure House)
        {
            House.Gone = false;
            House.Slot = ListStructure.Count;
            if (House.Lot != null)
            {
                House.Lot.Structure = House;
                House.Lot.StructureId = House.Id;
            }
            House.SavedRevision = -1;
            Deleted.Remove(House.Id);
            DicId.Add(House.Id, House);
            ListStructure.Add(House);
            Refresh(House);
        }

        void Drop(Structure Gone)
        {
            Unindex(Gone);
            Gone.Gone = true;
            DicId.Remove(Gone.Id);
            if (Saved.Remove(Gone.Id))
            {
                Deleted.Add(Gone.Id);
            }

            int Last = ListStructure.Count - 1;
            Structure Moved = ListStructure[Last];
            ListStructure[Gone.Slot] = Moved;
            Moved.Slot = Gone.Slot;
            ListStructure.RemoveAt(Last);
        }

        void Refresh(Structure Target)
        {
            Target.Dirty = false;
            Target.Measure();
            int MinX = Cell(Target.Box.Min.X);
            int MinY = Cell(Target.Box.Min.Y);
            int MaxX = Cell(Target.Box.Max.X);
            int MaxY = Cell(Target.Box.Max.Y);
            if (Target.Indexed && MinX == Target.CellMinX && MinY == Target.CellMinY && MaxX == Target.CellMaxX && MaxY == Target.CellMaxY)
            {
                return;
            }

            Unindex(Target);
            Target.CellMinX = MinX;
            Target.CellMinY = MinY;
            Target.CellMaxX = MaxX;
            Target.CellMaxY = MaxY;
            for (int Y = MinY; Y <= MaxY; Y++)
            {
                for (int X = MinX; X <= MaxX; X++)
                {
                    long Id = Key(X, Y);
                    List<Structure> ListBucket;
                    if (!DicCell.TryGetValue(Id, out ListBucket))
                    {
                        ListBucket = new List<Structure>();
                        DicCell.Add(Id, ListBucket);
                    }

                    ListBucket.Add(Target);
                }
            }

            Target.Indexed = true;
        }

        void Unindex(Structure Target)
        {
            if (!Target.Indexed)
            {
                return;
            }

            for (int Y = Target.CellMinY; Y <= Target.CellMaxY; Y++)
            {
                for (int X = Target.CellMinX; X <= Target.CellMaxX; X++)
                {
                    long Id = Key(X, Y);
                    List<Structure> ListBucket;
                    if (!DicCell.TryGetValue(Id, out ListBucket))
                    {
                        continue;
                    }

                    ListBucket.Remove(Target);
                    if (ListBucket.Count == 0)
                    {
                        DicCell.Remove(Id);
                    }
                }
            }

            Target.Indexed = false;
        }

        static int Cell(float Value)
        {
            return (int)Math.Floor(Value / CellSize);
        }

        static long Key(int X, int Y)
        {
            return ((long)X << 32) ^ (uint)Y;
        }
    }

}
