using System;
using System.Collections.Generic;
using System.Numerics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The racing line the bots follow, built from a race track's objects and links, and the track's checkpoints in their order.
    /// The race goes from checkpoint to checkpoint, so a link is a segment once for each checkpoint the ships head for over it: a segment leads
    /// to its target checkpoint, and at that checkpoint the next segments lead to the following one. The ships start at the player starts,
    /// heading for the first checkpoint, which is the finish line.
    /// From each object, the segments follow the native bots' choice: the object's choices toward the target checkpoint, drawn by weight,
    /// a jump before the others, or else the link that leads to the checkpoint by the shortest path. A segment the bots never draw,
    /// with a weight of 0, is the shortest way around a jump, which a bot that cannot make the jump takes instead.
    /// Each segment stores the shortest distance from its end to the finish line.
    /// </summary>
    public class RacingTrack
    {
        public readonly List<TrackSegment> ListSegment;
        public readonly Dictionary<TrackSegment, float> DicDistanceToFinishBySegment;
        /// <summary>
        /// Shortest distance from the finish line around the track and back to it.
        /// </summary>
        public readonly float LapDistance;
        public readonly List<TrackCheckpoint> ListCheckpoint;
        private readonly RaceTrackLayout Layout;
        /// <summary>
        /// For each target checkpoint, the shortest path distance from each object to that checkpoint.
        /// </summary>
        private readonly List<Dictionary<RaceTrackObject, float>> ListDicCostByObject;
        /// <summary>
        /// For each target checkpoint, the links taken from each object reached while heading for it, with their weights.
        /// </summary>
        private readonly List<Dictionary<RaceTrackObject, List<RaceTrackLink>>> ListDicLeavingLinkByObject;
        private readonly List<Dictionary<RaceTrackObject, List<int>>> ListDicLeavingWeightByObject;
        private readonly List<Dictionary<RaceTrackObject, List<float>>> ListDicLeavingCostByObject;
        private readonly List<Dictionary<RaceTrackLink, TrackSegment>> ListDicSegmentByLink;

        public RacingTrack(RaceTrackLayout Layout, RaceTrackScenery Scenery)
        {
            this.Layout = Layout;

            ListSegment = new List<TrackSegment>();
            DicDistanceToFinishBySegment = new Dictionary<TrackSegment, float>();
            ListCheckpoint = new List<TrackCheckpoint>();
            ListDicCostByObject = new List<Dictionary<RaceTrackObject, float>>();
            ListDicLeavingLinkByObject = new List<Dictionary<RaceTrackObject, List<RaceTrackLink>>>();
            ListDicLeavingWeightByObject = new List<Dictionary<RaceTrackObject, List<int>>>();
            ListDicLeavingCostByObject = new List<Dictionary<RaceTrackObject, List<float>>>();
            ListDicSegmentByLink = new List<Dictionary<RaceTrackLink, TrackSegment>>();

            List<RaceTrackObject> ListTrackObject = new List<RaceTrackObject>();
            ListTrackObject.AddRange(Layout.ListCheckpoint);
            ListTrackObject.AddRange(Layout.ListWeaponGate);
            ListTrackObject.AddRange(Layout.ListPathNode);
            ListTrackObject.AddRange(Layout.ListRepairBay);
            ListTrackObject.AddRange(Layout.ListPlayerStart);

            for (int C = 0; C < Layout.ListCheckpoint.Count; ++C)
            {
                ListDicCostByObject.Add(GetCostsToObject(ListTrackObject, Layout.ListCheckpoint[C]));
                ListDicLeavingLinkByObject.Add(new Dictionary<RaceTrackObject, List<RaceTrackLink>>());
                ListDicLeavingWeightByObject.Add(new Dictionary<RaceTrackObject, List<int>>());
                ListDicLeavingCostByObject.Add(new Dictionary<RaceTrackObject, List<float>>());
                ListDicSegmentByLink.Add(new Dictionary<RaceTrackLink, TrackSegment>());
            }

            AddLeavingLinks();
            CreateSegments();
            ComputeDistancesToFinish();

            LapDistance = float.PositiveInfinity;
            foreach (TrackSegment LapStartSegment in GetLeavingSegments(Layout.ListCheckpoint[0], GetCheckpointIndexAfter(0)))
            {
                LapDistance = MathF.Min(LapDistance, LapStartSegment.Span.Length() + DicDistanceToFinishBySegment[LapStartSegment]);
            }

            CreateCheckpoints(Scenery);
        }

        /// <summary>
        /// Dijkstra over the links walked backward from the target, each as long as the straight line between its objects.
        /// Objects that never reach the target are left out.
        /// </summary>
        private static Dictionary<RaceTrackObject, float> GetCostsToObject(List<RaceTrackObject> ListTrackObject, RaceTrackObject TargetObject)
        {
            Dictionary<RaceTrackObject, float> DicCostByObject = new Dictionary<RaceTrackObject, float>();
            List<RaceTrackObject> ListOpenObject = new List<RaceTrackObject>();
            DicCostByObject.Add(TargetObject, 0f);
            ListOpenObject.Add(TargetObject);

            while (ListOpenObject.Count > 0)
            {
                RaceTrackObject NearestObject = ListOpenObject[0];
                foreach (RaceTrackObject OpenObject in ListOpenObject)
                {
                    if (DicCostByObject[OpenObject] < DicCostByObject[NearestObject])
                    {
                        NearestObject = OpenObject;
                    }
                }

                ListOpenObject.Remove(NearestObject);
                foreach (RaceTrackObject StartObject in ListTrackObject)
                {
                    RaceTrackLink LinkToNearest = StartObject.GetLinkTo(NearestObject);
                    if (LinkToNearest == null)
                    {
                        continue;
                    }

                    float Cost = DicCostByObject[NearestObject] + GetLinkLength(LinkToNearest);
                    if (!DicCostByObject.ContainsKey(StartObject))
                    {
                        DicCostByObject.Add(StartObject, Cost);
                        ListOpenObject.Add(StartObject);
                    }
                    else if (Cost < DicCostByObject[StartObject])
                    {
                        DicCostByObject[StartObject] = Cost;
                    }
                }
            }

            return DicCostByObject;
        }

        private static float GetLinkLength(RaceTrackLink ActiveLink)
        {
            return Vector3.Distance(ActiveLink.StartObject.Location, ActiveLink.EndObject.Location);
        }

        /// <summary>
        /// Reaching the checkpoint a ship heads for turns it toward the next one.
        /// </summary>
        private int GetCheckpointIndexAfter(int CheckpointIndex)
        {
            return (CheckpointIndex + 1) % Layout.ListCheckpoint.Count;
        }

        private int GetTargetCheckpointIndex(RaceTrackObject ReachedObject, int TargetCheckpointIndex)
        {
            if (ReachedObject == Layout.ListCheckpoint[TargetCheckpointIndex])
            {
                return GetCheckpointIndexAfter(TargetCheckpointIndex);
            }

            return TargetCheckpointIndex;
        }

        /// <summary>
        /// Walks the track from the player starts, or from the finish line when it has none, recording the links taken from each object
        /// for each checkpoint it is reached heading for.
        /// </summary>
        private void AddLeavingLinks()
        {
            List<RaceTrackObject> ListOpenObject = new List<RaceTrackObject>();
            List<int> ListOpenTargetCheckpointIndex = new List<int>();

            foreach (RaceTrackObject PlayerStart in Layout.ListPlayerStart)
            {
                ListOpenObject.Add(PlayerStart);
                ListOpenTargetCheckpointIndex.Add(0);
            }

            if (Layout.ListPlayerStart.Count == 0)
            {
                ListOpenObject.Add(Layout.ListCheckpoint[0]);
                ListOpenTargetCheckpointIndex.Add(GetCheckpointIndexAfter(0));
            }

            while (ListOpenObject.Count > 0)
            {
                RaceTrackObject ReachedObject = ListOpenObject[ListOpenObject.Count - 1];
                int TargetCheckpointIndex = ListOpenTargetCheckpointIndex[ListOpenTargetCheckpointIndex.Count - 1];
                ListOpenObject.RemoveAt(ListOpenObject.Count - 1);
                ListOpenTargetCheckpointIndex.RemoveAt(ListOpenTargetCheckpointIndex.Count - 1);

                if (ListDicLeavingLinkByObject[TargetCheckpointIndex].ContainsKey(ReachedObject))
                {
                    continue;
                }

                List<RaceTrackLink> ListLeavingLink = new List<RaceTrackLink>();
                List<int> ListLeavingWeight = new List<int>();
                List<float> ListLeavingCost = new List<float>();
                AddChosenLinks(ReachedObject, TargetCheckpointIndex, ListLeavingLink, ListLeavingWeight, ListLeavingCost);
                ListDicLeavingLinkByObject[TargetCheckpointIndex].Add(ReachedObject, ListLeavingLink);
                ListDicLeavingWeightByObject[TargetCheckpointIndex].Add(ReachedObject, ListLeavingWeight);
                ListDicLeavingCostByObject[TargetCheckpointIndex].Add(ReachedObject, ListLeavingCost);

                foreach (RaceTrackLink LeavingLink in ListLeavingLink)
                {
                    ListOpenObject.Add(LeavingLink.EndObject);
                    ListOpenTargetCheckpointIndex.Add(GetTargetCheckpointIndex(LeavingLink.EndObject, TargetCheckpointIndex));
                }
            }
        }

        /// <summary>
        /// The native bot uses the object's choices when they lead to the target checkpoint and some has a positive weight: the only choice,
        /// else the first jump, else a draw among the choices by weight, or the choice an intelligent bot picks by cost. Otherwise it takes the next link
        /// on the shortest path. Each choice keeps its weight and its cost to the checkpoint. A jump keeps the shortest path's link as its way around,
        /// with a weight of 0.
        /// </summary>
        private void AddChosenLinks(RaceTrackObject ReachedObject, int TargetCheckpointIndex, List<RaceTrackLink> ListLeavingLink, List<int> ListLeavingWeight,
            List<float> ListLeavingCost)
        {
            RaceTrackLink ShortestLink = GetShortestLink(ReachedObject, TargetCheckpointIndex);
            if (ReachedObject.ListChoice.Count > 0 && ReachedObject.ListChoice[0].CheckpointIndex == TargetCheckpointIndex && GetPositiveWeightSum(ReachedObject) > 0)
            {
                if (ReachedObject.ListChoice.Count == 1)
                {
                    RaceTrackChoice OnlyChoice = ReachedObject.ListChoice[0];
                    AddLink(ReachedObject.GetLinkTo(OnlyChoice.Destination), 1, OnlyChoice.CostToCheckpoint, ListLeavingLink, ListLeavingWeight, ListLeavingCost);
                }
                else
                {
                    foreach (RaceTrackChoice ActiveChoice in ReachedObject.ListChoice)
                    {
                        if (ActiveChoice.Weight > 0 || ActiveChoice.IsJump)
                        {
                            AddLink(ReachedObject.GetLinkTo(ActiveChoice.Destination), ActiveChoice.Weight, ActiveChoice.CostToCheckpoint, ListLeavingLink, ListLeavingWeight, ListLeavingCost);
                        }
                    }

                    if (GetFirstJumpChoice(ReachedObject) != null)
                    {
                        AddLink(ShortestLink, 0, GetShortestLinkCost(ShortestLink, TargetCheckpointIndex), ListLeavingLink, ListLeavingWeight, ListLeavingCost);
                    }
                }
            }

            if (ListLeavingLink.Count == 0)
            {
                AddLink(ShortestLink, 1, GetShortestLinkCost(ShortestLink, TargetCheckpointIndex), ListLeavingLink, ListLeavingWeight, ListLeavingCost);
            }
        }

        /// <summary>
        /// A link the object lacks, or a way around that is already one of the choices, adds nothing.
        /// </summary>
        private static void AddLink(RaceTrackLink AddedLink, int Weight, float Cost, List<RaceTrackLink> ListLeavingLink, List<int> ListLeavingWeight, List<float> ListLeavingCost)
        {
            if (AddedLink == null || ListLeavingLink.Contains(AddedLink))
            {
                return;
            }

            ListLeavingLink.Add(AddedLink);
            ListLeavingWeight.Add(Weight);
            ListLeavingCost.Add(Cost);
        }

        /// <summary>
        /// The link's length and its end's path distance to the checkpoint. 0 without a link, which adds nothing.
        /// </summary>
        private float GetShortestLinkCost(RaceTrackLink ShortestLink, int TargetCheckpointIndex)
        {
            if (ShortestLink == null)
            {
                return 0f;
            }

            return GetLinkLength(ShortestLink) + ListDicCostByObject[TargetCheckpointIndex][ShortestLink.EndObject];
        }

        private static int GetPositiveWeightSum(RaceTrackObject ReachedObject)
        {
            int PositiveWeightSum = 0;
            foreach (RaceTrackChoice ActiveChoice in ReachedObject.ListChoice)
            {
                if (ActiveChoice.Weight > 0)
                {
                    PositiveWeightSum += ActiveChoice.Weight;
                }
            }

            return PositiveWeightSum;
        }

        private static RaceTrackChoice GetFirstJumpChoice(RaceTrackObject ReachedObject)
        {
            foreach (RaceTrackChoice ActiveChoice in ReachedObject.ListChoice)
            {
                if (ActiveChoice.IsJump)
                {
                    return ActiveChoice;
                }
            }

            return null;
        }

        /// <summary>
        /// The link whose length and end's path distance to the target checkpoint add up to the least, null when no link reaches it.
        /// </summary>
        private RaceTrackLink GetShortestLink(RaceTrackObject ReachedObject, int TargetCheckpointIndex)
        {
            Dictionary<RaceTrackObject, float> DicCostByObject = ListDicCostByObject[TargetCheckpointIndex];
            RaceTrackLink ShortestLink = null;
            float ShortestCost = float.MaxValue;

            foreach (RaceTrackLink LeavingLink in ReachedObject.ListLink)
            {
                if (!DicCostByObject.ContainsKey(LeavingLink.EndObject))
                {
                    continue;
                }

                float Cost = GetLinkLength(LeavingLink) + DicCostByObject[LeavingLink.EndObject];
                if (Cost < ShortestCost)
                {
                    ShortestCost = Cost;
                    ShortestLink = LeavingLink;
                }
            }

            return ShortestLink;
        }

        /// <summary>
        /// One segment per link taken toward each checkpoint, then each segment leads to the links taken from its end.
        /// </summary>
        private void CreateSegments()
        {
            for (int C = 0; C < ListDicLeavingLinkByObject.Count; ++C)
            {
                foreach (List<RaceTrackLink> ListLeavingLink in ListDicLeavingLinkByObject[C].Values)
                {
                    foreach (RaceTrackLink LeavingLink in ListLeavingLink)
                    {
                        TrackSegment NewSegment = CreateSegment(LeavingLink, C);
                        ListDicSegmentByLink[C].Add(LeavingLink, NewSegment);
                        ListSegment.Add(NewSegment);
                    }
                }
            }

            for (int C = 0; C < ListDicSegmentByLink.Count; ++C)
            {
                foreach (KeyValuePair<RaceTrackLink, TrackSegment> SegmentByLink in ListDicSegmentByLink[C])
                {
                    RaceTrackObject EndObject = SegmentByLink.Key.EndObject;
                    int NextTargetCheckpointIndex = GetTargetCheckpointIndex(EndObject, C);
                    TrackSegment ActiveSegment = SegmentByLink.Value;
                    ActiveSegment.ListNextSegment.AddRange(GetLeavingSegments(EndObject, NextTargetCheckpointIndex));
                    ActiveSegment.ListNextWeight.AddRange(ListDicLeavingWeightByObject[NextTargetCheckpointIndex][EndObject]);
                    ActiveSegment.ListNextCost.AddRange(ListDicLeavingCostByObject[NextTargetCheckpointIndex][EndObject]);
                }
            }

            foreach (TrackSegment ActiveSegment in ListSegment)
            {
                foreach (TrackSegment NextSegment in ActiveSegment.ListNextSegment)
                {
                    ActiveSegment.DicJunctionByNextSegment.Add(NextSegment, new TrackJunction(ActiveSegment, NextSegment));
                }
            }
        }

        /// <summary>
        /// An object never reached while heading for the checkpoint, as on a track still being laid out in the editor, leads nowhere.
        /// </summary>
        private List<TrackSegment> GetLeavingSegments(RaceTrackObject ReachedObject, int TargetCheckpointIndex)
        {
            List<TrackSegment> ListLeavingSegment = new List<TrackSegment>();
            if (!ListDicLeavingLinkByObject[TargetCheckpointIndex].ContainsKey(ReachedObject))
            {
                return ListLeavingSegment;
            }

            foreach (RaceTrackLink LeavingLink in ListDicLeavingLinkByObject[TargetCheckpointIndex][ReachedObject])
            {
                ListLeavingSegment.Add(ListDicSegmentByLink[TargetCheckpointIndex][LeavingLink]);
            }

            return ListLeavingSegment;
        }

        /// <summary>
        /// The native Left widths are on the side the segment's Perpendicular points away from, its Right side.
        /// A segment is a jump when its start's choices jump to its end.
        /// </summary>
        private static TrackSegment CreateSegment(RaceTrackLink ActiveLink, int TargetCheckpointIndex)
        {
            bool IsJump = false;
            foreach (RaceTrackChoice ActiveChoice in ActiveLink.StartObject.ListChoice)
            {
                if (ActiveChoice.IsJump && ActiveChoice.Destination == ActiveLink.EndObject)
                {
                    IsJump = true;
                }
            }

            return new TrackSegment(ActiveLink.StartObject.Location, ActiveLink.EndObject.Location, ActiveLink.StartRightWidth, ActiveLink.StartLeftWidth,
                ActiveLink.EndRightWidth, ActiveLink.EndLeftWidth, IsJump, TargetCheckpointIndex);
        }

        /// <summary>
        /// A segment reaching the finish line while heading for it ends the lap. Any other goes from end to end through its best next segment.
        /// Segments that never reach the finish keep an infinite distance.
        /// </summary>
        private void ComputeDistancesToFinish()
        {
            RaceTrackObject FinishCheckpoint = Layout.ListCheckpoint[0];
            List<TrackSegment> ListOpenSegment = new List<TrackSegment>();

            foreach (KeyValuePair<RaceTrackLink, TrackSegment> SegmentByLink in ListDicSegmentByLink[0])
            {
                if (SegmentByLink.Key.EndObject == FinishCheckpoint)
                {
                    DicDistanceToFinishBySegment.Add(SegmentByLink.Value, 0f);
                }
            }

            foreach (TrackSegment ActiveSegment in ListSegment)
            {
                if (!DicDistanceToFinishBySegment.ContainsKey(ActiveSegment))
                {
                    DicDistanceToFinishBySegment.Add(ActiveSegment, float.PositiveInfinity);
                    ListOpenSegment.Add(ActiveSegment);
                }
            }

            bool HasChanged = true;
            while (HasChanged)
            {
                HasChanged = false;

                foreach (TrackSegment ActiveSegment in ListOpenSegment)
                {
                    foreach (TrackSegment NextSegment in ActiveSegment.ListNextSegment)
                    {
                        float DistanceToFinish = NextSegment.Span.Length() + DicDistanceToFinishBySegment[NextSegment];
                        if (DistanceToFinish < DicDistanceToFinishBySegment[ActiveSegment])
                        {
                            DicDistanceToFinishBySegment[ActiveSegment] = DistanceToFinish;
                            HasChanged = true;
                        }
                    }
                }
            }
        }

        /// <summary>
        /// A checkpoint's gate is its class's gate, the first checkpoint's class being the start's, crossed along the way the segments leave it.
        /// The distance from a gate to the lap's end is the distance between its distance to the finish line and the first gate's, around the lap.
        /// </summary>
        private void CreateCheckpoints(RaceTrackScenery Scenery)
        {
            List<float> ListDistanceToFinish = new List<float>();
            foreach (RaceTrackObject Checkpoint in Layout.ListCheckpoint)
            {
                ListDistanceToFinish.Add(GetLowestDistanceToFinish(Checkpoint.Location));
            }

            for (int C = 0; C < Layout.ListCheckpoint.Count; ++C)
            {
                RaceTrackObject Checkpoint = Layout.ListCheckpoint[C];
                RaceTrackObjectClass CheckpointClass = Scenery.CheckpointClass;
                if (C == 0)
                {
                    CheckpointClass = Scenery.StartCheckpointClass;
                }

                Vector3 AxisX;
                Vector3 AxisY;
                Vector3 AxisZ;
                Checkpoint.GetAxes(out AxisX, out AxisY, out AxisZ);
                Vector3 GateDirection = CheckpointClass.GateDirection;
                Vector3 Direction = Vector3.Normalize(AxisX * GateDirection.X + AxisY * GateDirection.Y + AxisZ * GateDirection.Z);
                Vector3 RaceDirection = Vector3.Zero;
                foreach (TrackSegment LeavingSegment in GetLeavingSegments(Checkpoint, GetCheckpointIndexAfter(C)))
                {
                    RaceDirection += LeavingSegment.Direction;
                }

                if (Vector3.Dot(Direction, RaceDirection) < 0f)
                {
                    Direction = -Direction;
                }

                float GateScale = CheckpointClass.DrawScale * Checkpoint.Scale;
                float DistanceToLapEnd = WrapToLap(ListDistanceToFinish[C] - ListDistanceToFinish[0]);

                ListCheckpoint.Add(new TrackCheckpoint(C, Checkpoint.Location, Direction, AxisX, AxisZ, CheckpointClass.GateWidth * GateScale * 0.5f,
                    CheckpointClass.GateHeight * GateScale * 0.5f, ListDistanceToFinish[C], DistanceToLapEnd));
            }
        }

        /// <summary>
        /// The distance brought within one lap, from 0 up to the lap's distance.
        /// </summary>
        public float WrapToLap(float Distance)
        {
            float WrappedDistance = Distance % LapDistance;
            if (WrappedDistance < 0f)
            {
                WrappedDistance += LapDistance;
            }

            return WrappedDistance;
        }

        /// <summary>
        /// Distance left in the lap from a location, on the segment holding it nearest the finish, or on the closest segment when none holds it.
        /// </summary>
        public float GetLowestDistanceToFinish(Vector3 Location)
        {
            float LowestDistanceToFinish = float.MaxValue;

            foreach (TrackSegment ActiveSegment in ListSegment)
            {
                if (ActiveSegment.IsInside(Location, 0f))
                {
                    LowestDistanceToFinish = MathF.Min(LowestDistanceToFinish, GetDistanceToFinish(ActiveSegment, Location));
                }
            }

            if (LowestDistanceToFinish == float.MaxValue)
            {
                return GetDistanceToFinish(GetClosestSegment(Location), Location);
            }

            return LowestDistanceToFinish;
        }

        /// <summary>
        /// Distance left in the lap from a location on the segment.
        /// </summary>
        public float GetDistanceToFinish(TrackSegment ActiveSegment, Vector3 Location)
        {
            return Vector3.Distance(Location, ActiveSegment.EndLocation) + DicDistanceToFinishBySegment[ActiveSegment];
        }

        /// <summary>
        /// Segment whose surface comes nearest the location, where a new path starts.
        /// </summary>
        public TrackSegment GetClosestSegment(Vector3 Location)
        {
            TrackSegment ClosestSegment = ListSegment[0];
            float ClosestDistanceSquared = float.MaxValue;

            foreach (TrackSegment ActiveSegment in ListSegment)
            {
                float DistanceSquared = Vector3.DistanceSquared(ActiveSegment.GetClosestLocation(Location), Location);
                if (DistanceSquared < ClosestDistanceSquared)
                {
                    ClosestDistanceSquared = DistanceSquared;
                    ClosestSegment = ActiveSegment;
                }
            }

            return ClosestSegment;
        }
    }
}
