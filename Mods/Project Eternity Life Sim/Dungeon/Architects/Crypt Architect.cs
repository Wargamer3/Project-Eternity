using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Straight rooms, one in each part of a floor cut in two again and again, joined by halls that turn at right angles.
    public sealed class CryptArchitect : DungeonArchitect
    {
        const int CellsPerPart = 256;
        const int FewestParts = 3;
        const int MostParts = 32;
        // A part this long can still be cut in two.
        const int DivisibleCells = 12;
        const int SmallestPart = 6;
        const int SmallestRoom = 4;
        const int LargestRoom = 12;
        // How far the ground goes around the stairs that come from the floor above.
        const int EntryReach = 2;
        // The ways to the stairs and out of its part of a floor are this wide.
        const int WideHallWidth = 2;
        // The pillars stay this far from the cell a group arrives on.
        const int EntryGap = 4;
        // A platform in the middle of a room, with its steps, leaves this much ground along the walls. A smaller room has none.
        const int PlatformMargin = 2;
        const int SmallestPlatformRoom = 8;
        // The rock between two rooms drawn by hand, and how wide a doorway into one is.
        const int DrawnGapCells = 2;
        const int DrawnWayCells = 1;

        static readonly Point[] ArraySide = new Point[] { new Point(0, -1), new Point(1, 0), new Point(0, 1), new Point(-1, 0) };

        public CryptArchitect()
            : base(32, 32, true, new DungeonWallShape(false, 0f, new float[0], false))
        {
        }

        // The rooms drawn by hand take their place first, and the parts are cut out of what is left.
        public override void DigRooms(DungeonFloor Floor, List<DungeonPlannedRoom> ListPlannedRoom, Point Link, Random Dice)
        {
            List<Rectangle> ListPlannedPlace = new List<Rectangle>();
            List<DungeonPlannedRoom> ListPlacedRoom = new List<DungeonPlannedRoom>();
            foreach (DungeonPlannedRoom PlannedRoom in ListPlannedRoom)
            {
                Rectangle Place = FindPlannedPlace(Floor, PlannedRoom, ListPlannedPlace, Link, DrawnGapCells, Dice);
                if (!Place.IsEmpty)
                {
                    ListPlannedPlace.Add(Place);
                    ListPlacedRoom.Add(PlannedRoom);
                }
            }

            foreach (Rectangle Part in GetParts(Floor, ListPlannedPlace, Dice))
            {
                int Width = Dice.Next(SmallestRoom, Math.Min(LargestRoom + 1, Part.Width - 1));
                int Height = Dice.Next(SmallestRoom, Math.Min(LargestRoom + 1, Part.Height - 1));
                Rectangle Room = new Rectangle(Part.X + Dice.Next(1, Part.Width - Width), Part.Y + Dice.Next(1, Part.Height - Height), Width, Height);
                int RoomId = AddRoom(Floor, Room, Dice);
                for (int Y = Room.Top; Y < Room.Bottom; Y++)
                {
                    for (int X = Room.Left; X < Room.Right; X++)
                    {
                        DigRoomCell(Floor, X, Y, RoomId);
                    }
                }

                Floor.At(Room.Center.X, Room.Center.Y).Reserved = true;
            }

            for (int R = 0; R < ListPlacedRoom.Count; R++)
            {
                DigPlannedRoom(Floor, ListPlacedRoom[R], ListPlannedPlace[R], DrawnWayCells);
            }
        }

        public override void DigHall(DungeonFloor Floor, DungeonLink Hall, Random Dice)
        {
            List<Point> ListEnd = new List<Point>();
            ListEnd.Add(GetHallEnd(Floor, Hall.A, Floor.Rooms[Hall.B].Center));
            ListEnd.Add(GetHallEnd(Floor, Hall.B, Floor.Rooms[Hall.A].Center));
            DigWay(Floor, ListEnd[0], ListEnd[1], Hall.Width, Dice.Next(2) == 0);
            OpenWayIn(Floor, Hall.A, ListEnd);
            OpenWayIn(Floor, Hall.B, ListEnd);
        }

        public override void DigWayOut(DungeonFloor Floor, int RoomId, Point End, Point Outward, Random Dice)
        {
            List<Point> ListEnd = new List<Point>();
            ListEnd.Add(GetHallEnd(Floor, RoomId, End));
            DigWay(Floor, ListEnd[0], End, WideHallWidth, Dice.Next(2) == 0);
            OpenWayIn(Floor, RoomId, ListEnd);
        }

        // Under the stairs of the floor above, a small room of its own joined to the nearest one.
        public override Point DigEntry(DungeonFloor Floor, Point Link, Random Dice)
        {
            if (Link.X < 0)
            {
                return Floor.Rooms[0].Center;
            }

            for (int Y = Link.Y - EntryReach; Y <= Link.Y + EntryReach; Y++)
            {
                for (int X = Link.X - EntryReach; X <= Link.X + EntryReach; X++)
                {
                    DigHallCell(Floor, X, Y);
                }
            }

            int NearestId = 0;
            for (int R = 1; R < Floor.Rooms.Count; R++)
            {
                if (!Floor.RoomDetails[R].IsDrawn && GetWalk(Link, Floor.Rooms[R].Center) < GetWalk(Link, Floor.Rooms[NearestId].Center))
                {
                    NearestId = R;
                }
            }

            DigWay(Floor, Link, Floor.Rooms[NearestId].Center, WideHallWidth, Dice.Next(2) == 0);
            return Link;
        }

        public override void AdornRooms(DungeonFloor Floor, Point Entry, bool[] ArrayPillarChoice, Random Dice)
        {
            for (int R = 0; R < Floor.Rooms.Count; R++)
            {
                if (Floor.RoomDetails[R].IsDrawn)
                {
                    continue;
                }

                Rectangle Room = Floor.Rooms[R];
                if (!Room.Contains(Entry) && Dice.Next(3) == 0)
                {
                    RaiseRoom(Floor, R);
                    if (Floor.RoomDetails[R].Elevation > 0)
                    {
                        continue;
                    }
                }

                foreach (int X in new int[] { Room.Left + 1, Room.Right - 2 })
                {
                    foreach (int Y in new int[] { Room.Top + 1, Room.Bottom - 2 })
                    {
                        DungeonCell CornerCell = Floor.At(X, Y);
                        if (!CornerCell.Reserved && CornerCell.Role == DungeonRole.Floor && CornerCell.Height == 0 && GetWalk(Entry, new Point(X, Y)) >= EntryGap)
                        {
                            ArrayPillarChoice[Y * Floor.Width + X] = true;
                        }
                    }
                }
            }
        }

        static List<Rectangle> GetParts(DungeonFloor Floor, List<Rectangle> ListTakenPlace, Random Dice)
        {
            List<Rectangle> ListPart = new List<Rectangle>();
            ListPart.Add(new Rectangle(EdgeCells, EdgeCells, Floor.Width - EdgeCells * 2, Floor.Height - EdgeCells * 2));
            foreach (Rectangle TakenPlace in ListTakenPlace)
            {
                ListPart = GetPartsAround(ListPart, TakenPlace);
            }

            int PartCount = Math.Clamp(Floor.Width * Floor.Height / CellsPerPart + Dice.Next(3, 6), FewestParts, MostParts);
            while (ListPart.Count < PartCount)
            {
                int LargestIndex = -1;
                int LargestArea = 0;
                for (int P = 0; P < ListPart.Count; P++)
                {
                    bool IsDivisible = ListPart[P].Width >= DivisibleCells || ListPart[P].Height >= DivisibleCells;
                    if (IsDivisible && ListPart[P].Width * ListPart[P].Height > LargestArea)
                    {
                        LargestIndex = P;
                        LargestArea = ListPart[P].Width * ListPart[P].Height;
                    }
                }

                if (LargestIndex < 0)
                {
                    break;
                }

                Rectangle Part = ListPart[LargestIndex];
                ListPart.RemoveAt(LargestIndex);
                if (IsCutAcrossWidth(Part, Dice))
                {
                    int CutWidth = Dice.Next(SmallestPart, Part.Width - SmallestPart + 1);
                    ListPart.Add(new Rectangle(Part.X, Part.Y, CutWidth, Part.Height));
                    ListPart.Add(new Rectangle(Part.X + CutWidth, Part.Y, Part.Width - CutWidth, Part.Height));
                }
                else
                {
                    int CutHeight = Dice.Next(SmallestPart, Part.Height - SmallestPart + 1);
                    ListPart.Add(new Rectangle(Part.X, Part.Y, Part.Width, CutHeight));
                    ListPart.Add(new Rectangle(Part.X, Part.Y + CutHeight, Part.Width, Part.Height - CutHeight));
                }
            }

            return ListPart;
        }

        // What is left of the parts around a place, where it is large enough for a room.
        static List<Rectangle> GetPartsAround(List<Rectangle> ListPart, Rectangle TakenPlace)
        {
            List<Rectangle> ListPartLeft = new List<Rectangle>();
            foreach (Rectangle Part in ListPart)
            {
                if (!Part.Intersects(TakenPlace))
                {
                    ListPartLeft.Add(Part);
                    continue;
                }

                Rectangle Overlap = Rectangle.Intersect(Part, TakenPlace);
                AddPart(ListPartLeft, new Rectangle(Part.Left, Part.Top, Part.Width, Overlap.Top - Part.Top));
                AddPart(ListPartLeft, new Rectangle(Part.Left, Overlap.Bottom, Part.Width, Part.Bottom - Overlap.Bottom));
                AddPart(ListPartLeft, new Rectangle(Part.Left, Overlap.Top, Overlap.Left - Part.Left, Overlap.Height));
                AddPart(ListPartLeft, new Rectangle(Overlap.Right, Overlap.Top, Part.Right - Overlap.Right, Overlap.Height));
            }

            return ListPartLeft;
        }

        static void AddPart(List<Rectangle> ListPart, Rectangle NewPart)
        {
            if (NewPart.Width >= SmallestPart && NewPart.Height >= SmallestPart)
            {
                ListPart.Add(NewPart);
            }
        }

        static bool IsCutAcrossWidth(Rectangle Part, Random Dice)
        {
            if (Part.Width < DivisibleCells)
            {
                return false;
            }

            if (Part.Height < DivisibleCells || Part.Width > Part.Height * 1.3f)
            {
                return true;
            }

            return Part.Width >= Part.Height / 1.3f && Dice.Next(2) == 0;
        }

        static void DigWay(DungeonFloor Floor, Point Start, Point End, int Width, bool StartsAcross)
        {
            Point Bend = new Point(Start.X, End.Y);
            Point OtherBend = new Point(End.X, Start.Y);
            if (StartsAcross)
            {
                Bend = new Point(End.X, Start.Y);
                OtherBend = new Point(Start.X, End.Y);
            }

            if (IsWayClear(Floor, Start, Bend) && IsWayClear(Floor, Bend, End))
            {
                DigStraight(Floor, Start, Bend, Width);
                DigStraight(Floor, Bend, End, Width);
            }
            else if (IsWayClear(Floor, Start, OtherBend) && IsWayClear(Floor, OtherBend, End))
            {
                DigStraight(Floor, Start, OtherBend, Width);
                DigStraight(Floor, OtherBend, End, Width);
            }
            else
            {
                DigAround(Floor, Start, End, Width);
            }
        }

        // Whether no room drawn by hand stands on the straight way from one cell to the other.
        static bool IsWayClear(DungeonFloor Floor, Point Start, Point End)
        {
            Point Step = new Point(Math.Sign(End.X - Start.X), Math.Sign(End.Y - Start.Y));
            int StepCount = GetWalk(Start, End);
            for (int S = 0; S <= StepCount; S++)
            {
                if (Floor.SetKeptCell.Contains(Floor.At(Start.X + Step.X * S, Start.Y + Step.Y * S)))
                {
                    return false;
                }
            }

            return true;
        }

        // Goes around the rooms drawn by hand with as few turns as it can.
        static void DigAround(DungeonFloor Floor, Point Start, Point End, int Width)
        {
            foreach (Point WayCell in new StraightHallRoute(Floor, Start, End).GetCells())
            {
                for (int Y = 0; Y < Width; Y++)
                {
                    for (int X = 0; X < Width; X++)
                    {
                        DigHallCell(Floor, WayCell.X + X, WayCell.Y + Y);
                    }
                }
            }
        }

        static void DigStraight(DungeonFloor Floor, Point Start, Point End, int Width)
        {
            Point Step = new Point(Math.Sign(End.X - Start.X), Math.Sign(End.Y - Start.Y));
            int StepCount = GetWalk(Start, End);
            for (int S = 0; S <= StepCount; S++)
            {
                for (int L = 0; L < Width; L++)
                {
                    // The lanes lie side by side across the way.
                    DigHallCell(Floor, Start.X + Step.X * S + Math.Abs(Step.Y) * L, Start.Y + Step.Y * S + Math.Abs(Step.X) * L);
                }
            }
        }

        // Raises a whole room, with steps at each of its ways in, or only its middle when they are too wide for that and the room is large.
        static void RaiseRoom(DungeonFloor Floor, int RoomId)
        {
            Rectangle Room = Floor.Rooms[RoomId];
            List<DungeonCell> ListStep = new List<DungeonCell>();
            for (int Y = Room.Top; Y < Room.Bottom; Y++)
            {
                for (int X = Room.Left; X < Room.Right; X++)
                {
                    if (Floor.At(X, Y).Role == DungeonRole.StairUp)
                    {
                        return;
                    }

                    if (IsWayIn(Floor, Room, X, Y))
                    {
                        ListStep.Add(Floor.At(X, Y));
                    }
                }
            }

            if (ListStep.Count == 0)
            {
                return;
            }

            SetHeight(Floor, Room, 1);
            foreach (DungeonCell StepCell in ListStep)
            {
                StepCell.Height = 0;
                StepCell.Role = DungeonRole.Step;
            }

            bool IsClimbable = true;
            foreach (DungeonCell StepCell in ListStep)
            {
                IsClimbable = IsClimbable && CountRaisedSides(Floor, StepCell) == 1;
            }

            if (!IsClimbable)
            {
                foreach (DungeonCell StepCell in ListStep)
                {
                    StepCell.Role = DungeonRole.Floor;
                }

                SetHeight(Floor, Room, 0);
                if (Room.Width < SmallestPlatformRoom || Room.Height < SmallestPlatformRoom)
                {
                    return;
                }

                RaiseMiddle(Floor, Room);
            }

            Floor.RoomDetails[RoomId].Elevation = 1;
        }

        static void RaiseMiddle(DungeonFloor Floor, Rectangle Room)
        {
            Rectangle Platform = Room;
            Platform.Inflate(-PlatformMargin, -PlatformMargin);
            SetHeight(Floor, Platform, 1);
            for (int Y = Room.Top; Y < Room.Bottom; Y++)
            {
                for (int X = Room.Left; X < Room.Right; X++)
                {
                    DungeonCell RoomCell = Floor.At(X, Y);
                    if (RoomCell.Height == 0 && CountRaisedSides(Floor, RoomCell) == 1)
                    {
                        RoomCell.Role = DungeonRole.Step;
                    }
                }
            }
        }

        static void SetHeight(DungeonFloor Floor, Rectangle Ground, int Height)
        {
            for (int Y = Ground.Top; Y < Ground.Bottom; Y++)
            {
                for (int X = Ground.Left; X < Ground.Right; X++)
                {
                    Floor.At(X, Y).Height = Height;
                }
            }
        }

        // Whether people walk into the room from beside the cell.
        static bool IsWayIn(DungeonFloor Floor, Rectangle Room, int X, int Y)
        {
            foreach (Point Side in ArraySide)
            {
                if (!Room.Contains(X + Side.X, Y + Side.Y) && !Floor.IsSolid(X + Side.X, Y + Side.Y))
                {
                    return true;
                }
            }

            return false;
        }

        static int CountRaisedSides(DungeonFloor Floor, DungeonCell LowCell)
        {
            int RaisedCount = 0;
            foreach (Point Side in ArraySide)
            {
                DungeonCell NearCell = Floor.At(LowCell.X + Side.X, LowCell.Y + Side.Y);
                if (NearCell != null && NearCell.Height == 1)
                {
                    RaisedCount++;
                }
            }

            return RaisedCount;
        }

        static int GetWalk(Point Start, Point End)
        {
            return Math.Abs(Start.X - End.X) + Math.Abs(Start.Y - End.Y);
        }
    }
}
