using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // World-space footprints of freestanding pieces. The grid only accelerates point queries.
    internal sealed class ForestClearance
    {
        internal const float TreeMargin = 12f;
        const float CellSize = 256f;
        readonly Dictionary<Point, List<LotRect>> DicStoredFootprints;
        internal int FootprintCount { get; private set; }
        readonly Dictionary<long, List<LotRect>> DicFootprints;

        internal ForestClearance()
        {
            DicStoredFootprints = new Dictionary<Point, List<LotRect>>();
            DicFootprints = new Dictionary<long, List<LotRect>>();
        }

        internal bool Update(MapInfo Chunk)
        {
            Point Storage = new Point(Chunk.ChunkX, Chunk.ChunkZ);
            List<LotRect> ListPlaced = new List<LotRect>();
            Vector2 Origin = new Vector2(Chunk.MapMapContainer.OffsetX, Chunk.MapMapContainer.OffsetY);
            IncludeBuildings(Chunk.LooseBuildings, Origin, ListPlaced);
            if (Chunk.Structures != null)
            {
                foreach (Structure StoredStructure in Chunk.Structures.Structures)
                {
                    if (StoredStructure.Lot == null && StoredStructure.StorageChunkX == Storage.X && StoredStructure.StorageChunkZ == Storage.Y)
                    {
                        Origin = new Vector2(Convert.ToSingle(StoredStructure.OriginX), Convert.ToSingle(StoredStructure.OriginY));
                        IncludeBuildings(StoredStructure.Buildings, Origin, ListPlaced);
                    }
                }
            }

            if (DicStoredFootprints.TryGetValue(Storage, out List<LotRect> ListPrevious))
            {
                if (SameFootprints(ListPrevious, ListPlaced))
                {
                    return false;
                }
                DicStoredFootprints.Remove(Storage);
                foreach (LotRect Previous in ListPrevious)
                {
                    Index(Previous, false);
                }
                FootprintCount -= ListPrevious.Count;
            }
            else if (ListPlaced.Count == 0)
            {
                return false;
            }

            foreach (LotRect Footprint in ListPlaced)
            {
                Store(Storage, Footprint);
            }
            return true;
        }

        static bool SameFootprints(List<LotRect> ListPrevious, List<LotRect> ListPlaced)
        {
            if (ListPrevious.Count != ListPlaced.Count)
            {
                return false;
            }
            for (int F = 0; F < ListPlaced.Count; F++)
            {
                LotRect Previous = ListPrevious[F];
                LotRect Placed = ListPlaced[F];
                if (Placed.Center != Previous.Center || Placed.Half != Previous.Half || Placed.Angle != Previous.Angle)
                {
                    return false;
                }
            }
            return true;
        }

        static void IncludeBuildings(List<BuildingItem> ListBuildings, Vector2 Origin, List<LotRect> ListPlaced)
        {
            foreach (BuildingItem PlacedBuilding in ListBuildings)
            {
                if (PlacedBuilding == null)
                {
                    continue;
                }

                Vector2 Center = Origin + new Vector2(PlacedBuilding.Position.X, PlacedBuilding.Position.Y);
                Vector2 Half = new Vector2(PlacedBuilding.Width, PlacedBuilding.Length) * 0.5f + new Vector2(TreeMargin);
                if (PlacedBuilding.Interaction == "Bridge")
                {
                    // Carry the deck clearance one deck width onto each bank, along the direction of travel.
                    Half.Y += PlacedBuilding.Width;
                }
                ListPlaced.Add(new LotRect(Center, Half, PlacedBuilding.Angle));
            }
        }

        internal void Read(BinaryReader Reader, int Count)
        {
            for (int F = 0; F < Count; F++)
            {
                Point Storage = new Point(Reader.ReadInt32(), Reader.ReadInt32());
                Vector2 Center = new Vector2(Reader.ReadSingle(), Reader.ReadSingle());
                Vector2 Half = new Vector2(Reader.ReadSingle(), Reader.ReadSingle());
                Store(Storage, new LotRect(Center, Half, Reader.ReadSingle()));
            }
        }

        internal void Write(BinaryWriter Writer)
        {
            foreach (KeyValuePair<Point, List<LotRect>> Stored in DicStoredFootprints)
            {
                foreach (LotRect Footprint in Stored.Value)
                {
                    Writer.Write(Stored.Key.X);
                    Writer.Write(Stored.Key.Y);
                    Writer.Write(Footprint.Center.X);
                    Writer.Write(Footprint.Center.Y);
                    Writer.Write(Footprint.Half.X);
                    Writer.Write(Footprint.Half.Y);
                    Writer.Write(Footprint.Angle);
                }
            }
        }

        void Store(Point Storage, LotRect Footprint)
        {
            if (!DicStoredFootprints.TryGetValue(Storage, out List<LotRect> ListStored))
            {
                ListStored = new List<LotRect>();
                DicStoredFootprints.Add(Storage, ListStored);
            }
            ListStored.Add(Footprint);
            FootprintCount++;
            Index(Footprint, true);
        }

        void Index(LotRect Footprint, bool Add)
        {
            Footprint.Bounds(out float MinX, out float MinZ, out float MaxX, out float MaxZ);
            for (int Z = Cell(MinZ); Z <= Cell(MaxZ); Z++)
            {
                for (int X = Cell(MinX); X <= Cell(MaxX); X++)
                {
                    long Key = WorldStream.Key(X, Z);
                    if (!Add)
                    {
                        List<LotRect> ListOld = DicFootprints[Key];
                        ListOld.Remove(Footprint);
                        if (ListOld.Count == 0)
                        {
                            DicFootprints.Remove(Key);
                        }
                        continue;
                    }
                    if (!DicFootprints.TryGetValue(Key, out List<LotRect> ListNearby))
                    {
                        ListNearby = new List<LotRect>();
                        DicFootprints.Add(Key, ListNearby);
                    }
                    ListNearby.Add(Footprint);
                }
            }
        }

        internal bool Occupied(Vector2 Site)
        {
            if (DicFootprints.TryGetValue(WorldStream.Key(Cell(Site.X), Cell(Site.Y)), out List<LotRect> ListNearby))
            {
                foreach (LotRect Footprint in ListNearby)
                {
                    if (Footprint.Contains(Site.X, Site.Y))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        static int Cell(float Position)
        {
            return Convert.ToInt32(MathF.Floor(Position / CellSize));
        }
    }
}
