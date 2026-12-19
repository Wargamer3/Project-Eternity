using System.Numerics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// One particle of a smoke cloud, in simulation units. Each update its size is its start size times the size curve,
    /// and it moves at its start velocity times the velocity curve, both read at its relative time. It dies past its lifetime.
    /// </summary>
    public class SmokeParticle
    {
        private readonly Vector3 StartVelocity;
        private readonly Vector3 StartSize;
        private readonly float Lifetime;
        public Vector3 Position;
        public Vector3 Size { get; private set; }
        /// <summary>
        /// 0 at the particle's birth, 1 at the end of its lifetime.
        /// </summary>
        public float RelativeTime { get; private set; }

        public bool IsDead
        {
            get
            {
                return RelativeTime > 1f;
            }
        }

        public SmokeParticle(Vector3 StartPosition, Vector3 StartVelocity, Vector3 StartSize, float Lifetime)
        {
            this.StartVelocity = StartVelocity;
            this.StartSize = StartSize;
            this.Lifetime = Lifetime;

            Position = StartPosition;
            Size = StartSize;
            RelativeTime = 0f;
        }

        public void Update(float DeltaTime, ParticleLookupCurve SizeMultiplierCurve, ParticleLookupCurve VelocityMultiplierCurve)
        {
            RelativeTime += DeltaTime / Lifetime;
            Size = StartSize * SizeMultiplierCurve.GetValue(RelativeTime);
            Position += StartVelocity * VelocityMultiplierCurve.GetValue(RelativeTime) * DeltaTime;
        }
    }
}
