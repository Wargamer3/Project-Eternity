using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class SceneRoute
    {
        internal enum Modes { Off, Start, Ground, Seat, Result, Running, Finished }

        internal const string Tool = "Test NPC route";
        internal const string ClearTool = "Clear route";
        internal Modes Mode;
        internal readonly SceneRouteDiagnostics Diagnostics;
        internal bool ShowSolids;
        internal string Status;
        readonly List<List<Vector3>> ListLines;
        readonly List<BoxVolume> ListSolids;
        MapInfo StartMap;
        MapInfo SeatMap;
        FurnitureItem Chair;
        Vector3 StartPoint;
        PlayerCharacter StartPerson;
        double SecondsSinceCheck;
        Vector3 Approach;
        bool HasApproach;
        int Revision;
        AIObjective RunOrder;
        AutomatedAction LastStep;
        string StepName;
        Vector3 LastProgress;
        double StillSeconds;
        double WaitingSeconds;
        SceneRouteMark Failure;
        internal bool Following;
        internal bool Reachable;
        internal PlayerCharacter RunPerson
        {
            get { return StartPerson; }
        }
        readonly List<LivePlaytestStop> LiveStops = new List<LivePlaytestStop>();
        internal const string AleGoal = "Order ale";
        readonly List<PlaytestStepRunner> ListRunners;
        readonly PlaytestPeriod Period;
        string PlaytestName;
        internal ScenePlaytestResult Report { get; private set; }
        internal AIObjective TestOrder { get { return RunOrder; } }
        internal bool CanSave
        {
            get { return CanRun && Mode == Modes.Result && StartPerson.SharedMapContex.User == null && !string.IsNullOrEmpty(SavedNpcPlaytest.Key(StartPerson)); }
        }

        internal SavedNpcPlaytest Capture(string Name)
        {
            if (!CanSave)
            {
                return null;
            }
            SavedNpcPlaytest Test = new SavedNpcPlaytest { Name = Name, PersonName = StartPerson.Name,
                PersonKey = SavedNpcPlaytest.Key(StartPerson), StartX = StartMap.ChunkX, StartZ = StartMap.ChunkZ, Feet = StartPoint };
            string Role = "Sit";
            if (TavernLife.ServesDrinks(Chair.Interaction))
            {
                Role = AleGoal;
            }
            Test.Goal = PlaytestStop.From(Role, Chair, SeatMap, Vector3.Zero);
            Test.Goal.BindFurniture(Chair, SeatMap);
            Test.ListSteps = PlaytestStep.ForGoal(Test.Goal);
            Test.CapturePeriod(StartPerson.SharedMapContex.RootMapContainer.Clock);
            Diagnostics.CaptureStops(Test);
            return Test;
        }

        internal void Replay(SavedNpcPlaytest Test, NavMapGameManager Manager, int EditRevision, ScenePlaytestBatch Batch)
        {
            Clear();
            Period.Apply(Manager.Clock, Test);
            Report = new ScenePlaytestResult();
            Report.WorldPoint = new Vector3(Test.StartX * WorldStream.Slot.ChunkSize + Test.Feet.X, Test.Feet.Z, Test.StartZ * WorldStream.Slot.ChunkSize + Test.Feet.Y);
            Mode = Modes.Finished;
            MapInfo Home = WorldStream.ChunkAt(Test.StartX, Test.StartZ, true);
            if (Home == null)
            {
                Status = Test.Name + " failed. The start chunk is unavailable.";
                return;
            }
            Manager.AwakeMap(Home);
            WorldStream.ChunkAt(Test.Goal.ChunkX, Test.Goal.ChunkZ, true);
            PlayerCharacter Person = Test.FindPerson(Manager);
            if (Person == null || !TownLife.CanPlace(Person))
            {
                Status = Test.Name + " failed. " + Test.PersonName + " is unavailable for a playtest.";
                return;
            }
            if (!Test.UsesRecordedSeatRoute())
            {
                string Error = PlaytestStep.Validate(Test.ListSteps);
                if (Error.Length > 0)
                {
                    Status = Error;
                    return;
                }
                List<MapInfo> ListStarts = new List<MapInfo> { Home };
                ListRunners.Add(new PlaytestStepRunner(Person, Test, Batch.RunningAll));
                foreach (PlaytestStart Partner in Test.ListPartners)
                {
                    MapInfo Start = WorldStream.ChunkAt(Partner.StartX, Partner.StartZ, true);
                    if (Start != null)
                    {
                        Manager.AwakeMap(Start);
                    }
                    PlayerCharacter Companion = Partner.FindPerson(Manager);
                    if (Start == null || !TownLife.CanPlace(Companion) || ListRunners.Exists(Runner => Runner.Patron == Companion))
                    {
                        Status = Partner.PersonName + " or their starting position is unavailable.";
                        ListRunners.Clear();
                        return;
                    }
                    ListStarts.Add(Start);
                    ListRunners.Add(new PlaytestStepRunner(Companion, Test, Batch.RunningAll));
                }
                PlaceAtStart(Test, Home, Person, Batch);
                for (int P = 0; P < Test.ListPartners.Count; P++)
                {
                    PlaytestStepRunner Partner = ListRunners[P + 1];
                    PlaceParticipant(Test.ListPartners[P], ListStarts[P + 1], Partner.Patron, Batch);
                }
                PlaytestName = Test.Name;
                Mode = Modes.Running;
                foreach (PlaytestStepRunner Runner in ListRunners)
                {
                    Runner.Recorder = Report.Recorder;
                    Runner.Start();
                }
                WatchSteps(0d);
                return;
            }
            MapInfo Destination = WorldStream.ChunkAt(Test.Goal.ChunkX, Test.Goal.ChunkZ, true);
            if (Home == null || Destination == null)
            {
                Status = Test.Name + " failed. The start or destination chunk is unavailable.";
                return;
            }
            Manager.AwakeMap(Destination);
            FurnitureItem Target = Test.Goal.Resolve(Destination) as FurnitureItem;
            bool ServeAle = Test.Goal.Role == AleGoal;
            if (Target == null || (ServeAle && !TavernLife.ServesDrinks(Target.Interaction)) || (!ServeAle && !FurnitureUse.IsSeat(Target)))
            {
                Report.WorldPoint = Test.Goal.Location(Destination);
                Status = Test.Name + " failed. Missing seat: " + Test.Goal.Label + ".";
                if (ServeAle)
                {
                    Status = Test.Name + " failed. Reaching the bar - missing counter " + Test.Goal.Label + ".";
                }
                return;
            }
            Dictionary<FurnitureItem, MapInfo> Close = new Dictionary<FurnitureItem, MapInfo>();
            foreach (PlaytestStop Stop in Test.Stops)
            {
                MapInfo Chunk = WorldStream.ChunkAt(Stop.ChunkX, Stop.ChunkZ, true);
                PlacedPiece Piece = null;
                if (Chunk != null)
                {
                    Piece = Stop.Resolve(Chunk);
                }
                if (Piece == null)
                {
                    Report.Outcome = ScenePlaytestResult.Outcomes.Failed;
                    Report.WorldPoint = CursorGround.From(Stop.First);
                    Status = Test.Name + " failed. Missing " + Stop.Label + " on the saved route.";
                    return;
                }
                LiveStops.Add(new LivePlaytestStop { Saved = Stop, Piece = Piece, Map = Chunk });
                if (Stop.Role == "Open" && Piece is FurnitureItem Door)
                {
                    if (!BuiltDoor.CanResetClosed(Chunk, Door, out FurnitureItem Other))
                    {
                        Report.WorldPoint = Stop.Location(Chunk);
                        Report.Floor = Piece.Floor;
                        Status = Test.Name + " failed. Cannot reset " + Stop.Label + " while its swing is obstructed.";
                        return;
                    }
                    Close[Door] = Chunk;
                    if (Other != null)
                    {
                        Close[Other] = Chunk;
                    }
                }
            }
            foreach (KeyValuePair<FurnitureItem, MapInfo> Entry in Close)
            {
                if (Entry.Key.Open)
                {
                    Entry.Key.Open = false;
                    Entry.Key.Moved();
                    BuildingZones.Refresh(Entry.Value);
                }
            }
            PlaceAtStart(Test, Home, Person, Batch);
            SetDestination(Target, Destination, Manager, EditRevision);
            PlaytestName = Test.Name;
            Report.WorldPoint = ChunkOrigin.ModelWorld(ChunkOrigin.PieceToChunk(Destination, Target, Target.Position), ChunkOrigin.Shift(Destination));
            Report.Floor = Target.Floor;
            if (Reachable)
            {
                StartOrder(Batch.RunningAll);
            }
            else
            {
                Mode = Modes.Finished;
                Report.Outcome = ScenePlaytestResult.Outcomes.Failed;
                Status = Test.Name + " failed. " + Status;
            }
        }

        void PlaceAtStart(SavedNpcPlaytest Test, MapInfo Home, PlayerCharacter Person, ScenePlaytestBatch Batch)
        {
            PlaceParticipant(Test, Home, Person, Batch);
            PickPerson(Person, Home);
        }

        // Puts a participant at their recorded start with nothing left from before the run: no orders, seat or reservation.
        void PlaceParticipant(PlaytestStart Start, MapInfo Home, PlayerCharacter Person, ScenePlaytestBatch Batch)
        {
            Batch.Remember(Person);
            while (Person.Orders.TopObjective() != null)
            {
                Person.Orders.PopTopObjective();
            }
            if (Person.Movement.Seating.Active)
            {
                Person.Movement.Seating.Cancel(Person);
            }
            Person.Orders.ReleaseFurnitureReservations();
            Home.Adopt(Person);
            Person.Movement.SetPosition(Start.Feet);
            Report.Recorder.Start(Person);
        }

        internal bool CanRun
        {
            get { return PlaytestName == null && StartPerson != null && (Mode == Modes.Result || Mode == Modes.Finished) && Reachable; }
        }

        internal SceneRoute()
        {
            ListRunners = new List<PlaytestStepRunner>();
            Diagnostics = new SceneRouteDiagnostics();
            ListLines = new List<List<Vector3>>();
            ListSolids = new List<BoxVolume>();
            Period = new PlaytestPeriod();
        }

        // Moves the clock by whole hours while a run plays. Clearing the route gives the world its own hour back.
        internal void ShiftHour(WorldClock Clock, int Hours)
        {
            Period.ShiftHour(Clock, Hours);
        }

        internal void Begin()
        {
            Clear();
            Mode = Modes.Start;
            Status = "Click a character to start at their feet, or choose Pick ground.";
        }

        internal void Clear()
        {
            Period.Release();
            Stop();
            ListRunners.Clear();
            PlaytestName = null;
            Report = null;
            LiveStops.Clear();
            Failure = null;
            Reachable = false;
            Diagnostics.Clear();
            Mode = Modes.Off;
            StartMap = null;
            StartPerson = null;
            SecondsSinceCheck = 0d;
            SeatMap = null;
            Chair = null;
            HasApproach = false;
            ListLines.Clear();
            ListSolids.Clear();
            Status = "";
        }

        internal void PickPerson(PlayerCharacter Person, MapInfo Map)
        {
            StartPerson = Person;
            SetStart(Map, Person.Position);
        }

        internal void PickStart(ChunkSurfaceHit Hit)
        {
            if (Hit.Normal.Y < .5f || Hit.Furniture != null)
            {
                Status = "Pick the ground, a floor or a landing.";
                return;
            }
            SetStart(Hit.Chunk, CursorGround.From(Hit.LocalPosition));
        }

        void SetStart(MapInfo Map, Vector3 Feet)
        {
            StartMap = Map;
            StartPoint = Feet;
            Mode = Modes.Seat;
            Status = "Pick a chair to test sitting, or a tavern bar counter to order and drink an ale.";
        }

        internal void PickDestination(FurnitureItem Furniture, MapInfo Map, NavMapGameManager Manager, int EditRevision)
        {
            if (Mode == Modes.Running)
            {
                return;
            }
            if (Furniture == null || (!FurnitureUse.IsSeat(Furniture) && !TavernLife.ServesDrinks(Furniture.Interaction)))
            {
                if (Mode != Modes.Result && Mode != Modes.Finished)
                {
                    Status = "Pick a chair, bench or tavern bar counter.";
                }
                return;
            }
            ListRunners.Clear();
            PlaytestName = null;
            Report = null;
            LiveStops.Clear();
            SetDestination(Furniture, Map, Manager, EditRevision);
        }

        void SetDestination(FurnitureItem Furniture, MapInfo Map, NavMapGameManager Manager, int EditRevision)
        {
            UpdatePersonStart();
            if (StartMap == null)
            {
                return;
            }
            Failure = null;
            SeatMap = Map;
            Chair = Furniture;
            Mode = Modes.Result;
            Check(Manager, EditRevision);
        }

        bool UpdatePersonStart()
        {
            if (StartPerson == null)
            {
                return false;
            }
            MapInfo Home = StartPerson.Movement.ResidentChunk;
            if (Home == null)
            {
                Home = StartMap;
            }
            if (Home == null || !Home.People.Contains(StartPerson) || StartPerson.Life.Away.Busy)
            {
                Begin();
                Status = "That character is no longer here. Pick another character.";
                return false;
            }
            bool Moved = Home != StartMap || StartPerson.Position != StartPoint;
            StartMap = Home;
            StartPoint = StartPerson.Position;
            return Moved;
        }

        internal void Refresh(NavMapGameManager Manager, int EditRevision, double ElapsedSeconds)
        {
            if (Mode == Modes.Running)
            {
                if (Report != null)
                {
                    Report.Recorder.Advance(ElapsedSeconds);
                }
                WatchRun(ElapsedSeconds);
                return;
            }
            if (Mode == Modes.Finished && PlaytestName != null && Diagnostics.Checking)
            {
                string Reason = "";
                Diagnostics.Advance(SeatMap, ref Reason);
                if (Reason.Length > 0)
                {
                    if (ListRunners.Count > 0)
                    {
                        Status += " " + Reason;
                    }
                    else
                    {
                        Status = PlaytestName + " failed. " + Reason;
                    }
                }
                return;
            }
            if (Mode == Modes.Seat)
            {
                UpdatePersonStart();
            }
            if (Mode == Modes.Result)
            {
                SecondsSinceCheck += ElapsedSeconds;
                if (EditRevision != Revision || (SecondsSinceCheck >= .5d && UpdatePersonStart()))
                {
                    if (Mode == Modes.Result)
                    {
                        Check(Manager, EditRevision);
                    }
                }
                Diagnostics.Advance(SeatMap, ref Status);
            }
        }

        internal void Run()
        {
            if (!CanRun)
            {
                return;
            }
            StartOrder(false);
        }

        void StartOrder(bool BatchRun)
        {
            UpdatePersonStart();
            if (StartPerson == null || !LifeKnowledge.FurniturePresent(SeatMap, Chair))
            {
                Status = "The character or seat is unavailable.";
                return;
            }
            if (StartPerson.Combat.CombatEncounter != null)
            {
                Status = "Finish the encounter before running this route.";
                return;
            }
            Failure = null;
            if (TavernLife.ServesDrinks(Chair.Interaction))
            {
                PlaytestStop Counter = PlaytestStop.From(AleGoal, Chair, SeatMap, Vector3.Zero);
                SavedNpcPlaytest Preview = new SavedNpcPlaytest { Goal = Counter, ListSteps = PlaytestStep.ForGoal(Counter) };
                Preview.ListSteps[0].Picked = Chair;
                ListRunners.Clear();
                PlaytestStepRunner Runner = new PlaytestStepRunner(StartPerson, Preview, BatchRun);
                ListRunners.Add(Runner);
                Runner.Start();
                Mode = Modes.Running;
                WatchSteps(0d);
                return;
            }
            if (DrinkAleAction.SeatedAt(StartPerson, Chair))
            {
                Mode = Modes.Finished;
                Status = StartPerson.Name + " is already seated on " + Chair.Interaction + ".";
                return;
            }
            if (!SitInteraction.QueueSit(StartPerson, Chair, SeatMap))
            {
                Mode = Modes.Finished;
                MarkFailure("Cannot start the route to " + Chair.Interaction);
                return;
            }
            if (Report != null)
            {
                Report.Outcome = ScenePlaytestResult.Outcomes.Failed;
            }
            WaitingSeconds = 0d;
            RunOrder = StartPerson.Orders.TopObjective();
            Mode = Modes.Running;
            StepName = "Starting route";
            LastStep = null;
            WatchRun(0d);
        }

        internal void Stop()
        {
            if (ListRunners.Count > 0 && Mode == Modes.Running)
            {
                foreach (PlaytestStepRunner Runner in ListRunners)
                {
                    Runner.Stop();
                }
                ListRunners.Clear();
                RunOrder = null;
                Following = false;
                Mode = Modes.Finished;
                Status = "Playtest stopped.";
                return;
            }
            if (RunOrder == null)
            {
                return;
            }
            ReleaseOrder();
            Mode = Modes.Finished;
            Status = "Stopped during " + StepName + ".";
        }

        void ReleaseOrder()
        {
            CharacterOrders Orders = StartPerson.Orders;
            if (Orders.TopObjective() == RunOrder)
            {
                Orders.PopTopObjective();
            }
            else
            {
                Orders.ListAIObjective.Remove(RunOrder);
            }
            RunOrder = null;
            LastStep = null;
            Following = false;
        }

        Vector3 PersonWorldPosition()
        {
            return StartPerson.Position + CursorGround.From(ChunkOrigin.Shift(StartPerson.SharedMapContex.CurrentMapInfo));
        }

        void MarkFailure(string Reason)
        {
            MarkFailure(Reason, StartPerson);
        }

        void MarkFailure(string Reason, PlayerCharacter Person)
        {
            MapInfo Home = Person.SharedMapContex.CurrentMapInfo;
            Failure = new SceneRouteMark(Reason, Person.Position + CursorGround.From(ChunkOrigin.Shift(Home)), Color.OrangeRed);
            if (Report != null)
            {
                Report.WorldPoint = CursorGround.From(Failure.Position);
                Report.Floor = ActionPanelLifeCursor.FloorUnder(Home, Person.Position);
            }
            Status = Reason + ".";
        }

        void WatchSteps(double ElapsedSeconds)
        {
            bool Complete = true;
            PlaytestStepRunner FailureRun = null;
            List<string> ListStatus = new List<string>();
            foreach (PlaytestStepRunner Runner in ListRunners)
            {
                Runner.Advance(ElapsedSeconds);
                Complete &= Runner.Finished;
                string Progress = Runner.Status;
                if (ListRunners.Count > 1 && !Runner.Passed)
                {
                    Progress = Runner.Patron.Name + ": " + Progress;
                }
                ListStatus.Add(Progress);
                if (Runner.Finished && !Runner.Passed)
                {
                    FailureRun = Runner;
                    break;
                }
            }
            RunOrder = ListRunners[0].Order;
            Status = string.Join(" | ", ListStatus);
            if (!Complete && FailureRun == null)
            {
                return;
            }
            string Reason = "";
            if (FailureRun != null)
            {
                Reason = FailureRun.Status;
            }
            else
            {
                FailureRun = SharedSeatFailure(out Reason);
            }
            if (FailureRun != null)
            {
                MarkFailure(FailureRun.Patron.Name + ": " + Reason.TrimEnd('.'), FailureRun.Patron);
                if (Report != null)
                {
                    Report.Outcome = ScenePlaytestResult.Outcomes.Failed;
                    FailureRun.CheckBlockedTravel(Diagnostics);
                }
            }
            else if (Report != null)
            {
                Report.Floor = ListRunners[0].Floor;
                Report.WorldPoint = ListRunners[0].Focus;
                Report.Outcome = ScenePlaytestResult.Outcomes.Passed;
            }
            foreach (PlaytestStepRunner Runner in ListRunners)
            {
                Runner.Stop();
            }
            Following = false;
            RunOrder = null;
            Mode = Modes.Finished;
        }

        PlaytestStepRunner SharedSeatFailure(out string Reason)
        {
            for (int R = 1; R < ListRunners.Count; R++)
            {
                PlaytestStepRunner Member = ListRunners[R];
                foreach (KeyValuePair<int, SeatMotion.Target> Used in Member.DicSeats)
                {
                    for (int P = 0; P < R; P++)
                    {
                        if (!ListRunners[P].DicSeats.TryGetValue(Used.Key, out SeatMotion.Target Other) || Used.Value.Furniture != Other.Furniture)
                        {
                            continue;
                        }
                        Vector3 Position = ChunkOrigin.Rebase(Other.Point, Other.Map, Used.Value.Map);
                        if (Vector3.DistanceSquared(Position, Used.Value.Point) < 1f)
                        {
                            Reason = "used the same seat as " + ListRunners[P].Patron.Name + " at step " + (Used.Key + 1);
                            return Member;
                        }
                    }
                }
            }
            Reason = "";
            return null;
        }

        void WatchRun(double ElapsedSeconds)
        {
            if (ListRunners.Count > 0)
            {
                WatchSteps(ElapsedSeconds);
                return;
            }
            if (PlaytestName != null)
            {
                Vector3 Feet = PersonWorldPosition();
                foreach (LivePlaytestStop Stop in LiveStops)
                {
                    if (Stop.Piece is FurnitureItem || !StartPerson.Movement.Swimming.Active)
                    {
                        Stop.Observe(Feet, LastStep);
                    }
                }
            }
            if (DrinkAleAction.SeatedAt(StartPerson, Chair))
            {
                // The sit order owns its normal completion and the resulting seat.
                RunOrder = null;
                Following = false;
                Mode = Modes.Finished;
                Status = StartPerson.Name + " sat on " + Chair.Interaction + ".";
                if (PlaytestName != null)
                {
                    Report.Recorder.Seated(StartPerson);
                    foreach (LivePlaytestStop Stop in LiveStops)
                    {
                        if (!Stop.Passed)
                        {
                            MarkFailure(PlaytestName + " failed at " + Stop.Saved.Role + " - " + Stop.Saved.Label);
                            Report.WorldPoint = Stop.Saved.Location(Stop.Map);
                            Report.Floor = Stop.Piece.Floor;
                            return;
                        }
                    }
                    Report.Outcome = ScenePlaytestResult.Outcomes.Passed;
                    Status = PlaytestName + " passed. " + Status;
                }
                return;
            }
            CharacterOrders Orders = StartPerson.Orders;
            if (!LifeKnowledge.FurniturePresent(SeatMap, Chair) || StartPerson.Life.Away.Busy || !Orders.ListAIObjective.Contains(RunOrder))
            {
                MarkFailure("Route ended during " + StepName);
            }
            else if (Orders.TopObjective() != RunOrder)
            {
                WaitingSeconds += ElapsedSeconds;
                if (Report == null || WaitingSeconds < 30d)
                {
                    Status = "Waiting for " + Orders.CurrentGoal + ".";
                    return;
                }
                MarkFailure("NPC was occupied with " + Orders.CurrentGoal + " for thirty seconds");
            }
            else
            {
                WaitingSeconds = 0d;
                if (LastStep is FollowPath Previous && Previous.Failed)
                {
                    MarkFailure("Path failed during " + StepName);
                }
                else if (RunOrder.ListRemainingStep.Count == 0)
                {
                    MarkFailure("Seat was not reached during " + StepName);
                }
                else
                {
                    AutomatedAction Step = RunOrder.ListRemainingStep[0];
                    Vector3 Point = PersonWorldPosition();
                    if (LastStep != Step || Vector3.DistanceSquared(LastProgress, Point) >= 1f)
                    {
                        StillSeconds = 0d;
                        LastProgress = Point;
                    }
                    else if (Step is FollowPath)
                    {
                        StillSeconds += ElapsedSeconds;
                    }
                    LastStep = Step;
                    StepName = Step.ActionName;
                    if (Step is SwingBuiltDoorAction Door)
                    {
                        StepName = "opening " + Door.FurnitureTarget.Interaction;
                    }
                    else if (Step is FollowPath Path)
                    {
                        string Destination = Chair.Interaction;
                        if (RunOrder.ListRemainingStep.Count > 1 && RunOrder.ListRemainingStep[1] is SwingBuiltDoorAction NextDoor)
                        {
                            Destination = NextDoor.FurnitureTarget.Interaction;
                        }
                        StepName = "walking to " + Destination;
                        if (Path.Active is GroundController Ground && Path.SegmentIndex < Path.Segments.Count)
                        {
                            int Count = Path.Segments[Path.SegmentIndex].Polyline.Count;
                            StepName += " (waypoint " + Math.Min(Count, Ground.WaypointIndex + 1) + "/" + Count + ")";
                        }
                    }
                    if (StillSeconds < 8d)
                    {
                        Status = StartPerson.Name + " - " + StepName;
                        return;
                    }
                    MarkFailure("No walking progress for eight seconds during " + StepName);
                }
            }
            ReleaseOrder();
            Mode = Modes.Finished;
        }

        void Check(NavMapGameManager Manager, int EditRevision)
        {
            Diagnostics.Clear();
            SecondsSinceCheck = 0d;
            Revision = EditRevision;
            HasApproach = false;
            Reachable = false;
            ListLines.Clear();
            ListSolids.Clear();
            if (!WorldStream.ByCoord.ContainsValue(StartMap) || !WorldStream.ByCoord.ContainsValue(SeatMap) || !LifeKnowledge.FurniturePresent(SeatMap, Chair))
            {
                Status = "The start or chair is unavailable.";
                return;
            }
            if (TavernLife.ServesDrinks(Chair.Interaction))
            {
                Reachable = StartPerson != null;
                Status = "Order ale at " + Chair.Interaction + ", take it to a free tavern seat and drink it.";
                if (!Reachable)
                {
                    Status = "Pick an NPC to test drink service.";
                }
                HasApproach = true;
                Approach = ChunkOrigin.Rebase(ChunkOrigin.PieceToChunk(SeatMap, Chair, Chair.Position), SeatMap, StartMap);
                return;
            }
            PlayerCharacter Walker = StartPerson;
            if (Walker == null)
            {
                Walker = new PlayerCharacter(Manager, StartMap, StartPoint);
            }
            List<AutomatedAction> ListPlan = SitInteraction.BuildSeatPlan(Walker, Chair, SeatMap, false, out SeatMotion.Target Seat);
            Reachable = ListPlan != null;
            Vector3 LocalChair = ChunkOrigin.PieceToChunk(SeatMap, Chair, Chair.Position);
            Vector3 End = ChunkOrigin.Rebase(LocalChair, SeatMap, StartMap);
            if (Seat != null)
            {
                HasApproach = true;
                Approach = ChunkOrigin.Rebase(Seat.Approach(), Seat.Map, StartMap);
                End = Approach;
            }
            float Pad = 32f;
            float Left = Math.Min(StartPoint.X, End.X) - Pad;
            float Back = Math.Min(StartPoint.Y, End.Y) - Pad;
            float Right = Math.Max(StartPoint.X, End.X) + Pad;
            float Front = Math.Max(StartPoint.Y, End.Y) + Pad;
            bool Streaming = false;
            if (ListPlan == null)
            {
                Status = Chair.Interaction + " is unreachable from this start.";
                if (Seat == null)
                {
                    Status = "Every seat is occupied or reserved.";
                }
            }
            else
            {
                foreach (AutomatedAction Step in ListPlan)
                {
                    if (Step is RoadTripAction)
                    {
                        Streaming = true;
                    }
                    if (Step is FollowPath Travel)
                    {
                        MapInfo Frame = Travel.Frame;
                        if (Frame == null)
                        {
                            Frame = StartMap;
                        }
                        foreach (PathSegment Segment in Travel.Segments)
                        {
                            Streaming |= Segment.Trail != null || Segment.Coarse;
                            List<Vector3> ListPoints = new List<Vector3>();
                            foreach (Vector3 Waypoint in Segment.Polyline)
                            {
                                Vector3 Point = ChunkOrigin.Rebase(Waypoint, Frame, StartMap);
                                ListPoints.Add(Point);
                                Left = Math.Min(Left, Point.X - Pad);
                                Right = Math.Max(Right, Point.X + Pad);
                                Back = Math.Min(Back, Point.Y - Pad);
                                Front = Math.Max(Front, Point.Y + Pad);
                            }
                            ListLines.Add(ListPoints);
                        }
                    }
                }
            }
            if (Seat != null)
            {
                Diagnostics.Gather(StartMap, Manager.UpdatedMaps, Left, Back, Right, Front);
                if (ListPlan == null)
                {
                    Status = "No walkable route. Checking nearby props...";
                    if (StartPerson != null)
                    {
                        Walker = new PlayerCharacter(Manager, StartMap, StartPoint);
                        Walker.Movement.Body = StartPerson.Movement.Body.Copy();
                    }
                    Diagnostics.CheckProps(Walker, Seat);
                }
                else
                {
                    string Itinerary = Diagnostics.ReadPlan(ListPlan, Seat);
                    Status = "Reachable. " + Itinerary;
                    if (Streaming)
                    {
                        Status = "Long route. Further legs are planned while traveling. " + Itinerary;
                    }
                }
            }
            StructureWorld.SolidsWithin(StartMap, Left, Back, Right, Front, ListSolids);
            Vector2 Origin = StructureWorld.OriginOf(StartMap);
            foreach (MapInfo Chunk in Manager.UpdatedMaps)
            {
                if (Chunk == StartMap || !StructureWorld.RectOf(Chunk, 0f, out float MinX, out float MinY, out float MaxX, out float MaxY))
                {
                    continue;
                }
                if (MaxX >= Left + Origin.X && MinX <= Right + Origin.X && MaxY >= Back + Origin.Y && MinY <= Front + Origin.Y)
                {
                    StructureWorld.Solids(Chunk.LooseFurniture, Chunk.LooseBuildings, StructureWorld.Between(Chunk, StartMap), ListSolids);
                }
            }
            for (int S = ListSolids.Count - 1; S >= 0; S--)
            {
                BoxVolume Solid = ListSolids[S];
                float Reach = (Solid.Width + Solid.Length) * .5f;
                if (Solid.Position.X + Reach < Left || Solid.Position.X - Reach > Right || Solid.Position.Y + Reach < Back || Solid.Position.Y - Reach > Front)
                {
                    ListSolids.RemoveAt(S);
                }
            }
        }

        internal void Draw(CustomSpriteBatch Batch, Viewport Pane, Matrix Camera, Matrix Lens)
        {
            if (StartMap == null)
            {
                return;
            }
            Vector3 Offset = CursorGround.From(ChunkOrigin.Shift(StartMap));
            if (ShowSolids)
            {
                foreach (BoxVolume Solid in ListSolids)
                {
                    Vector3 Base = Solid.Position + Offset;
                    Vector3 Rise = Vector3.UnitZ * Solid.Height;
                    Vector3 Along = new Vector3(MathF.Cos(Solid.Angle), MathF.Sin(Solid.Angle), 0f) * Solid.Width * .5f;
                    Vector3 Across = new Vector3(-MathF.Sin(Solid.Angle), MathF.Cos(Solid.Angle), 0f) * Solid.Length * .5f;
                    Vector3 Previous = Base - Along - Across;
                    foreach (Vector3 Corner in new Vector3[] { Base + Along - Across, Base + Along + Across, Base - Along + Across, Base - Along - Across })
                    {
                        WorldEditorUI.WorldLine(Batch, Pane, Camera, Lens, Previous, Corner, Color.IndianRed);
                        WorldEditorUI.WorldLine(Batch, Pane, Camera, Lens, Previous + Rise, Corner + Rise, Color.IndianRed);
                        WorldEditorUI.WorldLine(Batch, Pane, Camera, Lens, Corner, Corner + Rise, Color.IndianRed);
                        Previous = Corner;
                    }
                }
            }
            Vector3 Feet = StartPoint + Offset;
            if (StartPerson != null && StartPerson.Movement.ResidentChunk != null)
            {
                Feet = StartPerson.Position + CursorGround.From(ChunkOrigin.Shift(StartPerson.Movement.ResidentChunk));
            }
            Offset.Z += 2f;
            foreach (List<Vector3> Line in ListLines)
            {
                for (int P = 1; P < Line.Count; P++)
                {
                    WorldEditorUI.WorldLine(Batch, Pane, Camera, Lens, Line[P - 1] + Offset, Line[P] + Offset, Color.LimeGreen);
                }
            }
            Diagnostics.Draw(Batch, Pane, Camera, Lens, Offset);
            if (Failure != null)
            {
                WorldEditorUI.WorldCircle(Batch, Pane, Camera, Lens, Failure.Position, PhysicsManager.CharacterRadius + 2f, Failure.Ink);
                Vector3 Pixel = WorldEditorUI.WorldPixel(Failure.Position, Pane, Camera, Lens);
                if (Pixel.Z > 0f && Pixel.Z < 1f)
                {
                    WorldEditorUI.Label(Batch, Failure.Label, Convert.ToInt32(Pixel.X) + 8, Convert.ToInt32(Pixel.Y) - 20, 270, Failure.Ink);
                }
            }
            WorldEditorUI.WorldCircle(Batch, Pane, Camera, Lens, Feet, PhysicsManager.CharacterRadius, Color.Cyan);
            if (HasApproach)
            {
                WorldEditorUI.WorldCircle(Batch, Pane, Camera, Lens, Approach + Offset, PhysicsManager.CharacterRadius, Color.Gold);
            }
        }
    }
}