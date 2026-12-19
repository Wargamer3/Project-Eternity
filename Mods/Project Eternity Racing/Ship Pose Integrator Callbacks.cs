using System.Numerics;
using BepuPhysics;
using BepuUtilities;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Applies the world gravity to every ship. The ship rules add their own forces before the step.
    /// </summary>
    public struct ShipPoseIntegratorCallbacks : IPoseIntegratorCallbacks
    {
        public Vector3 Gravity;
        private Vector3Wide GravityDeltaTime;

        public readonly AngularIntegrationMode AngularIntegrationMode
        {
            get
            {
                return AngularIntegrationMode.Nonconserving;
            }
        }

        public readonly bool AllowSubstepsForUnconstrainedBodies
        {
            get
            {
                return false;
            }
        }

        public readonly bool IntegrateVelocityForKinematics
        {
            get
            {
                return false;
            }
        }

        public ShipPoseIntegratorCallbacks(Vector3 Gravity)
        {
            this.Gravity = Gravity;
            GravityDeltaTime = new Vector3Wide();
        }

        public void Initialize(Simulation Simulation)
        {
        }

        public void PrepareForIntegration(float DeltaTime)
        {
            GravityDeltaTime = Vector3Wide.Broadcast(Gravity * DeltaTime);
        }

        public void IntegrateVelocity(Vector<int> BodyIndices, Vector3Wide Position, QuaternionWide Orientation, BodyInertiaWide LocalInertia, Vector<int> IntegrationMask, int WorkerIndex, Vector<float> DeltaTime, ref BodyVelocityWide Velocity)
        {
            Velocity.Linear += GravityDeltaTime;
        }
    }
}
