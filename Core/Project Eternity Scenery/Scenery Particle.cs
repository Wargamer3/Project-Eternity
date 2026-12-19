using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// A living sprite, in Unreal's space: the world's, or its component's when its emitter keeps its particles there.
    /// Each tick starts its velocity, size and rotation rate again from their base values before the modules change them.
    /// It is born at zero, with no size and no colour, as Unreal clears it, and its modules give it the rest.
    /// </summary>
    public sealed class SceneryParticle
    {
        public Vector3 Location;
        public Vector3 OldLocation;
        public Vector3 BaseVelocity;
        public Vector3 Velocity;
        public Vector3 BaseSize;
        public Vector3 Size;
        public float Rotation;
        public float BaseRotationRate;
        public float RotationRate;
        public Vector4 Color;

        /// <summary>
        /// A mesh particle's roll, pitch and yaw in degrees, and how fast they turn a second, as Unreal's mesh rotation payload keeps them.
        /// </summary>
        public Vector3 MeshRotation;
        public Vector3 MeshRotationRate;

        /// <summary>
        /// The share of its life the particle has lived; it dies past 1.
        /// </summary>
        public float RelativeTime;
        public float OneOverMaxLifetime;
        public float SubImageIndex;

        /// <summary>
        /// The RelativeTime at which a random SubUV emitter last picked the particle's image.
        /// </summary>
        public float LastImageTime;
        public readonly Vector3[] ArrayModuleVector;

        public SceneryParticle(int ModuleVectorCount)
        {
            ArrayModuleVector = new Vector3[ModuleVectorCount];
        }
    }
}
