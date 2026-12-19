namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// One tested input and how its predicted trajectory scored.
    /// </summary>
    public class PredictionResult
    {
        public float Turn;
        public float Thrust;
        public float Roll;
        public bool IsOnTrack;
        public float Facing;
        public float VelocityTowards;
        public float VelocityAway;
        public float DistanceAlong;
        public float DistanceAway;
        public bool IsNearEdgeOfTrack;
        public float ProximityToEdge;
        public int SegmentIndex;
        public float DistanceLeft;
        public float EvaluationScore;

        public bool IsBetterThan(PredictionResult OtherResult)
        {
            return EvaluationScore > OtherResult.EvaluationScore;
        }

        public void CopyFrom(PredictionResult SourceResult)
        {
            Turn = SourceResult.Turn;
            Thrust = SourceResult.Thrust;
            Roll = SourceResult.Roll;
            IsOnTrack = SourceResult.IsOnTrack;
            Facing = SourceResult.Facing;
            VelocityTowards = SourceResult.VelocityTowards;
            VelocityAway = SourceResult.VelocityAway;
            DistanceAlong = SourceResult.DistanceAlong;
            DistanceAway = SourceResult.DistanceAway;
            IsNearEdgeOfTrack = SourceResult.IsNearEdgeOfTrack;
            ProximityToEdge = SourceResult.ProximityToEdge;
            SegmentIndex = SourceResult.SegmentIndex;
            DistanceLeft = SourceResult.DistanceLeft;
            EvaluationScore = SourceResult.EvaluationScore;
        }
    }
}
