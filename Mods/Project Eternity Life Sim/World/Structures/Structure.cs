using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A house, castle, or loose prop: pieces that belong together, owned by the world instead of a chunk.
    /// Pieces are stored relative to the structure origin, independently of any chunk.
    /// </summary>
    public sealed class Structure
    {
        public readonly int Id;
        public readonly StructureWorld World;
        public BuildingZone Lot { get; internal set; }
        public readonly double OriginX;
        public readonly double OriginY;
        // Wild structure storage partition only; lot structures are saved separately.
        public int? StorageChunkX { get; internal set; }
        public int? StorageChunkZ { get; internal set; }
        public readonly List<FurnitureItem> Furniture;
        internal readonly List<LifeSimStep> PrivateFurnitureUsers;
        public readonly List<BuildingItem> Buildings;
        // What its rooms are for, set in the editor's interior check. Saved with lot buildings only.
        public readonly List<RoomRoleMark> ListRoomRoles;
        // The ground it covers, and the revision this was found at. The index of the structures keeps it, so it is known before the pieces are read.
        private List<CoveredGround> ListCoveredGround;
        private int CoveredGroundRevision;

        internal System.Threading.Tasks.Task<byte[]> PieceRead;
        internal BoundingBox Box;
        internal bool Dirty;
        internal bool Gone;
        internal bool Indexed;
        internal int Slot;
        internal int Stamp;
        internal int CellMinX;
        internal int CellMinY;
        internal int CellMaxX;
        internal int CellMaxY;
        internal int EditorViewCount;
        internal int SavedRevision = -1;
        public bool PiecesLoaded { get; internal set; } = true;
        // Set for a building on a lot: past the distance where its pieces are drawn. They can be loaded all the same, for the residents around it.
        internal bool IsFarFromPlayers;

        public int Revision { get; internal set; }
        public string Name { get; internal set; } = string.Empty;

        public string DisplayName
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(Name))
                {
                    return Name;
                }
                if (Lot != null && !string.IsNullOrWhiteSpace(Lot.Name))
                {
                    return Lot.Name;
                }
                return "Building " + Id;
            }
        }

        public int Count
        {
            get
            {
                return Furniture.Count + Buildings.Count;
            }
        }

        public bool Alive
        {
            get
            {
                return !Gone;
            }
        }

        /// <summary>
        /// World space, sim axes: X and Y on the ground, Z up.
        /// </summary>
        public BoundingBox Bounds
        {
            get
            {
                World.Settle();
                return Box;
            }
        }

        public Vector2 Origin
        {
            get
            {
                return new Vector2((float)OriginX, (float)OriginY);
            }
        }

        internal Structure(StructureWorld World, int Id, BuildingZone Lot, double OriginX, double OriginY, int? StorageChunkX, int? StorageChunkZ)
        {
            Furniture = new List<FurnitureItem>();
            PrivateFurnitureUsers = new List<LifeSimStep>();
            Buildings = new List<BuildingItem>();
            ListRoomRoles = new List<RoomRoleMark>();
            ListCoveredGround = new List<CoveredGround>();
            CoveredGroundRevision = -1;
            this.World = World;
            this.Id = Id;
            this.Lot = Lot;
            this.OriginX = OriginX;
            this.OriginY = OriginY;
            this.StorageChunkX = StorageChunkX;
            this.StorageChunkZ = StorageChunkZ;
        }

        // Whether the world's save holds the structure, in its lot or with a chunk.
        public bool IsSaved()
        {
            return Lot != null || StorageChunkX.HasValue;
        }

        public List<CoveredGround> GetCoveredGround()
        {
            if (PiecesLoaded && CoveredGroundRevision != Revision)
            {
                ListCoveredGround = CoveredGround.GetCoveredBy(Buildings, Furniture);
                CoveredGroundRevision = Revision;
            }

            return ListCoveredGround;
        }

        internal void RestoreCoveredGround(List<CoveredGround> ListSavedGround)
        {
            ListCoveredGround = ListSavedGround;
            CoveredGroundRevision = Revision;
        }

        // Whether the building is drawn piece by piece. Otherwise its simpler model stands in for it.
        public bool ShowsPieces()
        {
            return PiecesLoaded && !IsFarFromPlayers;
        }

        // Whether a plant at this place of the world, that spreads this far from its foot, would grow into it.
        public bool CoversGround(float WorldX, float WorldY, float PlantReach)
        {
            if (WorldX < Box.Min.X - PlantReach || WorldX > Box.Max.X + PlantReach || WorldY < Box.Min.Y - PlantReach || WorldY > Box.Max.Y + PlantReach)
            {
                return false;
            }

            float LocalX = Convert.ToSingle(WorldX - OriginX);
            float LocalY = Convert.ToSingle(WorldY - OriginY);
            foreach (CoveredGround PieceGround in GetCoveredGround())
            {
                if (PieceGround.IsReached(LocalX, LocalY, PlantReach))
                {
                    return true;
                }
            }

            return false;
        }

        internal void Stale()
        {
            Revision++;
            if (Dirty || Gone)
            {
                return;
            }

            Dirty = true;
            World.Queue(this);
        }

        internal void Take(PlacedPiece Piece)
        {
            Revision++;
            Piece.Structure = this;
            if (Piece is BuildingItem Building)
            {
                Buildings.Add(Building);
            }
            else if (Piece is FurnitureItem Item)
            {
                Furniture.Add(Item);
            }
        }

        internal void Release(PlacedPiece Piece)
        {
            Revision++;
            Piece.Structure = null;
            if (Piece is BuildingItem Building)
            {
                Buildings.Remove(Building);
            }
            else if (Piece is FurnitureItem Item)
            {
                Furniture.Remove(Item);
            }
        }

        internal void Measure()
        {
            if (!PiecesLoaded)
            {
                return;
            }

            Vector2 Shift = Origin;
            Vector3 Min = new Vector3(float.MaxValue);
            Vector3 Max = new Vector3(float.MinValue);
            for (int B = 0; B < Buildings.Count; B++)
            {
                StructureWorld.Grow(Buildings[B].Reach(), Shift, 0f, ref Min, ref Max);
            }

            for (int F = 0; F < Furniture.Count; F++)
            {
                StructureWorld.Grow(Furniture[F].Reach(), Shift, 0f, ref Min, ref Max);
            }

            if (Min.X > Max.X)
            {
                Box = new BoundingBox(new Vector3(Shift, 0f), new Vector3(Shift, 0f));
            }
            else
            {
                Box = new BoundingBox(Min, Max);
            }
        }
    }

    /// <summary>
    /// Pieces seen from another chunk: add Shift to their position to express it in the asking chunk's frame.
    /// </summary>
}
