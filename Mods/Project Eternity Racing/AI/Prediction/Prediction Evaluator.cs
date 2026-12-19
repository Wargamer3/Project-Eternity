using System;
using System.Collections.Generic;
using System.Numerics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Scores a predicted trajectory: progress and speed along the track, distance and speed across it,
    /// facing at the evaluation step, nearness to the edge, and whether it stayed on the track.
    /// A hunting vampire scores it by how close it ends to its prey's predicted position instead.
    /// </summary>
    public class PredictionEvaluator
    {
        private const float EdgeOfTrackWidthScale = 1.1f;
        private const float EdgeOfTrackScalingWidthScale = 0.666f;

        private readonly BotPath Path;
        private readonly AIConstants AI;
        private readonly ShipSimulation Simulation;
        private readonly BotHunter Hunter;
        private readonly float EdgeOfTrackWidth;
        private readonly float EdgeOfTrackScalingWidthInverse;

        public PredictionEvaluator(BotPath Path, AIConstants AI, ShipSimulation Simulation, Vector3 VehicleBoundingBox, BotHunter Hunter)
        {
            this.Path = Path;
            this.AI = AI;
            this.Simulation = Simulation;
            this.Hunter = Hunter;

            EdgeOfTrackWidth = MathF.Max(VehicleBoundingBox.X, VehicleBoundingBox.Y) * EdgeOfTrackWidthScale;
            EdgeOfTrackScalingWidthInverse = 1f / (EdgeOfTrackWidth * EdgeOfTrackScalingWidthScale);
        }

        /// <summary>
        /// Facing at the trajectory's last location. Facing into a coming turn scores from 1 to 1.5 when a ray ahead
        /// crosses the junction toward its inside corner; otherwise it is the cosine with the desired direction.
        /// </summary>
        public void EvaluateFacing(int SegmentIndex, PredictedShipState State, PredictionResult Result)
        {
            List<TrackSegment> ListPathSegment = Path.ListPathSegment;
            int ActiveSegmentIndex = Math.Min(SegmentIndex, ListPathSegment.Count - 1);
            TrackSegment ActiveSegment = ListPathSegment[ActiveSegmentIndex];
            Vector3 Forward = new Vector3(State.Forward.X, State.Forward.Y, 0f);
            Vector3 Location = State.GetLastLocation();

            if (ActiveSegmentIndex + 1 >= ListPathSegment.Count)
            {
                Result.Facing = Vector3.Dot(ActiveSegment.Direction, Forward);
                return;
            }

            TrackSegment NextSegment = ListPathSegment[ActiveSegmentIndex + 1];
            bool IsLeftTurn = Vector3.Dot(ActiveSegment.Perpendicular, NextSegment.Direction) > 0f;
            bool IsFacingLeft = Vector3.Dot(Forward, ActiveSegment.Perpendicular) > 0f;

            if (IsLeftTurn == IsFacingLeft)
            {
                Vector3 RayEnd = Location + Forward * (ActiveSegment.Span.Length() * 2f);
                float RayFacing = ActiveSegment.DicJunctionByNextSegment[NextSegment].GetForwardRayFacing(Location, RayEnd);
                if (RayFacing > 0f)
                {
                    Result.Facing = RayFacing;
                    return;
                }
            }

            Result.Facing = Vector3.Dot(ActiveSegment.GetDesiredDirection(NextSegment, Location), Forward);
        }

        /// <summary>
        /// Measures where the trajectory ends on its segment, then scores it. Ending on the inside of a turn rewards
        /// the distance from the center line and lightens the speed across the track.
        /// </summary>
        public void EvaluatePrediction(int SegmentIndex, PredictedShipState State, PredictionResult Result)
        {
            List<TrackSegment> ListPathSegment = Path.ListPathSegment;
            int ActiveSegmentIndex = Math.Min(SegmentIndex, ListPathSegment.Count - 1);
            Vector3 Location = State.GetLastLocation();

            float Progress = ListPathSegment[ActiveSegmentIndex].GetProgress(Location);
            if (Progress >= 1f && ActiveSegmentIndex + 1 < ListPathSegment.Count)
            {
                ++ActiveSegmentIndex;
                Progress = ListPathSegment[ActiveSegmentIndex].GetProgress(Location);
            }

            TrackSegment ActiveSegment = ListPathSegment[ActiveSegmentIndex];
            float ProgressAlong = Math.Clamp(Progress, 0f, 1f);
            Result.SegmentIndex = ActiveSegmentIndex;
            Result.DistanceLeft = Math.Clamp(1f - Progress, 0f, 1f);

            float LateralOffset = ActiveSegment.GetLateralOffset(Location);
            float DistanceFromCenter = MathF.Abs(LateralOffset);
            bool IsLocationLeft = LateralOffset > 0f;
            float HalfWidth = ActiveSegment.GetHalfWidth(ProgressAlong, IsLocationLeft);
            float WidthRatio = 1f;
            if (HalfWidth != 0f)
            {
                WidthRatio = Math.Clamp(DistanceFromCenter / HalfWidth, 0f, 1f);
            }

            float DistanceAway = WidthRatio * WidthRatio;
            float InverseMaxSpeed = 1f / Simulation.MaxSpeed;
            Vector2 HorizontalSpan = new Vector2(ActiveSegment.Span.X, ActiveSegment.Span.Y);
            Vector2 HorizontalPerpendicular = new Vector2(ActiveSegment.Perpendicular.X, ActiveSegment.Perpendicular.Y);
            float VelocityTowards = MathF.Abs(Vector2.Dot(State.Velocity, HorizontalSpan)) / HorizontalSpan.Length() * InverseMaxSpeed;
            float VelocityAcross = Vector2.Dot(State.Velocity, HorizontalPerpendicular);
            float VelocityAway = MathF.Abs(VelocityAcross) * InverseMaxSpeed;
            bool IsVelocityLeft = VelocityAcross > 0f;

            if (ActiveSegmentIndex + 1 < ListPathSegment.Count)
            {
                float TurnCosine = Vector3.Dot(ListPathSegment[ActiveSegmentIndex + 1].Direction, ActiveSegment.Perpendicular);
                bool IsLeftTurn = TurnCosine > 0f;
                bool IsLocationInside = IsLeftTurn == IsLocationLeft;
                bool IsVelocityInside = IsLeftTurn == IsVelocityLeft;

                if (MathF.Abs(TurnCosine) > AI.StraightAwayCosineDefinition)
                {
                    if (IsLocationInside)
                    {
                        DistanceAway = -AI.InsideTrackBonusCoefficient * WidthRatio * WidthRatio;
                        VelocityAway *= GetInsideTurnVelocityCoefficient(IsVelocityInside);
                    }
                    else if (IsVelocityInside)
                    {
                        VelocityAway *= AI.OutsideTurnVelocityToInsideCoefficient;
                    }
                }
            }

            float DistanceToEdge = HalfWidth - DistanceFromCenter;
            Result.IsNearEdgeOfTrack = DistanceToEdge < EdgeOfTrackWidth;
            Result.ProximityToEdge = (EdgeOfTrackWidth - DistanceToEdge) * EdgeOfTrackScalingWidthInverse;

            float DistanceAlong = ActiveSegmentIndex - Path.CurrentSegmentIndex + ProgressAlong;
            Score(Result, VelocityTowards, VelocityAway, DistanceAlong, DistanceAway);
            if (Hunter.HasPrey)
            {
                Result.EvaluationScore = Hunter.GetChaseScore(Location);
            }
        }

        private float GetInsideTurnVelocityCoefficient(bool IsVelocityInside)
        {
            if (IsVelocityInside)
            {
                return AI.InsideTurnVelocityToInsideCoefficient;
            }

            return AI.InsideTurnVelocityToOutsideCoefficient;
        }

        /// <summary>
        /// A positive score shrinks near the edge. Staying on the track outweighs everything else.
        /// </summary>
        private void Score(PredictionResult Result, float VelocityTowards, float VelocityAway, float DistanceAlong, float DistanceAway)
        {
            Result.VelocityTowards = VelocityTowards;
            Result.VelocityAway = VelocityAway;
            Result.DistanceAlong = DistanceAlong;
            Result.DistanceAway = DistanceAway;

            float EvaluationScore = AI.VelocityAlongTrackCoefficient * VelocityTowards - AI.VelocityAcrossTrackCoefficient * VelocityAway
                + AI.DistanceAlongTrackCoefficient * DistanceAlong - AI.DistanceAcrossTrackCoefficient * DistanceAway + AI.FacingCoefficient * Result.Facing;

            if (EvaluationScore >= 0f && Result.IsNearEdgeOfTrack)
            {
                float Proximity = MathF.Min(Result.ProximityToEdge, 1f);
                EvaluationScore *= AI.NearEdgeCoefficient - Proximity * (AI.NearEdgeCoefficient - AI.AtEdgeCoefficient);
            }

            if (Result.IsOnTrack)
            {
                EvaluationScore += AI.OnTrackCoefficient;
            }

            Result.EvaluationScore = EvaluationScore;
        }
    }
}
