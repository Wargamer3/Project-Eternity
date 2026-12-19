using System;
using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class DungeonEntrances
    {
        internal readonly Dictionary<Guid, DungeonRun> DicOpen;
        readonly Dictionary<Guid, byte[]> DicSaved;

        internal DungeonEntrances()
        {
            DicOpen = new Dictionary<Guid, DungeonRun>();
            DicSaved = new Dictionary<Guid, byte[]>();
        }

        internal int Count
        {
            get { return DicOpen.Count + DicSaved.Count; }
        }

        internal DungeonRun Open(FurnitureItem Stair, HouseholdState Home, MapInfo Area)
        {
            if (Stair.EntranceId == Guid.Empty)
            {
                Stair.EntranceId = Guid.NewGuid();
                if (Stair.Structure != null)
                {
                    Stair.Structure.Stale();
                    WorldStream.QueueWildStructureSave(Stair.Structure);
                }
                else
                {
                    WorldStream.QueueChunkSave(Area);
                }
            }
            return OpenRun(Stair.EntranceId, Home, Area);
        }

        DungeonRun OpenRun(Guid Id, HouseholdState Home, MapInfo Area)
        {
            if (DicOpen.TryGetValue(Id, out DungeonRun Existing))
            {
                return Existing;
            }
            DungeonRun Run = new DungeonRun();
            bool AdoptSavedRun = Count == 0 && Home.Dungeon != null && Home.Dungeon.Floors.Count > 0;
            if (AdoptSavedRun)
            {
                Run = Home.Dungeon;
                Home.Dungeon = null;
            }
            Run.Party = Home.Party;
            Run.EntranceId = Id;
            if (DicSaved.TryGetValue(Id, out byte[] Snapshot))
            {
                using BinaryReader Reader = new BinaryReader(new MemoryStream(Snapshot, false));
                Run.Seed = Reader.ReadInt32();
                Run.FloorCount = Reader.ReadInt32();
                DungeonSnapshot.Read(Reader.ReadBytes(Snapshot.Length - 8), Run);
                DicSaved.Remove(Id);
            }
            else if (!AdoptSavedRun)
            {
                Run.Seed = BitConverter.ToInt32(Id.ToByteArray(), 0) & int.MaxValue;
                Run.Wing = Biomes.Wing(Area, Home);
            }
            DicOpen.Add(Id, Run);
            return Run;
        }

        internal void Write(BinaryWriter Writer, bool IncludeOccupants)
        {
            Writer.Write(Count);
            foreach (KeyValuePair<Guid, byte[]> SavedEntrance in DicSaved)
            {
                Writer.Write(SavedEntrance.Key.ToByteArray());
                Writer.Write(SavedEntrance.Value.Length);
                Writer.Write(SavedEntrance.Value);
            }
            foreach (KeyValuePair<Guid, DungeonRun> OpenEntrance in DicOpen)
            {
                byte[] Snapshot = DungeonSnapshot.Write(OpenEntrance.Value, IncludeOccupants);
                Writer.Write(OpenEntrance.Key.ToByteArray());
                Writer.Write(Snapshot.Length + 8);
                Writer.Write(OpenEntrance.Value.Seed);
                Writer.Write(OpenEntrance.Value.FloorCount);
                Writer.Write(Snapshot);
            }
        }

        internal void OpenSaved(HouseholdState Home)
        {
            List<Guid> ListEntranceId = new List<Guid>(DicSaved.Keys);
            foreach (Guid Id in ListEntranceId)
            {
                OpenRun(Id, Home, null);
            }
        }

        internal void Read(BinaryReader Reader)
        {
            int Count = Reader.ReadInt32();
            for (int E = 0; E < Count; E++)
            {
                Guid Id = new Guid(Reader.ReadBytes(16));
                int Size = Reader.ReadInt32();
                byte[] Snapshot = Reader.ReadBytes(Size);
                if (Snapshot.Length != Size)
                {
                    throw new EndOfStreamException();
                }
                DicSaved.Add(Id, Snapshot);
            }
        }
    }
}
