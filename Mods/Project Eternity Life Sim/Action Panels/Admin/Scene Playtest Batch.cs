using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class ScenePlaytestResult
    {
        internal enum Outcomes { CouldNotStart, Failed, Passed }
        internal readonly PlaytestRecorder Recorder;

        internal ScenePlaytestResult()
        {
            Recorder = new PlaytestRecorder();
        }

        internal Outcomes Outcome;
        internal string Reason;
        internal SceneRouteProp Blocker;
        internal Vector3 WorldPoint;
        internal int Floor;

        internal string Label()
        {
            switch (Outcome)
            {
                case Outcomes.Passed:
                    return "Passed";

                case Outcomes.Failed:
                    return "Failed";

                default:
                    return "Couldn't start";
            }
        }
    }

    public sealed class PlaytestReturn
    {
        readonly PlayerCharacter Person;
        readonly MapInfo OriginalMap;
        readonly Vector3 OriginalFeet;
        readonly Matrix OriginalFacing;
        readonly SeatMotion.Target OriginalSeat;

        public PlaytestReturn(PlayerCharacter Walker)
        {
            Person = Walker;
            OriginalMap = Walker.SharedMapContex.CurrentMapInfo;
            OriginalFeet = Walker.Position;
            OriginalFacing = Walker.RotationMatrix;
            OriginalSeat = Walker.Movement.Seating.Chair;
        }

        public bool Holds(PlayerCharacter Walker)
        {
            return Person == Walker;
        }

        public void Restore(AIObjective Order)
        {
            if (Person != null && OriginalMap != null && TownLife.CanPlace(Person))
            {
                if (Order != null && Person.Orders.TopObjective() == Order)
                {
                    Person.Orders.PopTopObjective();
                }
                else if (Order != null)
                {
                    Person.Orders.ListAIObjective.Remove(Order);
                }
                if (Person.Movement.Seating.Active)
                {
                    Person.Movement.Seating.Cancel(Person);
                }
                OriginalMap.Adopt(Person);
                Person.Movement.SetPosition(OriginalFeet);
                Person.RotationMatrix = OriginalFacing;
                if (OriginalSeat != null && OriginalSeat.Present())
                {
                    Person.Movement.Seating.BeginSit(Person, OriginalSeat);
                    Person.Movement.Seating.Advance(Person, 1.6f);
                }
            }
        }
    }

    internal sealed class ScenePlaytestBatch
    {
        readonly Dictionary<SavedNpcPlaytest, ScenePlaytestResult> DicResults;
        readonly Queue<SavedNpcPlaytest> QueueTests;
        internal SavedNpcPlaytest Current { get; private set; }
        internal SavedNpcPlaytest Inspected;
        internal bool RunningAll { get; private set; }
        readonly List<PlaytestReturn> ListReturns;
        readonly HashSet<string> SetParticipants;
        NavMapGameManager ActiveMap;
        AIObjective Order;
        int Revision;
        int Count;
        int Passed;
        int Failed;
        int Unavailable;

        internal ScenePlaytestBatch()
        {
            DicResults = new Dictionary<SavedNpcPlaytest, ScenePlaytestResult>();
            QueueTests = new Queue<SavedNpcPlaytest>();
            ListReturns = new List<PlaytestReturn>();
            SetParticipants = new HashSet<string>();
        }

        internal string Progress()
        {
            return "Playtest " + (Count - QueueTests.Count) + "/" + Count + " - " + Current.Name + ". ";
        }

        internal string Row(SavedNpcPlaytest Test)
        {
            if (Test == Current)
            {
                return "Running / " + Test.Name;
            }
            if (DicResults.TryGetValue(Test, out ScenePlaytestResult Result))
            {
                return Result.Label() + " / " + Test.Name;
            }
            if (RunningAll && QueueTests.Contains(Test))
            {
                return "Queued / " + Test.Name;
            }
            return "Run / " + Test.Name;
        }

        internal void ForgetResult(SavedNpcPlaytest Test)
        {
            DicResults.Remove(Test);
        }

        internal ScenePlaytestResult ResultOf(SavedNpcPlaytest Test)
        {
            DicResults.TryGetValue(Test, out ScenePlaytestResult Result);
            return Result;
        }

        internal void Begin(SceneRoute Route, NavMapGameManager Manager, int EditRevision, SavedNpcPlaytest Single, IList<SavedNpcPlaytest> Nearby = null)
        {
            Cancel(Route);
            Revision = EditRevision;
            RunningAll = Single == null;
            if (RunningAll)
            {
                IList<SavedNpcPlaytest> SelectedTests = Nearby;
                if (Nearby == null)
                {
                    DicResults.Clear();
                    SelectedTests = WorldStream.Slot.Playtests;
                }
                ActiveMap = Manager;
                Manager.ListPlaytestBatches.Add(this);
                Count = SelectedTests.Count;
                Passed = 0;
                Failed = 0;
                Unavailable = 0;
                foreach (SavedNpcPlaytest Test in SelectedTests)
                {
                    SetParticipants.Add(Test.PersonKey);
                    foreach (PlaytestStart Partner in Test.ListPartners)
                    {
                        SetParticipants.Add(Partner.PersonKey);
                    }
                    DicResults.Remove(Test);
                    QueueTests.Enqueue(Test);
                }
            }
            else
            {
                // A single run also keeps its participants out of idle goals, so a rerun starts like the first run.
                ActiveMap = Manager;
                Manager.ListPlaytestBatches.Add(this);
                SetParticipants.Add(Single.PersonKey);
                foreach (PlaytestStart Partner in Single.ListPartners)
                {
                    SetParticipants.Add(Partner.PersonKey);
                }
                DicResults.Remove(Single);
                QueueTests.Enqueue(Single);
            }
            Next(Route, Manager);
        }

        internal bool IncludesParticipant(string Key)
        {
            return SetParticipants.Contains(Key);
        }

        void ReleaseParticipants()
        {
            if (ActiveMap != null)
            {
                ActiveMap.ListPlaytestBatches.Remove(this);
                ActiveMap = null;
            }
            SetParticipants.Clear();
        }

        void Next(SceneRoute Route, NavMapGameManager Manager)
        {
            if (QueueTests.Count == 0)
            {
                ReleaseParticipants();
                Current = null;
                RunningAll = false;
                return;
            }
            Current = QueueTests.Dequeue();
            Route.Replay(Current, Manager, Revision, this);
            Order = Route.TestOrder;
        }

        // Keeps where a participant or a spawned bystander stood. A batch puts them back after each test; a single run keeps them where
        // the run left them until it is stopped, restarted or replaced.
        internal void Remember(PlayerCharacter Walker)
        {
            foreach (PlaytestReturn Member in ListReturns)
            {
                if (Member.Holds(Walker))
                {
                    return;
                }
            }
            ListReturns.Add(new PlaytestReturn(Walker));
        }

        void ReturnPerson()
        {
            foreach (PlaytestReturn Member in ListReturns)
            {
                Member.Restore(Order);
                Order = null;
            }
            ListReturns.Clear();
            Order = null;
        }

        internal bool Advance(SceneRoute Route, NavMapGameManager Manager, int EditRevision)
        {
            if (Current == null)
            {
                return false;
            }
            if (Revision != EditRevision || Route.Report == null)
            {
                Cancel(Route);
                return true;
            }
            if (Route.Mode == SceneRoute.Modes.Running || Route.Diagnostics.Checking)
            {
                return false;
            }
            ScenePlaytestResult Result = Route.Report;
            Result.Reason = Route.Status;
            Result.Blocker = Route.Diagnostics.Blocker;
            if (Result.Blocker != null)
            {
                MapInfo Map = Result.Blocker.Map;
                FurnitureItem Piece = Result.Blocker.Piece;
                Result.WorldPoint = ChunkOrigin.ModelWorld(ChunkOrigin.PieceToChunk(Map, Piece, Piece.Position), ChunkOrigin.Shift(Map));
                Result.Floor = Piece.Floor;
            }
            Result.Recorder.Finish(Current, Result);
            Route.Status = Result.Reason;
            DicResults[Current] = Result;
            if (RunningAll)
            {
                switch (Result.Outcome)
                {
                    case ScenePlaytestResult.Outcomes.Passed:
                        Passed++;
                        break;

                    case ScenePlaytestResult.Outcomes.Failed:
                        Failed++;
                        break;

                    default:
                        Unavailable++;
                        break;
                }
                if (QueueTests.Count == 0)
                {
                    Route.Status = "Playtests complete. " + Passed + " passed, " + Failed + " failed, " + Unavailable + " couldn't start.";
                }
            }
            if (RunningAll)
            {
                ReturnPerson();
            }
            Next(Route, Manager);
            return true;
        }

        internal void Cancel(SceneRoute Route)
        {
            if (Current != null)
            {
                Route.Stop();
            }
            ReturnPerson();
            ReleaseParticipants();
            QueueTests.Clear();
            Current = null;
            Inspected = null;
            RunningAll = false;
        }
    }
}
