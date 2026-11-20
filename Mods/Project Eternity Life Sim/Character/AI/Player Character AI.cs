using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public partial class PlayerCharacter
    {
        const string MoveGoal = "Move";
        const string EatGoal = "Eat";
        const string HygieneGoal = "Hygiene";
        const string BladderGoal = "Bladder";
        const string SocialGoal = "Social";
        const string SleepGoal = "Sleep";
        const string PickEvent = "Pick";

        bool SolidStoppedMove;
        int LastObstacleStamp = -1;
        double UrgencyCooldown;
        readonly List<Structure> ListNearStructure;
        readonly List<PieceGroup> ListNearPieces;

        double DungeonHygieneCost;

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
            if (AIControlled || Revealed.IsPlayerOrder)
            {
                ResumeSteps(Revealed);
            }
            else
            {
                ListCurrentAIObjectiveStep = new List<AutomatedAction>();
            }
        }

        public int EstimateDuration(AIBehavior Behavior)
        {
            int Estimate = Behavior.TimeRequired + DurationAdjust();
            if (Estimate < 0)
            {
                Estimate = 0;
            }

            return Estimate;
        }

        public int BillActionCost(AIBehavior Behavior)
        {
            if (Behavior.GoalName == MoveGoal)
            {
                return 1;
            }

            return Behavior.ActionCost;
        }

        void WatchCommittedPlan(GameTime gameTime)
        {
            AIObjective Top = TopObjective();
            if (!AIControlled && (Top == null || !Top.IsPlayerOrder))
            {
                return;
            }

            if (ListCurrentAIObjectiveStep != null && ListCurrentAIObjectiveStep.Count > 0 && ListCurrentAIObjectiveStep[0] is FollowPath Walking && Walking.Active != null)
            {
                Walking.KeepFrame();
            }

            RefreshTrackedTarget();
            RerouteAroundObstacles();
            if (AIControlled)
            {
                EnforceLeash();
                DropUnaffordableObjective();
                UrgencyCooldown -= gameTime.ElapsedGameTime.TotalSeconds;
                if (UrgencyCooldown <= 0d)
                {
                    UrgencyCooldown = PerceptionIntervalSeconds;
                    PushUrgentObjective();
                }
            }
        }

        void RerouteAroundObstacles()
        {
            bool Hit = SolidStoppedMove;
            SolidStoppedMove = false;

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

            ListNearPieces.Clear();
            StructureWorld.Near(Here, 16f, ListNearStructure, ListNearPieces);
            bool Crosses = RouteHitsSolid(Path, ListNearPieces);
            if (!Crosses && !Hit)
            {
                LastObstacleStamp = -1;
                return;
            }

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
            if (!TryPathGoal(Path, out Goal))
            {
                return;
            }

            bool Hurried = Path.Segments[Path.Segments.Count - 1].Kind == Traversal.Run;
            FollowPath Next = PlanPath(Here, Goal, Hurried);
            LastObstacleStamp = Stamp;
            if (Next.Segments.Count == 0 || RouteHitsSolid(Next, ListNearPieces))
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

        bool RouteHitsSolid(FollowPath Path, List<PieceGroup> Groups)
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
                    float DX = ListLine[L].X - Position.X;
                    float DY = ListLine[L].Y - Position.Y;
                    float Dist = DX * DX + DY * DY;
                    if (Dist < Nearest)
                    {
                        Nearest = Dist;
                        StartPoint = L;
                    }
                }
            }

            Vector3 From = Position;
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
                    if (SolidBetween(Groups, From, ListLine[L]))
                    {
                        return true;
                    }

                    From = ListLine[L];
                }
            }

            return false;
        }

        static bool SolidBetween(List<PieceGroup> Groups, Vector3 From, Vector3 To)
        {
            foreach (PieceGroup ActiveGroup in Groups)
            {
                if (PieceHits(ActiveGroup, From + ActiveGroup.Shift, To + ActiveGroup.Shift))
                {
                    return true;
                }
            }

            return false;
        }

        static bool PieceHits(PieceGroup Group, Vector3 From, Vector3 To)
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

                        Hash = Hash * 31 + ActiveFurniture.Position.GetHashCode();
                        Hash = Hash * 31 + ActiveFurniture.Width.GetHashCode();
                        Hash = Hash * 31 + ActiveFurniture.Length.GetHashCode();
                        Hash = Hash * 31 + ActiveFurniture.Angle.GetHashCode();
                    }
                }

                if (ActiveGroup.Buildings != null)
                {
                    foreach (BuildingItem ActiveBuilding in ActiveGroup.Buildings)
                    {
                        if (ActiveBuilding == null || !ActiveBuilding.BlocksBody())
                        {
                            continue;
                        }

                        Hash = Hash * 31 + ActiveBuilding.Position.GetHashCode();
                        Hash = Hash * 31 + ActiveBuilding.Width.GetHashCode();
                        Hash = Hash * 31 + ActiveBuilding.Length.GetHashCode();
                        Hash = Hash * 31 + ActiveBuilding.Angle.GetHashCode();
                    }
                }
            }

            return Hash;
        }

        static bool TryPathGoal(FollowPath Path, out Vector3 Goal)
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

        void RefillStandingOrder(AIObjective Top)
        {
            LifeSimBehavior Behavior = Top.ChosenBehavior as LifeSimBehavior;
            Vector3 Point;
            if (Behavior == null || !Behavior.Tracks(out Point))
            {
                return;
            }

            if (Vector3.Distance(Position, Point) <= NavMeshLimits.AgentRadius * 2f)
            {
                return;
            }

            RefillSteps(Top);
        }

        void AdvanceNeeds(GameTime gameTime, bool Dungeon = false)
        {
            double HungerScale = 1d;
            double HygieneScale = 1d;
            double SleepScale = 1d;
            double SocialScale = 1d;
            double ComfortScale = 1d;
            double FunScale = 1d;
            double BladderScale = 1d;
            foreach (Personality ActivePersonality in ListPersonality)
            {
                ActivePersonality.ValidateNeedRates();
                HungerScale *= (double)ActivePersonality.NeedRate * ActivePersonality.HungerRate;
                HygieneScale *= (double)ActivePersonality.NeedRate * ActivePersonality.HygieneRate;
                SleepScale *= (double)ActivePersonality.NeedRate * ActivePersonality.SleepRate;
                SocialScale *= (double)ActivePersonality.NeedRate * ActivePersonality.SocialRate;
                ComfortScale *= (double)ActivePersonality.NeedRate * ActivePersonality.ComfortRate;
                FunScale *= (double)ActivePersonality.NeedRate * ActivePersonality.FunRate;
                BladderScale *= (double)ActivePersonality.NeedRate * ActivePersonality.BladderRate;
            }
        
        
            double Seconds = gameTime.ElapsedGameTime.TotalSeconds;
            if (Dungeon)
            {
                Seconds /= 60d;
                double HygieneCost = Seconds * HygieneScale;
                if (!double.IsFinite(HygieneCost) || HygieneCost < 0d)
                {
                    throw new System.InvalidOperationException("Dungeon hygiene progression must be finite and non-negative.");
                }
        
                DungeonHygieneCost = System.Math.Min(20d, DungeonHygieneCost + HygieneCost);
                AdvanceNeed(ref Hunger, ref HungerRemainder, Seconds * HungerScale);
                AdvanceNeed(ref Sleep, ref SleepRemainder, Seconds * SleepScale);
                return;
            }
        
            Seconds /= 20d;
            AdvanceNeed(ref Hunger, ref HungerRemainder, Seconds * HungerScale);
            AdvanceNeed(ref Hygiene, ref HygieneRemainder, Seconds * HygieneScale);
            AdvanceNeed(ref Sleep, ref SleepRemainder, Seconds * SleepScale);
            AdvanceNeed(ref Social, ref SocialRemainder, Seconds * SocialScale);
            AdvanceNeed(ref Comfort, ref ComfortRemainder, Seconds * ComfortScale);
            AdvanceNeed(ref Fun, ref FunRemainder, Seconds * FunScale);
            AdvanceNeed(ref Bladder, ref BladderRemainder, Seconds * BladderScale);
        }

        internal void ApplyDungeonHygieneCost()
        {
            if (Hygiene < Motives.Full)
            {
                AdvanceNeed(ref Hygiene, ref HygieneRemainder, DungeonHygieneCost);
                Hygiene = System.Math.Min(Motives.Full, Hygiene);
            }
        
            if (Hygiene >= Motives.Full)
            {
                HygieneRemainder = 0d;
            }
        
            DungeonHygieneCost = 0d;
        }

        static void AdvanceNeed(ref int Need, ref double Remainder, double Increase)
        {
            double Total = Remainder + Increase;
            if (!double.IsFinite(Total) || Total < 0d || Total > int.MaxValue)
            {
                throw new System.InvalidOperationException("Personality need progression must be finite, non-negative, and fit in an integer.");
            }

            int Whole = (int)Total;
            Need = checked(Need + Whole);
            Remainder = Total - Whole;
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

            if (Vector3.Distance(Position, Bottom.Place) > Bottom.LeashRadius)
            {
                PopTopObjective();
            }
        }

        void DropUnaffordableObjective()
        {
            if (!HasAffordableWindow || WaivesRealTimeBudget() || ListAIObjective.Count == 0)
            {
                return;
            }

            AIObjective Top = ListAIObjective[ListAIObjective.Count - 1];
            if (Top.IsStandingOrder || Top.ChosenBehavior == null)
            {
                return;
            }

            if (EstimateDuration(Top.ChosenBehavior) > AffordableSeconds)
            {
                PopTopObjective();
            }
        }

        void PushUrgentObjective()
        {
            if (InPractice)
            {
                return;
            }

            AIObjective Top = TopObjective();
            if (Top == null)
            {
                return;
            }

            int Margin;
            if (Top.Precision > 0)
            {
                Margin = HighPrecisionUrgencyMargin;
            }
            else
            {
                Margin = ShortTermUrgencyMargin;
            }
            int CurrentUrgency;
            if (Top.ChosenBehavior == null)
            {
                CurrentUrgency = Top.Urgency;
            }
            else
            {
                CurrentUrgency = EffectiveUrgency(Top.ChosenBehavior);
            }
            List<AIBehavior> ListCandidates = new List<AIBehavior>();
            List<AIBehavior> ListForbidden;
            foreach (AIBehavior ActiveCandidate in AutonomousBehaviors(out ListForbidden))
            {
                if (!IsOnStack(ActiveCandidate))
                {
                    ListCandidates.Add(ActiveCandidate);
                }
            }

            AIDecisionTrace Decision = ScoreCandidates(ListCandidates, "Urgency interruption", ListForbidden);
            LastAIDecision = Decision;
            AIBehavior Urgent = null;
            List<AIBehavior> ListMostUrgent = new List<AIBehavior>();
            foreach (AIBehavior ActiveCandidate in ListCandidates)
            {
                if (ActiveCandidate.GoalName == Top.GoalName || ActiveCandidate.EligibilityWeight <= 0 || EffectiveUrgency(ActiveCandidate) < (long)CurrentUrgency + Margin)
                {
                    continue;
                }

                if (Urgent == null || EffectiveUrgency(ActiveCandidate) > EffectiveUrgency(Urgent))
                {
                    Urgent = ActiveCandidate;
                    ListMostUrgent.Clear();
                    ListMostUrgent.Add(ActiveCandidate);
                }
                else if (EffectiveUrgency(ActiveCandidate) == EffectiveUrgency(Urgent))
                {
                    ListMostUrgent.Add(ActiveCandidate);
                }
            }

            Decision.MarkTieSet(ListMostUrgent);
            if (Urgent == null)
            {
                Decision.Select(null, "No eligible behavior exceeded the active objective's urgency threshold.");
                return;
            }

            Decision.Select(Urgent, "Selected the first eligible action with the highest urgency.");
            AIObjective ShortTerm = new AIObjective();
            ShortTerm.GoalName = Urgent.GoalName;
            ShortTerm.ChosenBehavior = Urgent;
            ShortTerm.Urgency = EffectiveUrgency(Urgent);
            ShortTerm.Precision = Urgent.Precision;
            ShortTerm.IsFight = Urgent.GoalName == "Fight";
            PushShortTerm(ShortTerm);
        }

        public void EnterPractice()
        {
            InPractice = true;
            RefreshCombatFlag();
        }

        public void LeavePractice()
        {
            InPractice = false;
            RefreshCombatFlag();
        }

    }
}
