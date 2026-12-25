using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A kind of room that people know by what stands in it: a library, a nest, a chapel.
    public sealed class DungeonRoomKind
    {
        public readonly string Name;
        // One ornament for this many cells of a room.
        public readonly int CellsPerOrnament;
        // Whether its ornaments come in any order. Otherwise the first ones, which tell the room from another, find their place before the others.
        public readonly bool IsMixed;
        // Whether one such room of each floor has a chest, whatever it is used for.
        public readonly bool HoldsTreasure;
        // The first ones find their place before the others.
        public readonly List<DungeonCenterpiece> ListCenterpiece;
        public readonly List<DungeonOrnament> ListOrnament;
        // The traits of the creatures that live there. Any of the theme when there are none near the level of the characters.
        public readonly List<string> ListResidentTrait;
        // What its chests hold. Anything when nothing is said.
        public readonly List<DungeonTreasure.Kinds> ListTreasureKind;
        // What the rooms of this kind are used for.
        readonly DungeonPurpose[] ArrayPurpose;

        public DungeonRoomKind(string Name, int CellsPerOrnament, bool IsMixed, bool HoldsTreasure, DungeonPurpose[] ArrayPurpose)
        {
            this.Name = Name;
            this.CellsPerOrnament = CellsPerOrnament;
            this.IsMixed = IsMixed;
            this.HoldsTreasure = HoldsTreasure;
            this.ArrayPurpose = ArrayPurpose;
            ListCenterpiece = new List<DungeonCenterpiece>();
            ListOrnament = new List<DungeonOrnament>();
            ListResidentTrait = new List<string>();
            ListTreasureKind = new List<DungeonTreasure.Kinds>();
        }

        // Whether something stands at the middle of the wall the room faces.
        public bool HasFacedOrnament()
        {
            foreach (DungeonOrnament Ornament in ListOrnament)
            {
                if (Ornament.IsFaced)
                {
                    return true;
                }
            }

            return false;
        }

        public bool Suits(DungeonPurpose Purpose)
        {
            return Array.IndexOf(ArrayPurpose, Purpose) >= 0;
        }
    }
}
