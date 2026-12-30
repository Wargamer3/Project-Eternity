using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The path of a move action on the ground. What happens to its mover on the way can end it early: one that can't walk anymore, as stuck in a web or knocked prone,
    /// stops where it is, one whose Speed drops goes only as far as a move at that Speed would, and one whose way is blocked, as by a wall raised in front of it, stops
    /// there. One that a zone keeps out from now on, as hazards it believes in, stops too, at the edge of the zone it was walking into. A jump or a climb goes on to its
    /// end first.
    /// </summary>
    public sealed class EncounterGroundMovement : FollowPath
    {
        // A walker that hasn't moved this far in this time has its way blocked.
        private const float HeadwayUnits = 1f;
        private const float BlockedSeconds = 1f;
        // How much longer than the straight line a path that counts as one is.
        private const float StraightTolerance = 1.1f;

        private readonly Skirmish Fight;
        // The path as it was planned, in the frame of the chunk the move started in: what is left of it is measured again when the Speed drops.
        private readonly MapInfo PlannedFrame;
        private List<PathSegment> ListPlannedSegment;
        // The distance the path was measured with, and the Speed of the mover then. A distance of 0 doesn't depend on the Speed, as the 5 feet of a Step.
        private float SpeedDistance;
        private float PlannedSpeed;
        // Where the walker last made headway, and the time since.
        private Vector3 HeadwayPosition;
        private float SecondsWithoutHeadway;
        // The zones that kept the mover out when it set off: the path goes around those.
        private readonly List<SpellZone> ListKnownBarringZone;
        // Where the walker last stood outside each zone, in the world. A zone it walked in from the start of its move has none.
        private readonly Dictionary<SpellZone, Vector3> DicOutsidePositionByZone;
        private readonly Dictionary<SpellZone, Vector3> DicInsidePositionByZone;
        // What the move passes through, as the space of an enemy.
        public readonly SpaceCrossing Crossing;
        // How much of the distance of the move the path spends, with what the terrain adds, in world units.
        public float SpentUnits;
        // The mover goes on its hands and knees: being prone doesn't stop it.
        public bool IsCrawl;

        // How far the path planned goes, whatever the terrain adds.
        public float GetPlannedLength()
        {
            float Length = 0f;
            foreach (PathSegment PlannedSegment in ListPlannedSegment)
            {
                for (int P = 1; P < PlannedSegment.Polyline.Count; P++)
                {
                    Length += Vector3.Distance(PlannedSegment.Polyline[P - 1], PlannedSegment.Polyline[P]);
                }
            }

            return Length;
        }

        public EncounterGroundMovement(Skirmish Fight, PlayerCharacter Owner, List<PathSegment> Segments, MapInfo Frame, float SpeedDistance)
            : this(Fight, Owner, Segments, Frame, SpeedDistance, new SpaceCrossing(Owner))
        {
        }

        public EncounterGroundMovement(Skirmish Fight, PlayerCharacter Owner, List<PathSegment> Segments, MapInfo Frame, float SpeedDistance, SpaceCrossing Crossing)
            : base(Owner, Segments, Frame, true)
        {
            this.Fight = Fight;
            this.Crossing = Crossing;
            this.SpeedDistance = SpeedDistance;
            PlannedFrame = Frame;
            PlannedSpeed = PracticeMath.StrideUnits(Owner);
            ListKnownBarringZone = new List<SpellZone>();
            foreach (SpellZone ActiveZone in Fight.GetSpellZones())
            {
                if (ActiveZone.Bars(Owner))
                {
                    ListKnownBarringZone.Add(ActiveZone);
                }

                // Something else than a walk took it out of the zone, as a push.
                if (ActiveZone.Holds(Owner))
                {
                    ActiveZone.GetCreatureState(Owner).IsHeld = false;
                }
            }

            DicOutsidePositionByZone = new Dictionary<SpellZone, Vector3>();
            DicInsidePositionByZone = new Dictionary<SpellZone, Vector3>();
            ListPlannedSegment = new List<PathSegment>();
            foreach (PathSegment PlannedSegment in Segments)
            {
                ListPlannedSegment.Add(CopySegment(PlannedSegment));
            }
        }

        private static PathSegment CopySegment(PathSegment SourceSegment)
        {
            PathSegment CopiedSegment = new PathSegment();
            CopiedSegment.Kind = SourceSegment.Kind;
            CopiedSegment.RequiredPose = SourceSegment.RequiredPose;
            CopiedSegment.Surface = SourceSegment.Surface;
            CopiedSegment.Polyline.AddRange(SourceSegment.Polyline);
            return CopiedSegment;
        }

        // Where the path as it was planned ends, in the frame of the chunk the move starts in.
        public Vector3 GetEnd()
        {
            List<Vector3> ListLastPoint = ListPlannedSegment[ListPlannedSegment.Count - 1].Polyline;
            return ListLastPoint[ListLastPoint.Count - 1];
        }

        // False for a path that turns, as around a wall, beyond the detours of a run over uneven ground.
        public bool IsStraight()
        {
            float LengthUnits = 0f;
            foreach (PathSegment PlannedSegment in ListPlannedSegment)
            {
                for (int P = 1; P < PlannedSegment.Polyline.Count; P++)
                {
                    LengthUnits += Vector3.Distance(PlannedSegment.Polyline[P - 1], PlannedSegment.Polyline[P]);
                }
            }

            return LengthUnits <= Vector3.Distance(ListPlannedSegment[0].Polyline[0], GetEnd()) * StraightTolerance;
        }

        public override void OnStarted()
        {
            Crossing.Open(Fight);
            base.OnStarted();
        }

        public override void OnCancel()
        {
            base.OnCancel();
            Crossing.Close(Fight);
        }

        public override bool Update(GameTime gameTime)
        {
            if (SegmentIndex < Segments.Count)
            {
                KeepFrame();
                NotePositions();
                SpellZone NewBarringZone = GetNewBarringZone();
                SpellZone HoldingZone = GetHoldingZone();
                if (NewBarringZone != null)
                {
                    StopAtEdge(NewBarringZone);
                }
                else if (HoldingZone != null)
                {
                    GoBackInside(HoldingZone);
                }
                else if (Owner.CurrentHP <= 0 || (Owner.Combat.Prone && !IsCrawl) || Owner.Combat.Immobilized || Crossing.IsBarred())
                {
                    StopWalking();
                }
                else
                {
                    FollowSpeed();
                    StopWhenBlocked(gameTime);
                }
            }

            bool IsGoingOn = base.Update(gameTime);
            if (IsGoingOn)
            {
                Crossing.Follow();
            }
            else
            {
                Crossing.Close(Fight);
                Owner.Combat.LeftMoveUnits = System.Math.Max(0f, SpeedDistance - SpentUnits);
            }

            return IsGoingOn;
        }

        // Where the mover last stood out of each zone, and in it.
        private void NotePositions()
        {
            Vector3 WorldPosition = ChunkOrigin.ModelWorld(Owner.Position, ChunkOrigin.Shift(Frame));
            foreach (SpellZone ActiveZone in Fight.GetSpellZones())
            {
                if (ActiveZone.ContainsSpaceAt(Owner.Position, Frame, SpellDamageArea.GetLargerSpaceUnits(Owner)))
                {
                    DicInsidePositionByZone[ActiveZone] = WorldPosition;
                }
                else
                {
                    DicOutsidePositionByZone[ActiveZone] = WorldPosition;
                }
            }
        }

        // The zone the mover fails to leave. Null when there is none.
        private SpellZone GetHoldingZone()
        {
            foreach (SpellZone ActiveZone in Fight.GetSpellZones())
            {
                if (ActiveZone.Holds(Owner))
                {
                    return ActiveZone;
                }
            }

            return null;
        }

        // Ends the walk of a creature that fails to leave a zone, where it last stood in it.
        private void GoBackInside(SpellZone HoldingZone)
        {
            bool WalkedOut = IsWalking() && DicInsidePositionByZone.ContainsKey(HoldingZone);
            StopWalking();
            if (WalkedOut)
            {
                Vector3 InsidePosition = DicInsidePositionByZone[HoldingZone];
                ChunkCross.Settle(Owner, InsidePosition.X, InsidePosition.Z, InsidePosition.Y);
                Owner.Movement.SetPosition(Owner.Position);
            }

            HoldingZone.KeepInside(Owner);
        }

        // The zone that keeps the mover out since it set off. Null when there is none.
        private SpellZone GetNewBarringZone()
        {
            foreach (SpellZone ActiveZone in Fight.GetSpellZones())
            {
                if (ActiveZone.Bars(Owner) && !ListKnownBarringZone.Contains(ActiveZone))
                {
                    return ActiveZone;
                }
            }

            return null;
        }

        // Ends the walk of a creature that a zone started to keep out as it walked in: it stands where it last was outside, not in the zone, which it could leave by the
        // other side. One that was in the zone from the start stops where it is.
        private void StopAtEdge(SpellZone BarringZone)
        {
            bool WalkedIn = IsWalking() && DicOutsidePositionByZone.ContainsKey(BarringZone) && BarringZone.ContainsSpaceAt(Owner.Position, Frame, SpellDamageArea.GetLargerSpaceUnits(Owner));
            StopWalking();
            if (WalkedIn)
            {
                Vector3 OutsidePosition = DicOutsidePositionByZone[BarringZone];
                ChunkCross.Settle(Owner, OutsidePosition.X, OutsidePosition.Z, OutsidePosition.Y);
                Owner.Movement.SetPosition(Owner.Position);
            }
        }

        // Ends the walk of a creature that pushes against something the path didn't know of, as a wall raised on the way, or a house a broken bridge passed over.
        private void StopWhenBlocked(GameTime gameTime)
        {
            bool IsGettingUp = Owner.Movement.Seating.Active || Owner.Movement.BedRest.Active;
            if (SegmentIndex >= Segments.Count || !IsWalking() || IsGettingUp || Vector3.Distance(Owner.Position, HeadwayPosition) >= HeadwayUnits)
            {
                HeadwayPosition = Owner.Position;
                SecondsWithoutHeadway = 0f;
                return;
            }

            SecondsWithoutHeadway += (float)gameTime.ElapsedGameTime.TotalSeconds;
            if (SecondsWithoutHeadway >= BlockedSeconds)
            {
                Fight.LastResult = "Something blocks the way of " + Owner.Name + ".";
                StopWalking();
            }
        }

        private bool IsWalking()
        {
            return Segments[SegmentIndex].Kind == Traversal.Walk || Segments[SegmentIndex].Kind == Traversal.Run;
        }

        public bool HasWayAhead()
        {
            return SegmentIndex < Segments.Count;
        }

        // False in the middle of a jump or a climb, and once the path is over.
        public bool IsOnItsFeet()
        {
            return HasWayAhead() && IsWalking();
        }

        // What a unit of the way costs on average, with what the terrain adds.
        public float GetGroundCost()
        {
            float PlannedLength = GetPlannedLength();
            if (PlannedLength <= 0f)
            {
                return 1f;
            }

            return SpentUnits / PlannedLength;
        }

        // Drops the path ahead: all of it for a mover that walks, or what follows the jump or the climb it is in.
        public void StopWalking()
        {
            int FirstDroppedSegment = SegmentIndex + 1;
            if (IsWalking())
            {
                FirstDroppedSegment = SegmentIndex;
                base.OnCancel();
            }

            Segments.RemoveRange(FirstDroppedSegment, Segments.Count - FirstDroppedSegment);
        }

        // Only a Speed lower than the lowest one so far changes the path: the move never gets longer.
        private void FollowSpeed()
        {
            float CurrentSpeed = PracticeMath.StrideUnits(Owner);
            if (SpeedDistance <= 0f || CurrentSpeed >= PlannedSpeed - .01f)
            {
                return;
            }

            SpeedDistance *= CurrentSpeed / PlannedSpeed;
            PlannedSpeed = CurrentSpeed;
            StrideBudget Budget = new StrideBudget(Owner, PlannedFrame, Fight.GetSpellZones(), SpeedDistance, ListPlannedSegment[0].Polyline[0]);
            ListPlannedSegment = Budget.GetCoveredSegments(ListPlannedSegment);
            if (ListPlannedSegment.Count <= SegmentIndex)
            {
                StopWalking();
                return;
            }

            FollowPlannedSegments();
        }

        // Replaces the path ahead with the part of the planned one the mover hasn't walked yet.
        private void FollowPlannedSegments()
        {
            int FirstReplacedSegment = SegmentIndex + 1;
            if (IsWalking())
            {
                FirstReplacedSegment = SegmentIndex;
                base.OnCancel();
            }

            Segments.RemoveRange(FirstReplacedSegment, Segments.Count - FirstReplacedSegment);
            for (int S = FirstReplacedSegment; S < ListPlannedSegment.Count; S++)
            {
                PathSegment SegmentAhead = CopySegment(ListPlannedSegment[S]);
                for (int P = 0; P < SegmentAhead.Polyline.Count; P++)
                {
                    SegmentAhead.Polyline[P] = ChunkOrigin.Rebase(SegmentAhead.Polyline[P], PlannedFrame, Frame);
                }

                if (S == SegmentIndex)
                {
                    DropWalkedPoints(SegmentAhead.Polyline);
                }

                Segments.Add(SegmentAhead);
            }
        }

        // Keeps the points after the place on the line nearest to the mover, which it goes on from.
        private void DropWalkedPoints(List<Vector3> ListPoint)
        {
            int NearestPoint = 1;
            bool IsAtEnd = false;
            float NearestDistance = float.MaxValue;
            for (int P = 1; P < ListPoint.Count; P++)
            {
                Vector3 Way = ListPoint[P] - ListPoint[P - 1];
                float Progress = 0f;
                if (Way.LengthSquared() > .0001f)
                {
                    Progress = MathHelper.Clamp(Vector3.Dot(Owner.Position - ListPoint[P - 1], Way) / Way.LengthSquared(), 0f, 1f);
                }

                float Distance = Vector3.Distance(Owner.Position, ListPoint[P - 1] + Way * Progress);
                if (Distance < NearestDistance)
                {
                    NearestDistance = Distance;
                    NearestPoint = P;
                    IsAtEnd = P == ListPoint.Count - 1 && Progress >= 1f;
                }
            }

            ListPoint.RemoveRange(0, NearestPoint);
            if (IsAtEnd)
            {
                ListPoint.Clear();
            }

            ListPoint.Insert(0, Owner.Position);
        }

        protected override AutomatedAction Copy()
        {
            EncounterGroundMovement CopiedMovement = new EncounterGroundMovement(Fight, Owner, Segments, Frame, SpeedDistance, Crossing);
            CopiedMovement.IsCrawl = IsCrawl;
            return CopiedMovement;
        }
    }
}
