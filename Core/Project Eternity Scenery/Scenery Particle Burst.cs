namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// Count particles spawned at once when the emitter's loop reaches Time, a share of its duration; with CountLow not 0, a count from CountLow up to but not including Count, truncated as the original picks it.
    /// </summary>
    public sealed class SceneryParticleBurst
    {
        public readonly int Count;
        public readonly int CountLow;
        public readonly float Time;

        public SceneryParticleBurst(int Count, int CountLow, float Time)
        {
            this.Count = Count;
            this.CountLow = CountLow;
            this.Time = Time;
        }
    }
}
