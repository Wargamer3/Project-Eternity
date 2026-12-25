using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the halls of a temple are used for.
    public static class TempleRooms
    {
        public static List<DungeonRoomKind> CreateRoomKinds()
        {
            List<DungeonRoomKind> ListRoomKind = new List<DungeonRoomKind>();
            ListRoomKind.Add(CreateArmory());
            ListRoomKind.Add(CreateTreasury());
            ListRoomKind.Add(CreateTortureChamber());
            ListRoomKind.Add(CreateChapel());
            return ListRoomKind;
        }

        // The arms of those who stand guard, under their colors.
        static DungeonRoomKind CreateArmory()
        {
            DungeonRoomKind RoomKind = new DungeonRoomKind("Armory", 12, false, true, new DungeonPurpose[] { DungeonPurpose.Guard });
            RoomKind.ListCenterpiece.Add(new DungeonCenterpiece("Temple Arms Rack", 1, 1, 0f, false, 3));
            RoomKind.ListOrnament.Add(new DungeonOrnament("Temple Banner", 1, true, false, 4));
            RoomKind.ListOrnament.Add(new DungeonOrnament("Temple Arms Rack", 1, true, false, 3));
            RoomKind.ListResidentTrait.Add("Construct");
            RoomKind.ListResidentTrait.Add("Kholo");
            RoomKind.ListResidentTrait.Add("Serpentfolk");
            RoomKind.ListTreasureKind.Add(DungeonTreasure.Kinds.Weapon);
            return RoomKind;
        }

        // What was offered to the god.
        static DungeonRoomKind CreateTreasury()
        {
            DungeonRoomKind RoomKind = new DungeonRoomKind("Treasury", 9, false, false, new DungeonPurpose[] { DungeonPurpose.Treasure, DungeonPurpose.Lair });
            RoomKind.ListCenterpiece.Add(new DungeonCenterpiece("Temple Relic", 1, 1, 0f, true, 1));
            RoomKind.ListOrnament.Add(new DungeonOrnament("Temple Treasure Heap", 1, false, false, 3));
            RoomKind.ListOrnament.Add(new DungeonOrnament("Temple Jars", 1, false, false, 3));
            RoomKind.ListOrnament.Add(new DungeonOrnament("Temple Serpent", 1, true, false, 2));
            RoomKind.ListResidentTrait.Add("Dragon");
            RoomKind.ListTreasureKind.Add(DungeonTreasure.Kinds.Gem);
            RoomKind.ListTreasureKind.Add(DungeonTreasure.Kinds.Staff);
            RoomKind.ListTreasureKind.Add(DungeonTreasure.Kinds.Wand);
            return RoomKind;
        }

        // What was done to those who had nothing to offer.
        static DungeonRoomKind CreateTortureChamber()
        {
            DungeonRoomKind RoomKind = new DungeonRoomKind("Torture Chamber", 12, false, false, new DungeonPurpose[] { DungeonPurpose.Rescue });
            RoomKind.ListCenterpiece.Add(new DungeonCenterpiece("Temple Torture Rack", 2, 1, 0f, false, 1));
            RoomKind.ListOrnament.Add(new DungeonOrnament("Temple Iron Maiden", 1, true, false, 1));
            RoomKind.ListOrnament.Add(new DungeonOrnament("Temple Stocks", 1, false, false, 2));
            RoomKind.ListOrnament.Add(new DungeonOrnament("Dungeon Cage", 1, false, false, 2));
            RoomKind.ListResidentTrait.Add("Fiend");
            return RoomKind;
        }

        // Pews before an altar, before the god.
        static DungeonRoomKind CreateChapel()
        {
            DungeonRoomKind RoomKind = new DungeonRoomKind("Chapel", 14, false, false, new DungeonPurpose[] { DungeonPurpose.Rest, DungeonPurpose.Shrine, DungeonPurpose.Lair });
            RoomKind.ListCenterpiece.Add(new DungeonCenterpiece("Temple Altar", 2, 1, 0.45f, true, 1));
            RoomKind.ListCenterpiece.Add(new DungeonCenterpiece("Temple Pew", 2, 1, -0.2f, false, 6));
            RoomKind.ListOrnament.Add(new DungeonOrnament("Temple Idol", 1, true, true, 1));
            RoomKind.ListOrnament.Add(new DungeonOrnament("Temple Banner", 1, true, false, 2));
            RoomKind.ListOrnament.Add(new DungeonOrnament("Temple Mask", 1, true, false, 2));
            RoomKind.ListResidentTrait.Add("Celestial");
            RoomKind.ListResidentTrait.Add("Fiend");
            RoomKind.ListResidentTrait.Add("Monitor");
            RoomKind.ListTreasureKind.Add(DungeonTreasure.Kinds.Scroll);
            RoomKind.ListTreasureKind.Add(DungeonTreasure.Kinds.Staff);
            RoomKind.ListTreasureKind.Add(DungeonTreasure.Kinds.Wand);
            return RoomKind;
        }
    }
}
