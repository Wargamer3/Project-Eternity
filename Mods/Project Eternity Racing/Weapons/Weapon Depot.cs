using System.Collections.Generic;
using System.Numerics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A weapon gate of the track, which gives a weapon to a ship entering its trigger box. A rank and damage based gate draws the weapon
    /// from the distribution of the ship's rank; a fixed gate gives its own weapon. The native random gates, only on an unfinished track,
    /// were not read and draw as rank based ones. The scale distance is the gap between the leader and the last ship at which the gate
    /// draws from every rank. Location is the gate's place in simulation units.
    /// </summary>
    public class WeaponDepot
    {
        public enum DepotTypes { RankAndDamageBased, Fixed, Random }

        public readonly Vector3 Location;
        public readonly TriggerBox Box;
        public readonly float ScaleDistance;
        public readonly DepotTypes DepotType;
        public readonly RacingWeapon.WeaponTypes FixedWeaponType;
        /// <summary>
        /// Ships inside the box, so that a ship gets a weapon when it enters and not again until it has left.
        /// </summary>
        public readonly List<Vehicule> ListShipInside;

        public WeaponDepot(RaceTrackObject WeaponGate, RaceTrackObjectClass WeaponGateClass)
        {
            Location = WeaponGate.Location;
            Box = RaceTrackScenery.CreateTriggerBox(WeaponGate, WeaponGateClass);
            ScaleDistance = WeaponGateClass.ScaleDistance;
            DepotType = GetDepotType(WeaponGate.GetText("depotType", "rankAndDamageBased"));
            FixedWeaponType = GetWeaponType(WeaponGate.GetText("weapon", "cannonBall"));
            ListShipInside = new List<Vehicule>();
        }

        private static DepotTypes GetDepotType(string DepotTypeName)
        {
            switch (DepotTypeName)
            {
                case "fixed":
                    return DepotTypes.Fixed;

                case "random":
                    return DepotTypes.Random;

                default:
                    return DepotTypes.RankAndDamageBased;
            }
        }

        /// <summary>
        /// The weapons the tracks name, by their native names. Cannon ball is what the gates store when they name none of their own.
        /// </summary>
        private static RacingWeapon.WeaponTypes GetWeaponType(string WeaponName)
        {
            switch (WeaponName)
            {
                case "airBlast":
                    return RacingWeapon.WeaponTypes.AirBlast;

                case "rockets":
                    return RacingWeapon.WeaponTypes.Rockets;

                case "magnet":
                    return RacingWeapon.WeaponTypes.Magnet;

                case "barrier":
                    return RacingWeapon.WeaponTypes.Barrier;

                case "cluster":
                    return RacingWeapon.WeaponTypes.Cluster;

                case "cable":
                    return RacingWeapon.WeaponTypes.Cable;

                default:
                    return RacingWeapon.WeaponTypes.CannonBall;
            }
        }
    }
}
