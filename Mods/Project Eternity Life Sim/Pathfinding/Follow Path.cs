using System.Collections.Generic;
using System.Text;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class FollowPath : AutomatedAction
    {
        public List<PathSegment> Segments;
        public int SegmentIndex;
        public TraversalController Active;
        public MapInfo Frame;
        public const float KeepOwnPace = 0f;
        // Above zero, the owner moves at this pace while it follows the path and gets its own pace back afterwards.
        public float Pace;
        // The owner comes to rest at the end of the path, as at the end of a move in an encounter, instead of going on to another step.
        public readonly bool StopsAtEnd;
        float PaceBeforePath;
        bool PaceApplied;
        WideTrail Trail;
        public bool Failed { get; private set; }

        MapInfo Stood
        {
            get
            {
                if (Owner == null || Owner.SharedMapContex == null)
                {
                    return null;
                }
                else
                {
                    return Owner.SharedMapContex.CurrentMapInfo;
                }
            }
        }

        public override Pose PoseNeeded
        {
            get
            {
                if (Segments.Count == 0)
                {
                    return Pose.Stand;
                }

                return Segments[0].RequiredPose;
            }
        }

        public override Pose PoseLeft
        {
            get
            {
                if (Segments.Count == 0)
                {
                    return Pose.Stand;
                }

                return Segments[Segments.Count - 1].RequiredPose;
            }
        }

        public FollowPath(PlayerCharacter Owner, List<PathSegment> Segments)
            : base("Follow Path", Owner)
        {
            if (Segments != null)
            {
                this.Segments = Segments;
            }
            else
            {
                this.Segments = new List<PathSegment>();
            }
            for (int S = 0; S < this.Segments.Count; S++)
            {
                if (this.Segments[S] != null && this.Segments[S].Trail != null)
                {
                    Trail = this.Segments[S].Trail;
                    break;
                }
            }
        }

        public FollowPath(PlayerCharacter Owner, List<PathSegment> Segments, MapInfo Frame)
            : this(Owner, Segments)
        {
            this.Frame = Frame;
        }

        public FollowPath(PlayerCharacter Owner, List<PathSegment> Segments, MapInfo Frame, bool StopsAtEnd)
            : this(Owner, Segments, Frame)
        {
            this.StopsAtEnd = StopsAtEnd;
        }

        /// <summary>
        /// Physics moves the owner into whichever chunk it stands on, so the points still ahead follow it into that chunk's frame.
        /// </summary>
        public void KeepFrame()
        {
            MapInfo Now = Stood;
            if (Frame == null)
            {
                Frame = Now;
                return;
            }

            if (Now == null || Now == Frame)
            {
                return;
            }

            for (int S = SegmentIndex; S < Segments.Count; S++)
            {
                List<Vector3> ListPolyline = Segments[S].Polyline;
                for (int P = 0; P < ListPolyline.Count; P++)
                {
                    ListPolyline[P] = ChunkOrigin.Rebase(ListPolyline[P], Frame, Now);
                }
            }

            if (Trail != null)
            {
                Trail.Rebase(Frame, Now);
            }

            Frame = Now;
        }

        public override void OnStarted()
        {
            SegmentIndex = 0;
            Failed = false;
            Active = null;
            KeepFrame();
            if (Pace > KeepOwnPace && !PaceApplied)
            {
                PaceBeforePath = Owner.Movement.MovePace;
                Owner.Movement.MovePace = Pace;
                PaceApplied = true;
            }

            if (Segments.Count > 0)
            {
                BeginSegment();
            }
        }

        void GiveOwnPaceBack()
        {
            if (PaceApplied)
            {
                Owner.Movement.MovePace = PaceBeforePath;
                PaceApplied = false;
            }
        }

        public override bool Update(GameTime gameTime)
        {
            if (Segments.Count == 0 || SegmentIndex >= Segments.Count)
            {
                GiveOwnPaceBack();
                return false;
            }

            KeepFrame();
            if (RollWindow())
            {
                return true;
            }

            if (Active == null)
            {
                BeginSegment();
            }

            if (!Active.Tick(gameTime.ElapsedGameTime.TotalSeconds))
            {
                return true;
            }
            if (Active.Failed)
            {
                Failed = true;
                OnCancel();
                return false;
            }

            SegmentIndex++;
            if (SegmentIndex >= Segments.Count)
            {
                Active = null;
                Owner.Movement.IsSliding = false;
                GiveOwnPaceBack();
                return false;
            }

            BeginSegment();
            return true;
        }

        public override void Hurry()
        {
            GroundGait.Apply(Segments, true, Owner.Movement.Body);
        }

        public override void OnCancel()
        {
            if (Active != null && (Active.Kind == Traversal.LeapOver || Active.Kind == Traversal.LedgeClimb) && Owner.Movement.Parkour != null && Owner.Movement.Parkour.IsActive)
            {
                Owner.Movement.Parkour.Cancel("Path cancelled");
            }
            if (Active != null && Active.Kind == Traversal.Ladder)
            {
                Owner.Movement.CurrentPose = Pose.Stand;
            }
            Active = null;
            Owner.Movement.IsSliding = false;
            GiveOwnPaceBack();
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override AutomatedAction Copy()
        {
            FollowPath Clone = new FollowPath(Owner, Segments, Frame, StopsAtEnd);
            Clone.Pace = Pace;
            return Clone;
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }

        public override void DrawIcon(CustomSpriteBatch g, Vector2 Position)
        {
        }

        // The clips of the climbs on the path, and of what goes under something low.
        internal override void PrepareClips()
        {
            foreach (PathSegment PlannedSegment in Segments)
            {
                if (PlannedSegment != null)
                {
                    Owner.Animation.BodyModel.PrepareAnimation(TraversalController.ClipName(PlannedSegment.Kind));
                    if (PlannedSegment.Kind == Traversal.Crawl)
                    {
                        Owner.Animation.Crawl.PrepareClips(Owner.Animation.GetHandsName());
                    }
                    else if (PlannedSegment.Kind == Traversal.Slide)
                    {
                        Owner.Animation.Slide.PrepareClips(Owner.Animation.GetHandsName());
                    }
                }
            }
        }

        internal override string HeldClip()
        {
            if (Active == null)
            {
                return null;
            }

            return TraversalController.ClipName(Active.Kind);
        }

        internal override void WriteInspection(StringBuilder Report)
        {
            Report.AppendLine("    Path: segment " + SegmentIndex + " of " + Segments.Count + ", failed " + Failed);
            for (int S = 0; S < Segments.Count; S++)
            {
                PathSegment Segment = Segments[S];
                StringBuilder PointLine = new StringBuilder();
                foreach (Vector3 PathPoint in Segment.Polyline)
                {
                    PointLine.Append(" (" + RemoteControlServer.FormatVector(PathPoint) + ")");
                }

                Report.AppendLine("    " + S + " " + Segment.Kind + ", coarse " + Segment.Coarse + ":" + PointLine);
            }
        }

        bool RollWindow()
        {
            if (Trail == null || Owner == null || SegmentIndex >= Segments.Count || !Due())
            {
                return false;
            }

            Traversal Pace = Segments[SegmentIndex].Kind;
            MapInfo Chunk;

            if (Stood != null)
            {
                Chunk = Stood;
            }
            else
            {
                Chunk = Trail.Home;
            }
            List<PathSegment> ListNext = LongRoute.Advance(Trail, Owner.Position, Chunk);
            if (ListNext.Count == 0)
            {
                return false;
            }

            GroundGait.Apply(ListNext, Pace == Traversal.Run, Owner.Movement.Body);
            Segments = ListNext;
            SegmentIndex = 0;
            // The next stretch of the trail is planned now: read its climbs ahead too.
            if (Owner.Animation.BodyModel != null)
            {
                PrepareClips();
            }
            Trail = null;
            for (int S = 0; S < Segments.Count; S++)
            {
                if (Segments[S] != null && Segments[S].Trail != null)
                {
                    Trail = Segments[S].Trail;
                    break;
                }
            }

            Active = null;
            BeginSegment();
            return true;
        }

        bool Due()
        {
            PathSegment Now = Segments[SegmentIndex];
            if (Now == null || (Now.Kind != Traversal.Walk && Now.Kind != Traversal.Run))
            {
                return false;
            }

            if (Now.Coarse)
            {
                return true;
            }

            return DetailAhead() <= NavMeshLimits.CellSize * 32f;
        }

        float DetailAhead()
        {
            float Left = 0f;
            Vector3 At = Owner.Position;
            for (int S = SegmentIndex; S < Segments.Count; S++)
            {
                PathSegment Segment = Segments[S];
                if (Segment == null || Segment.Coarse)
                {
                    break;
                }

                List<Vector3> ListLine = Segment.Polyline;
                if (ListLine == null)
                {
                    continue;
                }

                int Start = 0;
                GroundController Ground;
                if (S == SegmentIndex)
                {
                    Ground = Active as GroundController;
                }
                else
                {
                    Ground = null;
                }
                if (Ground != null)
                {
                    Start = Ground.WaypointIndex;
                }

                for (int L = Start; L < ListLine.Count; L++)
                {
                    float DX = ListLine[L].X - At.X;
                    float DY = ListLine[L].Y - At.Y;
                    Left += (float)System.Math.Sqrt(DX * DX + DY * DY);
                    At = ListLine[L];
                }
            }

            return Left;
        }

        private static bool IsOnFoot(PathSegment PlannedSegment)
        {
            return PlannedSegment.Kind == Traversal.Walk || PlannedSegment.Kind == Traversal.Run;
        }

        private void BeginSegment()
        {
            bool IsLast = SegmentIndex == Segments.Count - 1;
            bool RunsOn = !IsLast && Pace > KeepOwnPace && IsOnFoot(Segments[SegmentIndex]) && IsOnFoot(Segments[SegmentIndex + 1]);
            Active = TraversalControllers.Create(Owner, Segments[SegmentIndex], StopsAtEnd && IsLast, RunsOn);
        }
    }
}
