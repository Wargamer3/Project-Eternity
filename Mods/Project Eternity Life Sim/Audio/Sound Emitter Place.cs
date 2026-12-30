using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A furniture piece that makes a sound near the listener, and where it stands in the world (X and Z on the ground, Y its height).
    public sealed class SoundEmitterPlace
    {
        public readonly FurnitureItem Emitter;
        public readonly Vector3 WorldPosition;

        public SoundEmitterPlace(FurnitureItem Emitter, Vector3 WorldPosition)
        {
            this.Emitter = Emitter;
            this.WorldPosition = WorldPosition;
        }
    }
}
