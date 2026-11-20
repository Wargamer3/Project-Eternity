using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public partial class PlayerCharacter
    {
        double FurnitureRetry;
        bool WaitingForFurniture;
        internal bool FurnitureUnavailable;
        public OverworldEncounter CombatEncounter { get; internal set; }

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
                        WaitAction Pause = new WaitAction(this, 1);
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
                if (IsLocomoting(Objective.ListRemainingStep))
                {
                    return;
                }
            }
        }

        internal void EndCombatObjective(AIObjective Objective)
        {
            CombatEncounter = null;
            TurnBased = false;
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

        bool PrepareFurniturePlan(AIObjective Objective, GameTime Time)
        {
            if (ReserveFurniturePlan(Objective))
            {
                WaitingForFurniture = false;
                FurnitureRetry = 0d;
                return true;
            }

            if (!WaitingForFurniture)
            {
                Logs.AddLog("Waiting for available furniture for " + Objective.GoalName + ".");
                WaitingForFurniture = true;
            }

            FurnitureRetry -= Time.ElapsedGameTime.TotalSeconds;
            if (FurnitureRetry > 0d)
            {
                return false;
            }

            FurnitureRetry = PerceptionIntervalSeconds;
            if (!Objective.IsPlayerOrder && !Objective.HasFixedPlan && Objective.ChosenBehavior != null)
            {
                List<AutomatedAction> ListAlternative = Objective.ChosenBehavior.GetAIExecutionPlan(SharedMapContex.RootMapContainer);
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
            if (DungeonMind != null)
            {
                DungeonMind.CancelAttack();
            }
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
            if (CombatEncounter != null)
            {
                int CombatIndex = ListAIObjective.IndexOf(CombatEncounter.ObjectiveFor(this));
                if (CombatIndex >= 0)
                {
                    ListAIObjective.Insert(CombatIndex, Order);
                    return;
                }
            }
            int Behind;
            if (Goal == MoveGoal)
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

        void PlanQueuedMove(AIObjective Objective)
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
            if (!TryPathGoal(Path, out Goal))
            {
                return;
            }

            MapInfo Here;
            if (SharedMapContex == null)
            {
                Here = null;
            }
            else
            {
                Here = SharedMapContex.CurrentMapInfo;
            }
            if (Here == null)
            {
                return;
            }

            if (Path.Frame != null)
            {
                Goal = ChunkOrigin.Rebase(Goal, Path.Frame, Here);
            }

            bool Hurried = Path.Segments[Path.Segments.Count - 1].Kind == Traversal.Run;
            FollowPath Next = PlanPath(Here, Goal, Hurried);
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
                if (Level.IsPlayerOrder && Level.GoalName == MoveGoal)
                {
                    return A;
                }
            }

            return -1;
        }

        void RefillSteps(AIObjective Objective)
        {
            ReleaseFurnitureReservations();
            if (Objective.IsPlayerOrder || Objective.HasFixedPlan || Objective.Yielding)
            {
                if (Objective.IsPlayerOrder && Objective.GoalName == MoveGoal)
                {
                    PlanQueuedMove(Objective);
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

            List<AutomatedAction> ListSteps = Objective.ChosenBehavior.GetAIExecutionPlan(SharedMapContex.RootMapContainer);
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

        void ResumeSteps(AIObjective Objective)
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
                if (!TryPathGoal(Path, out Goal))
                {
                    RefillSteps(Objective);
                    return;
                }

                MapInfo Here;
                if (SharedMapContex == null)
                {
                    Here = null;
                }
                else
                {
                    Here = SharedMapContex.CurrentMapInfo;
                }
                if (Path.Frame != null && Here != null)
                {
                    Goal = ChunkOrigin.Rebase(Goal, Path.Frame, Here);
                }

                bool Hurried = Path.Segments.Count > 0 && Path.Segments[Path.Segments.Count - 1].Kind == Traversal.Run;
                Path.OnCancel();
                FollowPath Next = PlanPath(Here, Goal, Hurried);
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

    }
}
