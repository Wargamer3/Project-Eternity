using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public partial class PlayerCharacter
    {
        public FollowPath PlanPath(MapInfo Chunk, Vector3 Goal, bool Hurried)
        {
            RouteStyle Style = RouteStyle.Direct;
            bool PreferRun = Hurried;
            bool PreferLinks = false;
            AIObjective Top = TopObjective();
            if (Top != null && Top.Urgency > 0)
            {
                PreferRun = true;
            }

            foreach (Personality ActivePersonality in ListPersonality)
            {
                if (ActivePersonality.PrefersRun)
                {
                    PreferRun = true;
                }

                if (ActivePersonality.PrefersOptionalLinks)
                {
                    PreferLinks = true;
                }

                if (Top != null && Top.IsFight && ActivePersonality.HasCombatTaste)
                {
                    Style = Personality.RouteFor(ActivePersonality.Taste);
                }
            }

            List<PathSegment> ListSegments = new List<PathSegment>();
            if (Chunk != null)
            {
                List<NavCut> ListCuts = new List<NavCut>();
                List<NavOffMeshLink> ListLinks = new List<NavOffMeshLink>();
                GatherLocalChanges(ListCuts, ListLinks);
                ListSegments = LocalPathQuery.Find(Chunk, Position, Goal, Body, Style, PreferLinks, ListCuts, ListLinks, null, null, null, null, RoadTravel.Preference(this));
            }

            GroundGait.Apply(ListSegments, PreferRun, Body);
            return new FollowPath(this, ListSegments);
        }

        public FollowPath PlanPath(LifeSimMap Map, Vector3 Goal, bool Hurried)
        {
            if (Map == null)
            {
                return PlanPath((MapInfo)null, Goal, Hurried);
            }

            if (Map.Chunk != null && (Map.Chunk.Heights != null || Map.Chunk.Kind == GroundKind.Grid))
            {
                return PlanPath(Map.Chunk, Goal, Hurried);
            }

            return PlanPath(Map.StandaloneInfo, Goal, Hurried);
        }

        public void ApplyReaction(AutomatedAction Reaction)
        {
            if (Reaction == null || Reaction.HitStaysInPose)
            {
                return;
            }

            CurrentPose = Reaction.PoseLeft;
            if (Reaction.PoseLeft != Pose.Incapacitated)
            {
                return;
            }

            AIObjective Downed = new AIObjective();
            Downed.GoalName = "Incapacitated";
            Downed.ListRemainingStep.Add(Reaction);
            ReleaseFurnitureReservations();
            ListAIObjective.Clear();
            ListAIObjective.Add(Downed);
            ListCurrentAIObjectiveStep = Downed.ListRemainingStep;
            Reaction.OnStarted();
        }

        public void EnterIncapacitated()
        {
            AIObjective Top = TopObjective();
            if (CurrentPose == Pose.Incapacitated && Top != null && Top.GoalName == "Incapacitated")
            {
                return;
            }

            ApplyReaction(new IncapacitatedStep(this));
        }

        public void RecoverFromIncapacitation()
        {
            if (CurrentHP <= 0)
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

            if (CurrentPose == Pose.Incapacitated)
            {
                CurrentPose = Pose.Stand;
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

        public ChunkHop NextHop()
        {
            AIObjective Top = TopObjective();
            if (Top == null)
            {
                return null;
            }

            foreach (AutomatedAction ActiveStep in Top.ListRemainingStep)
            {
                if (ActiveStep is CrossPortalAction Portal)
                {
                    return Portal.Hop;
                }

                if (ActiveStep is BorderCrossAction Border)
                {
                    return Border.Hop;
                }
            }

            return null;
        }

        public void AccountForWhatWasSeen()
        {
            AIObjective Top = TopObjective();
            if (Top == null || Top.ChosenBehavior == null)
            {
                return;
            }

            ChunkHop Next = NextHop();
            if (Next != null && Belief.RouteLink(Next.FromChunk, Next.ToChunk) == null)
            {
                RefillSteps(Top);
                if (Top.ListRemainingStep.Count == 0)
                {
                    WaitAction Pause = new WaitAction(this, 1);
                    Top.ListRemainingStep.Add(Pause);
                    ListCurrentAIObjectiveStep = Top.ListRemainingStep;
                    Pause.OnStarted();
                }

                return;
            }

            if (Top.ListRemainingStep.Count == 0 || Top.ListRemainingStep[0] is WaitAction)
            {
                return;
            }

            FollowPath Path = Top.ListRemainingStep[0] as FollowPath;
            if (Path == null || Path.Segments.Count == 0 || Path.SegmentIndex >= Path.Segments.Count)
            {
                return;
            }

            PathSegment Segment = Path.Segments[Path.SegmentIndex];
            if (Segment.Polyline.Count == 0)
            {
                return;
            }

            Vector3 Ahead = Segment.Polyline[Segment.Polyline.Count - 1];
            MapInfo Here = SharedMapContex.CurrentMapInfo;
            foreach (BelievedObject Object in Belief.ListObject)
            {
                if (Object.Kind != WorldMarkerKind.Blocker || Object.Chunk != Here)
                {
                    continue;
                }

                if (Vector3.Distance(Ahead, Object.LocalPosition) <= 12f)
                {
                    Top.ListRemainingStep.Insert(0, new WaitAction(this, 1));
                    ListCurrentAIObjectiveStep = Top.ListRemainingStep;
                    return;
                }
            }

            if (ObstacleOnPath(Path) == null)
            {
                return;
            }

            RefillSteps(Top);
            FollowPath Replanned;
            if (Top.ListRemainingStep.Count > 0)
            {
                Replanned = Top.ListRemainingStep[0] as FollowPath;
            }
            else
            {
                Replanned = null;
            }
            if (Replanned != null && Replanned.Segments.Count > 0 && ObstacleOnPath(Replanned) == null)
            {
                return;
            }

            if (Top.ListRemainingStep.Count > 0 && Top.ListRemainingStep[0] is WaitAction)
            {
                return;
            }

            WaitAction ObstaclePause = new WaitAction(this, 1);
            Top.ListRemainingStep.Insert(0, ObstaclePause);
            ListCurrentAIObjectiveStep = Top.ListRemainingStep;
            ObstaclePause.OnStarted();
        }

        void GatherLocalChanges(List<NavCut> Cuts, List<NavOffMeshLink> Links)
        {
            MapInfo Here = SharedMapContex.CurrentMapInfo;
            if (Here == null || Belief == null || Body == null)
            {
                return;
            }

            foreach (BelievedObject Object in Belief.ListObject)
            {
                if (Object.Chunk != Here)
                {
                    continue;
                }

                if (Object.Kind == WorldMarkerKind.Obstacle)
                {
                    NavCut Cut = new NavCut();
                    Cut.Center = Object.LocalPosition;
                    if (Object.CutRadius > 0f)
                    {
                        Cut.Radius = Object.CutRadius;
                    }
                    else
                    {
                        Cut.Radius = NavCut.DefaultRadius;
                    }
                    Cuts.Add(Cut);
                }

                if (Object.HasTraversal && Body.Allows(Object.TraversalKind))
                {
                    Links.Add(new NavOffMeshLink(Object.TraversalKind, Object.LocalPosition, Object.TraversalEnd));
                }
            }
        }

        BelievedObject ObstacleOnPath(FollowPath Path)
        {
            if (Path == null || Belief == null)
            {
                return null;
            }

            for (int S = Path.SegmentIndex; S < Path.Segments.Count; S++)
            {
                BelievedObject Hit = ObstacleOnRoute(Path.Segments[S]);
                if (Hit != null)
                {
                    return Hit;
                }
            }

            return null;
        }

        BelievedObject ObstacleOnRoute(PathSegment Segment)
        {
            if (Segment == null || Segment.Polyline.Count < 2)
            {
                return null;
            }

            MapInfo Here = SharedMapContex.CurrentMapInfo;
            foreach (BelievedObject Object in Belief.ListObject)
            {
                if (Object.Kind != WorldMarkerKind.Obstacle || Object.Chunk != Here)
                {
                    continue;
                }

                if (RouteCrosses(Segment, Object))
                {
                    return Object;
                }
            }

            return null;
        }

        static bool RouteCrosses(PathSegment Segment, BelievedObject Obstacle)
        {
            float Radius;
            if (Obstacle.CutRadius > 0f)
            {
                Radius = Obstacle.CutRadius;
            }
            else
            {
                Radius = NavCut.DefaultRadius;
            }
            float RadiusSq = Radius * Radius;
            int Last = Segment.Polyline.Count - 1;
            for (int P = 0; P < Last; P++)
            {
                if (SamplesHit(Segment.Polyline[P], Segment.Polyline[P + 1], Obstacle.LocalPosition, RadiusSq))
                {
                    return true;
                }
            }

            return false;
        }

        static bool SamplesHit(Vector3 From, Vector3 To, Vector3 Center, float RadiusSq)
        {
            Vector3 Flat = new Vector3(To.X - From.X, To.Y - From.Y, 0f);
            int Steps = (int)(Flat.Length() / 8f);
            if (Steps < 1)
            {
                Steps = 1;
            }

            for (int S = 0; S < Steps; S++)
            {
                float T = S / (float)Steps;
                float DX = From.X + (To.X - From.X) * T - Center.X;
                float DY = From.Y + (To.Y - From.Y) * T - Center.Y;
                if (DX * DX + DY * DY <= RadiusSq)
                {
                    return true;
                }
            }

            return false;
        }

        void RefreshCombatFlag()
        {
            IsInCombat = InPractice || CombatEncounter != null;
            foreach (AIObjective Level in ListAIObjective)
            {
                if (Level.IsFight)
                {
                    IsInCombat = true;
                    return;
                }
            }
        }
    }
}
