using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class PlaytestStepRunner
    {
        internal readonly PlayerCharacter Patron;
        internal readonly Dictionary<int, SeatMotion.Target> DicSeats;
        readonly SavedNpcPlaytest Test;
        readonly bool BatchRun;
        int Index;
        Structure House;
        MapInfo TargetMap;
        SeatMotion.Target Place;
        OrderAleAction Purchase;
        DrinkAleAction Drink;
        MapInfo ServerMap;
        Vector3 ServerFeet, LastFeet, LastStaffFeet, WalkArrival;
        Matrix ServerFacing;
        AutomatedAction LastStep;
        double Idle;
        bool AtBar, PlannedTravel, RecordedHandoff;
        internal PlaytestRecorder Recorder;
        internal FurnitureItem TravelTarget { get; private set; }
        internal Vector3 Focus;
        internal int Floor;
        internal AIObjective Order { get; private set; }
        internal string Status { get; private set; }
        internal bool Finished { get; private set; }
        internal bool Passed { get; private set; }

        internal PlaytestStepRunner(PlayerCharacter Patron, SavedNpcPlaytest Test, bool BatchRun)
        {
            this.Patron = Patron;
            DicSeats = new Dictionary<int, SeatMotion.Target>();
            this.Test = Test;
            this.BatchRun = BatchRun;
        }

        internal void Start()
        {
            Focus = Feet(Patron);
            string Error = PlaytestStep.Validate(Test.ListSteps);
            if (Error.Length > 0)
            {
                Finished = true;
                Status = Error;
                return;
            }
            BeginStep();
        }

        static Vector3 Feet(PlayerCharacter Person)
        {
            return ChunkOrigin.ModelWorld(Person.Position, ChunkOrigin.Shift(Person.SharedMapContex.CurrentMapInfo));
        }

        string Prefix()
        {
            return "Step " + (Index + 1) + "/" + Test.ListSteps.Count + " - ";
        }

        void Fail(string Reason)
        {
            Status = Prefix() + Reason;
            Finished = true;
        }

        void BeginStep()
        {
            PlaytestStep Step = Test.ListSteps[Index];
            LastStep = null;
            PlannedTravel = false;
            Idle = 0d;
            AtBar = false;
            FurnitureItem Piece = Step.Picked;
            if (Step.Target != null)
            {
                TargetMap = WorldStream.ChunkAt(Step.Target.ChunkX, Step.Target.ChunkZ, true);
                if (TargetMap == null)
                {
                    Fail("Destination chunk is unavailable.");
                    return;
                }
                if (Step.Kind != PlaytestStep.Kinds.Walk && Piece == null)
                {
                    Piece = Step.Target.Resolve(TargetMap) as FurnitureItem;
                }
                Focus = Step.Target.Location(TargetMap);
                Floor = Step.Floor;
                if (Piece != null)
                {
                    Focus = ChunkOrigin.ModelWorld(ChunkOrigin.PieceToChunk(TargetMap, Piece, Piece.Position), ChunkOrigin.Shift(TargetMap));
                    Floor = Piece.Floor;
                }
            }
            TravelTarget = Piece;
            Status = Prefix() + Step.Label();
            List<AutomatedAction> Plan;
            switch (Step.Kind)
            {
                case PlaytestStep.Kinds.Walk:
                    Place = null;
                    PlannedTravel = true;
                    Plan = TravelPlan(Patron, out Place);
                    if (Plan == null)
                    {
                        Fail("Walk failed - no route to the picked point.");
                        return;
                    }
                    if (Plan.Count == 0 && Patron.Movement.Seating.Active)
                    {
                        Plan.Add(new StandUpAction(Patron));
                    }
                    WalkArrival = WalkDestination(Plan, Step);
                    Queue("Walk to point", Plan);
                    break;

                case PlaytestStep.Kinds.Order:
                    Drink = null;
                    RecordedHandoff = false;
                    Place = null;
                    if (Piece == null || !TavernLife.ServesDrinks(Piece.Interaction))
                    {
                        Fail("Reaching the bar failed - missing counter.");
                        return;
                    }
                    House = Piece.Structure;
                    PlayerCharacter Keeper = TavernLife.InnkeeperAt(Piece);
                    if (Keeper == null || Keeper == Patron)
                    {
                        Fail("Reaching the bar failed - no innkeeper serving this counter.");
                        return;
                    }
                    if (Patron.Inventory.IsCarrying(OrderAleAction.Ale) || !Patron.Inventory.CanAddItem(OrderAleAction.NewAle()))
                    {
                        Fail("Receiving the ale failed - the NPC already carries ale or has no inventory space.");
                        return;
                    }
                    PlannedTravel = true;
                    Plan = TravelPlan(Patron, out Place);
                    if (Plan == null)
                    {
                        Fail("Reaching the bar failed - the service positions are unreachable.");
                        return;
                    }
                    if (BatchRun && Keeper.Orders.TopObjective() == null && TownLife.CanPlace(Keeper) && !Keeper.Movement.Seating.Active)
                    {
                        ServerMap = Keeper.SharedMapContex.CurrentMapInfo;
                        ServerFeet = Keeper.Position;
                        ServerFacing = Keeper.RotationMatrix;
                    }
                    Purchase = (OrderAleAction)Plan[Plan.Count - 1];
                    Queue("Order ale", Plan);
                    break;

                case PlaytestStep.Kinds.Sit:
                    Place = null;
                    if (Step.Seat == PlaytestStep.Seats.Chair)
                    {
                        if (Piece == null || !FurnitureUse.IsSeat(Piece))
                        {
                            Fail("The selected chair is missing.");
                            return;
                        }
                        House = Piece.Structure;
                    }
                    else
                    {
                        if (House == null)
                        {
                            WorldStream.ChunkAt(Test.Goal.ChunkX, Test.Goal.ChunkZ, true);
                            foreach (Structure Building in WorldStream.Structures.Structures)
                            {
                                if (Building.Id == Test.Goal.House)
                                {
                                    House = Building;
                                    break;
                                }
                            }
                        }
                        if (House == null || !House.Alive)
                        {
                            Fail("Pick a specific chair or order at a tavern first.");
                            return;
                        }
                        StructureFile.LoadPieces(WorldStream.Slot, WorldStream.Structures, House);
                    }
                    PlannedTravel = true;
                    Plan = TravelPlan(Patron, out Place);
                    if (Plan == null || Place == null)
                    {
                        Fail(Step.Label() + " failed - no free, reachable seat for this selection.");
                        return;
                    }
                    TargetMap = Place.Map;
                    Focus = ChunkOrigin.ModelWorld(Place.Point, ChunkOrigin.Shift(Place.Map));
                    Floor = Place.Furniture.Floor;
                    Status = Prefix() + "Going to " + Place.Furniture.Interaction + " on floor " + Floor + ".";
                    Queue("Sit", Plan);
                    break;

                case PlaytestStep.Kinds.Drink:
                    if (Place == null || !DrinkAleAction.SeatedAt(Patron, Place.Furniture) || !Patron.Inventory.IsCarrying(OrderAleAction.Ale))
                    {
                        Fail("Drinking requires the NPC to be seated with the ale.");
                        return;
                    }
                    Drink = new DrinkAleAction(Patron) { RecordVisit = !BatchRun };
                    Queue("Drink ale", new List<AutomatedAction> { Drink });
                    break;
            }
        }

        Vector3 WalkDestination(List<AutomatedAction> Plan, PlaytestStep Step)
        {
            Vector3 Picked = Step.Target.Position;
            for (int I = Plan.Count - 1; I >= 0; I--)
            {
                FollowPath Path = Plan[I] as FollowPath;
                if (Path == null || Path.Segments.Count == 0)
                {
                    continue;
                }
                PathSegment Last = Path.Segments[Path.Segments.Count - 1];
                if (!Last.Coarse && Last.Trail == null && Last.Polyline.Count > 0)
                {
                    Vector3 End = ChunkOrigin.Rebase(Last.Polyline[Last.Polyline.Count - 1], Path.Frame ?? Patron.SharedMapContex.CurrentMapInfo, TargetMap);
                    Vector2 Offset = new Vector2(End.X - Picked.X, End.Y - Picked.Y);
                    if (Offset.LengthSquared() <= NavMeshLimits.AgentRadius * NavMeshLimits.AgentRadius
                        && System.Math.Abs(End.Z - Picked.Z) <= NavMeshLimits.AgentMaxClimb
                        && ActionPanelLifeCursor.FloorUnder(TargetMap, End) == Step.Floor)
                    {
                        Picked.Z = End.Z;
                    }
                }
                break;
            }
            return Picked;
        }

        internal List<AutomatedAction> TravelPlan(PlayerCharacter Walker, out SeatMotion.Target Seat)
        {
            Seat = null;
            PlaytestStep Step = Test.ListSteps[Index];
            switch (Step.Kind)
            {
                case PlaytestStep.Kinds.Walk:
                    List<AutomatedAction> Plan = new List<AutomatedAction>();
                    if (CharacterJourney.AppendTravelSteps(Walker, TargetMap, Step.Target.Position, Plan))
                    {
                        return Plan;
                    }
                    return null;

                case PlaytestStep.Kinds.Order:
                    return TavernLife.BuildAleOrder(Walker, TravelTarget);

                case PlaytestStep.Kinds.Sit:
                    if (Step.Seat == PlaytestStep.Seats.Chair)
                    {
                        return SitInteraction.BuildSeatPlan(Walker, TravelTarget, TargetMap, false, out Seat);
                    }
                    int RequiredFloor = -1;
                    if (Step.Seat == PlaytestStep.Seats.Floor)
                    {
                        RequiredFloor = Step.Floor;
                    }
                    return TavernLife.FindTavernSeatAI(Walker, House, RequiredFloor, out Seat);

                default:
                    return null;
            }
        }

        internal void CheckBlockedTravel(SceneRouteDiagnostics Diagnostics)
        {
            if (!Finished || Passed || !PlannedTravel || AtBar)
            {
                return;
            }
            MapInfo Start = Patron.SharedMapContex.CurrentMapInfo;
            NavMapGameManager Manager = Patron.SharedMapContex.RootMapContainer;
            if (Manager == null || Start == null)
            {
                return;
            }
            PlayerCharacter Walker = new PlayerCharacter(Manager, Start, Patron.Position);
            Walker.Movement.Body = Patron.Movement.Body.Copy();
            if (TravelPlan(Walker, out _) != null)
            {
                return;
            }
            Vector3 End = CursorGround.From(Focus - ChunkOrigin.Shift(Start));
            Vector3 From = Patron.Position;
            const float Pad = 32f;
            Diagnostics.Gather(Start, Manager.UpdatedMaps, System.Math.Min(From.X, End.X) - Pad, System.Math.Min(From.Y, End.Y) - Pad,
                System.Math.Max(From.X, End.X) + Pad, System.Math.Max(From.Y, End.Y) + Pad);
            Diagnostics.CheckStep(this, Walker, End);
        }

        void Queue(string Goal, List<AutomatedAction> Plan)
        {
            if (Plan.Count > 0)
            {
                Patron.Orders.GiveOrder(Goal, StanceSequence.Splice(Patron.Movement.CurrentPose, Plan));
                Order = Patron.Orders.TopObjective();
            }
        }

        internal void Advance(double Seconds)
        {
            if (Finished)
            {
                return;
            }
            PlaytestStep Step = Test.ListSteps[Index];
            bool Complete = false;
            switch (Step.Kind)
            {
                case PlaytestStep.Kinds.Walk:
                    Vector3 Local = ChunkOrigin.Rebase(Patron.Position, Patron.SharedMapContex.CurrentMapInfo, TargetMap);
                    Complete = !Patron.Movement.Seating.Active && GroundController.IsAtGroundDestination(Local, WalkArrival, 2f);
                    break;

                case PlaytestStep.Kinds.Order:
                    if (Purchase.AtCounter && !AtBar)
                    {
                        AtBar = true;
                        Idle = 0d;
                        Status = Prefix() + "Waiting for the handoff from " + Purchase.Server.Name + ".";
                    }
                    if (Recorder != null && !RecordedHandoff && Purchase.Handoff != null && Purchase.Handoff.Transferred)
                    {
                        Recorder.Handoff(Patron, Purchase.Server);
                        RecordedHandoff = true;
                    }
                    Complete = Purchase.Handoff != null && Purchase.Handoff.Transferred && !Patron.Movement.HandingItem && Patron.Inventory.IsCarrying(OrderAleAction.Ale);
                    break;

                case PlaytestStep.Kinds.Sit:
                    Complete = DrinkAleAction.SeatedAt(Patron, Place.Furniture);
                    break;

                case PlaytestStep.Kinds.Drink:
                    Complete = Drink.Consumed && DrinkAleAction.SeatedAt(Patron, Place.Furniture);
                    break;
            }
            if (Complete)
            {
                if (Recorder != null && Step.Kind == PlaytestStep.Kinds.Sit)
                {
                    Recorder.Seated(Patron);
                }
                if (Recorder != null && Step.Kind == PlaytestStep.Kinds.Drink)
                {
                    Recorder.Drink(Patron);
                }
                if (Step.Kind == PlaytestStep.Kinds.Sit && Test.ListPartners.Count > 0)
                {
                    DicSeats[Index] = Place;
                }
                EndOrder(Patron, Order);
                Order = null;
                if (Step.Kind == PlaytestStep.Kinds.Order)
                {
                    ReleaseServer();
                }
                if (Step.Kind == PlaytestStep.Kinds.Drink)
                {
                    Purchase = null;
                }
                Index++;
                if (Index == Test.ListSteps.Count)
                {
                    Passed = true;
                    Finished = true;
                    Status = Patron.Name + " completed all " + Index + " steps.";
                    if (Place != null)
                    {
                        Status += " Last seat: " + Place.Furniture.Interaction + ", floor " + Place.Furniture.Floor + ".";
                    }
                    return;
                }
                BeginStep();
                return;
            }
            if (Order == null || !Patron.Orders.ListAIObjective.Contains(Order) || Order.ListRemainingStep.Count == 0 || Patron.Life.Away.Busy)
            {
                string Reason = Step.Label() + " failed before completion.";
                if (Step.Kind == PlaytestStep.Kinds.Order && AtBar)
                {
                    Reason = "Receiving the ale failed before the handoff completed.";
                }
                Fail(Reason);
                return;
            }
            Vector3 Now = Feet(Patron);
            Vector3 Staff = LastStaffFeet;
            if (Step.Kind == PlaytestStep.Kinds.Order && AtBar)
            {
                Staff = Feet(Purchase.Server);
            }
            AutomatedAction Current = Order.ListRemainingStep[0];
            if (LastStep != Current || Vector3.DistanceSquared(Now, LastFeet) > 1f || Vector3.DistanceSquared(Staff, LastStaffFeet) > 1f)
            {
                LastStep = Current;
                LastFeet = Now;
                LastStaffFeet = Staff;
                Idle = 0d;
            }
            else
            {
                Idle += Seconds;
                if (Idle >= 30d)
                {
                    Fail(Status.Substring(Prefix().Length) + " No progress for thirty seconds.");
                }
            }
        }

        static void EndOrder(PlayerCharacter Person, AIObjective Objective)
        {
            if (Objective == null)
            {
                return;
            }
            if (Person.Orders.TopObjective() == Objective)
            {
                Person.Orders.PopTopObjective();
            }
            else
            {
                Person.Orders.ListAIObjective.Remove(Objective);
            }
        }

        void ReleaseServer()
        {
            if (Purchase == null)
            {
                return;
            }
            EndOrder(Purchase.Server, Purchase.ServiceOrder);
            if (ServerMap != null && Purchase.ServiceOrder != null && Purchase.Server.Orders.TopObjective() == null && TownLife.CanPlace(Purchase.Server))
            {
                ServerMap.Adopt(Purchase.Server);
                Purchase.Server.Movement.SetPosition(ServerFeet);
                Purchase.Server.RotationMatrix = ServerFacing;
            }
            ServerMap = null;
        }

        internal void Stop()
        {
            EndOrder(Patron, Order);
            Order = null;
            ReleaseServer();
            if (Purchase != null && (!Passed || BatchRun) && Purchase.Handoff != null && Purchase.Handoff.Transferred && (Drink == null || !Drink.Consumed))
            {
                ItemInfo Gift = Purchase.Handoff.Gift;
                if (Purchase.Server.Inventory.CanAddItem(Gift) && Patron.Inventory.RemoveCarried(Gift))
                {
                    Purchase.Server.Inventory.AddItem(Gift);
                }
            }
        }
    }
}
