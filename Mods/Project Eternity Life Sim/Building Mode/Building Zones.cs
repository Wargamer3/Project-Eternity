using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The part of a lot inside one loaded chunk, as a chunk-local box. A cache rebuilt from the lot, never saved.
    /// </summary>
    public static class BuildingZones
    {

        public const float PadBlend = 48f;
        public static List<ZoneFootprint> Cover(IList<MapInfo> Maps, Vector3 WorldA, Vector3 WorldB)
        {
            List<ZoneFootprint> ListFound = new List<ZoneFootprint>();
            if (Maps == null)
            {
                return ListFound;
            }

            float Left = Math.Min(WorldA.X, WorldB.X);
            float Right = Math.Max(WorldA.X, WorldB.X);
            float Top = Math.Min(WorldA.Y, WorldB.Y);
            float Bottom = Math.Max(WorldA.Y, WorldB.Y);
            for (int M = 0; M < Maps.Count; M++)
            {
                MapInfo Map = Maps[M];
                if (Map == null || Map.MapMapContainer == null || Map.MapMapContainer.SpanX <= 0f || Map.MapMapContainer.SpanY <= 0f)
                {
                    continue;
                }

                float X0 = Map.MapMapContainer.OffsetX;
                float Y0 = Map.MapMapContainer.OffsetY;
                float X1 = X0 + Map.MapMapContainer.SpanX;
                float Y1 = Y0 + Map.MapMapContainer.SpanY;
                float L = Math.Max(Left, X0);
                float R = Math.Min(Right, X1);
                float T = Math.Max(Top, Y0);
                float B = Math.Min(Bottom, Y1);
                if (R < L || B < T)
                {
                    continue;
                }

                ZoneFootprint Foot = new ZoneFootprint(null);
                Foot.Chunk = Map;
                Foot.Min = new Vector3(L - X0, T - Y0, 0f);
                Foot.Max = new Vector3(R - X0, B - Y0, 0f);
                ListFound.Add(Foot);
            }

            return ListFound;
        }

        /// <summary>
        /// Registers a new lot and levels the ground under it.
        /// </summary>
        public static void Add(LotWorld World, BuildingZone Zone, IEnumerable<MapInfo> Loaded)
        {
            Add(World, Zone, Loaded, null);
        }

        internal static void Add(LotWorld World, BuildingZone Zone, IEnumerable<MapInfo> Loaded, WorldTerrainStroke Grading)
        {
            World.Add(Zone, Loaded);
            Grade(Zone, Grading);
            Rebuild(Zone);
            WorldStream.QueueLotsSave(World);
        }

        static void Grade(BuildingZone Zone, WorldTerrainStroke Grading)
        {
            double LotMinX;
            double LotMinY;
            double LotMaxX;
            double LotMaxY;
            if (!Zone.Bounds(out LotMinX, out LotMinY, out LotMaxX, out LotMaxY))
            {
                return;
            }

            float MinX = (float)LotMinX;
            float MinY = (float)LotMinY;
            float MaxX = (float)LotMaxX;
            float MaxY = (float)LotMaxY;
            List<MapInfo> ListLand = Around(Zone, MinX, MinY, MaxX, MaxY, PadBlend);
            float Height;
            if (!Mean(ListLand, Zone, MinX, MinY, MaxX, MaxY, out Height))
            {
                return;
            }

            List<MapInfo> ListChanged = new List<MapInfo>();
            for (int L = 0; L < ListLand.Count; L++)
            {
                MapInfo Chunk = ListLand[L];
                if (Chunk == null || Chunk.Heights == null || Chunk.MapMapContainer == null)
                {
                    continue;
                }

                if (Grading != null)
                {
                    Grading.CapturePad(Chunk, MinX, MinY, MaxX, MaxY, PadBlend);
                }
                Chunk.Kind = GroundKind.Heightmap;
                Chunk.Heights.LevelPad(Chunk.MapMapContainer.OffsetX, Chunk.MapMapContainer.OffsetY, MinX, MinY, MaxX, MaxY, Height, PadBlend, Zone.SignedDistanceWorld);
                ListChanged.Add(Chunk);
            }

            if (ListChanged.Count == 0)
            {
                return;
            }

            Zone.Level = Height;
            Zone.Graded = true;
            for (int F = 0; F < Zone.Footprints.Count; F++)
            {
                ZoneFootprint Foot = Zone.Footprints[F];
                Foot.Min = new Vector3(Foot.Min.X, Foot.Min.Y, Height);
                Foot.Max = new Vector3(Foot.Max.X, Foot.Max.Y, Height);
            }

            if (Zone.EntryChunk != null && Zone.EntryChunk.Heights != null)
            {
                float Ground;
                float SlopeX;
                float SlopeY;
                if (Zone.EntryChunk.Heights.Sample(Zone.Entry.X, Zone.Entry.Y, out Ground, out SlopeX, out SlopeY))
                {
                    Zone.Entry = new Vector3(Zone.Entry.X, Zone.Entry.Y, Ground);
                    Zone.Door = new Vector3(Zone.Door.X, Zone.Door.Y, Ground);
                }
            }

            RefreshGround(ListChanged);
        }

        /// <summary>
        /// Levels the ground under a building placed outside a lot to the height of its base, so the terrain does not come through its
        /// floor, and blends it into the land around like a lot's pad. Grading keeps the old ground so the placement can be undone.
        /// </summary>
        internal static void GradeFootprint(LotRect WorldFootprint, float Height, WorldTerrainStroke Grading)
        {
            float MinX;
            float MinY;
            float MaxX;
            float MaxY;
            WorldFootprint.Bounds(out MinX, out MinY, out MaxX, out MaxY);
            List<MapInfo> ListLand = new List<MapInfo>();
            KeepChunksAround(ListLand, MinX, MinY, MaxX, MaxY, PadBlend);
            List<MapInfo> ListChanged = new List<MapInfo>();
            foreach (MapInfo Land in ListLand)
            {
                if (Land.Heights == null || Land.MapMapContainer == null)
                {
                    continue;
                }

                Grading.CapturePad(Land, MinX, MinY, MaxX, MaxY, PadBlend);
                Land.Kind = GroundKind.Heightmap;
                Land.Heights.LevelPad(Land.MapMapContainer.OffsetX, Land.MapMapContainer.OffsetY, MinX, MinY, MaxX, MaxY, Height, PadBlend, WorldFootprint.SignedDistance);
                ListChanged.Add(Land);
            }

            RefreshGround(ListChanged);
        }

        static void RefreshGround(List<MapInfo> ListChanged)
        {
            for (int C = 0; C < ListChanged.Count; C++)
            {
                MapInfo Chunk = ListChanged[C];
                Chunk.Heights.Rebuild();
                if (Chunk.Forest != null && Chunk.Forest.HasTrees)
                {
                    ForestScatter.Fill(Chunk);
                }

                WorldStream.OpenView(Chunk);
                WorldStream.Submit(Chunk);
                WorldStream.QueueChunkSave(Chunk);
            }
        }

        static List<MapInfo> Around(BuildingZone Zone, float MinX, float MinY, float MaxX, float MaxY, float Blend)
        {
            List<MapInfo> ListFound = new List<MapInfo>();
            for (int F = 0; F < Zone.Footprints.Count; F++)
            {
                MapInfo SelectedChunk;

                if (Zone.Footprints[F] == null)
                {
                    SelectedChunk = null;
                }
                else
                {
                    SelectedChunk = Zone.Footprints[F].Chunk;
                }

                Keep(ListFound, SelectedChunk);
            }

            KeepChunksAround(ListFound, MinX, MinY, MaxX, MaxY, Blend);
            return ListFound;
        }

        // Adds the chunks the rectangle and its blend reach, loading them, to those already found.
        static void KeepChunksAround(List<MapInfo> ListFound, float MinX, float MinY, float MaxX, float MaxY, float Blend)
        {
            if (WorldStream.Slot == null || WorldStream.Slot.ChunkSize <= 1f)
            {
                return;
            }

            float Size = WorldStream.Slot.ChunkSize;
            int X0 = (int)Math.Floor((MinX - Blend) / Size);
            int X1 = (int)Math.Floor((MaxX + Blend) / Size);
            int Z0 = (int)Math.Floor((MinY - Blend) / Size);
            int Z1 = (int)Math.Floor((MaxY + Blend) / Size);
            for (int Z = Z0; Z <= Z1; Z++)
            {
                for (int X = X0; X <= X1; X++)
                {
                    if (!Holds(ListFound, X, Z, Size))
                    {
                        Keep(ListFound, WorldStream.ChunkAt(X, Z, true));
                    }
                }
            }
        }

        static bool Holds(List<MapInfo> Found, int X, int Z, float Size)
        {
            float OriginX = X * Size;
            float OriginY = Z * Size;
            for (int F = 0; F < Found.Count; F++)
            {
                MapInfo Chunk = Found[F];
                if (Chunk != null && Chunk.MapMapContainer != null)
                {
                    float DX = Chunk.MapMapContainer.OffsetX - OriginX;
                    float DY = Chunk.MapMapContainer.OffsetY - OriginY;
                    if (DX > -1f && DX < 1f && DY > -1f && DY < 1f)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        static void Keep(List<MapInfo> Found, MapInfo Chunk)
        {
            if (Chunk == null || Found.Contains(Chunk))
            {
                return;
            }

            Found.Add(Chunk);
        }

        static bool Mean(List<MapInfo> Land, BuildingZone Zone, float MinX, float MinY, float MaxX, float MaxY, out float Height)
        {
            Height = 0f;
            double Sum = 0d;
            int Count = 0;
            for (int L = 0; L < Land.Count; L++)
            {
                MapInfo Chunk = Land[L];
                HeightField Field;
                if (Chunk == null)
                {
                    Field = null;
                }
                else
                {
                    Field = Chunk.Heights;
                }
                if (Field == null || Field.Heights == null || Field.Spacing <= 0.01f || Chunk.MapMapContainer == null)
                {
                    continue;
                }

                float OriginX = Chunk.MapMapContainer.OffsetX;
                float OriginY = Chunk.MapMapContainer.OffsetY;
                for (int Z = 0; Z < Field.SamplesZ; Z++)
                {
                    for (int X = 0; X < Field.SamplesX; X++)
                    {
                        float WorldX = OriginX + X * Field.Spacing;
                        float WorldY = OriginY + Z * Field.Spacing;
                        if (WorldX < MinX || WorldY < MinY || WorldX > MaxX || WorldY > MaxY || !Zone.ContainsWorld(WorldX, WorldY))
                        {
                            continue;
                        }

                        Sum += Field.At(X, Z);
                        Count++;
                    }
                }
            }

            if (Count == 0)
            {
                return false;
            }

            Height = (float)(Sum / Count);
            return true;
        }

        /// <summary>
        /// Removes a lot and every piece standing inside it.
        /// </summary>
        public static void Delete(LotWorld World, BuildingZone Zone, PlaySession Session = null)
        {
            List<ZoneFootprint> ListFeet = new List<ZoneFootprint>(Zone.Footprints);
            World.Remove(Zone);
            for (int F = 0; F < ListFeet.Count; F++)
            {
                ClearFoot(ListFeet[F], Session);
            }

            WorldStream.QueueLotsSave(World);
        }

        public static bool Allows(MapInfo Chunk, float LocalX, float LocalY)
        {
            return At(Chunk, LocalX, LocalY) != null;
        }

        public static BuildingZone At(MapInfo Chunk, float LocalX, float LocalY)
        {
            if (Chunk == null || Chunk.Zones == null)
            {
                return null;
            }

            for (int Z = 0; Z < Chunk.Zones.Count; Z++)
            {
                BuildingZone Zone = Chunk.Zones[Z];
                if (Zone != null && Zone.Contains(Chunk, LocalX, LocalY))
                {
                    return Zone;
                }
            }

            return null;
        }

        public static BuildingZone Shared(MapInfo Start, float StartX, float StartY, MapInfo Goal, float GoalX, float GoalY)
        {
            if (Start == null || Start.Zones == null || Goal == null)
            {
                return null;
            }

            for (int Z = 0; Z < Start.Zones.Count; Z++)
            {
                BuildingZone Zone = Start.Zones[Z];
                if (Zone != null && Zone.Contains(Start, StartX, StartY) && Zone.Contains(Goal, GoalX, GoalY))
                {
                    return Zone;
                }
            }

            return null;
        }

        public static BuildingZone Named(PlayerCharacter Owner, string Name)
        {
            if (Owner == null || string.IsNullOrEmpty(Name))
            {
                return null;
            }

            List<BuildingZone> ListSeen = new List<BuildingZone>();
            if (Owner.SharedMapContex != null && Owner.SharedMapContex.RootMapContainer != null)
            {
                Consider(ListSeen, Owner.SharedMapContex.RootMapContainer.Lots.Lots, Name);
            }

            MapInfo Here;
            if (Owner.SharedMapContex == null)
            {
                Here = null;
            }
            else
            {
                Here = Owner.SharedMapContex.CurrentMapInfo;
            }
            if (Here != null)
            {
                Consider(ListSeen, Here.Zones, Name);
            }

            if (Owner.AI.Belief != null && Owner.AI.Belief.ListKnownArea != null)
            {
                for (int K = 0; K < Owner.AI.Belief.ListKnownArea.Count; K++)
                {
                    MapInfo Area = Owner.AI.Belief.ListKnownArea[K];
                    if (Area != null)
                    {
                        Consider(ListSeen, Area.Zones, Name);
                    }
                }
            }

            return SelectNamed(Owner, ListSeen);
        }

        public static BuildingZone KnownNamed(PlayerCharacter Owner, string Name)
        {
            if (Owner == null || string.IsNullOrEmpty(Name))
            {
                return null;
            }

            List<BuildingZone> ListSeen = new List<BuildingZone>();
            MapInfo Here;
            if (Owner.SharedMapContex == null)
            {
                Here = null;
            }
            else
            {
                Here = Owner.SharedMapContex.CurrentMapInfo;
            }
            if (Here != null)
            {
                Consider(ListSeen, Here.Zones, Name);
            }

            if (Owner.AI.Belief != null && Owner.AI.Belief.ListKnownArea != null)
            {
                for (int K = 0; K < Owner.AI.Belief.ListKnownArea.Count; K++)
                {
                    MapInfo Area = Owner.AI.Belief.ListKnownArea[K];
                    if (Area != null)
                    {
                        Consider(ListSeen, Area.Zones, Name);
                    }
                }
            }

            return SelectNamed(Owner, ListSeen);
        }

        static BuildingZone SelectNamed(PlayerCharacter Owner, List<BuildingZone> Seen)
        {
            BuildingZone Found = null;
            for (int S = 0; S < Seen.Count; S++)
            {
                if (!Seen[S].Public)
                {
                    continue;
                }

                if (Seen[S].Town >= 0 && Seen[S].Town == Owner.CityId)
                {
                    return Seen[S];
                }

                if (Found == null)
                {
                    Found = Seen[S];
                }
            }

            return Found;
        }

        public static void Rebuild(BuildingZone Zone)
        {
            if (Zone == null)
            {
                return;
            }

            for (int F = 0; F < Zone.Footprints.Count; F++)
            {
                Zone.Footprints[F].Stale();
            }
        }

        public static void Refresh(MapInfo Chunk)
        {
            if (Chunk == null || Chunk.Zones == null)
            {
                return;
            }

            for (int Z = 0; Z < Chunk.Zones.Count; Z++)
            {
                Rebuild(Chunk.Zones[Z]);
            }
        }

        public static List<ChunkHop> Walk(BuildingZone Zone, MapInfo Start, MapInfo Goal)
        {
            List<ChunkHop> ListEmpty = new List<ChunkHop>();
            if (Zone == null || Start == null || Goal == null || Start == Goal)
            {
                return ListEmpty;
            }

            Dictionary<MapInfo, MapInfo> DicParent = new Dictionary<MapInfo, MapInfo>();
            Dictionary<MapInfo, ChunkHop> DicEnteredBy = new Dictionary<MapInfo, ChunkHop>();
            List<MapInfo> ListOpen = new List<MapInfo>();
            List<MapInfo> ListClosed = new List<MapInfo>();
            ListOpen.Add(Start);
            MapInfo Found = null;
            while (ListOpen.Count > 0)
            {
                MapInfo Current = ListOpen[0];
                ListOpen.RemoveAt(0);
                if (ListClosed.Contains(Current))
                {
                    continue;
                }

                ListClosed.Add(Current);
                if (Current == Goal)
                {
                    Found = Current;
                    break;
                }

                if (!Zone.Covers(Current) || Current.ListLink == null)
                {
                    continue;
                }

                for (int L = 0; L < Current.ListLink.Count; L++)
                {
                    ChunkHop Link = Current.ListLink[L];
                    if (Link == null || !Link.IsOpen || Link.IsPortal)
                    {
                        continue;
                    }

                    ChunkHop Forward = null;
                    if (Link.FromChunk == Current)
                    {
                        Forward = Link;
                    }
                    else if (Link.ToChunk == Current)
                    {
                        Forward = Link.Reversed();
                    }

                    if (Forward == null || Forward.ToChunk == null || !Zone.Covers(Forward.ToChunk) || ListClosed.Contains(Forward.ToChunk) || DicEnteredBy.ContainsKey(Forward.ToChunk))
                    {
                        continue;
                    }

                    DicEnteredBy[Forward.ToChunk] = Forward;
                    DicParent[Forward.ToChunk] = Current;
                    ListOpen.Add(Forward.ToChunk);
                }
            }

            if (Found == null)
            {
                return ListEmpty;
            }

            List<ChunkHop> ListPath = new List<ChunkHop>();
            MapInfo Step = Found;
            while (DicParent.ContainsKey(Step))
            {
                ListPath.Add(DicEnteredBy[Step]);
                Step = DicParent[Step];
            }

            ListPath.Reverse();
            return ListPath;
        }

        static void Consider(List<BuildingZone> Seen, IReadOnlyList<BuildingZone> Zones, string Name)
        {
            if (Zones == null)
            {
                return;
            }

            for (int Z = 0; Z < Zones.Count; Z++)
            {
                BuildingZone Zone = Zones[Z];
                if (Zone == null || Seen.Contains(Zone) || Zone.Name != Name)
                {
                    continue;
                }

                Seen.Add(Zone);
            }
        }

        static void ClearFoot(ZoneFootprint Foot, PlaySession Session)
        {
            if (Foot == null || Foot.Chunk == null)
            {
                return;
            }

            List<FurnitureItem> ListInsideFurniture = new List<FurnitureItem>();
            List<BuildingItem> ListInsideBuildings = new List<BuildingItem>();
            List<Structure> ListNearby = new List<Structure>();
            List<PieceGroup> ListGroups = new List<PieceGroup>();
            StructureWorld.Near(Foot.Chunk, Foot.Min.X, Foot.Min.Y, Foot.Max.X, Foot.Max.Y, ListNearby, ListGroups);
            foreach (PieceGroup ActiveGroup in ListGroups)
            {
                foreach (FurnitureItem FurnitureToCheck in ActiveGroup.Furniture)
                {
                    if (FurnitureToCheck != null && Inside(Foot, FurnitureToCheck.Position.X + ActiveGroup.Shift.X, FurnitureToCheck.Position.Y + ActiveGroup.Shift.Y))
                    {
                        ListInsideFurniture.Add(FurnitureToCheck);
                    }
                }

                foreach (BuildingItem BuildingToCheck in ActiveGroup.Buildings)
                {
                    if (BuildingToCheck != null && Inside(Foot, BuildingToCheck.Position.X + ActiveGroup.Shift.X, BuildingToCheck.Position.Y + ActiveGroup.Shift.Y))
                    {
                        ListInsideBuildings.Add(BuildingToCheck);
                    }
                }
            }

            LifeSimMap Map;
            if (Foot.Chunk.MapMapContainer == null)
            {
                Map = null;
            }
            else
            {
                Map = Foot.Chunk.MapMapContainer.ActiveMap;
            }
            float Tile;
            if (Map != null && Map.TileSize.X > 0)
            {
                Tile = Map.TileSize.X;
            }
            else
            {
                Tile = 32f;
            }
            for (int I = 0; I < ListInsideFurniture.Count; I++)
            {
                FurnitureItem Furniture = ListInsideFurniture[I];
                Vector3 LocalPosition = ChunkOrigin.PieceToChunk(Foot.Chunk, Furniture, Furniture.Position);
                LifeKnowledge.ShareRemovedFurniture(Foot.Lot, Foot.Chunk, Furniture, LocalPosition, Session);
                BoxPlace.Drop(Foot.Chunk, Furniture);
            }

            for (int I = 0; I < ListInsideBuildings.Count; I++)
            {
                BuildingItem Box = ListInsideBuildings[I];
                if (Box.Kind == BuildingKind.Wall && Map != null)
                {
                    Vector3 Position = Box.Position;
                    if (Box.Structure != null)
                    {
                        Position.X += (float)(Box.Structure.OriginX - Foot.Chunk.MapMapContainer.OffsetX);
                        Position.Y += (float)(Box.Structure.OriginY - Foot.Chunk.MapMapContainer.OffsetY);
                    }

                    BoxPlace.ClearWall(Map, (int)(Position.X / Tile), (int)(Position.Y / Tile));
                }

                BoxPlace.Drop(Foot.Chunk, Box);
            }
        }

        static bool Inside(ZoneFootprint Foot, float LocalX, float LocalY)
        {
            if (Foot.Lot != null)
            {
                return Foot.Lot.Contains(Foot.Chunk, LocalX, LocalY);
            }

            return LocalX >= Foot.Min.X && LocalY >= Foot.Min.Y && LocalX <= Foot.Max.X && LocalY <= Foot.Max.Y;
        }

        internal static NavSourceGeometry Clip(ZoneFootprint Foot)
        {
            NavSourceGeometry Geometry = new NavSourceGeometry();
            if (Foot.Chunk == null || Foot.Chunk.MapMapContainer == null)
            {
                return Geometry;
            }

            HeightField Field = Foot.Chunk.Heights;
            if (Field != null && Field.Spacing > 0.01f)
            {
                float Step = Field.Spacing;
                for (float Y = Foot.Min.Y; Y < Foot.Max.Y - 0.01f; Y += Step)
                {
                    float Y1 = Math.Min(Y + Step, Foot.Max.Y);
                    for (float X = Foot.Min.X; X < Foot.Max.X - 0.01f; X += Step)
                    {
                        float X1 = Math.Min(X + Step, Foot.Max.X);
                        if (!Inside(Foot, (X + X1) * 0.5f, (Y + Y1) * 0.5f))
                        {
                            continue;
                        }

                        float A;
                        float B;
                        float C;
                        float D;
                        if (!FieldHeight(Field, X, Y, out A) || !FieldHeight(Field, X, Y1, out B) || !FieldHeight(Field, X1, Y1, out C) || !FieldHeight(Field, X1, Y, out D))
                        {
                            continue;
                        }

                        Geometry.Triangles.Add(new NavTriangle(new Vector3(X, Y, A), new Vector3(X, Y1, B), new Vector3(X1, Y1, C), NavArea.Ground));
                        Geometry.Triangles.Add(new NavTriangle(new Vector3(X, Y, A), new Vector3(X1, Y1, C), new Vector3(X1, Y, D), NavArea.Ground));
                    }
                }
            }
            else
            {
                LifeSimMap Map = Foot.Chunk.MapMapContainer.ActiveMap;
                if (Map != null)
                {
                    NavSourceGeometry Full = GridNavGeometry.Build(Map);
                    for (int T = 0; T < Full.Triangles.Count; T++)
                    {
                        NavTriangle Triangle = Full.Triangles[T];
                        Vector3 Center = (Triangle.A + Triangle.B + Triangle.C) / 3f;
                        if (Inside(Foot, Center.X, Center.Y))
                        {
                            Geometry.Triangles.Add(Triangle);
                        }
                    }
                }
            }

            // A wall or closed leaf can extend into this footprint from the adjoining chunk.
            StructureWorld.SolidsWithin(Foot.Chunk, Foot.Min.X, Foot.Min.Y, Foot.Max.X, Foot.Max.Y, Geometry.Blockers);
            return Geometry;
        }

        static bool FieldHeight(HeightField Field, float LocalX, float LocalY, out float Height)
        {
            float SlopeX;
            float SlopeY;
            return Field.Sample(LocalX, LocalY, out Height, out SlopeX, out SlopeY);
        }
    }

}
