using System;
using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class DungeonEntrances
    {
        internal readonly Dictionary<Guid, DungeonRun> DicOpen;
        // As they were read: the seed and the number of floors, the length of the drawing and the drawing, then the floors people went to.
        readonly Dictionary<Guid, byte[]> DicSaved;
        // Where the length of the drawing is.
        const int DrawingPosition = sizeof(int) * 2;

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
                int FloorCount = Reader.ReadInt32();
                int DrawingLength = Reader.ReadInt32();
                if (DrawingLength > 0)
                {
                    Run.SetDrawing(new DungeonDrawing(Reader));
                }

                Run.FloorCount = FloorCount;
                DungeonSnapshot.Read(Reader.ReadBytes(Snapshot.Length - DrawingPosition - sizeof(int) - DrawingLength), Run);
                DicSaved.Remove(Id);
            }
            else if (!AdoptSavedRun)
            {
                Run.ChooseLayout(BitConverter.ToInt32(Id.ToByteArray(), 0) & int.MaxValue);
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
                byte[] ArrayDrawing = GetDrawingBytes(OpenEntrance.Value);
                Writer.Write(OpenEntrance.Key.ToByteArray());
                Writer.Write(DrawingPosition + sizeof(int) + ArrayDrawing.Length + Snapshot.Length);
                Writer.Write(OpenEntrance.Value.Seed);
                Writer.Write(OpenEntrance.Value.FloorCount);
                Writer.Write(ArrayDrawing.Length);
                Writer.Write(ArrayDrawing);
                Writer.Write(Snapshot);
            }
        }

        // None for a generated dungeon.
        static byte[] GetDrawingBytes(DungeonRun Run)
        {
            if (Run.Drawing == null)
            {
                return new byte[0];
            }

            using MemoryStream Stream = new MemoryStream();
            using BinaryWriter Writer = new BinaryWriter(Stream);
            Run.Drawing.Write(Writer);
            Writer.Flush();
            return Stream.ToArray();
        }

        // Older saves have no drawing. They get a length of zero, which stands for none.
        static byte[] AddDrawingLength(byte[] Snapshot)
        {
            byte[] ArrayWithDrawing = new byte[Snapshot.Length + sizeof(int)];
            Array.Copy(Snapshot, ArrayWithDrawing, DrawingPosition);
            Array.Copy(Snapshot, DrawingPosition, ArrayWithDrawing, DrawingPosition + sizeof(int), Snapshot.Length - DrawingPosition);
            return ArrayWithDrawing;
        }

        internal void OpenSaved(HouseholdState Home)
        {
            List<Guid> ListEntranceId = new List<Guid>(DicSaved.Keys);
            foreach (Guid Id in ListEntranceId)
            {
                OpenRun(Id, Home, null);
            }
        }

        internal void Read(BinaryReader Reader, bool HasDrawings)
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
                if (!HasDrawings)
                {
                    Snapshot = AddDrawingLength(Snapshot);
                }

                DicSaved.Add(Id, Snapshot);
            }
        }
    }
}
