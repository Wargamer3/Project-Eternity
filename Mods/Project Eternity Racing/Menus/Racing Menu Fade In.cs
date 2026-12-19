namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// An opacity track of the original's menu scenes, FIUIInterpTrackOpacity: from 0 at its start to 1 at its end, along the curve's two keys,
    /// the first leaving with a tangent and the last flat. Restarting it plays it again from 0, as the scenes rewind their interpolations.
    /// </summary>
    public class RacingMenuFadeIn
    {
        private readonly float StartTime;
        private readonly float EndTime;
        private readonly float StartTangent;
        private float ElapsedTime;

        public RacingMenuFadeIn(float StartTime, float EndTime, float StartTangent)
        {
            this.StartTime = StartTime;
            this.EndTime = EndTime;
            this.StartTangent = StartTangent;
            ElapsedTime = 0f;
        }

        public void Restart()
        {
            ElapsedTime = 0f;
        }

        public void Update(float DeltaTime)
        {
            ElapsedTime += DeltaTime;
        }

        /// <summary>
        /// The curve between its keys is Unreal Engine 3's cubic Hermite segment from 0 to 1, the start tangent scaled by the segment's length.
        /// </summary>
        public float GetOpacity()
        {
            if (ElapsedTime <= StartTime)
            {
                return 0f;
            }

            if (ElapsedTime >= EndTime)
            {
                return 1f;
            }

            float SegmentLength = EndTime - StartTime;
            float S = (ElapsedTime - StartTime) / SegmentLength;
            float S2 = S * S;
            float S3 = S2 * S;
            float StartTangentWeight = S3 - 2f * S2 + S;
            float EndValueWeight = -2f * S3 + 3f * S2;
            return StartTangentWeight * SegmentLength * StartTangent + EndValueWeight;
        }
    }
}
