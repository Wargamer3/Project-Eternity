using System;
using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The World tab's Regenerate region row: the village and reach to rebuild, the buildings in it to protect, and the in-memory
    // generation of the same seed the region is rebuilt from.
    sealed class RegionRegeneration
    {
        const float ReachStep = 32f;
        const float MaximumReach = 640f;

        public int TownIndex;
        // How far past the village's radius the region reaches.
        public float Reach = 96f;
        public readonly List<RegionBuilding> ListBuildings;
        WorldGenerator Job;
        // The village, reach and edit history revision ListBuildings was gathered for.
        int GatheredTown;
        float GatheredReach;
        int GatheredRevision;

        public RegionRegeneration()
        {
            ListBuildings = new List<RegionBuilding>();
            GatheredTown = -1;
        }

        public bool HasTowns()
        {
            return TownLife.Book != null && TownLife.Book.Towns.Count > 0;
        }

        public TownRecord GetTown()
        {
            return TownLife.Book.Towns[TownIndex];
        }

        public Vector2 GetCenter()
        {
            TownRecord Town = GetTown();
            return new Vector2(Town.X, Town.Z);
        }

        public float GetRadius()
        {
            return GetTown().Radius + Reach;
        }

        public void ChangeTown(int Step)
        {
            int Count = TownLife.Book.Towns.Count;
            TownIndex = ((TownIndex + Step) % Count + Count) % Count;
        }

        public void ChangeReach(int Step)
        {
            Reach = Math.Clamp(Reach + Step * ReachStep, 0f, MaximumReach);
        }

        public void ToggleProtection(int Index)
        {
            ListBuildings[Index].Protected = !ListBuildings[Index].Protected;
        }

        public string GetTownLabel()
        {
            TownRecord Town = GetTown();
            string Name = Town.Name;
            if (string.IsNullOrWhiteSpace(Name))
            {
                Name = "Village " + (TownIndex + 1);
            }
            return Name;
        }

        public string GetReachLabel()
        {
            return "Reach " + (GetRadius() / PracticeMath.UnitsPerMeter).ToString("0") + " m";
        }

        public int GetProtectedCount()
        {
            int Count = 0;
            foreach (RegionBuilding Building in ListBuildings)
            {
                if (Building.Protected)
                {
                    Count++;
                }
            }
            return Count;
        }

        // Generated loose pieces are saved alone in their wild structure. Wild structures with more pieces were placed by hand.
        public static bool IsGeneratedPiece(Structure House)
        {
            return House.Buildings.Count == 1 && House.Furniture.Count == 0;
        }

        public static Vector2 GetLotCenter(BuildingZone Lot)
        {
            double MinX;
            double MinY;
            double MaxX;
            double MaxY;
            if (!Lot.Bounds(out MinX, out MinY, out MaxX, out MaxY))
            {
                return new Vector2(Convert.ToSingle(Lot.OriginX), Convert.ToSingle(Lot.OriginY));
            }
            return new Vector2(Convert.ToSingle((MinX + MaxX) * .5d), Convert.ToSingle((MinY + MaxY) * .5d));
        }

        // Loads every chunk the circle touches, so its lots, pieces and ground can be read and changed.
        public static void LoadChunks(Vector2 Center, float Radius, List<MapInfo> ListChunks)
        {
            WorldSlot Slot = WorldStream.Slot;
            int MinX = Convert.ToInt32(MathF.Floor((Center.X - Radius) / Slot.ChunkSize));
            int MaxX = Convert.ToInt32(MathF.Floor((Center.X + Radius) / Slot.ChunkSize));
            int MinZ = Convert.ToInt32(MathF.Floor((Center.Y - Radius) / Slot.ChunkSize));
            int MaxZ = Convert.ToInt32(MathF.Floor((Center.Y + Radius) / Slot.ChunkSize));
            for (int Z = MinZ; Z <= MaxZ; Z++)
            {
                for (int X = MinX; X <= MaxX; X++)
                {
                    if (Slot.Holds(X, Z))
                    {
                        ListChunks.Add(WorldStream.ChunkAt(X, Z, true));
                    }
                }
            }
        }

        // Lists the lots and hand-placed wild structures in the region again when the village, the reach or the world changed.
        // Buildings already listed keep their protection. Owned lots and hand-placed structures start protected.
        public void GatherBuildings(int Revision)
        {
            if (GatheredTown == TownIndex && GatheredReach == Reach && GatheredRevision == Revision)
            {
                return;
            }
            GatheredTown = TownIndex;
            GatheredReach = Reach;
            GatheredRevision = Revision;
            List<RegionBuilding> ListPrevious = new List<RegionBuilding>(ListBuildings);
            ListBuildings.Clear();
            Vector2 Center = GetCenter();
            float Radius = GetRadius();
            LoadChunks(Center, Radius, new List<MapInfo>());
            foreach (BuildingZone ExistingLot in WorldStream.Lots.Lots)
            {
                if (Vector2.DistanceSquared(GetLotCenter(ExistingLot), Center) > Radius * Radius)
                {
                    continue;
                }
                string Name = ExistingLot.Name;
                if (ExistingLot.Structure != null)
                {
                    Name = ExistingLot.Structure.DisplayName;
                }
                if (string.IsNullOrWhiteSpace(Name))
                {
                    Name = "Lot " + ExistingLot.Id;
                }
                ListBuildings.Add(new RegionBuilding(Name, ExistingLot, null, GetPreviousProtection(ListPrevious, ExistingLot, null, !string.IsNullOrEmpty(ExistingLot.OwnerId))));
            }
            foreach (Structure Existing in WorldStream.Structures.Structures)
            {
                if (Existing.Lot == null && Existing.Alive && !IsGeneratedPiece(Existing) && Vector2.DistanceSquared(Existing.Origin, Center) <= Radius * Radius)
                {
                    ListBuildings.Add(new RegionBuilding(Existing.DisplayName, null, Existing, GetPreviousProtection(ListPrevious, null, Existing, true)));
                }
            }
        }

        static bool GetPreviousProtection(List<RegionBuilding> ListPrevious, BuildingZone Lot, Structure House, bool Default)
        {
            foreach (RegionBuilding Previous in ListPrevious)
            {
                if (Previous.Lot == Lot && Previous.House == House)
                {
                    return Previous.Protected;
                }
            }
            return Default;
        }

        public bool IsRunning()
        {
            return Job != null;
        }

        // Starts generating the open world's seed in memory with the settings.
        public void Start(GenerationSettings Settings)
        {
            WorldSlot Slot = WorldStream.Slot;
            Job = WorldGenerator.BeginInMemory(Slot.Seed, WorldGenerator.FromSlot(Slot), Settings);
        }

        // Generates for a few milliseconds. Returns true once the villages are built.
        public bool Step()
        {
            Stopwatch Clock = Stopwatch.StartNew();
            while (!Job.IsDone() && Clock.ElapsedMilliseconds < 12)
            {
                Job.Step();
            }
            if (!Job.IsDone())
            {
                return false;
            }
            // Laying the generated villages replaced the open world's road ribbons. Its saved roads come back.
            RoadRibbon.Load(WorldStream.Slot);
            return true;
        }

        public string GetStatus()
        {
            return "Generating seed " + WorldStream.Slot.Seed + ": " + Job.Status + ". Esc cancels.";
        }

        public void Cancel()
        {
            Job.ReleasePreview();
            Job = null;
            RoadRibbon.Load(WorldStream.Slot);
        }

        // Rebuilds the region from the finished generation. Returns the undo step, or null when nothing changed.
        public WorldEdit Merge(out string Report)
        {
            RegionMerge RegionChanges = new RegionMerge(Job, GetCenter(), GetRadius(), TownIndex, ListBuildings);
            WorldEdit Edit = RegionChanges.Apply(out Report);
            Job.ReleasePreview();
            Job = null;
            return Edit;
        }
    }
}
