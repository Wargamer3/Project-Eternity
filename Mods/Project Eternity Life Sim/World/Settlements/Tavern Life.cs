using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class TavernLife
    {
        internal const string LotName = "Roadside Tavern";
        internal const string BarCounter = "Tavern Bar Counter";
        const string Innkeeper = "Eleanor";
        const string FirstPatron = "Galenka";
        const string SecondPatron = "Selena";
        // The shift a seeded innkeeper gets when she has no job yet: from early morning until after midnight.
        const float InnkeeperShiftStart = 6f;
        const float InnkeeperShiftEnd = 2f;
        static readonly Dictionary<string, BuildingZone> DicTavernByResident;
        static readonly HashSet<string> ServedPatrons;

        static TavernLife()
        {
            DicTavernByResident = new Dictionary<string, BuildingZone>();
            ServedPatrons = new HashSet<string>();
        }

        internal static bool Seed(WorldSlot Slot, TownBook Book, LotWorld Lots)
        {
            DicTavernByResident.Clear();
            ServedPatrons.Clear();
            if (Slot == null || Lots == null)
            {
                return false;
            }

            bool Added = false;
            foreach (BuildingZone Tavern in Lots.Lots)
            {
                if (Tavern.Name != LotName || !Tavern.Public || Tavern.Structure == null)
                {
                    continue;
                }

                Vector2 Center = new Vector2(Convert.ToSingle(Tavern.OriginX), Convert.ToSingle(Tavern.OriginY));
                int Town = FindTown(Book, Center);
                if (Town >= 0 && RegisterResidents(Book, Tavern, Town))
                {
                    Added |= AssignInnkeeperJob(Book, Tavern, Town);
                    continue;
                }

                Vector2 Entrance = Center + new Vector2(Tavern.Door.X, Tavern.Door.Y);
                Vector2 FirstArrival;
                Vector2 SecondArrival;
                if (!FindRoadArrivals(Entrance, out FirstArrival, out SecondArrival))
                {
                    continue;
                }

                Structure Building = Tavern.Structure;
                StructureFile.LoadPieces(Slot, Building.World, Building);
                FurnitureItem Counter = FindCounter(Building);
                FurnitureItem Shelf = FindFurniture(Building, "Tavern Bar Shelf");
                if (Counter == null)
                {
                    continue;
                }

                Vector3 Behind = BehindCounter(Counter, Shelf);
                if (Behind == Vector3.Zero)
                {
                    continue;
                }

                if (Town < 0)
                {
                    int X = Convert.ToInt32(Math.Floor(Center.X / Slot.ChunkSize));
                    int Z = Convert.ToInt32(Math.Floor(Center.Y / Slot.ChunkSize));
                    Town = Book.AddTown(LotName, Center.X, Center.Y, Tavern.Level, X, Z);
                    Added = true;
                }

                Vector3 BehindBar = Counter.Position + Behind * (Counter.Length * 0.5f + PhysicsManager.CharacterRadius + 4f);
                if (BuildCatalog.Find(Counter.Interaction).DrinkServiceSide == DrinkServiceSides.Shelf)
                {
                    BehindBar = (Counter.Position + Shelf.Position) * 0.5f;
                }
                Added |= AddResident(Book, Tavern, Town, Innkeeper, Center + new Vector2(BehindBar.X, BehindBar.Y));
                Added |= AddResident(Book, Tavern, Town, FirstPatron, FirstArrival);
                Added |= AddResident(Book, Tavern, Town, SecondPatron, SecondArrival);
                Added |= AssignInnkeeperJob(Book, Tavern, Town);
            }

            return Added;
        }

        // Gives the tavern's innkeeper her job at this tavern when she has none, so the bar is served during her shift.
        static bool AssignInnkeeperJob(TownBook Book, BuildingZone Tavern, int Town)
        {
            foreach (TownPerson Resident in Book.People)
            {
                if (Resident.Town == Town && Resident.Name == Innkeeper && Resident.Job == TownPerson.Jobs.None)
                {
                    Resident.Job = TownPerson.Jobs.Innkeeper;
                    Resident.WorkLotId = Tavern.Id;
                    Resident.ShiftStart = InnkeeperShiftStart;
                    Resident.ShiftEnd = InnkeeperShiftEnd;
                    return true;
                }
            }
            return false;
        }

        // Where the innkeeper stands behind the bar, in world coordinates with an absolute height.
        internal static bool GetStaffSpot(BuildingZone Tavern, out Vector3 WorldSpot)
        {
            WorldSpot = Vector3.Zero;
            if (Tavern.Structure == null || !Tavern.Structure.PiecesLoaded)
            {
                return false;
            }
            FurnitureItem Counter = FindCounter(Tavern.Structure);
            if (Counter == null)
            {
                return false;
            }
            FurnitureItem Shelf = FindFurniture(Tavern.Structure, "Tavern Bar Shelf");
            Vector3 Behind = BehindCounter(Counter, Shelf);
            if (Behind == Vector3.Zero)
            {
                return false;
            }
            Vector3 BehindBar = Counter.Position + Behind * (Counter.Length * 0.5f + PhysicsManager.CharacterRadius + 4f);
            if (BuildCatalog.Find(Counter.Interaction).DrinkServiceSide == DrinkServiceSides.Shelf && Shelf != null)
            {
                BehindBar = (Counter.Position + Shelf.Position) * 0.5f;
            }
            WorldSpot = new Vector3(Convert.ToSingle(Tavern.Structure.OriginX + BehindBar.X), Convert.ToSingle(Tavern.Structure.OriginY + BehindBar.Y), Counter.Position.Z);
            return true;
        }

        static int FindTown(TownBook Book, Vector2 Center)
        {
            for (int T = 0; T < Book.Towns.Count; T++)
            {
                TownRecord Town = Book.Towns[T];
                if (Town.Name == LotName && Town.X == Center.X && Town.Z == Center.Y)
                {
                    return T;
                }
            }

            return -1;
        }

        static bool RegisterResidents(TownBook Book, BuildingZone Tavern, int Town)
        {
            bool HasInnkeeper = RegisterResident(Book, Tavern, Town, Innkeeper);
            bool HasFirstPatron = RegisterResident(Book, Tavern, Town, FirstPatron);
            bool HasSecondPatron = RegisterResident(Book, Tavern, Town, SecondPatron);
            return HasInnkeeper && HasFirstPatron && HasSecondPatron;
        }

        static bool RegisterResident(TownBook Book, BuildingZone Tavern, int Town, string Name)
        {
            foreach (TownPerson Resident in Book.People)
            {
                if (Resident.Town == Town && Resident.Name == Name)
                {
                    DicTavernByResident[Resident.Id] = Tavern;
                    return true;
                }
            }

            return false;
        }

        static bool AddResident(TownBook Book, BuildingZone Tavern, int Town, string Name, Vector2 Position)
        {
            if (RegisterResident(Book, Tavern, Town, Name) || !File.Exists(TemplatePath(Name)))
            {
                return false;
            }

            TownPerson Resident = Book.Admit(Name, Town, Position.X, Position.Y, false);
            DicTavernByResident.Add(Resident.Id, Tavern);
            return true;
        }

        internal static bool FindRoadArrivals(Vector2 Entrance, out Vector2 FirstArrival, out Vector2 SecondArrival)
        {
            FirstArrival = Vector2.Zero;
            SecondArrival = Vector2.Zero;
            float BestDistance = float.PositiveInfinity;
            foreach (Vector2[] ActiveRoad in RoadRibbon.Routes)
            {
                for (int P = 1; P < ActiveRoad.Length; P++)
                {
                    Vector2 Start = ActiveRoad[P - 1];
                    Vector2 Run = ActiveRoad[P] - Start;
                    float Span = Run.LengthSquared();
                    if (Span <= 1f)
                    {
                        continue;
                    }

                    Vector2 Point = Start + Run * MathHelper.Clamp(Vector2.Dot(Entrance - Start, Run) / Span, 0f, 1f);
                    float Distance = Vector2.DistanceSquared(Entrance, Point);
                    if (Distance < BestDistance)
                    {
                        BestDistance = Distance;
                        float Length = MathF.Sqrt(Span);
                        float HalfSpread = Math.Min(18f, Length * 0.5f);
                        Vector2 Along = Run / Length;
                        float Center = MathHelper.Clamp(Vector2.Dot(Point - Start, Along), HalfSpread, Length - HalfSpread);
                        FirstArrival = Start + Along * (Center - HalfSpread);
                        SecondArrival = Start + Along * (Center + HalfSpread);
                    }
                }
            }

            return float.IsFinite(BestDistance);
        }

        static string TemplatePath(string Name)
        {
            return Path.Combine("Content", "Life Sim", "Characters", Name + ".pec");
        }

        internal static TownPerson ResidentAt(TownBook Book, string Template, Vector2 Point)
        {
            if (Template != Innkeeper && Template != FirstPatron && Template != SecondPatron)
            {
                return null;
            }
            TownPerson Nearest = null;
            float Best = float.PositiveInfinity;
            foreach (TownPerson Resident in Book.People)
            {
                if (!DicTavernByResident.TryGetValue(Resident.Id, out BuildingZone Inn) || Resident.Name != Template || WorldStream.Lots.Find(Inn.Id) != Inn)
                {
                    continue;
                }
                Vector2 Center = new Vector2(Convert.ToSingle(Inn.OriginX), Convert.ToSingle(Inn.OriginY));
                float Distance = Vector2.DistanceSquared(Point, Center);
                float Radius = Book.Towns[Resident.Town].Radius;
                if (Distance < Best && (Inn.ContainsWorld(Point.X, Point.Y) || Distance <= Radius * Radius))
                {
                    Best = Distance;
                    Nearest = Resident;
                }
            }
            return Nearest;
        }

        internal static bool HasTemplate(TownPerson Resident)
        {
            return DicTavernByResident.ContainsKey(Resident.Id) && File.Exists(TemplatePath(Resident.Name));
        }

        // The tavern this character drinks at as a resident patron. Null for anyone else: the innkeeper works there instead.
        public static BuildingZone GetPatronTavern(PlayerCharacter Patron)
        {
            BuildingZone Tavern;
            if (string.IsNullOrEmpty(Patron.TownPersonId) || !DicTavernByResident.TryGetValue(Patron.TownPersonId, out Tavern))
            {
                return null;
            }

            TownPerson Resident = WorkSchedule.GetPerson(Patron);
            if (Resident != null && Resident.Job == TownPerson.Jobs.Innkeeper)
            {
                return null;
            }

            return Tavern;
        }

        // Whether this patron already received the ale it ordered.
        public static bool HasBeenServed(PlayerCharacter Patron)
        {
            return ServedPatrons.Contains(Patron.TownPersonId);
        }

        public static List<AutomatedAction> FindTavernSeatAI(PlayerCharacter Patron, Structure Building, int RequiredFloor, out SeatMotion.Target Place)
        {
            // Prefer the public room, then look on the other floors of the same tavern.
            for (int P = 0; P < 2; P++)
            {
                foreach (FurnitureItem Seat in Building.Furniture)
                {
                    if ((Seat.Floor == 0) != (P == 0) || (RequiredFloor >= 0 && Seat.Floor != RequiredFloor) || !FurnitureUse.IsSeat(Seat))
                    {
                        continue;
                    }
                    List<AutomatedAction> ListSteps = SitInteraction.BuildSeatPlan(Patron, Seat, Patron.SharedMapContex.CurrentMapInfo, false, out Place);
                    if (ListSteps != null)
                    {
                        return ListSteps;
                    }
                }
            }
            Place = null;
            return null;
        }

        internal static void RecordAle(PlayerCharacter Patron)
        {
            if (!string.IsNullOrEmpty(Patron.TownPersonId) && DicTavernByResident.ContainsKey(Patron.TownPersonId))
            {
                ServedPatrons.Add(Patron.TownPersonId);
            }
        }

        // The counter an innkeeper on shift serves, or null when the character is no innkeeper on duty.
        public static FurnitureItem CounterForInnkeeper(PlayerCharacter Staff)
        {
            TownPerson Person = WorkSchedule.GetPerson(Staff);
            if (Person == null || Person.Job != TownPerson.Jobs.Innkeeper || !Person.IsOnShift(WorkSchedule.GetHour(Staff)) || WorldStream.Lots == null)
            {
                return null;
            }
            BuildingZone Workplace = WorldStream.Lots.Find(Person.WorkLotId);
            if (Workplace == null || Workplace.Structure == null || !Workplace.Structure.PiecesLoaded)
            {
                return null;
            }

            return FindCounter(Workplace.Structure);
        }

        public static PlayerCharacter InnkeeperAt(FurnitureItem Counter)
        {
            if (Counter == null || Counter.Structure == null || !ServesDrinks(Counter.Interaction) || Counter.Structure.Lot == null)
            {
                return null;
            }

            return FindInnkeeper(Counter.Structure.Lot);
        }

        // Why the counter is served or not, for the editor: who serves it, whose shift it waits for, or what is missing.
        internal static string DescribeService(FurnitureItem Counter, double Hour, out bool Served)
        {
            Served = false;
            if (!ServesDrinks(Counter.Interaction))
            {
                return "Not a serving counter.";
            }
            BuildingZone Lot = Counter.Structure.Lot;
            if (Lot == null)
            {
                return "No innkeeper: the building has no lot to work at.";
            }
            PlayerCharacter Server = FindInnkeeper(Lot);
            if (Server != null)
            {
                Served = true;
                return "Served by " + Server.Name + ".";
            }
            string OffDuty = string.Empty;
            string OnDutyAway = string.Empty;
            if (TownLife.Book != null)
            {
                foreach (TownPerson Staff in TownLife.Book.People)
                {
                    if (Staff.Job != TownPerson.Jobs.Innkeeper || Staff.WorkLotId != Lot.Id)
                    {
                        continue;
                    }
                    if (Staff.IsOnShift(Hour))
                    {
                        OnDutyAway = Staff.Name;
                    }
                    else if (OffDuty.Length == 0)
                    {
                        OffDuty = Staff.Name + " works " + Staff.GetShiftLabel();
                    }
                }
            }
            if (OnDutyAway.Length > 0)
            {
                return "No innkeeper here: " + OnDutyAway + " is on shift but not in a loaded chunk.";
            }
            if (OffDuty.Length > 0)
            {
                return "No innkeeper on shift at " + TownPerson.GetHourLabel(Convert.ToSingle(Hour)) + ": " + OffDuty + ".";
            }
            return "No innkeeper works at " + Lot.Name + ".";
        }

        public static List<AutomatedAction> BuildAleOrder(PlayerCharacter Customer, FurnitureItem Counter)
        {
            PlayerCharacter Keeper = InnkeeperAt(Counter);
            MapInfo Home = Customer.SharedMapContex.CurrentMapInfo;
            if (Keeper == null || Keeper == Customer || Home == null)
            {
                return null;
            }

            FurnitureItem Shelf = FindFurniture(Counter.Structure, "Tavern Bar Shelf");
            if (!Counter.Structure.Furniture.Contains(Counter))
            {
                return null;
            }

            if (BuildCatalog.Find(Counter.Interaction).CounterSection)
            {
                FurnitureItem Left = CounterEnd(Counter, -1);
                List<AutomatedAction> ListLeftSteps = AleAtEnd(Customer, Keeper, Counter, Left, Shelf, Home, -1);
                if (ListLeftSteps != null)
                {
                    return ListLeftSteps;
                }
                FurnitureItem Right = CounterEnd(Counter, 1);
                return AleAtEnd(Customer, Keeper, Counter, Right, Shelf, Home, 1);
            }
            return AleAtEnd(Customer, Keeper, Counter, Counter, Shelf, Home, -1);
        }

        static FurnitureItem CounterEnd(FurnitureItem Counter, int Side)
        {
            FurnitureItem Next = BuildPlan.CounterNeighbor(Counter, Counter.Structure.Furniture, Side);
            while (Next != null)
            {
                Counter = Next;
                Next = BuildPlan.CounterNeighbor(Counter, Counter.Structure.Furniture, Side);
            }
            return Counter;
        }

        static List<AutomatedAction> AleAtEnd(PlayerCharacter Customer, PlayerCharacter Keeper, FurnitureItem Counter, FurnitureItem EndSection, FurnitureItem Shelf, MapInfo Home, int Side)
        {
            // The two standing positions flank the service end without putting the counter between their hands.
            Vector3 Along = new Vector3(MathF.Cos(EndSection.Angle), MathF.Sin(EndSection.Angle), 0f);
            Vector3 Behind = BehindCounter(Counter, Shelf);
            if (Behind == Vector3.Zero)
            {
                return null;
            }

            Vector3 End = EndSection.Position + Along * (EndSection.Width * 0.5f + PhysicsManager.CharacterRadius + 6f) * Side;
            float ServiceOffset = 8.75f;
            if (BuildCatalog.Find(Counter.Interaction).DrinkServiceSide == DrinkServiceSides.Back)
            {
                // Leave enough space for both characters to stop at their service waypoints.
                ServiceOffset = PhysicsManager.CharacterRadius + 1.25f;
            }

            Vector3 GuestSpot = ChunkOrigin.PieceToChunk(Home, Counter, End - Behind * ServiceOffset);
            Vector3 StaffSpot = ChunkOrigin.PieceToChunk(Home, Counter, End + Behind * ServiceOffset);
            Vector3 Origin = ChunkOrigin.Shift(Home);
            MapInfo GuestChunk = ChunkCross.At(GuestSpot.X + Origin.X, GuestSpot.Y + Origin.Z);
            MapInfo StaffChunk = ChunkCross.At(StaffSpot.X + Origin.X, StaffSpot.Y + Origin.Z);
            if (GuestChunk == null || StaffChunk == null)
            {
                return null;
            }

            GuestSpot = ChunkOrigin.Rebase(GuestSpot, Home, GuestChunk);
            StaffSpot = ChunkOrigin.Rebase(StaffSpot, Home, StaffChunk);
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            if (BuildCatalog.Find(Counter.Interaction).CounterSection && !CharacterJourney.AppendTravelSteps(Keeper, StaffChunk, StaffSpot, ListSteps))
            {
                return null;
            }

            ListSteps.Clear();
            if (!CharacterJourney.AppendTravelSteps(Customer, GuestChunk, GuestSpot, ListSteps))
            {
                return null;
            }

            ListSteps.Add(new OrderAleAction(Customer, Keeper, StaffChunk, StaffSpot).AtFurniture(EndSection, GuestChunk, GuestSpot));
            return ListSteps;
        }

        static Vector3 BehindCounter(FurnitureItem Counter, FurnitureItem Shelf)
        {
            if (BuildCatalog.Find(Counter.Interaction).DrinkServiceSide == DrinkServiceSides.Back)
            {
                return new Vector3(MathF.Sin(Counter.Angle), -MathF.Cos(Counter.Angle), 0f);
            }

            if (Shelf != null)
            {
                Vector3 Behind = Shelf.Position - Counter.Position;
                Behind.Z = 0f;
                if (Behind.LengthSquared() >= 1f)
                {
                    return Vector3.Normalize(Behind);
                }
            }

            return Vector3.Zero;
        }

        public static bool ServesDrinks(string Name)
        {
            CatalogItem Card = BuildCatalog.Find(Name);
            return Card != null && Card.DrinkServiceSide != DrinkServiceSides.None;
        }

        public static FurnitureItem FindCounter(Structure Building)
        {
            foreach (FurnitureItem Counter in Building.Furniture)
            {
                if (ServesDrinks(Counter.Interaction))
                {
                    return Counter;
                }
            }
            return null;
        }

        static PlayerCharacter FindInnkeeper(BuildingZone Tavern)
        {
            foreach (MapInfo TavernChunk in ChunkCross.Maps)
            {
                if (TavernChunk.People == null)
                {
                    continue;
                }

                foreach (PlayerCharacter Resident in TavernChunk.People)
                {
                    if (WorkSchedule.IsOnDuty(Resident, TownPerson.Jobs.Innkeeper, Tavern))
                    {
                        return Resident;
                    }
                }
            }

            return null;
        }

        public static bool OutsideEntrance(PlayerCharacter Patron, BuildingZone Tavern, FurnitureItem Door)
        {
            Vector3 Feet = ChunkOrigin.ChunkToPiece(Patron, Door, Patron.Position);
            Vector2 Outward = new Vector2(Tavern.Door.X, Tavern.Door.Y);
            Vector2 FromDoor = new Vector2(Feet.X - Door.Position.X, Feet.Y - Door.Position.Y);
            return Vector2.Dot(Outward, FromDoor) > 0f;
        }

        public static bool PlanEntry(PlayerCharacter Patron, MapInfo Home, FurnitureItem Door, List<AutomatedAction> ListSteps)
        {
            if (BuiltDoor.IsLockedShut(Door))
            {
                return false;
            }
            Vector3 Approach = BuiltDoor.Approach(Door, Home, Patron.Position);
            Vector3 Origin = ChunkOrigin.Shift(Home);
            MapInfo Entrance = ChunkCross.At(Origin.X + Approach.X, Origin.Z + Approach.Y);
            if (Entrance == null)
            {
                return false;
            }

            Approach = ChunkOrigin.Rebase(Approach, Home, Entrance);
            if (!CharacterJourney.AppendTravelSteps(Patron, Entrance, Approach, ListSteps, null, Door))
            {
                return false;
            }

            ListSteps.Add(new SwingBuiltDoorAction(Patron, Entrance, Door, Approach, true));
            return true;
        }

        internal static void StartAIPlan(PlayerCharacter Patron, string Goal, List<AutomatedAction> ListSteps)
        {
            AIObjective Visit = new AIObjective();
            Visit.GoalName = Goal;
            Visit.HasFixedPlan = true;
            Visit.ListRemainingStep = StanceSequence.Splice(Patron.Movement.CurrentPose, ListSteps);
            Patron.Orders.CommitBottom(Visit);
            Visit.ListRemainingStep[0].OnStarted();
        }

        static FurnitureItem FindFurniture(Structure Building, string Name)
        {
            foreach (FurnitureItem ActiveFurniture in Building.Furniture)
            {
                if (ActiveFurniture.Interaction == Name)
                {
                    return ActiveFurniture;
                }
            }

            return null;
        }
    }
}
