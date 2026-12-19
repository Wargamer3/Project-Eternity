using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Rebuilds one circle of the open world from a world generated in memory with the same seed. Lots, houses, loose pieces and
    // roads inside the circle are replaced, the ground blends into the generated ground toward the middle, and residents of
    // replaced homes move into the new ones. Protected buildings keep their lot, pieces and ground. Every change is undoable.
    sealed class RegionMerge
    {
        // How wide the band is where the open world's ground fades into the generated ground, at the circle's edge and around
        // protected buildings.
        const float Feather = 96f;
        // How close generated pieces may come to a protected building.
        const float ProtectedMargin = 48f;

        readonly WorldGenerator Job;
        readonly Vector2 Center;
        readonly float Radius;
        readonly int TownIndex;
        readonly List<RegionBuilding> ListProtected;
        readonly List<MapInfo> ListChunks;
        readonly List<WorldEdit> ListParts;
        readonly List<int> ListRemovedLotIds;
        readonly List<BuildingZone> ListAddedLots;
        int RemovedPieces;
        int AddedPieces;
        int RehomedPeople;
        int HomelessPeople;

        public RegionMerge(WorldGenerator Job, Vector2 Center, float Radius, int TownIndex, List<RegionBuilding> ListBuildings)
        {
            this.Job = Job;
            this.Center = Center;
            this.Radius = Radius;
            this.TownIndex = TownIndex;
            ListProtected = new List<RegionBuilding>();
            foreach (RegionBuilding Building in ListBuildings)
            {
                if (Building.Protected)
                {
                    ListProtected.Add(Building);
                }
            }
            ListChunks = new List<MapInfo>();
            ListParts = new List<WorldEdit>();
            ListRemovedLotIds = new List<int>();
            ListAddedLots = new List<BuildingZone>();
        }

        // Applies the whole region and returns it as one undo step, or null when nothing changed.
        public WorldEdit Apply(out string Report)
        {
            RegionRegeneration.LoadChunks(Center, Radius, ListChunks);
            RemoveLots();
            RemoveWildPieces();
            BlendTerrain();
            AddLots();
            AddWildPieces();
            ReplaceRoutes();
            RehomeResidents();
            WorldStream.QueueLotsSave(WorldStream.Lots);

            Report = "Regenerated region: " + ListRemovedLotIds.Count + " lot(s) replaced by " + ListAddedLots.Count + ", " + RemovedPieces + " loose piece(s) replaced by "
                + AddedPieces + ", " + ListProtected.Count + " protected, " + RehomedPeople + " resident(s) rehomed";
            if (HomelessPeople > 0)
            {
                Report += ", " + HomelessPeople + " without a bed";
            }
            Report += ".";
            if (ListParts.Count == 0)
            {
                return null;
            }
            return new WorldEditGroup("regenerate region", ListParts);
        }

        bool IsInside(double WorldX, double WorldY)
        {
            double X = WorldX - Center.X;
            double Y = WorldY - Center.Y;
            return X * X + Y * Y <= Radius * Radius;
        }

        // The point lies on a protected building or within the margin around it.
        bool IsNearProtected(double WorldX, double WorldY)
        {
            foreach (RegionBuilding Building in ListProtected)
            {
                if (Building.GetDistance(WorldX, WorldY) <= ProtectedMargin)
                {
                    return true;
                }
            }
            return false;
        }

        bool IsProtectedLot(BuildingZone Lot)
        {
            foreach (RegionBuilding Building in ListProtected)
            {
                if (Building.Lot == Lot)
                {
                    return true;
                }
            }
            return false;
        }

        // A generated lot is left out when any corner or the middle of its rectangles comes near a protected building, or when a
        // protected building stands inside it.
        bool OverlapsProtected(BuildingZone Lot)
        {
            foreach (LotRect Rect in Lot.Rects)
            {
                Vector2 Along = new Vector2(MathF.Cos(Rect.Angle), MathF.Sin(Rect.Angle)) * Rect.Half.X;
                Vector2 Across = new Vector2(-MathF.Sin(Rect.Angle), MathF.Cos(Rect.Angle)) * Rect.Half.Y;
                Vector2[] ArrayPoints = { Rect.Center, Rect.Center + Along + Across, Rect.Center + Along - Across, Rect.Center - Along + Across, Rect.Center - Along - Across };
                foreach (Vector2 Point in ArrayPoints)
                {
                    if (IsNearProtected(Lot.OriginX + Point.X, Lot.OriginY + Point.Y))
                    {
                        return true;
                    }
                }
            }
            foreach (RegionBuilding Building in ListProtected)
            {
                Vector2 BuildingCenter = Building.GetCenter();
                if (Lot.SignedDistanceWorld(BuildingCenter.X, BuildingCenter.Y) <= ProtectedMargin)
                {
                    return true;
                }
            }
            return false;
        }

        void RemoveLots()
        {
            List<BuildingZone> ListLots = new List<BuildingZone>(WorldStream.Lots.Lots);
            foreach (BuildingZone ExistingLot in ListLots)
            {
                Vector2 LotCenter = RegionRegeneration.GetLotCenter(ExistingLot);
                if (!IsInside(LotCenter.X, LotCenter.Y) || IsProtectedLot(ExistingLot))
                {
                    continue;
                }
                LotPresenceEdit Removal = new LotPresenceEdit("remove lot", ExistingLot, null, null);
                if (Removal.Switch())
                {
                    ListParts.Add(Removal);
                    ListRemovedLotIds.Add(ExistingLot.Id);
                }
            }
        }

        void RemoveWildPieces()
        {
            List<Structure> ListStructures = new List<Structure>(WorldStream.Structures.Structures);
            foreach (Structure Existing in ListStructures)
            {
                if (Existing.Lot != null || !Existing.Alive || !RegionRegeneration.IsGeneratedPiece(Existing))
                {
                    continue;
                }
                if (!IsInside(Existing.OriginX, Existing.OriginY) || IsNearProtected(Existing.OriginX, Existing.OriginY))
                {
                    continue;
                }
                WildStructurePresenceEdit Removal = new WildStructurePresenceEdit(Existing);
                if (Removal.Switch())
                {
                    ListParts.Add(Removal);
                    RemovedPieces++;
                }
            }
        }

        // How much of the generated ground a sample takes: all of it well inside the circle, fading to none at its edge and near
        // protected buildings.
        float GetGroundWeight(double WorldX, double WorldY)
        {
            double X = WorldX - Center.X;
            double Y = WorldY - Center.Y;
            float Distance = Convert.ToSingle(Math.Sqrt(X * X + Y * Y));
            if (Distance >= Radius)
            {
                return 0f;
            }
            float Weight = Math.Clamp((Radius - Distance) / Feather, 0f, 1f);
            foreach (RegionBuilding Building in ListProtected)
            {
                Weight *= Math.Clamp(Building.GetDistance(WorldX, WorldY) / Feather, 0f, 1f);
            }
            return Weight * Weight * (3f - 2f * Weight);
        }

        void BlendTerrain()
        {
            RegionTerrainEdit Ground = new RegionTerrainEdit();
            foreach (MapInfo Chunk in ListChunks)
            {
                HeightField Field = Chunk.Heights;
                if (Field == null || Field.Heights == null || Chunk.Kind != GroundKind.Heightmap)
                {
                    continue;
                }

                bool Captured = false;
                double OffsetX = Convert.ToDouble(Chunk.MapMapContainer.OffsetX);
                double OffsetY = Convert.ToDouble(Chunk.MapMapContainer.OffsetY);
                for (int R = 0; R < Field.SamplesZ; R++)
                {
                    for (int C = 0; C < Field.SamplesX; C++)
                    {
                        double WorldX = OffsetX + C * Field.Spacing;
                        double WorldY = OffsetY + R * Field.Spacing;
                        float Weight = GetGroundWeight(WorldX, WorldY);
                        float Height;
                        Vector4 Blend;
                        if (Weight <= 0f || !Job.GetGround(WorldX, WorldY, out Height, out Blend))
                        {
                            continue;
                        }
                        if (!Captured)
                        {
                            Ground.Capture(Chunk);
                            Captured = true;
                        }
                        int Index = Field.Index(C, R);
                        Field.Heights[Index] = MathHelper.Lerp(Field.Heights[Index], Height, Weight);
                        Field.Blends[Index] = Vector4.Lerp(Field.Blends[Index], Blend, Weight);
                    }
                }
                if (Captured)
                {
                    RegionTerrainEdit.Refresh(Chunk);
                }
            }
            if (Ground.HasChunks())
            {
                Ground.Weld();
                ListParts.Add(Ground);
            }
        }

        int GetChunkCoordinate(double World)
        {
            return Convert.ToInt32(Math.Floor(World / WorldStream.Slot.ChunkSize));
        }

        void AddLots()
        {
            foreach (BuildingZone GeneratedLot in Job.GetLots().Lots)
            {
                Vector2 LotCenter = RegionRegeneration.GetLotCenter(GeneratedLot);
                int ChunkX = GetChunkCoordinate(GeneratedLot.OriginX);
                int ChunkZ = GetChunkCoordinate(GeneratedLot.OriginY);
                if (!IsInside(LotCenter.X, LotCenter.Y) || OverlapsProtected(GeneratedLot) || !WorldStream.Slot.Holds(ChunkX, ChunkZ))
                {
                    continue;
                }

                BuildingZone NewLot = CopyLot(GeneratedLot);
                MapInfo Context = WorldStream.ChunkAt(ChunkX, ChunkZ, true);
                WorldStream.Lots.Add(NewLot, WorldStream.ByCoord.Values);
                Structure GeneratedHouse = GeneratedLot.Structure;
                if (GeneratedHouse != null)
                {
                    Structure House = WorldStream.Structures.Create(NewLot, Context);
                    House.Name = GeneratedHouse.Name;
                    BuildResult Copies = new BuildResult();
                    foreach (BuildingItem Part in GeneratedHouse.Buildings)
                    {
                        SceneGroup.CopyPiece(Part, Copies);
                    }
                    foreach (FurnitureItem Part in GeneratedHouse.Furniture)
                    {
                        SceneGroup.CopyPiece(Part, Copies);
                    }
                    foreach (BuildingItem Copy in Copies.AddBuilding)
                    {
                        WorldStream.Structures.Add(House, Copy);
                    }
                    foreach (FurnitureItem Copy in Copies.AddFurniture)
                    {
                        WorldStream.Structures.Add(House, Copy);
                    }
                }
                ListParts.Add(new LotPresenceEdit("add lot", NewLot, null, null));
                ListAddedLots.Add(NewLot);
            }
        }

        BuildingZone CopyLot(BuildingZone Source)
        {
            BuildingZone Copy = new BuildingZone();
            Copy.Town = GetLiveTown(Source.Town);
            Copy.Name = Source.Name;
            Copy.Public = Source.Public;
            Copy.Price = Source.Price;
            Copy.OwnerId = Source.OwnerId;
            Copy.OriginX = Source.OriginX;
            Copy.OriginY = Source.OriginY;
            Copy.Level = Source.Level;
            Copy.Graded = Source.Graded;
            Copy.Door = Source.Door;
            Copy.Rects.AddRange(Source.Rects);
            return Copy;
        }

        // The open world's town nearest the generated town, so lots keep pointing at the town they serve.
        int GetLiveTown(int GeneratedTown)
        {
            TownBook GeneratedBook = Job.GetTownBook();
            if (GeneratedTown < 0)
            {
                return -1;
            }
            if (GeneratedBook == null || GeneratedTown >= GeneratedBook.Towns.Count || TownLife.Book == null)
            {
                return TownIndex;
            }
            TownRecord Generated = GeneratedBook.Towns[GeneratedTown];
            int Nearest = TownIndex;
            float NearestDistance = float.MaxValue;
            for (int T = 0; T < TownLife.Book.Towns.Count; T++)
            {
                TownRecord LiveTown = TownLife.Book.Towns[T];
                float Distance = Vector2.DistanceSquared(new Vector2(LiveTown.X, LiveTown.Z), new Vector2(Generated.X, Generated.Z));
                if (Distance < NearestDistance)
                {
                    NearestDistance = Distance;
                    Nearest = T;
                }
            }
            return Nearest;
        }

        void AddWildPieces()
        {
            List<GeneratedWildPiece> ListPieces = new List<GeneratedWildPiece>();
            Job.AddWildPieces(ListPieces);
            foreach (GeneratedWildPiece Generated in ListPieces)
            {
                int ChunkX = GetChunkCoordinate(Generated.OriginX);
                int ChunkZ = GetChunkCoordinate(Generated.OriginY);
                if (!IsInside(Generated.OriginX, Generated.OriginY) || IsNearProtected(Generated.OriginX, Generated.OriginY) || !WorldStream.Slot.Holds(ChunkX, ChunkZ))
                {
                    continue;
                }

                MapInfo Chunk = WorldStream.ChunkAt(ChunkX, ChunkZ, true);
                BuildResult Copies = new BuildResult();
                SceneGroup.CopyPiece(Generated.Piece, Copies);
                BuildingItem Copy = Copies.AddBuilding[0];
                float Ground = Generated.Piece.Position.Z;
                float Height;
                if (Generated.FollowsGround && PathReadout.SampleGround(new Vector2(Convert.ToSingle(Generated.OriginX), Convert.ToSingle(Generated.OriginY)), out Height))
                {
                    Ground = Height;
                }
                Copy.Position = new Vector3(0f, 0f, Ground);
                Structure Owner = WorldStream.Structures.CreateWild(Chunk, Generated.OriginX, Generated.OriginY);
                WorldStream.Structures.Add(Owner, Copy);
                WorldStream.QueueChunkSave(Chunk);
                BuildingZones.Refresh(Chunk);
                ListParts.Add(new WildStructurePresenceEdit(Owner));
                AddedPieces++;
            }
        }

        // The routes outside the circle stay. Inside it, the generated routes replace them, cut at the same edge.
        void ReplaceRoutes()
        {
            Vector2[][] ArrayBefore = RoadRibbon.Routes;
            List<Vector2[]> ListAfter = new List<Vector2[]>();
            RouteClip.Clip(ArrayBefore, Center, Radius, false, ListAfter);
            RouteClip.Clip(Job.GetRoutes(), Center, Radius, true, ListAfter);
            RouteSetEdit Routes = new RouteSetEdit(ArrayBefore, ListAfter.ToArray());
            if (Routes.Switch())
            {
                ListParts.Add(Routes);
            }
        }

        // Residents of replaced homes take the beds of the new houses in turn. Those left over keep no home until one is built.
        void RehomeResidents()
        {
            TownBook Book = TownLife.Book;
            if (Book == null)
            {
                return;
            }
            List<FurnitureItem> ListBeds = new List<FurnitureItem>();
            foreach (BuildingZone AddedLot in ListAddedLots)
            {
                if (AddedLot.Name != "House" || AddedLot.Structure == null)
                {
                    continue;
                }
                foreach (FurnitureItem Fixture in AddedLot.Structure.Furniture)
                {
                    if (FurnitureUse.IsBed(Fixture) && Fixture.Interaction != "Tent")
                    {
                        ListBeds.Add(Fixture);
                    }
                }
            }

            ResidentHomeEdit Homes = new ResidentHomeEdit();
            foreach (TownPerson Resident in Book.People)
            {
                if (!ListRemovedLotIds.Contains(Resident.HomeLotId))
                {
                    continue;
                }
                if (RehomedPeople < ListBeds.Count)
                {
                    FurnitureItem Bed = ListBeds[RehomedPeople];
                    Homes.Move(Resident, Bed.Structure.Lot.Id, Bed.Position);
                    RehomedPeople++;
                }
                else
                {
                    Homes.Move(Resident, 0, Vector3.Zero);
                    HomelessPeople++;
                }
            }
            if (Homes.GetCount() > 0)
            {
                ListParts.Add(Homes);
            }
        }
    }
}
