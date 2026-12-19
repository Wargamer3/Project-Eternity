using Microsoft.Xna.Framework;
using ProjectEternity.Core.Scenery;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Sparks the ship carries, at an offset in its body's frame, without turning with it, as the original attaches the component with an absolute rotation.
    /// </summary>
    public class ShipAttachedSpark
    {
        public readonly SceneryParticleSystem SparkSystem;
        public readonly Vector3 BodyOffset;

        public ShipAttachedSpark(SceneryParticleSystem SparkSystem, Vector3 BodyOffset)
        {
            this.SparkSystem = SparkSystem;
            this.BodyOffset = BodyOffset;
        }
    }
}
