using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the caves of a cavern are used for.
    public static class CavernRooms
    {
        public static List<DungeonRoomKind> CreateRoomKinds()
        {
            List<DungeonRoomKind> ListRoomKind = new List<DungeonRoomKind>();
            ListRoomKind.Add(CreateNest());
            ListRoomKind.Add(CreateCamp());
            ListRoomKind.Add(CreateCrystalCave());
            ListRoomKind.Add(CreateCageCave());
            ListRoomKind.Add(CreateMushroomGarden());
            return ListRoomKind;
        }

        // Eggs, and what is left of those who came for them.
        static DungeonRoomKind CreateNest()
        {
            DungeonRoomKind RoomKind = new DungeonRoomKind("Nest", 12, false, false, new DungeonPurpose[] { DungeonPurpose.Guard, DungeonPurpose.Lair });
            RoomKind.ListCenterpiece.Add(new DungeonCenterpiece("Cavern Nest", 2, 2, 0f, false, 2));
            RoomKind.ListOrnament.Add(new DungeonOrnament("Dungeon Bones", 1, false, false, 3));
            RoomKind.ListOrnament.Add(new DungeonOrnament("Cavern Boulders A", 1, false, false, 2));
            RoomKind.ListOrnament.Add(new DungeonOrnament("Cavern Stalagmites A", 1, false, false, 3));
            RoomKind.ListResidentTrait.Add("Beast");
            RoomKind.ListTreasureKind.Add(DungeonTreasure.Kinds.Gem);
            RoomKind.ListTreasureKind.Add(DungeonTreasure.Kinds.Weapon);
            return RoomKind;
        }

        // A pot over a fire, before the tents.
        static DungeonRoomKind CreateCamp()
        {
            DungeonRoomKind RoomKind = new DungeonRoomKind("Camp", 12, false, true, new DungeonPurpose[] { DungeonPurpose.Guard, DungeonPurpose.Lair });
            RoomKind.ListCenterpiece.Add(new DungeonCenterpiece("Cavern Camp Fire", 1, 1, 0f, false, 1));
            RoomKind.ListCenterpiece.Add(new DungeonCenterpiece("Cavern Tent", 2, 2, 0.7f, true, 2));
            RoomKind.ListOrnament.Add(new DungeonOrnament("Cavern Supplies", 1, false, false, 3));
            RoomKind.ListOrnament.Add(new DungeonOrnament("Dungeon Bones", 1, false, false, 1));
            RoomKind.ListOrnament.Add(new DungeonOrnament("Cavern Boulders B", 1, false, false, 2));
            RoomKind.ListResidentTrait.Add("Humanoid");
            RoomKind.ListTreasureKind.Add(DungeonTreasure.Kinds.Gem);
            RoomKind.ListTreasureKind.Add(DungeonTreasure.Kinds.Weapon);
            return RoomKind;
        }

        // Crystals as tall as a person.
        static DungeonRoomKind CreateCrystalCave()
        {
            DungeonRoomKind RoomKind = new DungeonRoomKind("Crystal Cave", 9, false, false, new DungeonPurpose[] { DungeonPurpose.Treasure });
            RoomKind.ListCenterpiece.Add(new DungeonCenterpiece("Cavern Great Teal Crystals", 1, 1, 0f, false, 1));
            RoomKind.ListOrnament.Add(new DungeonOrnament("Cavern Great Violet Crystals", 1, false, false, 3));
            RoomKind.ListOrnament.Add(new DungeonOrnament("Cavern Stalagmites B", 1, false, false, 2));
            RoomKind.ListOrnament.Add(new DungeonOrnament("Cavern Great Teal Crystals", 1, false, false, 2));
            RoomKind.ListResidentTrait.Add("Elemental");
            RoomKind.ListTreasureKind.Add(DungeonTreasure.Kinds.Gem);
            return RoomKind;
        }

        // Where the caught are kept until they are hungry enough.
        static DungeonRoomKind CreateCageCave()
        {
            DungeonRoomKind RoomKind = new DungeonRoomKind("Cage Cave", 10, false, false, new DungeonPurpose[] { DungeonPurpose.Rescue });
            RoomKind.ListOrnament.Add(new DungeonOrnament("Dungeon Cage", 1, false, false, 3));
            RoomKind.ListOrnament.Add(new DungeonOrnament("Dungeon Bones", 1, false, false, 2));
            RoomKind.ListOrnament.Add(new DungeonOrnament("Cavern Supplies", 1, false, false, 1));
            RoomKind.ListResidentTrait.Add("Giant");
            RoomKind.ListResidentTrait.Add("Orc");
            RoomKind.ListResidentTrait.Add("Troll");
            return RoomKind;
        }

        // Mushrooms no one can reach the caps of.
        static DungeonRoomKind CreateMushroomGarden()
        {
            DungeonRoomKind RoomKind = new DungeonRoomKind("Mushroom Garden", 8, false, false, new DungeonPurpose[] { DungeonPurpose.Rest, DungeonPurpose.Shrine });
            RoomKind.ListCenterpiece.Add(new DungeonCenterpiece("Cavern Giant Mushrooms", 1, 1, 0f, false, 3));
            RoomKind.ListOrnament.Add(new DungeonOrnament("Cavern Mushrooms", 1, false, false, 6));
            RoomKind.ListOrnament.Add(new DungeonOrnament("Cavern Boulders A", 1, false, false, 1));
            RoomKind.ListResidentTrait.Add("Fungus");
            RoomKind.ListResidentTrait.Add("Ooze");
            RoomKind.ListResidentTrait.Add("Plant");
            return RoomKind;
        }
    }
}
