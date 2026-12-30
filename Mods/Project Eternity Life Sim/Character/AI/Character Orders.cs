using System;
using System.IO;
using System.Text;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;
using ProjectEternity.Core.Units;
using ProjectEternity.Core.Graphics;
using static ProjectEternity.Core.Characters.Character;
using ProjectEternity.Core.Graphics.Importing;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{

    [FirstUpdateMethods(nameof(WatchCommittedPlan), nameof(UpdateOrders))]
    public sealed class CharacterOrders
    {
        private readonly PlayerCharacter Character;

        internal bool SolidStoppedMove;
        int LastObstacleStamp = -1;
        // Seconds until the route is checked again.
        double ObstacleCooldown;
        internal readonly List<Structure> ListNearStructure;
        internal readonly List<PieceGroup> ListNearPieces;
        double FurnitureRetry;
        bool WaitingForFurniture;
        public bool FurnitureUnavailable;
        public List<AutomatedAction> ListCurrentAIObjectiveStep;
        public List<AIObjective> ListAIObjective;
        public bool PassageAttemptFailed;
        public string CurrentGoal;
        public string NextGoal;//Wait until Current Goal ends

        internal CharacterOrders(PlayerCharacter Character)
        {
            this.Character = Character;
            ListNearStructure = new List<Structure>();
            ListNearPieces = new List<PieceGroup>();
            ListCurrentAIObjectiveStep = new List<AutomatedAction>();
            ListAIObjective = new List<AIObjective>();
        }

        internal void UpdateOrders(GameTime gameTime)
        {
            AIObjective Top = TopObjective();
            if (!Character.AI.AIControlled && (Top == null || !Top.IsPlayerOrder))
            {
                return;
            }
            if (!Character.FurniturePrivacy.CanContinueObjective(Top, gameTime))
            {
                return;
            }

            if (Top != null && Top.ListRemainingStep.Count > 0)
            {
                if (Character.Movement.Pickup.Active && !Character.Movement.Pickup.Owns(Top.ListRemainingStep[0]))
                {
                    return;
                }
                if (Character.Movement.BedRest.Active && Character.Movement.BedRest.Waking && !Character.Movement.BedRest.Owns(Top.ListRemainingStep[0]))
                {
                    return;
                }
                if (!PrepareFurniturePlan(Top, gameTime))
                {
                    return;
                }

                AdvanceObjectiveSteps(Top, gameTime);
            }
            else if (Top != null)
            {
                if (Top.IsStandingOrder && ListAIObjective.Count == 1)
                {
                    RefillStandingOrder(Top);
                }
                else
                {
                    PopTopObjective();
                }
            }

            if (Character.AI.AIControlled && ListAIObjective.Count == 0)
            {
                Character.AISelection.PickIdleAIGoal(gameTime);
            }
        }

        public AIObjective TopObjective()
        {
            if (ListAIObjective.Count == 0)
            {
                return null;
            }

            return ListAIObjective[ListAIObjective.Count - 1];
        }

        public AIObjective BottomObjective()
        {
            if (ListAIObjective.Count == 0)
            {
                return null;
            }

            return ListAIObjective[0];
        }

        public void CommitBottom(AIObjective Objective)
        {
            if (ListAIObjective.Count > 0)
            {
                return;
            }

            ListAIObjective.Add(Objective);
            CurrentGoal = Objective.GoalName;
            RefillSteps(Objective);
            RefreshCombatFlag();
        }

        public void PushShortTerm(AIObjective Objective)
        {
            ReleaseFurnitureReservations();
            ListAIObjective.Add(Objective);
            CurrentGoal = Objective.GoalName;
            RefillSteps(Objective);
            RefreshCombatFlag();
        }

        public void PopTopObjective()
        {
            if (ListAIObjective.Count == 0)
            {
                return;
            }

            AIObjective Removed = ListAIObjective[ListAIObjective.Count - 1];
            ReleaseFurnitureReservations();
            if (Removed.ListRemainingStep.Count > 0)
            {
                Removed.ListRemainingStep[0].OnCancel();
            }

            ListAIObjective.RemoveAt(ListAIObjective.Count - 1);
            RefreshCombatFlag();

            if (ListAIObjective.Count == 0)
            {
                CurrentGoal = null;
                ListCurrentAIObjectiveStep = new List<AutomatedAction>();
                return;
            }

            AIObjective Revealed = ListAIObjective[ListAIObjective.Count - 1];
            CurrentGoal = Revealed.GoalName;
            if (Character.AI.AIControlled || Revealed.IsPlayerOrder)
            {
                ResumeSteps(Revealed);
            }
            else
            {
                ListCurrentAIObjectiveStep = new List<AutomatedAction>();
            }
        }

        // Drops everything the character was doing, and gets it up from its seat.
        internal void EndAllOrders()
        {
            while (TopObjective() != null)
            {
                PopTopObjective();
            }

            if (Character.Movement.Seating.Active)
            {
                Character.Movement.Seating.Cancel(Character);
            }
        }

        internal void WatchCommittedPlan(GameTime gameTime)
        {
            AIObjective Top = TopObjective();
            if (!Character.AI.AIControlled && (Top == null || !Top.IsPlayerOrder))
            {
                return;
            }

            if (ListCurrentAIObjectiveStep != null && ListCurrentAIObjectiveStep.Count > 0 && ListCurrentAIObjectiveStep[0] is FollowPath Walking && Walking.Active != null)
            {
                Walking.KeepFrame();
            }

            RefreshTrackedTarget();
            RerouteAroundObstacles(gameTime);
            if (Character.AI.AIControlled)
            {
                EnforceLeash();
                Character.AI.UrgencyCooldown -= gameTime.ElapsedGameTime.TotalSeconds;
                if (Character.AI.UrgencyCooldown <= 0d)
                {
                    Character.AI.UrgencyCooldown = CharacterAI.PerceptionIntervalSeconds;
                    Character.AI.PushUrgentObjective();
                }
            }
        }

        // Looks along the route a few times each second for something that came in the way, and at once when the character bumped into it.
        void RerouteAroundObstacles(GameTime gameTime)
        {
            bool Hit = SolidStoppedMove;
            SolidStoppedMove = false;
            ObstacleCooldown -= gameTime.ElapsedGameTime.TotalSeconds;
            if (!Hit && ObstacleCooldown > 0d)
            {
                return;
            }

            ObstacleCooldown = CharacterAI.PerceptionIntervalSeconds;

            AIObjective Top = TopObjective();
            FollowPath Path;
            if (Top == null || Top.ListRemainingStep.Count == 0)
            {
                Path = null;
            }
            else
            {
                Path = Top.ListRemainingStep[0] as FollowPath;
            }
            if (Path == null || Path.Segments.Count == 0)
            {
                return;
            }

            MapInfo Here = Character.SharedMapContex.CurrentMapInfo;
            if (Here == null)
            {
                return;
            }

            bool Crosses = RouteHitsSolid(Path, Here);
            if (!Crosses && !Hit)
            {
                LastObstacleStamp = -1;
                return;
            }

            ListNearPieces.Clear();
            StructureWorld.Near(Here, 16f, ListNearStructure, ListNearPieces);
            int Stamp = StampBoxes(ListNearPieces);
            if (Stamp == LastObstacleStamp)
            {
                if (Hit)
                {
                    StopFollowing(Top, Path);
                }

                return;
            }

            Vector3 Goal;
            if (!GetPathGoal(Path, out Goal))
            {
                return;
            }

            bool Hurried = Path.Segments[Path.Segments.Count - 1].Kind == Traversal.Run;
            FollowPath Next = Character.Navigation.PlanPath(Here, Goal, Hurried);
            Next.Pace = Path.Pace;
            LastObstacleStamp = Stamp;
            if (Next.Segments.Count == 0 || RouteHitsSolid(Next, Here))
            {
                StopFollowing(Top, Path);
                return;
            }

            Path.OnCancel();
            Top.ListRemainingStep[0] = Next;
            ListCurrentAIObjectiveStep = Top.ListRemainingStep;
            Next.OnStarted();
        }

        static void StopFollowing(AIObjective Top, FollowPath Path)
        {
            Path.OnCancel();
            Top.ListRemainingStep.RemoveAt(0);
            if (Top.ListRemainingStep.Count > 0)
            {
                Top.ListRemainingStep[0].OnStarted();
            }
        }

        bool RouteHitsSolid(FollowPath Path, MapInfo Here)
        {
            int StartSegment = Path.SegmentIndex;
            if (StartSegment < 0)
            {
                StartSegment = 0;
            }

            int StartPoint = 0;
            float Nearest = float.MaxValue;
            if (StartSegment < Path.Segments.Count && Path.Segments[StartSegment].Polyline != null)
            {
                List<Vector3> ListLine = Path.Segments[StartSegment].Polyline;
                for (int L = 0; L < ListLine.Count; L++)
                {
                    float DX = ListLine[L].X - Character.Position.X;
                    float DY = ListLine[L].Y - Character.Position.Y;
                    float Dist = DX * DX + DY * DY;
                    if (Path.Segments[StartSegment].Kind == Traversal.Ladder)
                    {
                        // The entry and crest can share the same horizontal coordinates.
                        float DZ = ListLine[L].Z - Character.Position.Z;
                        Dist += DZ * DZ;
                    }
                    if (Dist < Nearest)
                    {
                        Nearest = Dist;
                        StartPoint = L;
                    }
                }
            }

            Vector3 From = Character.Position;
            for (int S = StartSegment; S < Path.Segments.Count; S++)
            {
                List<Vector3> ListLine = Path.Segments[S].Polyline;
                if (ListLine == null)
                {
                    continue;
                }

                int First;
                if (S == StartSegment)
                {
                    First = StartPoint;
                }
                else
                {
                    First = 0;
                }
                for (int L = First; L < ListLine.Count; L++)
                {
                    if (SolidBetween(Here, From, ListLine[L]))
                    {
                        return true;
                    }

                    From = ListLine[L];
                }
            }

            return false;
        }

        // Only the structures the leg goes over are looked at: a village has thousands of pieces.
        bool SolidBetween(MapInfo Here, Vector3 From, Vector3 To)
        {
            ListNearPieces.Clear();
            StructureWorld.Near(Here, Math.Min(From.X, To.X), Math.Min(From.Y, To.Y), Math.Max(From.X, To.X), Math.Max(From.Y, To.Y), ListNearStructure, ListNearPieces);
            foreach (PieceGroup ActiveGroup in ListNearPieces)
            {
                if (PieceHits(ActiveGroup, From - ActiveGroup.Shift, To - ActiveGroup.Shift))
                {
                    return true;
                }
            }

            return false;
        }

        internal static bool PieceHits(PieceGroup Group, Vector3 From, Vector3 To)
        {
            if (Group.Furniture != null)
            {
                foreach (FurnitureItem ActiveFurniture in Group.Furniture)
                {
                    if (ActiveFurniture != null && ActiveFurniture.HitsMove(From, To))
                    {
                        return true;
                    }
                }
            }

            if (Group.Buildings != null)
            {
                foreach (BuildingItem ActiveBuilding in Group.Buildings)
                {
                    if (ActiveBuilding != null && ActiveBuilding.HitsMove(From, To))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        static int StampBoxes(List<PieceGroup> Groups)
        {
            int Hash = 17;
            foreach (PieceGroup ActiveGroup in Groups)
            {
                Hash = Hash * 31 + ActiveGroup.Shift.GetHashCode();
                if (ActiveGroup.Furniture != null)
                {
                    foreach (FurnitureItem ActiveFurniture in ActiveGroup.Furniture)
                    {
                        if (ActiveFurniture == null || !ActiveFurniture.BlocksBody())
                        {
                            continue;
                        }

                        foreach (BoxVolume Solid in ActiveFurniture.CollisionVolumes())
                        {
                            Hash = Hash * 31 + Solid.Position.GetHashCode();
                            Hash = Hash * 31 + Solid.Width.GetHashCode();
                            Hash = Hash * 31 + Solid.Length.GetHashCode();
                            Hash = Hash * 31 + Solid.Angle.GetHashCode();
                        }
                    }
                }

                if (ActiveGroup.Buildings != null)
                {
                    foreach (BuildingItem ActiveBuilding in ActiveGroup.Buildings)
                    {
                        if (ActiveBuilding == null)
                        {
                            continue;
                        }

                        if (ActiveBuilding.BlocksWithModel())
                        {
                            foreach (BoxVolume Solid in ActiveBuilding.ModelSolids())
                            {
                                Hash = Hash * 31 + Solid.Position.GetHashCode();
                                Hash = Hash * 31 + Solid.Width.GetHashCode();
                                Hash = Hash * 31 + Solid.Length.GetHashCode();
                                Hash = Hash * 31 + Solid.Height.GetHashCode();
                                Hash = Hash * 31 + Solid.Angle.GetHashCode();
                            }
                        }
                        else if (ActiveBuilding.BlocksBody())
                        {
                            Hash = Hash * 31 + ActiveBuilding.Position.GetHashCode();
                            Hash = Hash * 31 + ActiveBuilding.Width.GetHashCode();
                            Hash = Hash * 31 + ActiveBuilding.Length.GetHashCode();
                            Hash = Hash * 31 + ActiveBuilding.Angle.GetHashCode();
                        }
                    }
                }
            }

            return Hash;
        }

        static bool GetPathGoal(FollowPath Path, out Vector3 Goal)
        {
            for (int S = Path.Segments.Count - 1; S >= 0; S--)
            {
                List<Vector3> ListLine = Path.Segments[S].Polyline;
                if (ListLine != null && ListLine.Count > 0)
                {
                    Goal = ListLine[ListLine.Count - 1];
                    return true;
                }
            }

            Goal = Vector3.Zero;
            return false;
        }

        void RefreshTrackedTarget()
        {
            AIObjective Top = TopObjective();
            LifeSimBehavior Behavior;
            if (Top == null)
            {
                Behavior = null;
            }
            else
            {
                Behavior = Top.ChosenBehavior as LifeSimBehavior;
            }
            Vector3 Point;
            if (Behavior == null || !Behavior.Tracks(out Point))
            {
                return;
            }

            if (Top.ListRemainingStep.Count == 0)
            {
                return;
            }

            FollowPath Path = Top.ListRemainingStep[0] as FollowPath;
            if (Path == null || Path.Segments.Count == 0)
            {
                return;
            }

            PathSegment Last = Path.Segments[Path.Segments.Count - 1];
            if (Last.Polyline.Count == 0)
            {
                return;
            }

            Vector3 End = Last.Polyline[Last.Polyline.Count - 1];
            if (Vector3.Distance(End, Point) > 24f)
            {
                RefillSteps(Top);
            }
        }

        internal void RefillStandingOrder(AIObjective Top)
        {
            LifeSimBehavior Behavior = Top.ChosenBehavior as LifeSimBehavior;
            Vector3 Point;
            if (Behavior == null || !Behavior.Tracks(out Point))
            {
                return;
            }

            if (Vector3.Distance(Character.Position, Point) <= NavMeshLimits.AgentRadius * 2f)
            {
                return;
            }

            RefillSteps(Top);
        }

        void EnforceLeash()
        {
            if (ListAIObjective.Count < 2)
            {
                return;
            }

            AIObjective Bottom = ListAIObjective[0];
            if (!Bottom.IsStandingOrder || Bottom.LeashRadius <= 0 || !Bottom.HasPlace)
            {
                return;
            }

            AIObjective Top = ListAIObjective[ListAIObjective.Count - 1];
            if (!Top.IsFight)
            {
                return;
            }

            if (Vector3.Distance(Character.Position, Bottom.Place) > Bottom.LeashRadius)
            {
                PopTopObjective();
            }
        }

        internal void AdvanceObjectiveSteps(AIObjective Objective, GameTime Time)
        {
            ListCurrentAIObjectiveStep = Objective.ListRemainingStep;
            int Guard = 0;
            while (Guard++ < 8 && Objective.ListRemainingStep.Count > 0)
            {
                AutomatedAction Step = Objective.ListRemainingStep[0];
                if (Step.Update(Time))
                {
                    return;
                }

                if (TopObjective() != Objective || Objective.ListRemainingStep.Count == 0 || Objective.ListRemainingStep[0] != Step)
                {
                    return;
                }

                if (PassageAttemptFailed)
                {
                    PassageAttemptFailed = false;
                    RefillSteps(Objective);
                    if (Objective.ListRemainingStep.Count == 0)
                    {
                        WaitAction Pause = new WaitAction(Character, 1);
                        Objective.ListRemainingStep.Add(Pause);
                        ListCurrentAIObjectiveStep = Objective.ListRemainingStep;
                        Pause.OnStarted();
                    }

                    return;
                }

                Objective.ListRemainingStep.RemoveAt(0);
                if (Objective.ListRemainingStep.Count == 0)
                {
                    return;
                }

                Objective.ListRemainingStep[0].OnStarted();
                if (CharacterMovement.HasMovementStep(Objective.ListRemainingStep))
                {
                    return;
                }
            }
        }

        internal void EndCombatObjective(AIObjective Objective)
        {
            Character.Combat.CombatEncounter = null;
            Character.Combat.Fall.Reset(Character, Character.Position.Z);
            Character.AI.TurnBased = false;
            int Index = ListAIObjective.IndexOf(Objective);
            if (Index >= 0)
            {
                if (Index == ListAIObjective.Count - 1)
                {
                    PopTopObjective();
                    return;
                }

                ListAIObjective.RemoveAt(Index);
            }

            RefreshCombatFlag();
        }

        internal void ReleaseFurnitureReservations()
        {
            AIObjective Top = TopObjective();
            if (Top == null)
            {
                return;
            }

            foreach (AutomatedAction ActiveAction in Top.ListRemainingStep)
            {
                if (ActiveAction is LifeSimStep ActiveStep)
                {
                    ActiveStep.ReleaseReservation();
                }
            }
        }

        bool ReserveFurniturePlan(AIObjective Objective)
        {
            foreach (AutomatedAction ActiveAction in Objective.ListRemainingStep)
            {
                if (ActiveAction is LifeSimStep ActiveStep && !ActiveStep.TryReserve())
                {
                    ReleaseFurnitureReservations();
                    return false;
                }
            }

            return true;
        }

        internal bool PrepareFurniturePlan(AIObjective Objective, GameTime Time)
        {
            if (ReserveFurniturePlan(Objective))
            {
                WaitingForFurniture = false;
                FurnitureRetry = 0d;
                return true;
            }

            if (!WaitingForFurniture)
            {
                Character.Logs.AddLog("Waiting for available furniture for " + Objective.GoalName + ".");
                WaitingForFurniture = true;
            }

            FurnitureRetry -= Time.ElapsedGameTime.TotalSeconds;
            if (FurnitureRetry > 0d)
            {
                return false;
            }

            FurnitureRetry = CharacterAI.PerceptionIntervalSeconds;
            if (!Objective.IsPlayerOrder && !Objective.HasFixedPlan && Objective.ChosenBehavior != null)
            {
                List<AutomatedAction> ListAlternative = Objective.ChosenBehavior.GetAIExecutionPlan(Character.SharedMapContex.RootMapContainer);
                if (ListAlternative != null && ListAlternative.Count > 0)
                {
                    if (Objective.ListRemainingStep.Count > 0)
                    {
                        Objective.ListRemainingStep[0].OnCancel();
                    }

                    Objective.ListRemainingStep = ListAlternative;
                    ListCurrentAIObjectiveStep = ListAlternative;
                    if (ReserveFurniturePlan(Objective))
                    {
                        ListAlternative[0].OnStarted();
                        WaitingForFurniture = false;
                        return true;
                    }
                }
            }

            return false;
        }

        public void GiveOrder(string Goal, List<AutomatedAction> Steps)
        {
            AIObjective Order = new AIObjective();
            Order.GoalName = Goal;
            Order.IsPlayerOrder = true;
            if (Steps != null)
            {
                Order.ListRemainingStep = Steps;
            }
            else
            {
                Order.ListRemainingStep = new List<AutomatedAction>();
            }
            if (Character.Combat.CombatEncounter != null)
            {
                int CombatIndex = ListAIObjective.IndexOf(Character.Combat.CombatEncounter.ObjectiveFor(Character));
                if (CombatIndex >= 0)
                {
                    ListAIObjective.Insert(CombatIndex, Order);
                    return;
                }
            }
            int Behind;
            if (Goal == CharacterAI.MoveGoal)
            {
                Behind = FirstQueuedMove();
            }
            else
            {
                Behind = -1;
            }
            if (Behind >= 0)
            {
                ListAIObjective.Insert(Behind, Order);
                return;
            }

            ReleaseFurnitureReservations();
            ListAIObjective.Add(Order);
            CurrentGoal = Goal;
            ListCurrentAIObjectiveStep = Order.ListRemainingStep;
            ReserveFurniturePlan(Order);
            if (Order.ListRemainingStep.Count > 0)
            {
                Order.ListRemainingStep[0].OnStarted();
            }
        }

        void PlanQueuedMovement(AIObjective Objective)
        {
            if (Objective.ListRemainingStep.Count == 0)
            {
                return;
            }

            FollowPath Path = Objective.ListRemainingStep[0] as FollowPath;
            if (Path == null || Path.Active != null || Path.SegmentIndex > 0)
            {
                return;
            }

            Vector3 Goal;
            if (!GetPathGoal(Path, out Goal))
            {
                return;
            }

            MapInfo Here = Character.SharedMapContex.CurrentMapInfo;
            if (Here == null)
            {
                return;
            }

            if (Path.Frame != null)
            {
                Goal = ChunkOrigin.Rebase(Goal, Path.Frame, Here);
            }

            bool Hurried = Path.Segments[Path.Segments.Count - 1].Kind == Traversal.Run;
            FollowPath Next = Character.Navigation.PlanPath(Here, Goal, Hurried);
            if (Next.Segments.Count == 0)
            {
                return;
            }

            Objective.ListRemainingStep[0] = Next;
            Next.OnStarted();
        }

        int FirstQueuedMove()
        {
            for (int A = 0; A < ListAIObjective.Count; A++)
            {
                AIObjective Level = ListAIObjective[A];
                if (Level.IsPlayerOrder && Level.GoalName == CharacterAI.MoveGoal)
                {
                    return A;
                }
            }

            return -1;
        }

        internal void RefillSteps(AIObjective Objective)
        {
            ReleaseFurnitureReservations();
            if (Objective.IsPlayerOrder || Objective.HasFixedPlan || Objective.Yielding)
            {
                if (Objective.IsPlayerOrder && Objective.GoalName == CharacterAI.MoveGoal)
                {
                    PlanQueuedMovement(Objective);
                }

                ListCurrentAIObjectiveStep = Objective.ListRemainingStep;
                ReserveFurniturePlan(Objective);
                return;
            }

            if (Objective.ChosenBehavior == null)
            {
                Objective.ListRemainingStep = new List<AutomatedAction>();
                ListCurrentAIObjectiveStep = Objective.ListRemainingStep;
                return;
            }

            List<AutomatedAction> ListSteps = Objective.ChosenBehavior.GetAIExecutionPlan(Character.SharedMapContex.RootMapContainer);
            if (ListSteps == null)
            {
                ListSteps = new List<AutomatedAction>();
            }

            Objective.ListRemainingStep = ListSteps;
            ListCurrentAIObjectiveStep = ListSteps;
            ReserveFurniturePlan(Objective);
            if (ListSteps.Count > 0)
            {
                ListSteps[0].OnStarted();
            }
        }

        internal void ResumeSteps(AIObjective Objective)
        {
            if (Objective.ListRemainingStep.Count == 0)
            {
                RefillSteps(Objective);
                return;
            }

            FollowPath Path = Objective.ListRemainingStep[0] as FollowPath;
            if (Path != null)
            {
                Vector3 Goal;
                if (!GetPathGoal(Path, out Goal))
                {
                    RefillSteps(Objective);
                    return;
                }

                MapInfo Here = Character.SharedMapContex.CurrentMapInfo;
                if (Path.Frame != null && Here != null)
                {
                    Goal = ChunkOrigin.Rebase(Goal, Path.Frame, Here);
                }

                bool Hurried = Path.Segments.Count > 0 && Path.Segments[Path.Segments.Count - 1].Kind == Traversal.Run;
                Path.OnCancel();
                FollowPath Next = Character.Navigation.PlanPath(Here, Goal, Hurried);
                Next.Pace = Path.Pace;
                if (Next.Segments.Count == 0)
                {
                    RefillSteps(Objective);
                    return;
                }

                Objective.ListRemainingStep[0] = Next;
                Next.OnStarted();
            }

            ListCurrentAIObjectiveStep = Objective.ListRemainingStep;
            ReserveFurniturePlan(Objective);
        }

        public void ApplyReaction(AutomatedAction Reaction)
        {
            if (Reaction == null || Reaction.HitStaysInPose)
            {
                return;
            }

            Character.Movement.CurrentPose = Reaction.PoseLeft;
            if (Reaction.PoseLeft != Pose.Incapacitated)
            {
                return;
            }

            AIObjective Downed = new AIObjective();
            Downed.GoalName = "Incapacitated";
            Downed.ListRemainingStep.Add(Reaction);
            ReleaseFurnitureReservations();
            for (int O = ListAIObjective.Count - 1; O >= 0; O--)
            {
                if (!ListAIObjective[O].IsFight)
                {
                    ListAIObjective.RemoveAt(O);
                }
            }

            ListAIObjective.Add(Downed);
            ListCurrentAIObjectiveStep = Downed.ListRemainingStep;
            Reaction.OnStarted();
        }

        public void EnterIncapacitated()
        {
            Character.Combat.EndStance();
            Character.ActiveSpells.EndSpellsOnUnconscious();
            AIObjective Top = TopObjective();
            if (Character.Movement.CurrentPose == Pose.Incapacitated && Top != null && Top.GoalName == "Incapacitated")
            {
                return;
            }

            ApplyReaction(new IncapacitatedStep(Character));
        }

        public void RecoverFromIncapacitation()
        {
            if (Character.CurrentHP <= 0)
            {
                return;
            }

            for (int A = ListAIObjective.Count - 1; A >= 0; A--)
            {
                if (ListAIObjective[A].GoalName == "Incapacitated")
                {
                    ListAIObjective.RemoveAt(A);
                }
            }

            if (Character.Movement.CurrentPose == Pose.Incapacitated)
            {
                Character.Movement.CurrentPose = Pose.Stand;
            }

            AIObjective Top = TopObjective();
            if (Top == null)
            {
                CurrentGoal = null;
                ListCurrentAIObjectiveStep = new List<AutomatedAction>();
            }
            else
            {
                CurrentGoal = Top.GoalName;
                ListCurrentAIObjectiveStep = Top.ListRemainingStep;
            }

            RefreshCombatFlag();
        }

        internal void RefreshCombatFlag()
        {
            Character.Combat.IsInCombat = Character.Combat.InPractice || Character.Combat.CombatEncounter != null;
            foreach (AIObjective ActiveObjective in ListAIObjective)
            {
                if (ActiveObjective.IsFight)
                {
                    Character.Combat.IsInCombat = true;
                    return;
                }
            }
        }
    }
}
