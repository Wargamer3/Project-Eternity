using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What closes a part of a floor: a lock, and the gates it holds, which open together.
    public sealed class DungeonLock
    {
        public readonly List<DungeonGate> ListGate;
        public bool IsOpen;
        // The level of the characters it is a match for.
        public int Level;
        // How many of its pins are lifted.
        public int LiftedPins;
        // Whether the picks broke in it: it can't be picked any more.
        public bool IsJammed;
        // How much harder its gates have become to lift.
        public int LiftPenalty;
        // What a spell adds to every check that opens it. No save holds it.
        public int SpellBonus;

        public DungeonLock(List<DungeonGate> ListGate)
        {
            this.ListGate = ListGate;
        }

        public DungeonLock(BinaryReader Reader)
            : this(new List<DungeonGate>())
        {
            DungeonSides.Sides[] ArraySide = System.Enum.GetValues<DungeonSides.Sides>();
            IsOpen = Reader.ReadBoolean();
            Level = Reader.ReadInt32();
            LiftedPins = Reader.ReadInt32();
            IsJammed = Reader.ReadBoolean();
            LiftPenalty = Reader.ReadInt32();
            int GateCount = Reader.ReadInt32();
            for (int G = 0; G < GateCount; G++)
            {
                Point FirstCell = new Point(Reader.ReadInt32(), Reader.ReadInt32());
                ListGate.Add(new DungeonGate(FirstCell, Reader.ReadInt32(), ArraySide[Reader.ReadInt32()]));
            }
        }

        public void Write(BinaryWriter Writer)
        {
            Writer.Write(IsOpen);
            Writer.Write(Level);
            Writer.Write(LiftedPins);
            Writer.Write(IsJammed);
            Writer.Write(LiftPenalty);
            Writer.Write(ListGate.Count);
            foreach (DungeonGate LockedGate in ListGate)
            {
                Writer.Write(LockedGate.FirstCell.X);
                Writer.Write(LockedGate.FirstCell.Y);
                Writer.Write(LockedGate.CellCount);
                Writer.Write(System.Convert.ToInt32(LockedGate.ClosedSide));
            }
        }

        // Whether one of its gates is closed between the two points, in the floor's units.
        public bool Bars(Vector2 From, Vector2 To)
        {
            if (IsOpen)
            {
                return false;
            }

            foreach (DungeonGate LockedGate in ListGate)
            {
                if (LockedGate.IsBetween(From, To))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
