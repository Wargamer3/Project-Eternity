using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How much faster a spell makes a creature on foot outside fights.
    public sealed class SpellOverlandPace
    {
        // How much faster than open ground the best road is.
        private const float BestRoadGain = .3f;

        // In percent.
        public readonly int AddedSpeed;
        // The share of the speed of the best road it has everywhere, in percent, as one that knows the way.
        public readonly int RoadShare;

        public SpellOverlandPace(int AddedSpeed, int RoadShare)
        {
            this.AddedSpeed = AddedSpeed;
            this.RoadShare = RoadShare;
        }

        // RoadPace: how fast the ground under the creature lets it go, 1 for open ground.
        public float GetPace(float RoadPace)
        {
            float KnownWayPace = 1f + BestRoadGain * RoadShare / 100f;
            return Math.Max(RoadPace, KnownWayPace) * (1f + AddedSpeed / 100f);
        }
    }
}
