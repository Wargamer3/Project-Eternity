namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A pilot's place in the standings a replay shows at a time: how far it is in the race, or when it finished.
    /// </summary>
    public class RaceReplayStanding
    {
        public readonly int ShipIndex;
        public readonly string PilotName;
        public readonly bool IsFinished;
        public readonly float FinishTime;
        public readonly int LapsCompleted;
        public readonly float RaceDistanceLeft;

        public RaceReplayStanding(int ShipIndex, string PilotName, bool IsFinished, float FinishTime, int LapsCompleted, float RaceDistanceLeft)
        {
            this.ShipIndex = ShipIndex;
            this.PilotName = PilotName;
            this.IsFinished = IsFinished;
            this.FinishTime = FinishTime;
            this.LapsCompleted = LapsCompleted;
            this.RaceDistanceLeft = RaceDistanceLeft;
        }

        /// <summary>
        /// The pilots that finished come first, in the order they finished, then the others by how little of the race they have left.
        /// </summary>
        public bool IsAheadOf(RaceReplayStanding OtherStanding)
        {
            if (IsFinished && OtherStanding.IsFinished)
            {
                return FinishTime < OtherStanding.FinishTime;
            }

            if (IsFinished)
            {
                return true;
            }

            if (OtherStanding.IsFinished)
            {
                return false;
            }

            return RaceDistanceLeft < OtherStanding.RaceDistanceLeft;
        }
    }
}
