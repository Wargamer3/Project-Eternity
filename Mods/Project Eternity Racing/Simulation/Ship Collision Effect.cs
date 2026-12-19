using System.Numerics;
using ProjectEternity.Core.Scenery;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// One collision effect of a ship, as the original's vehicle starts it from a contact: where the contact is and its normal, the ship's velocity
    /// and the two bodies' relative speed, the ship's impact, and what the ship hit, in simulation units.
    /// </summary>
    public class ShipCollisionEffect
    {
        public readonly Vector3 Location;
        /// <summary>
        /// The contact's normal, of unit length; its side does not matter to the effects.
        /// </summary>
        public readonly Vector3 Normal;
        public readonly Vector3 ShipVelocity;
        public readonly float RelativeSpeed;
        /// <summary>
        /// The ship's impact in the step of the effect, which the original passes to the sounds as their InputFloat.
        /// </summary>
        public readonly float Intensity;
        /// <summary>
        /// The scenery material the ship hit, null when it hit something else.
        /// </summary>
        public readonly SceneryPhysicalMaterial HitMaterial;
        /// <summary>
        /// The ship the ship hit, null when it hit something else.
        /// </summary>
        public readonly Vehicule HitShip;

        public ShipCollisionEffect(Vector3 Location, Vector3 Normal, Vector3 ShipVelocity, float RelativeSpeed, float Intensity, SceneryPhysicalMaterial HitMaterial, Vehicule HitShip)
        {
            this.Location = Location;
            this.Normal = Normal;
            this.ShipVelocity = ShipVelocity;
            this.RelativeSpeed = RelativeSpeed;
            this.Intensity = Intensity;
            this.HitMaterial = HitMaterial;
            this.HitShip = HitShip;
        }
    }
}
