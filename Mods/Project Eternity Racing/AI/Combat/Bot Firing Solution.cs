using System.Numerics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Leads a moving target with a straight shot. The shot leaves the nose with the shooter's velocity plus the projectile speed along the facing,
    /// so the target is followed with its velocity relative to the shooter. The native targeting controller searches the flight time
    /// with gravity; this keeps the straight flight, which is close for the fast cable spears.
    /// </summary>
    public static class BotFiringSolution
    {
        private const int LeadIterations = 4;

        /// <summary>
        /// Whether the shot passes within the allowable error of where the target will be.
        /// </summary>
        public static bool IsShotAimed(Vector3 Nose, Vector3 Facing, Vector3 ShooterVelocity, Vector3 TargetPosition, Vector3 TargetVelocity, float ProjectileSpeed,
            float AllowableError)
        {
            if (ProjectileSpeed <= 0f)
            {
                return false;
            }

            Vector3 RelativeVelocity = TargetVelocity - ShooterVelocity;
            Vector3 PredictedPosition = TargetPosition;
            for (int I = 0; I < LeadIterations; ++I)
            {
                float FlightTime = Vector3.Distance(PredictedPosition, Nose) / ProjectileSpeed;
                PredictedPosition = TargetPosition + RelativeVelocity * FlightTime;
            }

            Vector3 NoseToPredicted = PredictedPosition - Nose;
            float DistanceAlongFacing = Vector3.Dot(NoseToPredicted, Facing);
            if (DistanceAlongFacing <= 0f)
            {
                return false;
            }

            Vector3 MissOffset = NoseToPredicted - Facing * DistanceAlongFacing;

            return MissOffset.LengthSquared() < AllowableError * AllowableError;
        }
    }
}
