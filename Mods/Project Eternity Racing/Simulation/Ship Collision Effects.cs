namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The original vehicle's collision effect (FIVehicle RigidBodyCollision, 82C713D0). A contact of the ship's body starts an effect when the last one
    /// is at least SpawnEffectInterval old, the two bodies' relative speed times the ship's mass is above SpawnEffectMinMomentum, as the original
    /// multiplies the speed by fNxVehicleTotalMass, and a local player's view is within EffectRelevanceDistance of the contact (8231CBE8).
    /// Each effect is counted and kept with what the ship hit: a material of the scenery, another ship, or neither, such as the map's boxes,
    /// which only start the interval again.
    /// </summary>
    public class ShipCollisionEffects
    {
        /// <summary>
        /// Actor's fSpawnEffectInterval, which the vehicles keep.
        /// </summary>
        public const float SpawnEffectInterval = 0.5f;
        /// <summary>
        /// FIVehicleBase's fSpawnEffectMinSpeed, in simulation units of momentum.
        /// </summary>
        public const float SpawnEffectMinMomentum = 50000f;
        /// <summary>
        /// FIVehicleBase's fSpawnEffectMaxSpeed, the momentum at which the effects reach their full scale.
        /// </summary>
        public const float SpawnEffectMaxMomentum = 1000000f;
        /// <summary>
        /// The original asks for 40000 units, which its relevance check clamps to 30000.
        /// </summary>
        public const float EffectRelevanceDistance = 30000f;

        public int EffectCount { get; private set; } = 0;
        public ShipCollisionEffect LastEffect { get; private set; }
        private float TimeSinceEffect = 0f;

        public void Update(float DeltaTime)
        {
            TimeSinceEffect += DeltaTime;
        }

        public bool CanStartEffect(float RelativeSpeed, float Mass, float ViewDistance)
        {
            return TimeSinceEffect > SpawnEffectInterval && RelativeSpeed * Mass > SpawnEffectMinMomentum && ViewDistance < EffectRelevanceDistance;
        }

        public void StartEffect(ShipCollisionEffect StartedEffect)
        {
            LastEffect = StartedEffect;
            TimeSinceEffect = 0f;
            ++EffectCount;
        }
    }
}
