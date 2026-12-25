using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the rooms of a crypt are used for.
    public static class CryptRooms
    {
        public static List<DungeonRoomKind> CreateRoomKinds()
        {
            List<DungeonRoomKind> ListRoomKind = new List<DungeonRoomKind>();
            ListRoomKind.Add(CreateCoffinHall());
            ListRoomKind.Add(CreateBoneHall());
            ListRoomKind.Add(CreateNobleVault());
            ListRoomKind.Add(CreatePrison());
            ListRoomKind.Add(CreateLibrary());
            return ListRoomKind;
        }

        // Coffins side by side, some of them open.
        static DungeonRoomKind CreateCoffinHall()
        {
            DungeonRoomKind RoomKind = new DungeonRoomKind("Coffin Hall", 16, false, false, new DungeonPurpose[] { DungeonPurpose.Guard });
            RoomKind.ListCenterpiece.Add(new DungeonCenterpiece("Crypt Coffin A", 1, 2, 0f, false, 2));
            RoomKind.ListCenterpiece.Add(new DungeonCenterpiece("Crypt Coffin B", 1, 2, 0f, false, 2));
            RoomKind.ListCenterpiece.Add(new DungeonCenterpiece("Crypt Coffin A", 1, 2, 0f, false, 4));
            RoomKind.ListOrnament.Add(new DungeonOrnament("Crypt Candles", 1, true, false, 3));
            RoomKind.ListOrnament.Add(new DungeonOrnament("Crypt Urn", 1, true, false, 2));
            RoomKind.ListOrnament.Add(new DungeonOrnament("Crypt Ossuary", 2, true, false, 1));
            RoomKind.ListResidentTrait.Add("Ghoul");
            RoomKind.ListResidentTrait.Add("Mummy");
            RoomKind.ListResidentTrait.Add("Vampire");
            RoomKind.ListResidentTrait.Add("Wight");
            RoomKind.ListResidentTrait.Add("Zombie");
            return RoomKind;
        }

        // Walls of skulls.
        static DungeonRoomKind CreateBoneHall()
        {
            DungeonRoomKind RoomKind = new DungeonRoomKind("Bone Hall", 10, false, false, new DungeonPurpose[] { DungeonPurpose.Guard });
            RoomKind.ListOrnament.Add(new DungeonOrnament("Crypt Ossuary", 2, true, false, 4));
            RoomKind.ListOrnament.Add(new DungeonOrnament("Dungeon Bones", 1, false, false, 3));
            RoomKind.ListOrnament.Add(new DungeonOrnament("Crypt Candles", 1, true, false, 2));
            RoomKind.ListResidentTrait.Add("Skeleton");
            return RoomKind;
        }

        // One tomb for itself, that angels weep over.
        static DungeonRoomKind CreateNobleVault()
        {
            DungeonRoomKind RoomKind = new DungeonRoomKind("Noble Vault", 12, false, false, new DungeonPurpose[] { DungeonPurpose.Treasure, DungeonPurpose.Lair });
            RoomKind.ListCenterpiece.Add(new DungeonCenterpiece("Crypt Noble Tomb", 2, 2, 0f, true, 1));
            RoomKind.ListOrnament.Add(new DungeonOrnament("Crypt Angel", 1, true, false, 2));
            RoomKind.ListOrnament.Add(new DungeonOrnament("Crypt Candles", 1, true, false, 2));
            RoomKind.ListOrnament.Add(new DungeonOrnament("Crypt Urn", 1, true, false, 3));
            RoomKind.ListResidentTrait.Add("Ghost");
            RoomKind.ListResidentTrait.Add("Graveknight");
            RoomKind.ListResidentTrait.Add("Mummy");
            RoomKind.ListResidentTrait.Add("Vampire");
            RoomKind.ListResidentTrait.Add("Wight");
            RoomKind.ListTreasureKind.Add(DungeonTreasure.Kinds.Staff);
            RoomKind.ListTreasureKind.Add(DungeonTreasure.Kinds.Weapon);
            return RoomKind;
        }

        // Cells left open by whoever got out of them.
        static DungeonRoomKind CreatePrison()
        {
            DungeonRoomKind RoomKind = new DungeonRoomKind("Prison", 10, false, false, new DungeonPurpose[] { DungeonPurpose.Rescue });
            RoomKind.ListOrnament.Add(new DungeonOrnament("Crypt Cell", 2, true, false, 3));
            RoomKind.ListOrnament.Add(new DungeonOrnament("Crypt Shackles", 1, true, false, 3));
            RoomKind.ListOrnament.Add(new DungeonOrnament("Dungeon Bones", 1, false, false, 2));
            RoomKind.ListResidentTrait.Add("Ghoul");
            RoomKind.ListResidentTrait.Add("Zombie");
            return RoomKind;
        }

        // What the dead wrote down.
        static DungeonRoomKind CreateLibrary()
        {
            DungeonRoomKind RoomKind = new DungeonRoomKind("Library", 6, false, true, new DungeonPurpose[] { DungeonPurpose.Rest, DungeonPurpose.Shrine });
            RoomKind.ListCenterpiece.Add(new DungeonCenterpiece("Crypt Reading Table", 2, 1, 0f, false, 2));
            RoomKind.ListOrnament.Add(new DungeonOrnament("Crypt Bookcases", 2, true, false, 5));
            RoomKind.ListOrnament.Add(new DungeonOrnament("Crypt Bookcase", 1, true, false, 3));
            RoomKind.ListOrnament.Add(new DungeonOrnament("Crypt Lectern", 1, true, false, 1));
            RoomKind.ListOrnament.Add(new DungeonOrnament("Crypt Candles", 1, true, false, 2));
            RoomKind.ListResidentTrait.Add("Incorporeal");
            RoomKind.ListResidentTrait.Add("Spirit");
            RoomKind.ListTreasureKind.Add(DungeonTreasure.Kinds.Scroll);
            return RoomKind;
        }
    }
}
