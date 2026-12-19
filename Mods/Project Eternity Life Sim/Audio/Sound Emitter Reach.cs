using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A furniture piece whose sound reaches the listener: where it stands in the world (X and Z on the ground, Y its height) and how far.
    public class SoundEmitterReach
    {
        public readonly FurnitureItem Emitter;
        public readonly Vector3 WorldPosition;
        public readonly float Distance;

        public SoundEmitterReach(FurnitureItem Emitter, Vector3 WorldPosition, float Distance)
        {
            this.Emitter = Emitter;
            this.WorldPosition = WorldPosition;
            this.Distance = Distance;
        }
    }
}
