using System.Collections.Generic;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Runs each of the map's mines from the moment the race is loaded, the start countdown included, in every race mode.
    /// The original mine's tick (0x82CE3070) and contact (0x82CE3658) do not wait for the race to start.
    /// </summary>
    public class RaceTrackMines
    {
        private readonly RaceStandings Standings;
        private readonly RaceWeapons Weapons;
        private readonly ShipWorld World;
        public readonly List<RaceTrackMine> ListMine;

        public RaceTrackMines(List<TrackMine> ListTrackMine, RaceStandings Standings, RaceWeapons Weapons, ShipWorld World)
        {
            this.Standings = Standings;
            this.Weapons = Weapons;
            this.World = World;

            ListMine = new List<RaceTrackMine>();
            foreach (TrackMine PlacedMine in ListTrackMine)
            {
                ListMine.Add(new RaceTrackMine(PlacedMine));
            }
        }

        public void Update(float DeltaTime)
        {
            foreach (RaceTrackMine ActiveMine in ListMine)
            {
                ActiveMine.Update(DeltaTime, Standings, Weapons, ListMine, World);
            }
        }
    }
}
