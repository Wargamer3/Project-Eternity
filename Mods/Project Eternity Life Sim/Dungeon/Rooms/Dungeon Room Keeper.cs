using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Makes a kind of room, with a file of its own, out of a room drawn on a sheet.
    public sealed class DungeonRoomKeeper
    {
        readonly DungeonDrawnRoom SourceRoom;
        readonly DungeonRoomDrawing RoomDrawing;

        public DungeonRoomKeeper(DungeonDrawnRoom SourceRoom, DungeonRoomDrawing RoomDrawing)
        {
            this.SourceRoom = SourceRoom;
            this.RoomDrawing = RoomDrawing;
        }

        // What keeps the room out of the dungeons under that name. Empty when nothing does.
        public string FindIssue(string Name)
        {
            if (Name.Trim().Length == 0 || Name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            {
                return "A room can't have that name.";
            }

            List<DungeonWayIn> ListWayIn = RoomDrawing.GetWaysIn(1);
            if (ListWayIn.Count == 0)
            {
                return "No hall can come into this room: it needs level ground along its edge.";
            }

            if (!IsWalkable(ListWayIn[0].ListCell[0]))
            {
                return "People can't walk all over this room from one way in.";
            }

            return string.Empty;
        }

        // Looks at the room alone on a sheet, from the stairs in one way in.
        bool IsWalkable(Point WayCell)
        {
            DungeonDrawnFloor Sheet = new DungeonDrawnFloor();
            Point Corner = new Point((DungeonDrawnFloor.Size - RoomDrawing.Width) / 2, (DungeonDrawnFloor.Size - RoomDrawing.Length) / 2);
            Sheet.PutDown(RoomDrawing, Corner, new DungeonDrawnRoom(SourceRoom.Theme, null));
            foreach (Point OtherWayCell in RoomDrawing.ListWayCell)
            {
                Sheet.SetCell(Corner + OtherWayCell, DungeonDrawnFloor.Grounds.Rock, DungeonDrawnFloor.NoRoom);
            }

            Sheet.SetCell(Corner + WayCell, DungeonDrawnFloor.Grounds.Level, DungeonDrawnFloor.NoRoom);
            Sheet.AddMark(new DungeonDrawnMark(DungeonDrawnMark.Kinds.StairsUp, Corner + WayCell));
            return new DungeonDrawnSurvey(Sheet).ListIssue.Count == 0;
        }

        // Takes the place of the room with that name. That one, or else the kind the room already had, says who lives there and what it holds: the drawing alone changes.
        public DungeonRoomKind Keep(string Name)
        {
            string RelativePath = SourceRoom.Theme.Name + "/" + Name.Trim();
            DungeonRoomKind SourceKind = SourceRoom.Theme.GetNamedRoomKind(RelativePath);
            if (SourceKind == null)
            {
                SourceKind = SourceRoom.Kind;
            }

            if (SourceKind == null)
            {
                SourceKind = SourceRoom.Theme.PlainRoom;
            }

            DungeonRoomKind KeptKind = new DungeonRoomKind(RelativePath, SourceKind);
            KeptKind.Drawing = RoomDrawing;
            ChooseUses(KeptKind);
            KeptKind.Save();
            SourceRoom.Theme.AddRoomKind(KeptKind);
            return KeptKind;
        }

        // The marks say what the room is for. Without any it keeps its uses, and creatures live in one that has none.
        void ChooseUses(DungeonRoomKind KeptKind)
        {
            if (RoomDrawing.ListMark.Count > 0)
            {
                bool HasCreatures = RoomDrawing.HasMark(DungeonDrawnMark.Kinds.Creatures);
                bool HasChest = RoomDrawing.HasMark(DungeonDrawnMark.Kinds.Chest);
                KeptKind.IsGuardRoom = HasCreatures;
                KeptKind.IsTreasureRoom = HasChest && !HasCreatures;
                KeptKind.IsLair = HasCreatures && HasChest;
                KeptKind.IsPrison = RoomDrawing.HasMark(DungeonDrawnMark.Kinds.Captive);
                KeptKind.IsRestRoom = RoomDrawing.HasMark(DungeonDrawnMark.Kinds.Wanderer);
            }

            bool HasUse = KeptKind.IsGuardRoom || KeptKind.IsTreasureRoom || KeptKind.IsLair || KeptKind.IsPrison || KeptKind.IsRestRoom;
            if (!HasUse)
            {
                KeptKind.IsGuardRoom = true;
            }
        }

        // What to tell whoever drew it.
        public string GetResult(DungeonRoomKind KeptKind)
        {
            DungeonArchitect Architect = SourceRoom.Theme.Architect;
            int LongestSide = Math.Max(RoomDrawing.Width, RoomDrawing.Length);
            if (LongestSide > Math.Min(Architect.FloorWidth, Architect.FloorHeight) / 2)
            {
                return KeptKind.Name + " is kept. It is too large for most random dungeons, but it can be put down by hand.";
            }

            return KeptKind.Name + " is kept: random dungeons with this look can have it. Its creatures and its treasure are chosen in its file, in Dungeon Rooms.";
        }
    }
}
