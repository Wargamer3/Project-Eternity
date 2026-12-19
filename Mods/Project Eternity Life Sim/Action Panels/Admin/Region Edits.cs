using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Removes a wild structure with its pieces, or puts it back under the same id.
    sealed class WildStructurePresenceEdit : WorldEdit
    {
        readonly Structure House;

        public WildStructurePresenceEdit(Structure House)
            : base("wild structure")
        {
            this.House = House;
        }

        internal override bool Switch()
        {
            MapInfo Chunk;
            if (!WorldStream.ByCoord.TryGetValue(WorldStream.Key(House.StorageChunkX.Value, House.StorageChunkZ.Value), out Chunk))
            {
                return false;
            }
            if (House.Alive)
            {
                foreach (FurnitureItem Furnishing in House.Furniture)
                {
                    FurnitureUse.ReleaseAll(Furnishing);
                }
                House.World.RemoveEmptyStructure(House);
            }
            else
            {
                House.World.ReturnStructure(House);
            }
            WorldStream.QueueChunkSave(Chunk);
            BuildingZones.Refresh(Chunk);
            return true;
        }
    }

    // The ground samples of the chunks a regenerated region changed, swapped between their old and new heights and paint.
    sealed class RegionTerrainEdit : WorldEdit
    {
        readonly WorldSlot Slot;
        readonly Dictionary<Point, TerrainSampleEdit> DicSamples;

        public RegionTerrainEdit()
            : base("regenerate ground")
        {
            Slot = WorldStream.Slot;
            DicSamples = new Dictionary<Point, TerrainSampleEdit>();
        }

        // Keeps every sample of the chunk before it changes.
        public void Capture(MapInfo Chunk)
        {
            HeightField Field = Chunk.Heights;
            float Middle = Field.Spacing * (Field.SamplesX - 1) * .5f;
            TerrainSampleEdit Samples = new TerrainSampleEdit();
            Samples.Capture(Field, Middle, Middle, Field.Spacing * (Field.SamplesX + Field.SamplesZ));
            DicSamples.Add(new Point(Chunk.ChunkX, Chunk.ChunkZ), Samples);
        }

        public bool HasChunks()
        {
            return DicSamples.Count > 0;
        }

        public static void Refresh(MapInfo Chunk)
        {
            Chunk.Heights.Rebuild();
            WorldStream.Submit(Chunk);
            WorldStream.QueueChunkSave(Chunk);
        }

        public void Weld()
        {
            foreach (Point Cell in DicSamples.Keys)
            {
                WorldStream.WeldGround(WorldStream.ChunkAt(Cell.X, Cell.Y, true));
            }
        }

        internal override bool Switch()
        {
            if (Slot != WorldStream.Slot)
            {
                return false;
            }
            foreach (Point Cell in DicSamples.Keys)
            {
                if (WorldStream.ChunkAt(Cell.X, Cell.Y, true).Heights == null)
                {
                    return false;
                }
            }
            foreach (KeyValuePair<Point, TerrainSampleEdit> SampleEntry in DicSamples)
            {
                MapInfo Chunk = WorldStream.ChunkAt(SampleEntry.Key.X, SampleEntry.Key.Y, true);
                SampleEntry.Value.Switch(Chunk.Heights);
                Refresh(Chunk);
            }
            Weld();
            return true;
        }
    }

    // Swaps the road routes between two sets.
    sealed class RouteSetEdit : WorldEdit
    {
        readonly WorldSlot Slot;
        readonly Vector2[][] ArrayBefore;
        readonly Vector2[][] ArrayAfter;
        bool Applied;

        public RouteSetEdit(Vector2[][] ArrayBefore, Vector2[][] ArrayAfter)
            : base("regenerate roads")
        {
            Slot = WorldStream.Slot;
            this.ArrayBefore = ArrayBefore;
            this.ArrayAfter = ArrayAfter;
        }

        internal override bool Switch()
        {
            if (Slot != WorldStream.Slot)
            {
                return false;
            }
            if (Applied)
            {
                RoadRibbon.EditRoutes(ArrayBefore);
            }
            else
            {
                RoadRibbon.EditRoutes(ArrayAfter);
            }
            Applied = !Applied;
            Slot.RoadsNeedSave = true;
            return true;
        }
    }

    // Moves residents to other homes, and back.
    sealed class ResidentHomeEdit : WorldEdit
    {
        readonly List<TownPerson> ListPeople;
        readonly List<int> ListOtherLotIds;
        readonly List<Vector3> ListOtherBeds;

        public ResidentHomeEdit()
            : base("rehome residents")
        {
            ListPeople = new List<TownPerson>();
            ListOtherLotIds = new List<int>();
            ListOtherBeds = new List<Vector3>();
        }

        // Moves the resident now. Lot 0 leaves them without a home.
        public void Move(TownPerson Resident, int LotId, Vector3 Bed)
        {
            ListPeople.Add(Resident);
            ListOtherLotIds.Add(Resident.HomeLotId);
            ListOtherBeds.Add(Resident.HomeBedPosition);
            Resident.HomeLotId = LotId;
            Resident.HomeBedPosition = Bed;
        }

        public int GetCount()
        {
            return ListPeople.Count;
        }

        internal override bool Switch()
        {
            for (int P = 0; P < ListPeople.Count; P++)
            {
                TownPerson Resident = ListPeople[P];
                int LotId = Resident.HomeLotId;
                Vector3 Bed = Resident.HomeBedPosition;
                Resident.HomeLotId = ListOtherLotIds[P];
                Resident.HomeBedPosition = ListOtherBeds[P];
                ListOtherLotIds[P] = LotId;
                ListOtherBeds[P] = Bed;
            }
            return true;
        }
    }
}
