using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A dungeon drawn by hand, floor by floor. It stays as it was drawn: what happens to the people who go through it belongs to the floors built from it.
    public sealed class DungeonDrawing
    {
        public const int MostFloors = 20;

        // The first one is the one the gate leads to.
        public readonly List<DungeonDrawnFloor> ListFloor;

        public DungeonDrawing()
        {
            ListFloor = new List<DungeonDrawnFloor>();
        }

        // The next version of a drawing: both share the floors, which are drawn again on a copy.
        public DungeonDrawing(DungeonDrawing Source)
            : this()
        {
            ListFloor.AddRange(Source.ListFloor);
        }

        public DungeonDrawing(BinaryReader Reader)
            : this()
        {
            int FloorCount = Reader.ReadInt32();
            for (int F = 0; F < FloorCount; F++)
            {
                ListFloor.Add(new DungeonDrawnFloor(Reader));
            }
        }

        // Whether the floor is the same in both versions.
        public bool HasSameFloor(DungeonDrawing OtherVersion, int FloorIndex)
        {
            return FloorIndex < ListFloor.Count && FloorIndex < OtherVersion.ListFloor.Count && ListFloor[FloorIndex] == OtherVersion.ListFloor[FloorIndex];
        }

        public void Write(BinaryWriter Writer)
        {
            Writer.Write(ListFloor.Count);
            foreach (DungeonDrawnFloor DrawnFloor in ListFloor)
            {
                DrawnFloor.Write(Writer);
            }
        }
    }
}
