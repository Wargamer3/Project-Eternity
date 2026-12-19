using System.Numerics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Whether a bot sees the other ships. A cast from the nose to the target that hits the track hides it.
    /// Each target keeps its last answer until its next check, which comes sooner for a seen target than for a hidden one.
    /// </summary>
    public class BotLineOfSight
    {
        private readonly Vehicule Ship;
        private readonly ShipWorld World;
        private readonly AIConstants AI;
        private readonly float HalfBoundingBoxWidth;
        private float ElapsedTime = 0f;

        public BotLineOfSight(Vehicule Ship, ShipWorld World, AIConstants AI, float HalfBoundingBoxWidth)
        {
            this.Ship = Ship;
            this.World = World;
            this.AI = AI;
            this.HalfBoundingBoxWidth = HalfBoundingBoxWidth;
        }

        public void Update(float DeltaTime)
        {
            ElapsedTime += DeltaTime;
        }

        public bool IsTargetVisible(BotTargetInfo TargetInfo)
        {
            if (ElapsedTime < TargetInfo.NextVisibilityCheckTime)
            {
                return TargetInfo.IsVisible;
            }

            ShipPhysicsState PhysicsState = Ship.Simulation.PhysicsState;
            Vector3 WorldNose = ShipSimulationSpace.ToWorldUnits(PhysicsState.Position + PhysicsState.LocalX * HalfBoundingBoxWidth);
            Vector3 WorldTarget = ShipSimulationSpace.ToWorldUnits(TargetInfo.TargetProgress.Ship.Simulation.PhysicsState.Position);
            Vector3 NoseToTarget = WorldTarget - WorldNose;
            float Distance = NoseToTarget.Length();

            TargetInfo.IsVisible = true;
            if (Distance > 1e-4f)
            {
                Vector3 HitPosition;
                TargetInfo.IsVisible = !World.CastGroundRay(WorldNose, NoseToTarget / Distance, Distance, out HitPosition);
            }

            TargetInfo.NextVisibilityCheckTime = ElapsedTime + GetCheckDelay(TargetInfo.IsVisible);

            return TargetInfo.IsVisible;
        }

        private float GetCheckDelay(bool IsVisible)
        {
            if (Ship.IsVampire)
            {
                if (IsVisible)
                {
                    return AI.VampireLineOfSightSeenUpdateTime;
                }

                return AI.VampireLineOfSightUnseenUpdateTime;
            }

            if (IsVisible)
            {
                return AI.LineOfSightSeenUpdateTime;
            }

            return AI.LineOfSightUnseenUpdateTime;
        }
    }
}
