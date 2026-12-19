using System.Collections.Generic;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A repair bay of the track, the native pit stop, which repairs the ships inside its trigger box: the detection volume of the FIRepairBay class.
    /// </summary>
    public class RepairBay
    {
        public readonly TriggerBox Box;
        /// <summary>
        /// Ships that entered the box while still in the race, so that each is repaired until it leaves.
        /// </summary>
        public readonly List<Vehicule> ListShipInside;

        public RepairBay(RaceTrackObject Bay, RaceTrackObjectClass RepairBayClass)
        {
            Box = RaceTrackScenery.CreateTriggerBox(Bay, RepairBayClass);
            ListShipInside = new List<Vehicule>();
        }
    }
}
