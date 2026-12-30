using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Splits a building into rooms storey by storey, joins them through its doorways, stairs and ladders, then walks from the lot
    // entrance to find the rooms a character reaches, the ones a prop cuts off and the ones no way leads to. Positions are
    // structure-local on the ground with absolute heights.
    public sealed class InteriorSurvey
    {
        const int SmallestRoom = 6;
        // Walls count on a storey when they cross this band above its floor.
        const float WallBandLow = 12f;
        const float WallBandHigh = 72f;
        // A floor piece belongs to a storey when its walking height is this close to the storey's surface.
        const float FloorTolerance = 32f;

        public readonly Structure House;
        public readonly BuildingZone Lot;
        public readonly float Level;
        public float Tile;
        public float MinX;
        public float MinY;
        public int Columns;
        public int Rows;
        public readonly List<InteriorStorey> ListStoreys;
        public readonly List<InteriorRoom> ListRooms;
        public readonly List<InteriorLink> ListLinks;
        // Stairs and ladders with an end that leads into no room, so they join nothing.
        public readonly List<PlacedPiece> ListUnlinkedClimbs;
        public int OutsideRoom;
        public bool HasEntrance;
        public Vector3 Entrance;
        // The room the walk starts in: the entrance's room, or Outside when the lot has no entrance.
        public int StartRoom;

        public InteriorSurvey(Structure House, BuildingZone Lot)
        {
            this.House = House;
            this.Lot = Lot;
            ListStoreys = new List<InteriorStorey>();
            ListRooms = new List<InteriorRoom>();
            ListLinks = new List<InteriorLink>();
            ListUnlinkedClimbs = new List<PlacedPiece>();
            OutsideRoom = -1;
            StartRoom = -1;
            if (Lot != null)
            {
                Level = Lot.Level;
            }
            else
            {
                Level = House.Bounds.Min.Z;
            }

            PlaceGrid();
            int Highest = GetHighestStorey();
            for (int S = 0; S <= Highest; S++)
            {
                ListStoreys.Add(BuildStorey(S));
            }
            foreach (InteriorStorey ActiveStorey in ListStoreys)
            {
                FindRooms(ActiveStorey);
            }
            LinkDoors();
            LinkStairs();
            LinkLadders();
            NameRooms();
            PlaceEntrance();
            SpreadAccess();
        }

        public static string GetFloorName(int Storey)
        {
            if (Storey == 0)
            {
                return "Ground floor";
            }
            return "Floor " + Storey;
        }

        public static string GetPieceName(PlacedPiece Piece)
        {
            if (!string.IsNullOrEmpty(Piece.Interaction))
            {
                return Piece.Interaction;
            }
            if (!string.IsNullOrEmpty(Piece.Model))
            {
                return System.IO.Path.GetFileNameWithoutExtension(Piece.Model);
            }
            return "prop";
        }

        public int GetStorey(float Height)
        {
            int Storey = Convert.ToInt32(MathF.Floor((Height - Level) / BuildFloor.Story + .5f));
            return Math.Clamp(Storey, 0, BuildFloor.Highest);
        }

        public int GetCell(float X, float Y)
        {
            int Column = Convert.ToInt32(MathF.Floor((X - MinX) / Tile));
            int Row = Convert.ToInt32(MathF.Floor((Y - MinY) / Tile));
            if (Column < 0 || Row < 0 || Column >= Columns || Row >= Rows)
            {
                return -1;
            }
            return Row * Columns + Column;
        }

        public Vector2 GetCellCenter(int Cell)
        {
            return new Vector2(MinX + (Cell % Columns + .5f) * Tile, MinY + (Cell / Columns + .5f) * Tile);
        }

        // The room under the point, or the nearest room within Rings cells of it. Returns -1 when there is none.
        public int GetRoomNear(int Storey, Vector2 Point, int Rings)
        {
            if (Storey >= ListStoreys.Count)
            {
                return -1;
            }
            InteriorStorey Grid = ListStoreys[Storey];
            int Column = Convert.ToInt32(MathF.Floor((Point.X - MinX) / Tile));
            int Row = Convert.ToInt32(MathF.Floor((Point.Y - MinY) / Tile));
            int Nearest = -1;
            float NearestDistance = float.MaxValue;
            for (int R = Math.Max(0, Row - Rings); R <= Math.Min(Rows - 1, Row + Rings); R++)
            {
                for (int C = Math.Max(0, Column - Rings); C <= Math.Min(Columns - 1, Column + Rings); C++)
                {
                    int Cell = R * Columns + C;
                    if (Grid.ArrayRoomByCell[Cell] < 0)
                    {
                        continue;
                    }
                    float Distance = Vector2.DistanceSquared(GetCellCenter(Cell), Point);
                    if (Distance < NearestDistance)
                    {
                        NearestDistance = Distance;
                        Nearest = Grid.ArrayRoomByCell[Cell];
                    }
                }
            }
            return Nearest;
        }

        // The links of the shortest way from the start to the room, in walking order.
        public void GetRoute(int Room, List<InteriorLink> ListRoute)
        {
            ListRoute.Clear();
            int Current = Room;
            while (Current >= 0 && ListRooms[Current].ArrivalLink >= 0 && ListRoute.Count < ListLinks.Count)
            {
                InteriorLink Arrival = ListLinks[ListRooms[Current].ArrivalLink];
                ListRoute.Insert(0, Arrival);
                Current = Arrival.GetOtherRoom(Current);
            }
        }

        public int GetCount(InteriorRoom.Accesses Access)
        {
            int Count = 0;
            foreach (InteriorRoom ActiveRoom in ListRooms)
            {
                if (!ActiveRoom.Outside && ActiveRoom.Access == Access)
                {
                    Count++;
                }
            }
            return Count;
        }

        // The lot and the building's pieces, with two free cells around them so the outside closes around the walls.
        void PlaceGrid()
        {
            BoundingBox Box = House.Bounds;
            float Left = Convert.ToSingle(Box.Min.X - House.OriginX);
            float Back = Convert.ToSingle(Box.Min.Y - House.OriginY);
            float Right = Convert.ToSingle(Box.Max.X - House.OriginX);
            float Front = Convert.ToSingle(Box.Max.Y - House.OriginY);
            double LotMinX;
            double LotMinY;
            double LotMaxX;
            double LotMaxY;
            if (Lot != null && Lot.Bounds(out LotMinX, out LotMinY, out LotMaxX, out LotMaxY))
            {
                Left = Math.Min(Left, Convert.ToSingle(LotMinX - House.OriginX));
                Back = Math.Min(Back, Convert.ToSingle(LotMinY - House.OriginY));
                Right = Math.Max(Right, Convert.ToSingle(LotMaxX - House.OriginX));
                Front = Math.Max(Front, Convert.ToSingle(LotMaxY - House.OriginY));
            }

            Tile = 16f;
            while (true)
            {
                MinX = Left - Tile * 2f;
                MinY = Back - Tile * 2f;
                Columns = Math.Max(1, Convert.ToInt32(MathF.Ceiling((Right - Left) / Tile)) + 4);
                Rows = Math.Max(1, Convert.ToInt32(MathF.Ceiling((Front - Back) / Tile)) + 4);
                if (Columns * Rows <= 40000)
                {
                    break;
                }
                Tile *= 2f;
            }
        }

        static bool IsWall(BuildingKind Kind)
        {
            return Kind == BuildingKind.Wall || Kind == BuildingKind.Window || Kind == BuildingKind.Door || Kind == BuildingKind.Railing || Kind == BuildingKind.FlimsyWall;
        }

        // The end of a church is one tall gable, from the ground to the ridge.
        static bool IsStandingGable(BuildingItem Piece, float Surface)
        {
            const float ThickestGable = 1f * PracticeMath.UnitsPerMeter;
            return Piece.Kind == BuildingKind.Roof && Math.Min(Piece.Width, Piece.Length) <= ThickestGable && Piece.Position.Z <= Surface + WallBandLow;
        }

        static bool IsFloor(BuildingKind Kind)
        {
            return Kind == BuildingKind.Floor || Kind == BuildingKind.FlimsyFloor || Kind == BuildingKind.Stairs;
        }

        int GetHighestStorey()
        {
            int Highest = 0;
            foreach (BuildingItem ActivePiece in House.Buildings)
            {
                if (IsFloor(ActivePiece.Kind))
                {
                    Highest = Math.Max(Highest, GetStorey(ActivePiece.Position.Z + ActivePiece.Height));
                }
            }
            foreach (FurnitureItem ActiveProp in House.Furniture)
            {
                if (ActiveProp.Interaction == BuiltLadder.Name)
                {
                    Highest = Math.Max(Highest, GetStorey(ActiveProp.Position.Z + ActiveProp.Height));
                }
            }
            return Highest;
        }

        InteriorStorey BuildStorey(int Storey)
        {
            InteriorStorey Grid = new InteriorStorey(Storey, Level + Storey * BuildFloor.Story, Columns * Rows);
            foreach (BuildingItem ActivePiece in House.Buildings)
            {
                if (IsWall(ActivePiece.Kind) || IsStandingGable(ActivePiece, Grid.Surface))
                {
                    float Bottom = ActivePiece.Position.Z;
                    float Top = Bottom + ActivePiece.Height;
                    if (Bottom < Grid.Surface + WallBandHigh && Top > Grid.Surface + WallBandLow)
                    {
                        MarkWall(Grid, ActivePiece);
                    }
                }
                else if (Storey > 0 && IsFloor(ActivePiece.Kind))
                {
                    MarkFloor(Grid, ActivePiece);
                }
            }
            return Grid;
        }

        // The cells of the piece's footprint box, clipped to the grid.
        void GetCellSpan(PlacedPiece Piece, out int FirstColumn, out int FirstRow, out int LastColumn, out int LastRow)
        {
            float ReachX = BoxVolume.ReachOn(Piece.Body, 1f, 0f);
            float ReachY = BoxVolume.ReachOn(Piece.Body, 0f, 1f);
            FirstColumn = Math.Max(0, Convert.ToInt32(MathF.Floor((Piece.Position.X - ReachX - MinX) / Tile)));
            FirstRow = Math.Max(0, Convert.ToInt32(MathF.Floor((Piece.Position.Y - ReachY - MinY) / Tile)));
            LastColumn = Math.Min(Columns - 1, Convert.ToInt32(MathF.Floor((Piece.Position.X + ReachX - MinX) / Tile)));
            LastRow = Math.Min(Rows - 1, Convert.ToInt32(MathF.Floor((Piece.Position.Y + ReachY - MinY) / Tile)));
        }

        void MarkWall(InteriorStorey Grid, BuildingItem Wall)
        {
            int FirstColumn;
            int FirstRow;
            int LastColumn;
            int LastRow;
            GetCellSpan(Wall, out FirstColumn, out FirstRow, out LastColumn, out LastRow);
            BoxVolume CellBox = new BoxVolume();
            CellBox.Width = Tile * .8f;
            CellBox.Length = Tile * .8f;
            for (int R = FirstRow; R <= LastRow; R++)
            {
                for (int C = FirstColumn; C <= LastColumn; C++)
                {
                    int Cell = R * Columns + C;
                    Vector2 Center = GetCellCenter(Cell);
                    CellBox.Position = new Vector3(Center.X, Center.Y, 0f);
                    if (Wall.Body.FootprintOverlaps(CellBox))
                    {
                        Grid.ArrayWall[Cell] = true;
                    }
                }
            }
        }

        void MarkFloor(InteriorStorey Grid, BuildingItem Floor)
        {
            int FirstColumn;
            int FirstRow;
            int LastColumn;
            int LastRow;
            GetCellSpan(Floor, out FirstColumn, out FirstRow, out LastColumn, out LastRow);
            for (int R = FirstRow; R <= LastRow; R++)
            {
                for (int C = FirstColumn; C <= LastColumn; C++)
                {
                    int Cell = R * Columns + C;
                    Vector2 Center = GetCellCenter(Cell);
                    float Walk = Floor.WalkHeightAt(Center.X, Center.Y);
                    if (!float.IsNegativeInfinity(Walk) && Math.Abs(Walk - Grid.Surface) <= FloorTolerance)
                    {
                        Grid.ArrayWalkable[Cell] = true;
                    }
                }
            }
        }

        // Groups the open cells into rooms. On the ground storey, every area that reaches the edge of the grid is the outside.
        void FindRooms(InteriorStorey Grid)
        {
            bool[] ArraySeen = new bool[Grid.ArrayWall.Length];
            List<int> ListQueue = new List<int>();
            for (int C = 0; C < ArraySeen.Length; C++)
            {
                if (ArraySeen[C] || Grid.ArrayWall[C] || !Grid.ArrayWalkable[C])
                {
                    continue;
                }

                ListQueue.Clear();
                ListQueue.Add(C);
                ArraySeen[C] = true;
                bool Border = false;
                for (int Q = 0; Q < ListQueue.Count; Q++)
                {
                    int Cell = ListQueue[Q];
                    int Column = Cell % Columns;
                    int Row = Cell / Columns;
                    if (Column == 0 || Row == 0 || Column == Columns - 1 || Row == Rows - 1)
                    {
                        Border = true;
                    }
                    if (Column > 0)
                    {
                        Visit(Grid, ArraySeen, ListQueue, Cell - 1);
                    }
                    if (Column < Columns - 1)
                    {
                        Visit(Grid, ArraySeen, ListQueue, Cell + 1);
                    }
                    if (Row > 0)
                    {
                        Visit(Grid, ArraySeen, ListQueue, Cell - Columns);
                    }
                    if (Row < Rows - 1)
                    {
                        Visit(Grid, ArraySeen, ListQueue, Cell + Columns);
                    }
                }

                int Room;
                if (Grid.Index == 0 && Border)
                {
                    if (OutsideRoom < 0)
                    {
                        OutsideRoom = ListRooms.Count;
                        ListRooms.Add(new InteriorRoom(0, true));
                    }
                    Room = OutsideRoom;
                }
                else if (ListQueue.Count < SmallestRoom)
                {
                    continue;
                }
                else
                {
                    Room = ListRooms.Count;
                    ListRooms.Add(new InteriorRoom(Grid.Index, false));
                }
                foreach (int RoomCell in ListQueue)
                {
                    Grid.ArrayRoomByCell[RoomCell] = Room;
                    ListRooms[Room].ListCells.Add(RoomCell);
                }
            }

            foreach (InteriorRoom ActiveRoom in ListRooms)
            {
                if (ActiveRoom.Storey == Grid.Index)
                {
                    PlaceCenter(ActiveRoom, Grid);
                }
            }
        }

        static void Visit(InteriorStorey Grid, bool[] ArraySeen, List<int> ListQueue, int Cell)
        {
            if (ArraySeen[Cell] || Grid.ArrayWall[Cell] || !Grid.ArrayWalkable[Cell])
            {
                return;
            }
            ArraySeen[Cell] = true;
            ListQueue.Add(Cell);
        }

        // The room's cell nearest its middle, so the label sits inside an L-shaped room.
        void PlaceCenter(InteriorRoom Room, InteriorStorey Grid)
        {
            Vector2 Sum = Vector2.Zero;
            foreach (int RoomCell in Room.ListCells)
            {
                Sum += GetCellCenter(RoomCell);
            }
            Vector2 Middle = Sum / Room.ListCells.Count;
            Vector2 Nearest = GetCellCenter(Room.ListCells[0]);
            foreach (int RoomCell in Room.ListCells)
            {
                Vector2 Center = GetCellCenter(RoomCell);
                if (Vector2.DistanceSquared(Center, Middle) < Vector2.DistanceSquared(Nearest, Middle))
                {
                    Nearest = Center;
                }
            }
            Room.Center = new Vector3(Nearest, Grid.Surface);
        }

        // A doorway joins the rooms in front of and behind it, where a character stands to go through.
        void LinkDoors()
        {
            foreach (BuildingItem DoorPiece in House.Buildings)
            {
                if (DoorPiece.Kind != BuildingKind.Door)
                {
                    continue;
                }
                int Storey = GetStorey(DoorPiece.Position.Z);
                if (Storey >= ListStoreys.Count)
                {
                    continue;
                }
                foreach (Doorway ActiveDoorway in Doorway.GetDoorways(DoorPiece))
                {
                    LinkDoorway(ActiveDoorway, Storey);
                }
            }
        }

        void LinkDoorway(Doorway Passage, int Storey)
        {
            float Reach = Passage.HalfDepth + PhysicsManager.CharacterRadius + 2f;
            Vector2 Front = Passage.Middle + Passage.Normal * Reach;
            Vector2 Back = Passage.Middle - Passage.Normal * Reach;
            int FrontRoom = GetRoomNear(Storey, Front, 2);
            int BackRoom = GetRoomNear(Storey, Back, 2);
            if (FrontRoom < 0 || BackRoom < 0 || FrontRoom == BackRoom)
            {
                return;
            }

            float Surface = ListStoreys[Storey].Surface;
            FurnitureItem Blocker = GetBlocker(Surface, Front);
            if (Blocker == null)
            {
                Blocker = GetBlocker(Surface, Back);
            }
            if (Blocker == null)
            {
                Blocker = GetBlocker(Surface, Passage.Middle);
            }
            ListLinks.Add(new InteriorLink(InteriorLink.Kinds.Door, Passage.Piece, FrontRoom, new Vector3(Front, Surface), BackRoom, new Vector3(Back, Surface), Blocker));
        }

        // A flight joins the room at its foot to the room past its top step, a storey or more above.
        void LinkStairs()
        {
            foreach (BuildingItem Stair in House.Buildings)
            {
                if (Stair.Kind != BuildingKind.Stairs)
                {
                    continue;
                }

                List<Vector3> ListStep = GetSteps(Stair);
                if (ListStep.Count == 0)
                {
                    continue;
                }
                float Cos = MathF.Cos(Stair.Angle);
                float Sin = MathF.Sin(Stair.Angle);
                Vector3 Low = GetStepsAt(ListStep, ListStep[0].Z);
                Vector3 High = GetStepsAt(ListStep, ListStep[ListStep.Count - 1].Z);
                int BottomStorey = GetStorey(Low.Z);
                int TopStorey = GetStorey(High.Z);
                if (TopStorey <= BottomStorey || TopStorey >= ListStoreys.Count)
                {
                    continue;
                }

                Vector2 Climb = new Vector2(High.X - Low.X, High.Y - Low.Y);
                if (Climb.LengthSquared() < .01f)
                {
                    Climb = new Vector2(Cos, Sin);
                }
                Climb.Normalize();
                Vector2 Foot = new Vector2(Low.X, Low.Y) - Climb * Tile;
                Vector2 Landing = new Vector2(High.X, High.Y) + Climb * Tile;
                int FootRoom = GetRoomNear(BottomStorey, Foot, 3);
                int LandingRoom = GetRoomNear(TopStorey, Landing, 3);
                if (FootRoom < 0 || LandingRoom < 0 || FootRoom == LandingRoom)
                {
                    ListUnlinkedClimbs.Add(Stair);
                    continue;
                }

                float FootSurface = ListStoreys[BottomStorey].Surface;
                float LandingSurface = ListStoreys[TopStorey].Surface;
                FurnitureItem Blocker = GetBlocker(FootSurface, Foot);
                if (Blocker == null)
                {
                    Blocker = GetBlocker(LandingSurface, Landing);
                }
                ListLinks.Add(new InteriorLink(InteriorLink.Kinds.Stairs, Stair, FootRoom, new Vector3(Foot, FootSurface), LandingRoom, new Vector3(Landing, LandingSurface), Blocker));
            }
        }

        // Points on the steps of the flight, from the lowest to the highest.
        static List<Vector3> GetSteps(BuildingItem Stair)
        {
            const int Rows = 8;
            List<Vector3> ListStep = new List<Vector3>();
            Vector2 Side = new Vector2(MathF.Cos(Stair.Angle), MathF.Sin(Stair.Angle));
            Vector2 Depth = new Vector2(-Side.Y, Side.X);
            for (int A = 0; A <= Rows; A++)
            {
                for (int C = 0; C <= Rows; C++)
                {
                    float Along = (Convert.ToSingle(A) / Rows - .5f) * Stair.Width * .95f;
                    float Across = (Convert.ToSingle(C) / Rows - .5f) * Stair.Length * .95f;
                    Vector2 Point = new Vector2(Stair.Position.X, Stair.Position.Y) + Side * Along + Depth * Across;
                    float Height = GetStepHeight(Stair, Point);
                    if (!float.IsNegativeInfinity(Height))
                    {
                        ListStep.Add(new Vector3(Point, Height));
                    }
                }
            }
            ListStep.Sort(CompareHeights);
            return ListStep;
        }

        static int CompareHeights(Vector3 First, Vector3 Second)
        {
            return First.Z.CompareTo(Second.Z);
        }

        static float GetStepHeight(BuildingItem Stair, Vector2 Point)
        {
            if (!Stair.HasModelCollision())
            {
                return Stair.WalkHeightAt(Point.X, Point.Y);
            }
            float Height = float.NegativeInfinity;
            foreach (BoxVolume Step in Stair.ModelSolids())
            {
                if (Step.FootprintContains(Point.X, Point.Y))
                {
                    Height = Math.Max(Height, Step.Position.Z + Step.Height);
                }
            }
            return Height;
        }

        // The middle of the steps at this height.
        static Vector3 GetStepsAt(List<Vector3> ListStep, float Height)
        {
            const float Tolerance = 4f;
            Vector3 Sum = Vector3.Zero;
            int Count = 0;
            foreach (Vector3 Step in ListStep)
            {
                if (Math.Abs(Step.Z - Height) <= Tolerance)
                {
                    Sum += Step;
                    Count++;
                }
            }
            return Sum / Count;
        }

        void LinkLadders()
        {
            foreach (FurnitureItem Ladder in House.Furniture)
            {
                if (Ladder.Interaction != BuiltLadder.Name)
                {
                    continue;
                }
                int BottomStorey = GetStorey(Ladder.Position.Z);
                int TopStorey = GetStorey(Ladder.Position.Z + Ladder.Height);
                if (TopStorey <= BottomStorey || TopStorey >= ListStoreys.Count)
                {
                    ListUnlinkedClimbs.Add(Ladder);
                    continue;
                }
                Vector2 Center = new Vector2(Ladder.Position.X, Ladder.Position.Y);
                int BottomRoom = GetRoomNear(BottomStorey, Center, 3);
                int TopRoom = GetRoomNear(TopStorey, Center, 3);
                if (BottomRoom < 0 || TopRoom < 0 || BottomRoom == TopRoom)
                {
                    ListUnlinkedClimbs.Add(Ladder);
                    continue;
                }
                Vector3 Bottom = new Vector3(Center, ListStoreys[BottomStorey].Surface);
                Vector3 Top = new Vector3(Center, ListStoreys[TopStorey].Surface);
                ListLinks.Add(new InteriorLink(InteriorLink.Kinds.Ladder, Ladder, BottomRoom, Bottom, TopRoom, Top, null));
            }
        }

        // The solid prop on the storey that covers the point a character must stand on, or null when none does.
        FurnitureItem GetBlocker(float Surface, Vector2 Point)
        {
            Vector3 Feet = new Vector3(Point, 0f);
            float Margin = PhysicsManager.CharacterRadius * .75f;
            foreach (FurnitureItem Prop in House.Furniture)
            {
                if (Prop.Kind == BoxKind.DoorLeaf || Prop.Interaction == BuiltLadder.Name || !Prop.BlocksBody())
                {
                    continue;
                }
                if (Prop.Position.Z > Surface + 60f || Prop.Position.Z + Prop.Height < Surface + 4f)
                {
                    continue;
                }
                BoxVolume Grown = Prop.Body;
                Grown.Width += Margin * 2f;
                Grown.Length += Margin * 2f;
                if (Grown.FootprintContains(Feet.X, Feet.Y))
                {
                    return Prop;
                }
            }
            return null;
        }

        // Gives each room the role pinned inside it, or the one its most telling furniture suggests, and names it after the role,
        // numbering repeats.
        void NameRooms()
        {
            int[] ArrayKindByRoom = new int[ListRooms.Count];
            for (int R = 0; R < ArrayKindByRoom.Length; R++)
            {
                ArrayKindByRoom[R] = int.MaxValue;
            }
            foreach (FurnitureItem Furnishing in House.Furniture)
            {
                if (Furnishing.Kind == BoxKind.DoorLeaf)
                {
                    continue;
                }
                int Room = GetRoomNear(GetStorey(Furnishing.Position.Z), new Vector2(Furnishing.Position.X, Furnishing.Position.Y), 1);
                if (Room < 0 || ListRooms[Room].Outside)
                {
                    continue;
                }
                ArrayKindByRoom[Room] = Math.Min(ArrayKindByRoom[Room], GetRoomKind(GetPieceName(Furnishing)));
            }
            for (int R = 0; R < ListRooms.Count; R++)
            {
                ListRooms[R].Role = GetGuessedRole(ArrayKindByRoom[R]);
            }
            foreach (RoomRoleMark ActiveMark in House.ListRoomRoles)
            {
                int Room = GetMarkedRoom(ActiveMark);
                if (Room >= 0 && !ListRooms[Room].Outside)
                {
                    ListRooms[Room].Role = ActiveMark.Role;
                    ListRooms[Room].HasSetRole = true;
                }
            }

            Dictionary<string, int> DicCountByName = new Dictionary<string, int>();
            for (int R = 0; R < ListRooms.Count; R++)
            {
                InteriorRoom ActiveRoom = ListRooms[R];
                if (ActiveRoom.Outside)
                {
                    ActiveRoom.Name = "Outside";
                    continue;
                }
                string Name = RoomRoleMark.GetRoleName(ActiveRoom.Role);
                int Count;
                DicCountByName.TryGetValue(Name, out Count);
                Count++;
                DicCountByName[Name] = Count;
                if (Count > 1 || Name == "Room")
                {
                    Name += " " + Count;
                }
                ActiveRoom.Name = Name;
            }
        }

        // Lower kinds say more about a room: a bed makes a bedroom even beside a table.
        static int GetRoomKind(string PieceName)
        {
            if (Has(PieceName, "bed"))
            {
                return 0;
            }
            if (Has(PieceName, "counter") || (Has(PieceName, "bar") && !Has(PieceName, "barrel")) || Has(PieceName, "keg"))
            {
                return 1;
            }
            if (Has(PieceName, "stove") || Has(PieceName, "oven") || Has(PieceName, "cauldron") || Has(PieceName, "hearth"))
            {
                return 2;
            }
            if (Has(PieceName, "toilet") || Has(PieceName, "bath") || Has(PieceName, "tub"))
            {
                return 3;
            }
            if (Has(PieceName, "table"))
            {
                return 4;
            }
            if (Has(PieceName, "desk") || Has(PieceName, "book"))
            {
                return 5;
            }
            if (Has(PieceName, "crate") || Has(PieceName, "barrel") || Has(PieceName, "chest"))
            {
                return 6;
            }
            return int.MaxValue;
        }

        static bool Has(string Text, string Word)
        {
            return Text.IndexOf(Word, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        static RoomRoleMark.Roles GetGuessedRole(int Kind)
        {
            switch (Kind)
            {
                case 0:
                    return RoomRoleMark.Roles.Bedroom;

                case 1:
                    return RoomRoleMark.Roles.Bar;

                case 2:
                    return RoomRoleMark.Roles.Kitchen;

                case 3:
                    return RoomRoleMark.Roles.Washroom;

                case 4:
                    return RoomRoleMark.Roles.DiningRoom;

                case 5:
                    return RoomRoleMark.Roles.Study;

                case 6:
                    return RoomRoleMark.Roles.Storage;

                default:
                    return RoomRoleMark.Roles.Room;
            }
        }

        // The room a role mark sits in, or -1 when walls moved it out of every room.
        public int GetMarkedRoom(RoomRoleMark Mark)
        {
            return GetRoomNear(GetStorey(Mark.Point.Z), new Vector2(Mark.Point.X, Mark.Point.Y), 1);
        }

        // The lot's entrance in structure-local coordinates and the room it opens into.
        void PlaceEntrance()
        {
            StartRoom = OutsideRoom;
            if (Lot == null || Lot.Door == Vector3.Zero)
            {
                return;
            }
            HasEntrance = true;
            float X = Convert.ToSingle(Lot.OriginX + Lot.Door.X - House.OriginX);
            float Y = Convert.ToSingle(Lot.OriginY + Lot.Door.Y - House.OriginY);
            Entrance = new Vector3(X, Y, Lot.Door.Z);
            int Room = GetRoomNear(GetStorey(Lot.Door.Z), new Vector2(X, Y), 3);
            if (Room >= 0)
            {
                StartRoom = Room;
            }
        }

        // Walks the clear links from the start first, then the blocked ones, so each room learns whether a character gets there
        // and which link the shortest way arrives through.
        void SpreadAccess()
        {
            if (StartRoom < 0)
            {
                return;
            }
            List<int> ListQueue = new List<int>();
            ListRooms[StartRoom].Access = InteriorRoom.Accesses.Reachable;
            ListQueue.Add(StartRoom);
            Spread(ListQueue, 0, false);
            int Reached = ListQueue.Count;
            Spread(ListQueue, 0, true);
            for (int Q = Reached; Q < ListQueue.Count; Q++)
            {
                InteriorRoom BlockedRoom = ListRooms[ListQueue[Q]];
                InteriorLink Arrival = ListLinks[BlockedRoom.ArrivalLink];
                if (Arrival.IsBlocked())
                {
                    BlockedRoom.Blocker = Arrival.Blocker;
                }
                else
                {
                    BlockedRoom.Blocker = ListRooms[Arrival.GetOtherRoom(ListQueue[Q])].Blocker;
                }
            }
        }

        void Spread(List<int> ListQueue, int First, bool CrossesBlocked)
        {
            InteriorRoom.Accesses Arrival = InteriorRoom.Accesses.Reachable;
            if (CrossesBlocked)
            {
                Arrival = InteriorRoom.Accesses.Blocked;
            }
            for (int Q = First; Q < ListQueue.Count; Q++)
            {
                int Room = ListQueue[Q];
                for (int L = 0; L < ListLinks.Count; L++)
                {
                    InteriorLink ActiveLink = ListLinks[L];
                    if (!ActiveLink.Joins(Room) || (ActiveLink.IsBlocked() && !CrossesBlocked))
                    {
                        continue;
                    }
                    int Other = ActiveLink.GetOtherRoom(Room);
                    if (ListRooms[Other].Access != InteriorRoom.Accesses.Disconnected || Other == StartRoom)
                    {
                        continue;
                    }
                    ListRooms[Other].Access = Arrival;
                    ListRooms[Other].ArrivalLink = L;
                    ListQueue.Add(Other);
                }
            }
        }
    }
}
