using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class PlaytestCopy
    {
        internal enum Targets { Door, Counter, Chair, Crossing, Walk, Start, Floor, Server }

        internal sealed class Binding
        {
            internal Targets Kind;
            internal string Name;
            internal PlacedPiece Piece, Original;
            internal PlaytestStart Member;
            internal PlaytestStop Point;
            internal PlayerCharacter Server;
            internal int SourceFloor, Floor;
            internal bool HasFloor;
            internal readonly List<PlacedPiece> ListPieces;
            internal readonly List<int> ListFloors;

            internal Binding(Targets Kind, string Name)
            {
                this.Kind = Kind;
                this.Name = Name;
                ListPieces = new List<PlacedPiece>();
                ListFloors = new List<int>();
            }

            internal string Selection()
            {
                if (Piece != null)
                {
                    return PieceLabel(Piece);
                }
                if (Point != null)
                {
                    return Point.First.X.ToString("0") + ", " + Point.First.Y.ToString("0");
                }
                if (HasFloor)
                {
                    return "Floor " + Floor;
                }
                if (Server != null)
                {
                    return Server.Name;
                }
                return "Pick";
            }
        }

        internal readonly SavedNpcPlaytest Source;
        internal readonly List<Structure> ListBuildings;
        internal readonly List<Binding> ListBindings;
        internal readonly List<PlayerCharacter> ListStaff;
        readonly Dictionary<PlaytestStop, Binding> DicStops;
        readonly Dictionary<PlaytestMarker, Binding> DicChecks;
        internal Structure Destination;
        internal int Selected, First, FirstOption;
        internal string Message = "";

        internal PlaytestCopy(SavedNpcPlaytest Source)
        {
            this.Source = Source;
            ListBuildings = new List<Structure>();
            ListBindings = new List<Binding>();
            ListStaff = new List<PlayerCharacter>();
            DicStops = new Dictionary<PlaytestStop, Binding>();
            DicChecks = new Dictionary<PlaytestMarker, Binding>();
            foreach (BuildingZone Lot in WorldStream.Lots.Lots)
            {
                if (Lot.Structure != null && Lot.Structure.Alive && Lot.Structure.Id != Source.Goal.House)
                {
                    ListBuildings.Add(Lot.Structure);
                }
            }
        }

        internal static string BuildingName(Structure House)
        {
            if (House.Lot != null && !string.IsNullOrEmpty(House.Lot.Name))
            {
                return House.Lot.Name + " #" + House.Id;
            }
            return "Structure " + House.Id;
        }

        internal static string PieceLabel(PlacedPiece Piece)
        {
            return Piece.Interaction + " / F" + Piece.Floor + " / " + Piece.Position.X.ToString("0") + ", " + Piece.Position.Y.ToString("0");
        }

        internal static MapInfo MapAt(float X, float Z)
        {
            float Size = WorldStream.Slot.ChunkSize;
            return WorldStream.ChunkAt(Convert.ToInt32(MathF.Floor(X / Size)), Convert.ToInt32(MathF.Floor(Z / Size)), true);
        }

        internal bool ChooseBuilding(Structure House)
        {
            if (House == null || !House.Alive || House.Id == Source.Goal.House)
            {
                Message = "Pick another building or one of its props.";
                return false;
            }
            Destination = House;
            StructureFile.LoadPieces(WorldStream.Slot, House.World, House);
            ListBindings.Clear();
            DicStops.Clear();
            DicChecks.Clear();
            First = FirstOption = Selected = 0;
            Message = "";
            Targets GoalKind = Targets.Chair;
            if (Source.Goal.Role == SceneRoute.AleGoal)
            {
                GoalKind = Targets.Counter;
            }
            AddStop(Source.Goal, GoalKind);
            foreach (PlaytestStep Step in Source.ListSteps)
            {
                if (Step.Kind == PlaytestStep.Kinds.Walk)
                {
                    AddStop(Step.Target, Targets.Walk);
                }
                if (Step.Kind == PlaytestStep.Kinds.Order)
                {
                    AddStop(Step.Target, Targets.Counter);
                }
                if (Step.Kind == PlaytestStep.Kinds.Sit && Step.Seat == PlaytestStep.Seats.Chair)
                {
                    AddStop(Step.Target, Targets.Chair);
                }
                if (Step.Kind == PlaytestStep.Kinds.Sit && Step.Seat == PlaytestStep.Seats.Floor)
                {
                    FloorBinding(Step.Floor);
                }
            }
            if (Source.UsesRecordedSeatRoute())
            {
                foreach (PlaytestStop Stop in Source.Stops)
                {
                    Targets Kind = Targets.Crossing;
                    if (Stop.Role == "Open" || Stop.Role == "Pass")
                    {
                        Kind = Targets.Door;
                    }
                    AddStop(Stop, Kind);
                }
            }
            foreach (PlaytestMarker Check in Source.ListChecks)
            {
                Binding Row;
                if (Check.Kind == PlaytestMarker.Kinds.Door)
                {
                    Row = null;
                    foreach (KeyValuePair<PlaytestStop, Binding> Entry in DicStops)
                    {
                        if (Entry.Value.Kind == Targets.Door && Entry.Key.FurnitureId.ToString() == Check.Subject)
                        {
                            Row = Entry.Value;
                            break;
                        }
                    }
                    if (Row == null)
                    {
                        Row = PieceBinding(Targets.Door, Check.Label, null);
                    }
                }
                else if (Check.Kind == PlaytestMarker.Kinds.Ale)
                {
                    Row = new Binding(Targets.Server, "Innkeeper");
                    ListBindings.Add(Row);
                }
                else
                {
                    Row = FloorBinding(Check.Floor);
                }
                DicChecks.Add(Check, Row);
            }
            UpdateStaff();
            AddStart(Source);
            foreach (PlaytestStart Partner in Source.ListPartners)
            {
                AddStart(Partner);
            }
            DefaultStarts();
            return true;
        }

        void AddStop(PlaytestStop Stop, Targets Kind)
        {
            if (Stop == null || DicStops.ContainsKey(Stop))
            {
                return;
            }
            foreach (KeyValuePair<PlaytestStop, Binding> Entry in DicStops)
            {
                if (Entry.Value.Kind == Kind && Stop.FurnitureId != Guid.Empty && Stop.FurnitureId == Entry.Key.FurnitureId)
                {
                    Binding Existing = Entry.Value;
                    DicStops.Add(Stop, Existing);
                    return;
                }
            }
            Binding Row;
            if (Kind == Targets.Walk)
            {
                Row = new Binding(Kind, "Walk destination");
                ListBindings.Add(Row);
            }
            else
            {
                MapInfo Chunk = WorldStream.ChunkAt(Stop.ChunkX, Stop.ChunkZ, true);
                PlacedPiece Original = null;
                if (Chunk != null)
                {
                    Original = Stop.Resolve(Chunk);
                }
                Row = PieceBinding(Kind, Stop.Label, Original);
            }
            DicStops.Add(Stop, Row);
        }

        Binding PieceBinding(Targets Kind, string Label, PlacedPiece Original)
        {
            Binding Row = new Binding(Kind, Kind + " / " + Label);
            Row.Original = Original;
            if (Kind == Targets.Crossing)
            {
                foreach (BuildingItem Surface in Destination.Buildings)
                {
                    if (Surface.Interaction == Label || Original is BuildingItem Old && Old.Kind == BuildingKind.Stairs && Surface.Kind == Old.Kind)
                    {
                        Row.ListPieces.Add(Surface);
                    }
                }
            }
            else
            {
                foreach (FurnitureItem Fixture in Destination.Furniture)
                {
                    if ((Kind == Targets.Door && Fixture.Kind == BoxKind.DoorLeaf) || (Kind == Targets.Counter && TavernLife.ServesDrinks(Fixture.Interaction))
                        || (Kind == Targets.Chair && FurnitureUse.IsSeat(Fixture)))
                    {
                        Row.ListPieces.Add(Fixture);
                    }
                }
            }
            if (Row.ListPieces.Count == 1)
            {
                Row.Piece = Row.ListPieces[0];
            }
            else if (Kind != Targets.Door)
            {
                foreach (PlacedPiece Piece in Row.ListPieces)
                {
                    if (Piece.Interaction == Label && (Original == null || Piece.Floor == Original.Floor))
                    {
                        if (Row.Piece != null)
                        {
                            Row.Piece = null;
                            break;
                        }
                        Row.Piece = Piece;
                    }
                }
            }
            ListBindings.Add(Row);
            return Row;
        }

        Binding FloorBinding(int SourceFloor)
        {
            foreach (Binding Existing in ListBindings)
            {
                if (Existing.Kind == Targets.Floor && Existing.SourceFloor == SourceFloor)
                {
                    return Existing;
                }
            }
            Binding Row = new Binding(Targets.Floor, "Seating / source floor " + SourceFloor);
            Row.SourceFloor = SourceFloor;
            foreach (FurnitureItem Seat in Destination.Furniture)
            {
                if (FurnitureUse.IsSeat(Seat) && !Row.ListFloors.Contains(Seat.Floor))
                {
                    Row.ListFloors.Add(Seat.Floor);
                }
            }
            Row.ListFloors.Sort();
            Row.Floor = SourceFloor;
            Row.HasFloor = Row.ListFloors.Contains(SourceFloor);
            ListBindings.Add(Row);
            return Row;
        }

        internal int ChairCount(int Floor)
        {
            int Count = 0;
            foreach (FurnitureItem Item in Destination.Furniture)
            {
                if (Item.Floor == Floor && FurnitureUse.IsSeat(Item) && BuildCatalog.Find(Item.Interaction).Seats == 1)
                {
                    Count++;
                }
            }
            return Count;
        }

        void UpdateStaff()
        {
            ListStaff.Clear();
            foreach (Binding Row in ListBindings)
            {
                if (Row.Kind == Targets.Counter && Row.Piece is FurnitureItem Counter)
                {
                    PlayerCharacter Keeper = TavernLife.InnkeeperAt(Counter);
                    if (Keeper != null && !ListStaff.Contains(Keeper))
                    {
                        ListStaff.Add(Keeper);
                    }
                }
            }
            foreach (Binding Row in ListBindings)
            {
                if (Row.Kind == Targets.Server && !ListStaff.Contains(Row.Server))
                {
                    Row.Server = null;
                    if (ListStaff.Count == 1)
                    {
                        Row.Server = ListStaff[0];
                    }
                }
            }
        }

        void AddStart(PlaytestStart Member)
        {
            ListBindings.Add(new Binding(Targets.Start, Member.PersonName + " start") { Member = Member });
        }

        void DefaultStarts()
        {
            Vector2 Entrance = new Vector2(Convert.ToSingle(Destination.OriginX), Convert.ToSingle(Destination.OriginY));
            if (Destination.Lot != null)
            {
                Entrance += new Vector2(Destination.Lot.Door.X, Destination.Lot.Door.Y);
            }
            if (!TavernLife.FindRoadArrivals(Entrance, out Vector2 FirstSpot, out Vector2 SecondSpot))
            {
                return;
            }
            int Count = 0;
            foreach (Binding Row in ListBindings)
            {
                if (Row.Kind != Targets.Start)
                {
                    continue;
                }
                if (++Count > 2)
                {
                    break;
                }
                Vector2 Spot = FirstSpot;
                if (Count == 2)
                {
                    Spot = SecondSpot;
                }
                MapInfo Map = MapAt(Spot.X, Spot.Y);
                if (Map != null && Map.Heights != null)
                {
                    Vector3 World = new Vector3(Spot.X, 0f, Spot.Y);
                    Vector3 Local = World - ChunkOrigin.Shift(Map);
                    if (Map.Heights.Sample(Local.X, Local.Z, out World.Y, out _, out _))
                    {
                        ChunkSurfaceHit Hit = new ChunkSurfaceHit(Map, World, Vector3.Up, 0f);
                        if (PlaytestEditor.StandingRoom(Hit).Length == 0)
                        {
                            Row.Point = Point(Hit);
                        }
                    }
                }
            }
        }

        static PlaytestStop Point(ChunkSurfaceHit Hit)
        {
            Vector3 World = CursorGround.From(Hit.WorldPosition);
            return new PlaytestStop { Role = "Walk", Label = "Point", House = -1, ChunkX = Hit.Chunk.ChunkX, ChunkZ = Hit.Chunk.ChunkZ,
                Position = CursorGround.From(Hit.LocalPosition), First = World, Last = World };
        }

        internal void Pick(ChunkSurfaceHit Hit)
        {
            PlacedPiece Piece = Hit.Furniture;
            if (Piece == null)
            {
                Piece = Hit.Building;
            }
            if (Destination == null)
            {
                if (Piece != null)
                {
                    ChooseBuilding(Piece.Structure);
                }
                return;
            }
            Binding Row = ListBindings[Selected];
            if (Row.Kind == Targets.Start || Row.Kind == Targets.Walk)
            {
                Message = PlaytestEditor.StandingRoom(Hit);
                if (Message.Length == 0)
                {
                    Row.Point = Point(Hit);
                    Row.Floor = ActionPanelLifeCursor.FloorUnder(Hit.Chunk, Row.Point.Position);
                }
            }
            else if (Piece != null && Row.ListPieces.Contains(Piece))
            {
                ChooseOption(Row.ListPieces.IndexOf(Piece));
            }
            else
            {
                Message = "Pick a listed option or a matching piece in the destination building.";
            }
        }

        internal void ChooseOption(int Index)
        {
            Binding Row = ListBindings[Selected];
            if (Row.Kind == Targets.Floor)
            {
                Row.Floor = Row.ListFloors[Index];
                Row.HasFloor = true;
            }
            else if (Row.Kind == Targets.Server)
            {
                Row.Server = ListStaff[Index];
            }
            else
            {
                Row.Piece = Row.ListPieces[Index];
                UpdateStaff();
            }
            Message = "";
        }

        internal int OptionCount(Binding Row)
        {
            if (Row.Kind == Targets.Floor)
            {
                return Row.ListFloors.Count;
            }
            if (Row.Kind == Targets.Server)
            {
                return ListStaff.Count;
            }
            return Row.ListPieces.Count;
        }

        internal string OptionLabel(Binding Row, int Index)
        {
            if (Row.Kind == Targets.Floor)
            {
                int Floor = Row.ListFloors[Index];
                return "Floor " + Floor + " / " + ChairCount(Floor) + " chairs";
            }
            if (Row.Kind == Targets.Server)
            {
                return ListStaff[Index].Name;
            }
            return PieceLabel(Row.ListPieces[Index]);
        }

        PlaytestStop BoundStop(PlaytestStop Old)
        {
            Binding Row = DicStops[Old];
            if (Row.Kind == Targets.Walk)
            {
                return Row.Point;
            }
            PlacedPiece Piece = Row.Piece;
            Vector3 World = Piece.Position + new Vector3(Convert.ToSingle(Destination.OriginX), Convert.ToSingle(Destination.OriginY), 0f);
            MapInfo Map = MapAt(World.X, World.Y);
            PlaytestStop Stop = PlaytestStop.From(Old.Role, Piece, Map, World);
            if (Piece is FurnitureItem Furniture)
            {
                Stop.BindFurniture(Furniture, Map);
            }
            if (Row.Kind == Targets.Crossing && Row.Original != null)
            {
                Stop.First = CrossingPoint(Old.First, Row, World);
                Stop.Last = CrossingPoint(Old.Last, Row, World);
            }
            return Stop;
        }

        static Vector3 CrossingPoint(Vector3 Point, Binding Row, Vector3 World)
        {
            PlacedPiece Original = Row.Original;
            Structure Owner = Original.Structure;
            Vector3 Origin = Original.Position + new Vector3(Convert.ToSingle(Owner.OriginX), Convert.ToSingle(Owner.OriginY), 0f);
            Vector3 Offset = Point - Origin;
            float Turn = Row.Piece.Angle - Original.Angle;
            return World + Vector3.Transform(Offset, Matrix.CreateRotationZ(Turn));
        }

        internal SavedNpcPlaytest Save()
        {
            UpdateStaff();
            foreach (Binding Row in ListBindings)
            {
                if (Row.Kind == Targets.Crossing && (Row.Original == null || Row.Original.Structure == null))
                {
                    Message = "The recorded crossing " + Row.Name + " is missing from the source route.";
                    return null;
                }
                if (Row.Piece == null && Row.Point == null && Row.Server == null && !Row.HasFloor)
                {
                    Message = "Choose " + Row.Name + " before saving.";
                    return null;
                }
                if (Row.Piece != null && (Row.Piece.Structure != Destination || !Destination.Alive ||
                    (Row.Piece is FurnitureItem Fixture && !Destination.Furniture.Contains(Fixture)) || (Row.Piece is BuildingItem Surface && !Destination.Buildings.Contains(Surface))))
                {
                    Message = "The selected piece is no longer in the destination building.";
                    return null;
                }
                if (Row.Kind == Targets.Counter && TavernLife.InnkeeperAt((FurnitureItem)Row.Piece) == null)
                {
                    Message = "The selected counter needs an innkeeper on duty.";
                    return null;
                }
            }
            foreach (PlaytestMarker Check in Source.ListChecks)
            {
                if (Check.Kind == PlaytestMarker.Kinds.Seat && ChairCount(DicChecks[Check].Floor) <= Source.ListPartners.Count)
                {
                    Message = "There are too few different chairs for this group on the selected floor.";
                    return null;
                }
            }
            SavedNpcPlaytest Copy = new SavedNpcPlaytest();
            string Stem = Source.Name + " / " + BuildingName(Destination);
            Copy.Name = Stem;
            int Next = 2;
            while (WorldStream.Slot.Playtests.Exists(Test => string.Equals(Test.Name, Copy.Name, StringComparison.OrdinalIgnoreCase)))
            {
                Copy.Name = Stem + " (" + Next++ + ")";
            }
            Copy.Goal = BoundStop(Source.Goal);
            Copy.CopyPeriod(Source);
            Copy.ListSteps = new List<PlaytestStep>();
            foreach (PlaytestStep Step in Source.ListSteps)
            {
                PlaytestStep NewStep = Step.Copy();
                if (Step.Target != null)
                {
                    NewStep.Target = BoundStop(Step.Target);
                    Binding Row = DicStops[Step.Target];
                    NewStep.Floor = Row.Floor;
                    if (Row.Piece != null)
                    {
                        NewStep.Floor = Row.Piece.Floor;
                    }
                }
                if (Step.Kind == PlaytestStep.Kinds.Sit && Step.Seat == PlaytestStep.Seats.Floor)
                {
                    NewStep.Floor = FloorBinding(Step.Floor).Floor;
                }
                Copy.ListSteps.Add(NewStep);
            }
            if (Source.UsesRecordedSeatRoute())
            {
                foreach (PlaytestStop Stop in Source.Stops)
                {
                    Copy.Stops.Add(BoundStop(Stop));
                }
            }
            foreach (Binding Row in ListBindings)
            {
                if (Row.Kind == Targets.Start)
                {
                    PlaytestStart Member = Copy;
                    if (Row.Member != Source)
                    {
                        Member = new PlaytestStart();
                        Copy.ListPartners.Add(Member);
                    }
                    Member.PersonKey = Row.Member.PersonKey;
                    Member.PersonName = Row.Member.PersonName;
                    Member.StartX = Row.Point.ChunkX;
                    Member.StartZ = Row.Point.ChunkZ;
                    Member.Feet = Row.Point.Position;
                }
            }
            foreach (PlaytestMarker Check in Source.ListChecks)
            {
                Binding Row = DicChecks[Check];
                PlaytestMarker NewCheck = new PlaytestMarker { Kind = Check.Kind, Floor = Row.Floor };
                if (Row.Kind == Targets.Door)
                {
                    FurnitureItem Door = (FurnitureItem)Row.Piece;
                    Vector3 World = Door.Position + new Vector3(Convert.ToSingle(Destination.OriginX), Convert.ToSingle(Destination.OriginY), 0f);
                    PlaytestStop Reference = new PlaytestStop();
                    Reference.BindFurniture(Door, MapAt(World.X, World.Y));
                    NewCheck.Subject = Reference.FurnitureId.ToString();
                    NewCheck.Label = Door.Interaction;
                }
                if (Row.Kind == Targets.Server)
                {
                    NewCheck.Subject = PlaytestStart.Key(Row.Server);
                    NewCheck.Label = Row.Server.Name;
                }
                Copy.ListChecks.Add(NewCheck);
            }
            WorldStream.Slot.Playtests.Add(Copy);
            Message = WorldStream.SaveWorld();
            if (!string.IsNullOrEmpty(Message))
            {
                WorldStream.Slot.Playtests.Remove(Copy);
                return null;
            }
            return Copy;
        }
    }
}
