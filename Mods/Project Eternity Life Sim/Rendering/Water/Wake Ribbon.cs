using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One wave of a boat's wake: a band that follows a line across the water, highest on the line and flat at both edges.
    public class WakeRibbon
    {
        readonly WakeBatch Batch;
        WakeVertex LastInner;
        WakeVertex LastCrest;
        WakeVertex LastOuter;
        bool HasLast;

        public WakeRibbon(WakeBatch Batch)
        {
            this.Batch = Batch;
        }

        public void Begin()
        {
            HasLast = false;
        }

        // Carries the band on to Crest. Outward is the way the wave runs, and the band reaches Inner units behind the line and Outer
        // units before it. WaveNumber sets the smaller waves behind the first, and is 0 for a single swell.
        public void AddPoint(Vector2 Crest, Vector2 Outward, float Inner, float Outer, float Amplitude, float WaveNumber, float Froth)
        {
            WakeVertex NextInner = new WakeVertex(Crest - Outward * Inner, new Vector4(-Inner, -1f, Outward.X, Outward.Y), new Vector4(Amplitude, WaveNumber, 1f / Inner, Froth));
            WakeVertex CrestInner = new WakeVertex(Crest, new Vector4(0f, 0f, Outward.X, Outward.Y), new Vector4(Amplitude, WaveNumber, 1f / Inner, Froth));
            WakeVertex CrestOuter = new WakeVertex(Crest, new Vector4(0f, 0f, Outward.X, Outward.Y), new Vector4(Amplitude, WaveNumber, 1f / Outer, Froth));
            WakeVertex NextOuter = new WakeVertex(Crest + Outward * Outer, new Vector4(Outer, 1f, Outward.X, Outward.Y), new Vector4(Amplitude, WaveNumber, 1f / Outer, Froth));
            if (HasLast)
            {
                WakeVertex LastCrestOuter = LastCrest;
                LastCrestOuter.Second.Z = LastOuter.Second.Z;
                Batch.AddQuad(LastInner, LastCrest, CrestInner, NextInner);
                Batch.AddQuad(LastCrestOuter, LastOuter, NextOuter, CrestOuter);
            }

            LastInner = NextInner;
            LastCrest = CrestInner;
            LastOuter = NextOuter;
            HasLast = true;
        }
    }
}
