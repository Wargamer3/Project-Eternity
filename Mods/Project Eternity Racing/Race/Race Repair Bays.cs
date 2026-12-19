using System.Collections.Generic;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Repairs the ships in the map's repair bays, in every race mode. A ship whose hull starts touching a bay is taken in unless it is knocked out.
    /// Each update, every ship taken in that has damage and is neither sploded nor already repairing starts repairing.
    /// A ship whose hull stops touching the bay leaves it, and stops repairing if it still was.
    /// </summary>
    public class RaceRepairBays
    {
        private readonly RaceStandings Standings;
        private readonly ShipWorld World;
        private readonly List<RepairBay> ListRepairBay;

        public RaceRepairBays(List<RepairBay> ListRepairBay, RaceStandings Standings, ShipWorld World)
        {
            this.ListRepairBay = ListRepairBay;
            this.Standings = Standings;
            this.World = World;
        }

        public void Update()
        {
            foreach (RepairBay ActiveRepairBay in ListRepairBay)
            {
                UpdateShipsInBay(ActiveRepairBay);

                foreach (Vehicule RepairedShip in ActiveRepairBay.ListShipInside)
                {
                    RepairedShip.Simulation.Damage.StartRepair();
                }
            }
        }

        private void UpdateShipsInBay(RepairBay ActiveRepairBay)
        {
            foreach (RaceProgress ShipProgress in Standings.ListRaceProgress)
            {
                Vehicule Ship = ShipProgress.Ship;
                bool IsInside = World.IsTriggerBoxOverlappingBody(ActiveRepairBay.Box, Ship.Simulation.Body);
                bool WasInside = ActiveRepairBay.ListShipInside.Contains(Ship);

                if (IsInside && !WasInside && !ShipProgress.IsKnockedOut)
                {
                    ActiveRepairBay.ListShipInside.Add(Ship);
                }
                else if (!IsInside && WasInside)
                {
                    ActiveRepairBay.ListShipInside.Remove(Ship);
                    Ship.Simulation.Damage.EndRepair();
                }
            }
        }
    }
}
