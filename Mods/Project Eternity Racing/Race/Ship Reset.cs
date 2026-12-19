using System.Numerics;
using BepuPhysics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// One ship being reset: where it goes back to and how far along the reset it is.
    /// </summary>
    public class ShipReset
    {
        public readonly Vehicule Ship;
        /// <summary>
        /// Where the ship goes back to, in simulation units. Other resets keep clear of it.
        /// </summary>
        public readonly Vector3 ResetLocation;
        /// <summary>
        /// The body pose the ship is teleported to, in world units.
        /// </summary>
        public readonly RigidPose ResetPose;
        public float ResettingTime;
        public bool HasTeleported;

        public ShipReset(Vehicule Ship, Vector3 ResetLocation, RigidPose ResetPose)
        {
            this.Ship = Ship;
            this.ResetLocation = ResetLocation;
            this.ResetPose = ResetPose;

            ResettingTime = 0f;
            HasTeleported = false;
        }
    }
}
