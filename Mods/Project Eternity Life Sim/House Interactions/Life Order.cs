using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class LifeOrder
    {
        public const float Reach = 28f;

        static Dictionary<string, LifeInteraction> ByName;
        static readonly HashSet<Assembly> Scanned;

        public static IReadOnlyDictionary<string, LifeInteraction> Interactions
        {
            get
            {
                Ensure();
                return ByName;
            }
        }

        static LifeOrder()
        {
            Scanned = new HashSet<Assembly>();
        }


        public static void Load(Assembly Source)
        {
            Ensure();
            Take(Source);
        }

        static void Ensure()
        {
            if (ByName != null)
            {
                return;
            }

            ByName = new Dictionary<string, LifeInteraction>();
            Take(typeof(LifeOrder).Assembly);
            Assembly[] ArrayLoaded = AppDomain.CurrentDomain.GetAssemblies();
            for (int L = 0; L < ArrayLoaded.Length; L++)
            {
                Take(ArrayLoaded[L]);
            }

            string Folder = null;
            try
            {
                Folder = Path.GetDirectoryName(typeof(LifeOrder).Assembly.Location);
            }
            catch (System.Exception)
            {
                Folder = null;
            }

            if (string.IsNullOrEmpty(Folder) || !Directory.Exists(Folder))
            {
                return;
            }

            string[] ArrayFiles;
            try
            {
                ArrayFiles = Directory.GetFiles(Folder, "*Interaction*.dll");
            }
            catch (System.Exception)
            {
                return;
            }

            for (int F = 0; F < ArrayFiles.Length; F++)
            {
                Take(ReflectionHelper.LoadPluginAssembly(ArrayFiles[F]));
            }
        }

        static void Take(Assembly Source)
        {
            if (Source == null || Scanned.Contains(Source))
            {
                return;
            }

            Scanned.Add(Source);
            Type[] ArrayTypes;
            try
            {
                ArrayTypes = Source.GetTypes();
            }
            catch (ReflectionTypeLoadException Broken)
            {
                ArrayTypes = Broken.Types;
            }
            catch (System.Exception)
            {
                return;
            }

            if (ArrayTypes == null)
            {
                return;
            }

            List<Type> ListConcrete = new List<Type>();
            for (int T = 0; T < ArrayTypes.Length; T++)
            {
                if (ArrayTypes[T] != null)
                {
                    ListConcrete.Add(ArrayTypes[T]);
                }
            }

            List<LifeInteraction> ListFound = ReflectionHelper.GetObjectsFromBaseTypes<LifeInteraction>(typeof(LifeInteraction), ListConcrete.ToArray());
            for (int F = 0; F < ListFound.Count; F++)
            {
                LifeInteraction Item = ListFound[F];
                if (Item != null && !string.IsNullOrEmpty(Item.Name))
                {
                    ByName[Item.Name] = Item;
                }
            }
        }

        public static List<InteractionChoice> Choices(InteractionContext Context)
        {
            if (Context != null && Context.Area == null)
            {
                if (Context.Actor != null)
                {
                    if (Context.Actor.SharedMapContex != null)
                    {
                        Context.Area = Context.Actor.SharedMapContex.CurrentMapInfo;
                    }
                    else
                    {
                        Context.Area = null;
                    }
                }
                else
                {
                    Context.Area = null;
                }
            }
        
            Ensure();
            List<InteractionChoice> ListFound = new List<InteractionChoice>();
            foreach (LifeInteraction Item in ByName.Values)
            {
                Item.Offer(Context, ListFound);
            }
        
        
            ListFound.Sort(CompareChoice);
            return ListFound;
        }

        static int CompareChoice(InteractionChoice A, InteractionChoice B)
        {
            int Order = A.Order.CompareTo(B.Order);
            if (Order != 0)
            {
                return Order;
            }

            return string.Compare(A.Label, B.Label, StringComparison.Ordinal);
        }

        public static List<InteractTarget> Nearby(PlayerCharacter Actor, Vector3 Cursor, int Floor, IList<FurnitureItem> Room, IList<PlayerCharacter> People, InteractionContext Shared)
        {
            List<InteractTarget> ListFound = new List<InteractTarget>();
            if (Room != null)
            {
                for (int R = 0; R < Room.Count; R++)
                {
                    AddTarget(Actor, Room[R], Cursor, Floor, Room, People, Shared, ListFound);
                }
            }

            IList<GatherNode> ListNodes;

            if (Shared != null)
            {
                if (Shared.Area != null)
                {
                    ListNodes = Shared.Area.ResourceNodes;
                }
                else
                {
                    ListNodes = null;
                }
            }
            else
            {
                ListNodes = null;
            }
            if (ListNodes != null)
            {
                for (int N = 0; N < ListNodes.Count; N++)
                {
                    AddTarget(Actor, ListNodes[N], Cursor, Floor, Room, People, Shared, ListFound);
                }
            }

            MapInfo Area;
            if (Shared == null)
            {
                Area = null;
            }
            else
            {
                Area = Shared.Area;
            }
            if (Area != null && Actor != null && Actor.Belief != null)
            {
                foreach (WorldMarker Marker in Area.ListMarker)
                {
                    if (Marker == null || Marker.Kind != WorldMarkerKind.Door)
                    {
                        continue;
                    }

                    BelievedObject Known = Actor.Belief.FindObject(Marker.Name);
                    if (Known == null || Known.Kind != WorldMarkerKind.Door || Known.Chunk != Area)
                    {
                        continue;
                    }

                    AddTarget(Actor, new PassageInteractable(Area, Marker), Cursor, Floor, Room, People, Shared, ListFound);
                }
            }

            if (People != null)
            {
                for (int P = 0; P < People.Count; P++)
                {
                    PlayerCharacter Who = People[P];
                    if (!Near(Who, Cursor, Floor) || Who == Actor)
                    {
                        continue;
                    }

                    InteractionContext One;
                    if (Shared == null)
                    {
                        One = new InteractionContext();
                    }
                    else
                    {
                        One = Shared.Copy();
                    }
                    One.Actor = Actor;
                    One.Other = Who;
                    One.Target = null;
                    One.Room = Room;
                    One.People = People;
                    List<InteractionChoice> ListOffered = Choices(One);
                    if (ListOffered.Count == 0)
                    {
                        continue;
                    }

                    InteractTarget Target = new InteractTarget();
                    if (string.IsNullOrEmpty(Who.Name))
                    {
                        Target.Label = "Someone";
                    }
                    else
                    {
                        Target.Label = Who.Name;
                    }
                    Target.Person = Who;
                    Target.Choices = ListOffered;
                    ListFound.Add(Target);
                }
            }

            return ListFound;
        }

        public static bool UseDoor(PlayerCharacter Who, string DoorName, string Interaction)
        {
            if (Who == null)
            {
                return false;
            }

            List<AutomatedAction> ListSteps = LifePlan.UseDoor(Who, DoorName, Interaction);
            if (ListSteps.Count == 0)
            {
                return false;
            }

            Who.GiveOrder("Door", ListSteps);
            return true;
        }

        static void AddTarget(PlayerCharacter Actor, ILifeInteractable Target, Vector3 Cursor, int Floor, IList<FurnitureItem> Room, IList<PlayerCharacter> People, InteractionContext Shared,
            List<InteractTarget> Into)
        {
            Vector3 Position;
            if (Target is PlacedPiece Piece)
            {
                MapInfo Area;

                InteractionContext Shared2 = Shared;

                MapInfo Area2 = null;

                if (Shared2 != null)
                {
                    Area2 = Shared2.Area;
                }

                MapInfo Area3 = Area2;

                if (Area3 != null)
                {
                    Area = Area3;
                }
                else
 if (Actor != null)
                    {
                        if (Actor.SharedMapContex != null)
                        {
                            Area = Actor.SharedMapContex.CurrentMapInfo;
                        }
                        else
                        {
                            Area = null;
                        }
                    }
                    else
                    {
                        Area = null;
                    }
                Position = PieceToChunk(Area, Piece, Piece.Position);
            }
            else
            {
                MapInfo TargetArea = null;
                if (Shared != null)
                {
                    TargetArea = Shared.Area;
                }
                if (Target == null || !Target.TryGetInteractionPosition(TargetArea, out Position))
                {
                    return;
                }
            }

            if (!Near(Target, Position, Cursor, Floor))
            {
                return;
            }

            InteractionContext Context;
            if (Shared == null)
            {
                Context = new InteractionContext();
            }
            else
            {
                Context = Shared.Copy();
            }
            Context.Actor = Actor;
            Context.Other = null;
            Context.Target = Target;
            Context.Room = Room;
            Context.People = People;
            List<InteractionChoice> ListOffered = Choices(Context);
            if (ListOffered.Count == 0)
            {
                return;
            }

            InteractTarget Found = new InteractTarget();
            if (string.IsNullOrEmpty(Target.InteractionName))
            {
                Found.Label = "Something";
            }
            else
            {
                Found.Label = Target.InteractionName;
            }
            Found.Target = Target;
            Found.Choices = ListOffered;
            Into.Add(Found);
        }

        static bool Near(ILifeInteractable Target, Vector3 Position, Vector3 Cursor, int Floor)
        {
            return Target != null && Target.InteractionFloor == Floor && System.Math.Abs(Cursor.X - Position.X) <= Target.InteractionWidth * 0.5f + Reach
                && System.Math.Abs(Cursor.Y - Position.Y) <= Target.InteractionLength * 0.5f + Reach;
        }

        public static bool Near(FurnitureItem Box, Vector3 Cursor, int Floor)
        {
            Vector3 SelectedPosition;

            if (Box == null)
            {
                SelectedPosition = Vector3.Zero;
            }
            else
            {
                SelectedPosition = Box.Position;
            }

            return Near((ILifeInteractable)Box, SelectedPosition, Cursor, Floor);
        }

        public static bool Near(PlayerCharacter Who, Vector3 Cursor, int Floor)
        {
            if (Who == null || BuildFloor.Index(Who.Position.Z) != Floor)
            {
                return false;
            }

            float DX = Who.Position.X - Cursor.X;
            float DY = Who.Position.Y - Cursor.Y;
            return DX * DX + DY * DY <= 40f * 40f;
        }

        public static bool IsBed(FurnitureItem Box)
        {
            if (Box == null || string.IsNullOrEmpty(Box.Interaction))
            {
                return false;
            }

            return Box.Interaction == "Tent" || Box.Interaction.IndexOf("Bed", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static bool IsSeat(FurnitureItem Box)
        {
            if (Box == null)
            {
                return false;
            }

            CatalogItem Card = BuildCatalog.Find(Box.Interaction);
            return Card != null && Card.Seat;
        }

        public static bool Intimate(CharacterRelationship Bond)
        {
            if (Bond == null)
            {
                return false;
            }

            return Bond.Status == RelationshipStatus.Lover || Bond.Status == RelationshipStatus.Married || Bond.Mood == RelationshipMood.LoveyDovey;
        }

        public static bool SharingBed(PlayerCharacter A, PlayerCharacter B, IList<FurnitureItem> Room)
        {
            if (A == null || B == null || Room == null)
            {
                return false;
            }

            for (int R = 0; R < Room.Count; R++)
            {
                FurnitureItem Box = Room[R];
                if (IsBed(Box) && On(A, Box) && On(B, Box))
                {
                    return true;
                }
            }

            return false;
        }

        static bool On(PlayerCharacter Who, FurnitureItem Box)
        {
            if (Who == null || Box == null || BuildFloor.Index(Who.Position.Z) != Box.Floor)
            {
                return false;
            }

            Vector3 Position = PieceToLocal(Who, Box, Who.Position);
            float DX = System.Math.Abs(Position.X - Box.Position.X);
            float DY = System.Math.Abs(Position.Y - Box.Position.Y);
            return DX <= Box.Width * 0.5f + 8f && DY <= Box.Length * 0.5f + 8f;
        }

        public static void Fridge(PlayerCharacter Who, FurnitureItem Box, MapInfo Map)
        {
            Order(Who, Box, Map, "Eat", new EatMealAction(Who, null));
        }

        public static void Bed(PlayerCharacter Who, FurnitureItem Box, MapInfo Map, bool UntilHealed = false)
        {
            string SelectedName;

            if (Box == null)
            {
                SelectedName = "";
            }
            else
            {
                SelectedName = Box.Interaction;
            }

            CatalogItem Card = BuildCatalog.Find(SelectedName);
            int Comfort;
            if (Card == null)
            {
                Comfort = 0;
            }
            else
            {
                Comfort = Card.Comfort;
            }
            Order(Who, Box, Map, "Sleep", new SleepInBedAction(Who, Comfort, UntilHealed));
        }

        public static void Wash(PlayerCharacter Who, FurnitureItem Fixture, MapInfo Map)
        {
            string SelectedName2;

            if (Fixture == null)
            {
                SelectedName2 = "";
            }
            else
            {
                SelectedName2 = Fixture.Interaction;
            }

            CatalogItem Card = BuildCatalog.Find(SelectedName2);
            int Hygiene;
            if (Card == null)
            {
                Hygiene = 0;
            }
            else
            {
                Hygiene = Card.Hygiene;
            }
            Order(Who, Fixture, Map, "Hygiene", new WashAction(Who, Hygiene * 5));
        }

        public static void Toilet(PlayerCharacter Who, FurnitureItem Fixture, MapInfo Map)
        {
            Order(Who, Fixture, Map, "Bladder", new ToiletAction(Who));
        }

        public static bool Watch(PlayerCharacter Who, FurnitureItem Screen, MapInfo Map)
        {
            if (Who == null || Screen == null)
            {
                return false;
            }

            if (Map == null)
            {
                if (Who.SharedMapContex != null)
                {
                    Map = Who.SharedMapContex.CurrentMapInfo;
                }
                else
                {
                    Map = null;
                }
            }
            Vector3 ViewerPosition = PieceToLocal(Who, Screen, Who.Position);
            if (FurnitureUse.CanWatchFrom(Screen, ViewerPosition, Who.CurrentPose, FurnitureUse.Spacing(Map)))
            {
                MapInfo CharacterArea = null;
                if (Who.SharedMapContex != null)
                {
                    CharacterArea = Who.SharedMapContex.CurrentMapInfo;
                }
                Who.GiveOrder("Watch", StanceSequence.Splice(
                    Who.CurrentPose,
                    new List<AutomatedAction> { FurnitureUse.AtCurrentSeat(new WatchShowAction(Who, true).AtFurniture(Screen, Map, ChunkOrigin.Rebase(Who.Position, CharacterArea, Map)), Who, RoomFurniture(Map, Screen)) }));
                return true;
            }

            float Tile = FurnitureUse.Spacing(Map);
            IList<FurnitureItem> ListRoom = RoomFurniture(Map, Screen);
            IList<PlayerCharacter> ListPeople;

            if (Map != null)
            {
                ListPeople = Map.People;
            }
            else
            {
                ListPeople = null;
            }
            List<UseSpot> ListSpots = FurnitureUse.Choices(Screen, ListRoom, ListPeople, Who, Tile);
            for (int S = 0; S < ListSpots.Count; S++)
            {
                UseSpot Spot = ListSpots[S];
                List<AutomatedAction> ListSteps = new List<AutomatedAction>();
                PlacedPiece Frame;
                if (Spot.Seat == null)
                {
                    Frame = Screen;
                }
                else
                {
                    Frame = Spot.Seat;
                }
                Vector3 Point = PieceToChunk(Map, Frame, Spot.Point);
                Vector3 Approach = Point;
                if (Spot.Seat != null)
                {
                    Approach = SeatMotion.Approach(Spot.Seat.Interaction, Point, Spot.Seat.Angle, Spot.Seat.Length);
                }
                if (!Travel(Who, Map, Approach, ListSteps, null, Spot.Seat))
                {
                    continue;
                }

                LifeSimStep Watch = new WatchShowAction(Who, Spot.Sitting).AtFurniture(Screen, Map, Point);
                if (Spot.Seat != null)
                {
                    Watch.AtSeat(Spot.Seat, Spot.Point);
                }

                ListSteps.Add(Watch);
                Who.GiveOrder("Watch", StanceSequence.Splice(Who.CurrentPose, ListSteps));
                return true;
            }

            Who.Logs.AddLog("Could not watch: no reachable viewing spot is available.");
            return false;
        }

        public static bool Sit(PlayerCharacter Who, FurnitureItem Box, MapInfo Map)
        {
            if (Who == null || Box == null)
            {
                return false;
            }

            if (Map == null)
            {
                if (Who.SharedMapContex != null)
                {
                    Map = Who.SharedMapContex.CurrentMapInfo;
                }
                else
                {
                    Map = null;
                }
            }
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            CatalogItem Card = BuildCatalog.Find(Box.Interaction);
            int SelectedCount;

            if (Card == null)
            {
                SelectedCount = 1;
            }
            else
            {
                SelectedCount = Card.Seats;
            }

            List<Vector3> ListSpots = FurnitureUse.SeatSpots(Box.Position, Box.Width, Box.Angle, SelectedCount);
            Vector3? Selected = null;
            foreach (Vector3 ActiveSpot in ListSpots)
            {
                bool SelectedBooleanCondition = FurnitureUse.Available(Box, Who, ActiveSpot);

                if (SelectedBooleanCondition)
                {
                    MapInfo Map2 = Map;
                    List<PlayerCharacter> ListPeople2 = null;
                    if (Map2 != null)
                    {
                        ListPeople2 = Map2.People;
                    }
                
                    SelectedBooleanCondition = !FurnitureUse.Taken(ActiveSpot, ListPeople2, Who, FurnitureUse.Spacing(Map), Box);
                }

                if (SelectedBooleanCondition)
                {
                    Selected = ActiveSpot;
                    break;
                }
            }

            if (!Selected.HasValue)
            {
                Who.Logs.AddLog("Could not sit: every seat is occupied or reserved.");
                return false;
            }
            Vector3 Point = PieceToChunk(Map, Box, Selected.Value);
            SeatMotion.Target ChairTarget = new SeatMotion.Target(Box, Map, Point);
            if (!Travel(Who, Map, ChairTarget.Approach(), ListSteps, null, Box))
            {
                return false;
            }

            ListSteps.Add(new SitAction(Who).AtFurniture(Box, Map, Point));
            Who.GiveOrder("Sit", StanceSequence.Splice(Who.CurrentPose, ListSteps));
            return true;
        }

        public static bool Power(PlayerCharacter Who, FurnitureItem Box, MapInfo Map, bool Open)
        {
            if (Who == null || Box == null)
            {
                return false;
            }

            if (Map == null)
            {
                if (Who.SharedMapContex != null)
                {
                    Map = Who.SharedMapContex.CurrentMapInfo;
                }
                else
                {
                    Map = null;
                }
            }
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            if (!Travel(Who, Map, PieceToChunk(Map, Box, Box.Beside()), ListSteps, CutsFor(Box, Map)))
            {
                return false;
            }

            ListSteps.Add(new ScreenPowerAction(Who, Box, Open, Map).AtFurniture(Box, Map, PieceToChunk(Map, Box, Box.Beside())));
            string SelectedGoal;

            if (Open)
            {
                SelectedGoal = "Open TV";
            }
            else
            {
                SelectedGoal = "Close TV";
            }

            Who.GiveOrder(SelectedGoal, ListSteps);
            return true;
        }

        public static bool Meet(PlayerCharacter Who, PlayerCharacter Other, MapInfo Map, string Goal, SocialKind Kind)
        {
            List<AutomatedAction> ListSteps = LifePlan.Meet(Who, Other, Kind);
            if (ListSteps.Count == 0)
            {
                return false;
            }

            Who.GiveOrder(Goal, ListSteps);
            return true;
        }

        public static void Cook(PlayerCharacter Who, HouseholdState Home)
        {
            if (Who == null || Home == null)
            {
                return;
            }

            PreparedMeal Meal = Kitchen.Cook(Who.Life.Cooking, Cookbook.Feast, Home.Pantry);
            if (Meal == null)
            {
                Meal = Kitchen.Cook(Who.Life.Cooking, Cookbook.Stew, Home.Pantry);
            }

            if (Meal == null)
            {
                Meal = Kitchen.FromNothing();
            }

            Kitchen.PlaceOnTable(Meal, Who.SimHour);
            Home.Meals.Add(Meal);
            Who.Life.AddRank(LifeSkill.Cooking);
        }

        static IList<FurnitureItem> RoomFurniture(MapInfo Area, FurnitureItem Target)
        {
            FurnitureItem Target2 = Target;

            List<FurnitureItem> ListFurniture2 = null;

            if (Target2 != null)
            {
                Structure Structure2 = Target2.Structure;
                List<FurnitureItem> ListFurniture3 = null;
                if (Structure2 != null)
                {
                    ListFurniture3 = Structure2.Furniture;
                }
            
                ListFurniture2 = ListFurniture3;
            }

            List<FurnitureItem> ListFurniture4 = ListFurniture2;

            if (ListFurniture4 != null)
            {
                return ListFurniture4;
            }
            else
 if (Area != null)
                {
                    return Area.LooseFurniture;
                }
                else
                {
                    return null;
                }
        }

        internal static Vector3 PieceToChunk(MapInfo Area, PlacedPiece Piece, Vector3 Position)
        {
            if (Piece == null || Piece.Structure == null)
            {
                return Position;
            }

            return ChunkOrigin.Rebase(Position, Piece.Structure.OriginX, Piece.Structure.OriginY, Area);
        }

        public static Vector3 PieceToLocal(PlayerCharacter Who, PlacedPiece Piece, Vector3 Position)
        {
            if (Piece == null || Piece.Structure == null)
            {
                return Position;
            }

            MapInfo Here;
            if (Who == null || Who.SharedMapContex == null)
            {
                Here = null;
            }
            else
            {
                Here = Who.SharedMapContex.CurrentMapInfo;
            }
            double OffsetX;
            if (Here == null || Here.MapMapContainer == null)
            {
                OffsetX = 0d;
            }
            else
            {
                OffsetX = Here.MapMapContainer.OffsetX;
            }
            double OffsetY;
            if (Here == null || Here.MapMapContainer == null)
            {
                OffsetY = 0d;
            }
            else
            {
                OffsetY = Here.MapMapContainer.OffsetY;
            }
            Position.X -= (float)(Piece.Structure.OriginX - OffsetX);
            Position.Y -= (float)(Piece.Structure.OriginY - OffsetY);
            return Position;
        }

        public static bool Practice(PlayerCharacter Who, FurnitureItem Box, MapInfo Map, PlaySession Session)
        {
            if (Who == null || Box == null || Session == null || Session.Practice != null)
            {
                return false;
            }

            if (Map == null)
            {
                if (Who.SharedMapContex != null)
                {
                    Map = Who.SharedMapContex.CurrentMapInfo;
                }
                else
                {
                    Map = null;
                }
            }
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            if (!Travel(Who, Map, PieceToChunk(Map, Box, Box.Beside()), ListSteps, CutsFor(Box, Map)))
            {
                return false;
            }

            ListSteps.Add(new BeginPracticeStep(Who, Session, Box).AtFurniture(Box, Map, PieceToChunk(Map, Box, Box.Beside())));
            Who.GiveOrder("Practice", ListSteps);
            return true;
        }

        public static bool Stride(PlayerCharacter Who, Vector3 Spot, MapInfo Map, FurnitureItem Dummy)
        {
            if (Who == null || Map == null)
            {
                return false;
            }

            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            if (!Travel(Who, Map, Spot, ListSteps, CutsFor(Dummy, Map)))
            {
                return false;
            }

            if (!PracticeMath.StrideFits(PracticeMath.PathLength(ListSteps), PracticeMath.StrideUnits(Who)))
            {
                return false;
            }

            Who.GiveOrder("Stride", ListSteps);
            return true;
        }

        static List<NavCut> CutsFor(FurnitureItem Box, MapInfo Map)
        {
            if (Box == null)
            {
                return null;
            }

            List<NavCut> ListCuts = new List<NavCut>();
            NavCut Cut = new NavCut();
            Cut.Center = PieceToChunk(Map, Box, Box.Position);
            Cut.Radius = Box.Width * 0.45f;
            ListCuts.Add(Cut);
            return ListCuts;
        }

        public static bool Walk(PlayerCharacter Who, Vector3 Spot, MapInfo Chunk)
        {
            List<AutomatedAction> ListSteps = WalkSteps(Who, Spot, Chunk);
            if (ListSteps.Count == 0)
            {
                return false;
            }
            Who.GiveOrder("Move", ListSteps);
            return true;
        }

        static List<AutomatedAction> WalkSteps(PlayerCharacter Who, Vector3 Spot, MapInfo Chunk)
        {
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            if (Who == null || Chunk == null)
            {
                return ListSteps;
            }
        
        
            if (!Travel(Who, Chunk, Spot, ListSteps))
            {
                ListSteps.Clear();
            }
        
            return ListSteps;
        }

        public static bool EnterGate(InteractionContext Context, FurnitureItem Gate)
        {
            PlayerCharacter Who = Context.Actor;
            MapInfo Area = Context.Area;
            if (Who == null || Area == null || Gate == null || Context.Session == null || Context.EnterDungeon == null)
            {
                throw new ArgumentException("Dungeon gate entry requires an actor, area, gate and entry operation.");
            }
            Vector3 Spot = GateApproach(Area, Gate);
            MapInfo Here;

            if (Who.SharedMapContex != null)
            {
                Here = Who.SharedMapContex.CurrentMapInfo;
            }
            else
            {
                Here = null;
            }
            bool AtGate = Here != null && Vector3.DistanceSquared(Who.Position, ChunkOrigin.Rebase(Spot, Area, Here)) <= 16f;
            List<AutomatedAction> ListSteps;
            if (AtGate)
            {
                ListSteps = new List<AutomatedAction>();
            }
            else
            {
                ListSteps = WalkSteps(Who, Spot, Area);
            }
            if (!AtGate && ListSteps.Count == 0)
            {
                Context.Session.PracticeNote = "Cannot reach dungeon gate.";
                Who.Logs.AddLog(Context.Session.PracticeNote);
                return false;
            }
            Context.Session.PracticeNote = "Walking to dungeon gate.";
            ListSteps.Add(new EnterDungeonGateStep(Who, Context.Copy(), Gate, Spot));
            Who.GiveOrder("Enter Dungeon", ListSteps);
            return true;
        }

        internal static Vector3 GateApproach(MapInfo Area, FurnitureItem Gate)
        {
            return PieceToChunk(Area, Gate, Gate.Beside());
        }

        static void Order(PlayerCharacter Who, FurnitureItem Box, MapInfo Map, string Goal, LifeSimStep Use)
        {
            if (Who == null || Box == null)
            {
                return;
            }

            if (Map == null)
            {
                if (Who.SharedMapContex != null)
                {
                    Map = Who.SharedMapContex.CurrentMapInfo;
                }
                else
                {
                    Map = null;
                }
            }
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            Vector3 Spot = PieceToChunk(Map, Box, Box.Beside());
            if (IsBed(Box))
            {
                Spot = PieceToChunk(Map, Box, BedMotion.Approach(Who, Box));
            }
            if (!Travel(Who, Map, Spot, ListSteps, CutsFor(Box, Map)))
            {
                return;
            }

            ListSteps.Add(Use.AtFurniture(Box, Map, Spot));
            Who.GiveOrder(Goal, ListSteps);
        }

        static bool Travel(PlayerCharacter Who, MapInfo Map, Vector3 Spot, List<AutomatedAction> Steps, IList<NavCut> Cuts = null, PlacedPiece Ignore = null)
        {
            MapInfo Home;
            if (Who.SharedMapContex == null)
            {
                Home = null;
            }
            else
            {
                Home = Who.SharedMapContex.CurrentMapInfo;
            }
            if (Home == Map && GroundController.IsAtGroundDestination(Who.Position, Spot, 0.1f))
            {
                return true;
            }
        
            if (Map == null)
            {
                Who.Logs.AddLog("Could not reach the interaction: its destination chunk is unavailable.");
                return false;
            }
        
            if (Home == null || Home == Map)
            {
                List<PathSegment> ListHere = Route(Map, Who.Position, Spot, Who, Cuts, Ignore);
                if (ListHere.Count == 0)
                {
                    Who.Logs.AddLog("Could not reach the interaction: no local route.");
                    return false;
                }
        
        
                Steps.Add(new FollowPath(Who, ListHere) { Frame = Map });
                return true;
            }
        
        
            // A gate on the next chunk, or on ground the cursor calls a different map, is still one walk.
            // Border hops aim at the middle of a chunk edge, so a corner crossing runs the long way around.
            if (StraightGround(Who, Home, Map, Spot, Steps, Cuts, Ignore))
            {
                return true;
            }
        
        
            BuildingZone Shared = BuildingZones.Shared(Home, Who.Position.X, Who.Position.Y, Map, Spot.X, Spot.Y);
            List<ChunkHop> ListHops;
            if (Shared == null)
            {
                ListHops = new InterMapMovementAlgorithm().FindOpenBorders(Home, Map);
            }
            else
            {
                ListHops = BuildingZones.Walk(Shared, Home, Map);
            }
            if (ListHops.Count == 0)
            {
                if (RoadTrip.Try(Who, Map, Spot, Steps, Cuts, Ignore))
                {
                    return true;
                }
        
        
                Who.Logs.AddLog("Could not reach the interaction: no route between chunks.");
                return false;
            }
        
        
            if (ContinuousTerrainJourney(Who, ListHops, Spot, Map, Steps, Cuts, Ignore))
            {
                return true;
            }
        
        
            Vector3 From = Who.Position;
            MapInfo Leg = Home;
            for (int H = 0; H < ListHops.Count; H++)
            {
                ChunkHop Hop = ListHops[H];
                if (Hop.FromChunk != Leg)
                {
                    Hop = Hop.Reversed();
                }
        
        
                Vector3 Exit = Hop.FromPosition;
                Vector3 SelectedTo;

                if (Hop.IsPortal)
                {
                    SelectedTo = Exit;
                }
                else
                {
                    SelectedTo = Inside(Leg, Exit);
                }

                List<PathSegment> ListToEdge = Route(Leg, From, SelectedTo, Who, null);
                if (ListToEdge.Count == 0 && !GroundController.IsAtGroundDestination(From, SelectedTo, 0.1f))
                {
                    Who.Logs.AddLog("Could not reach the interaction: no route to the chunk border.");
                    return false;
                }
        
        
                if (ListToEdge.Count > 0)
                {
                    if (!Hop.IsPortal)
                    {
                        StampBorder(ListToEdge, Exit);
                    }
        
                    Steps.Add(new FollowPath(Who, ListToEdge) { Frame = Leg });
                }
        
                if (Hop.IsPortal)
                {
                    Steps.Add(new CrossPortalAction(Who, Hop.Copy()));
                }
                else
                {
                    Steps.Add(new BorderCrossAction(Who, Hop.Copy()));
                }
        
                if (Hop.IsPortal)
                {
                    From = Hop.ToPosition;
                }
                else
                {
                    From = Inside(Hop.ToChunk, Hop.ToPosition);
                }
                Leg = Hop.ToChunk;
            }
        
        
            List<PathSegment> ListToSpot = Route(Map, From, Spot, Who, Cuts, Ignore);
            if (ListToSpot.Count == 0)
            {
                if (GroundController.IsAtGroundDestination(From, Spot, 0.1f))
                {
                    return true;
                }
                Who.Logs.AddLog("Could not reach the interaction: no route from the arrival point.");
                return false;
            }
        
        
            Steps.Add(new FollowPath(Who, ListToSpot) { Frame = Map });
            return true;
        }

        public static bool AppendJourney(PlayerCharacter Who, List<ChunkHop> Hops, Vector3 Spot, MapInfo GoalMap, List<AutomatedAction> Steps)
        {
            if (Who == null || Hops == null || Steps == null || Hops.Count == 0)
            {
                return false;
            }
        
        
            MapInfo Home;
            if (Who.SharedMapContex == null)
            {
                Home = null;
            }
            else
            {
                Home = Who.SharedMapContex.CurrentMapInfo;
            }
            if (ContinuousTerrainJourney(Who, Hops, Spot, GoalMap, Steps, null, null))
            {
                return true;
            }
        
            Vector3 From = Who.Position;
            MapInfo Leg = Home;
            for (int H = 0; H < Hops.Count; H++)
            {
                ChunkHop Hop = Hops[H];
                if (Hop == null)
                {
                    return false;
                }
        
        
                if (Hop.FromChunk != Leg && Hop.ToChunk == Leg)
                {
                    Hop = Hop.Reversed();
                }
        
        
                if (Hop.IsPortal)
                {
                    List<PathSegment> ListToPortal = Route(Leg, From, Hop.FromPosition, Who, null);
                    // Abstract links through unloaded areas have no local navigation geometry to validate yet.
                    if (ListToPortal.Count == 0 && (Leg.Heights != null || Leg.MapMapContainer != null && Leg.MapMapContainer.ActiveMap != null)
                        && !GroundController.IsAtGroundDestination(From, Hop.FromPosition, 0.1f))
                    {
                        return false;
                    }
                    if (ListToPortal.Count > 0)
                    {
                        Steps.Add(new FollowPath(Who, ListToPortal) { Frame = Leg });
                    }
        
        
                    Steps.Add(new CrossPortalAction(Who, Hop.Copy()));
                    From = Hop.ToPosition;
                    Leg = Hop.ToChunk;
                    continue;
                }
        
        
                Vector3 Exit = Hop.FromPosition;
                List<PathSegment> ListToEdge = Route(Leg, From, Inside(Leg, Exit), Who, null);
                if (ListToEdge.Count == 0 && !GroundController.IsAtGroundDestination(From, Inside(Leg, Exit), 0.1f))
                {
                    return false;
                }
        
        
                if (ListToEdge.Count > 0)
                {
                    StampBorder(ListToEdge, Exit);
                    Steps.Add(new FollowPath(Who, ListToEdge) { Frame = Leg });
                }
                Steps.Add(new BorderCrossAction(Who, Hop.Copy()));
                From = Inside(Hop.ToChunk, Hop.ToPosition);
                Leg = Hop.ToChunk;
            }
        
        
            MapInfo SpotChunk;

            if (GoalMap != null)
            {
                SpotChunk = GoalMap;
            }
            else
            {
                SpotChunk = Leg;
            }
            List<PathSegment> ListToSpot = Route(SpotChunk, From, Spot, Who, null);
            if (ListToSpot.Count == 0)
            {
                if ((SpotChunk == null || SpotChunk.MapMapContainer == null || SpotChunk.MapMapContainer.ActiveMap == null) && (SpotChunk == null || SpotChunk.Heights == null))
                {
                    return true;
                }
        
                return GroundController.IsAtGroundDestination(From, Spot, 0.1f);
            }
        
        
            Steps.Add(new FollowPath(Who, ListToSpot) { Frame = SpotChunk });
            return true;
        }

        static bool StraightGround(PlayerCharacter Who, MapInfo Home, MapInfo Goal, Vector3 Spot, List<AutomatedAction> Steps, IList<NavCut> Cuts, PlacedPiece Ignore)
        {
            if (ChunkCross.Maps == null || Home == null || Goal == null)
            {
                return false;
            }

            Vector3 FromWorld = WorldPoint(Home, Who.Position);
            Vector3 ToWorld = WorldPoint(Goal, Spot);
            MapInfo Feet = ChunkCross.At(FromWorld.X, FromWorld.Y);
            MapInfo There = ChunkCross.At(ToWorld.X, ToWorld.Y);
            if (Feet == null || There == null || Feet.Heights == null || There.Heights == null)
            {
                return false;
            }

            if (Feet.Kind != GroundKind.Heightmap || There.Kind != GroundKind.Heightmap)
            {
                return false;
            }

            if (!ChunkCross.Maps.Contains(Feet) || !ChunkCross.Maps.Contains(There))
            {
                return false;
            }

            if (Feet != Home)
            {
                ChunkCross.Settle(Who, FromWorld.X, FromWorld.Y, Who.Position.Z);
                if (Who.SharedMapContex == null)
                {
                    Home = Feet;
                }
                else
                {
                    Home = Who.SharedMapContex.CurrentMapInfo;
                }
                if (Home == null)
                {
                    Home = Feet;
                }
            }

            float OriginX;
            if (Home.MapMapContainer == null)
            {
                OriginX = 0f;
            }
            else
            {
                OriginX = Home.MapMapContainer.OffsetX;
            }
            float OriginY;
            if (Home.MapMapContainer == null)
            {
                OriginY = 0f;
            }
            else
            {
                OriginY = Home.MapMapContainer.OffsetY;
            }
            Vector3 Target = new Vector3(ToWorld.X - OriginX, ToWorld.Y - OriginY, Spot.Z);
            List<PathSegment> ListPath = LocalPathQuery.Find(Home, Who.Position, Target, Who.Body, RouteStyle.Direct, false, Cuts, null, null, null, Ignore, ChunkCross.Maps, RoadTravel.Preference(Who));
            if (ListPath.Count == 0)
            {
                return false;
            }

            Steps.Add(new FollowPath(Who, ListPath, Home));
            return true;
        }

        static Vector3 WorldPoint(MapInfo Chunk, Vector3 Local)
        {
            float OriginX;
            if (Chunk == null || Chunk.MapMapContainer == null)
            {
                OriginX = 0f;
            }
            else
            {
                OriginX = Chunk.MapMapContainer.OffsetX;
            }
            float OriginY;
            if (Chunk == null || Chunk.MapMapContainer == null)
            {
                OriginY = 0f;
            }
            else
            {
                OriginY = Chunk.MapMapContainer.OffsetY;
            }
            return new Vector3(OriginX + Local.X, OriginY + Local.Y, Local.Z);
        }

        static bool ContinuousTerrainJourney(PlayerCharacter Who, List<ChunkHop> Hops, Vector3 Spot, MapInfo Goal, List<AutomatedAction> Steps, IList<NavCut> Cuts, PlacedPiece Ignore)
        {
            MapInfo Home;

            if (Who.SharedMapContex != null)
            {
                Home = Who.SharedMapContex.CurrentMapInfo;
            }
            else
            {
                Home = null;
            }
            if ((Home == null || Home.Heights == null) || Home.Kind != GroundKind.Heightmap || ChunkCross.Maps == null)
            {
                return false;
            }
        
        
            List<MapInfo> ListChunks = new List<MapInfo>
            { Home };
            MapInfo Leg = Home;
            foreach (ChunkHop ActiveHop in Hops)
            {
                if (ActiveHop == null || ActiveHop.IsPortal)
                {
                    return false;
                }
        
                MapInfo Next;
                if (ActiveHop.FromChunk == Leg)
                {
                    Next = ActiveHop.ToChunk;
                }
                else
 if (ActiveHop.ToChunk == Leg)
                    {
                        Next = ActiveHop.FromChunk;
                    }
                    else
                    {
                        Next = null;
                    }
                if ((Next == null || Next.Heights == null) || Next.Kind != GroundKind.Heightmap || !ChunkCross.Maps.Contains(Next))
                {
                    return false;
                }
        
                if (!ListChunks.Contains(Next))
                {
                    ListChunks.Add(Next);
                }
        
                Leg = Next;
            }
        
            if (Leg != Goal || !ChunkCross.Maps.Contains(Home))
            {
                return false;
            }
        
        
            Vector3 Target = ChunkOrigin.Rebase(Spot, Goal, Home);
            List<NavCut> ListLocalCuts = null;
            if (Cuts != null)
            {
                ListLocalCuts = new List<NavCut>();
                foreach (NavCut ActiveCut in Cuts)
                {
                    ListLocalCuts.Add(new NavCut {
                        Center = ChunkOrigin.Rebase(ActiveCut.Center, Goal, Home),
                        Radius = ActiveCut.Radius,
                    });
                }
            }
        
            List<PathSegment> ListPath = LocalPathQuery.Find(Home, Who.Position, Target, Who.Body, RouteStyle.Direct, false, ListLocalCuts, null, null, null, Ignore, ListChunks, RoadTravel.Preference(Who));
            if (ListPath.Count == 0)
            {
                return false;
            }
        
            Steps.Add(new FollowPath(Who, ListPath, Home));
            return true;
        }

        static void StampBorder(List<PathSegment> Path, Vector3 Border)
        {
            PathSegment Last = Path[Path.Count - 1];
            Vector3 End;
            if (Last.Polyline.Count > 0)
            {
                End = Last.Polyline[Last.Polyline.Count - 1];
            }
            else
            {
                End = Border;
            }
            Vector3 Point = new Vector3(Border.X, Border.Y, End.Z);
            float DX = Point.X - End.X;
            float DY = Point.Y - End.Y;
            if (DX * DX + DY * DY < 0.25f)
            {
                return;
            }

            if (Last.Kind == Traversal.Walk && Last.Polyline.Count > 0)
            {
                Last.Polyline.Add(Point);
                return;
            }

            PathSegment Straight = new PathSegment();
            Straight.Polyline.Add(End);
            Straight.Polyline.Add(Point);
            Path.Add(Straight);
        }

        static Vector3 Inside(MapInfo Chunk, Vector3 Border)
        {
            if (Chunk == null || Chunk.MapMapContainer == null)
            {
                return Border;
            }

            float Margin = 8f;
            float X = Border.X;
            float Y = Border.Y;
            float SpanX = Chunk.MapMapContainer.SpanX;
            float SpanY = Chunk.MapMapContainer.SpanY;
            if (SpanX > Margin * 2f)
            {
                if (X <= 0f)
                {
                    X = Margin;
                }
                else if (X >= SpanX)
                {
                    X = SpanX - Margin;
                }
            }

            if (SpanY > Margin * 2f)
            {
                if (Y <= 0f)
                {
                    Y = Margin;
                }
                else if (Y >= SpanY)
                {
                    Y = SpanY - Margin;
                }
            }

            return new Vector3(X, Y, Border.Z);
        }

        public static List<PathSegment> Route(MapInfo Chunk, Vector3 From, Vector3 To, PlayerCharacter Who, IList<NavCut> Cuts, PlacedPiece Ignore = null)
        {
            if (Chunk == null)
            {
                return new List<PathSegment>();
            }

            ZoneFootprint Foot = null;
            if (Chunk != null && Chunk.Zones != null)
            {
                for (int Z = 0; Z < Chunk.Zones.Count; Z++)
                {
                    BuildingZone Zone = Chunk.Zones[Z];
                    if (Zone == null || !Zone.Contains(Chunk, From.X, From.Y) || !Zone.Contains(Chunk, To.X, To.Y))
                    {
                        continue;
                    }

                    Foot = Zone.Foot(Chunk);
                    break;
                }
            }

            if (Cuts == null && Ignore == null && !RoadTravel.IsNearby(Chunk, From) && Foot != null && Foot.Interior != null && Foot.Interior.Triangles.Count > 0)
            {
                List<PathSegment> ListInsidePath = LocalPathQuery.Find(Foot.Interior, From, To, Who.Body, RouteStyle.Direct);
                if (ListInsidePath.Count > 0)
                {
                    return ListInsidePath;
                }
            }

            List<PathSegment> ListFound;
            if (Ignore != null)
            {
                ListFound = LocalPathQuery.Find(Chunk, From, To, Who.Body, RouteStyle.Direct, false, Cuts, null, Chunk.LooseFurniture, Chunk.LooseBuildings, Ignore, null, RoadTravel.Preference(Who));
            }
            else
            {
                ListFound = LocalPathQuery.Find(Chunk, From, To, Who.Body, RouteStyle.Direct, false, Cuts, null, null, null, null, null, RoadTravel.Preference(Who));
            }

            return ListFound;
        }
    }
}
