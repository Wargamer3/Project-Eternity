using System.Collections.Generic;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The cables fired during a race. A cable stays after its weapon is spent, until it is finished.
    /// </summary>
    public class RaceCables
    {
        private readonly CableSettings Settings;
        private readonly ShipWorld World;
        private readonly RaceStandings Standings;
        public readonly List<Cable> ListCable;

        public RaceCables(CableSettings Settings, ShipWorld World, RaceStandings Standings)
        {
            this.Settings = Settings;
            this.World = World;
            this.Standings = Standings;

            ListCable = new List<Cable>();
        }

        public Cable LaunchCable(Vehicule CableOwner, bool IsAltFire, bool IsVampireCable)
        {
            Cable NewCable = new Cable(Settings, World, CableOwner, IsAltFire, IsVampireCable);
            ListCable.Add(NewCable);

            return NewCable;
        }

        /// <summary>
        /// The ship's newest cable still in the race, none when it has none.
        /// </summary>
        public Cable GetLastCableLaunchedBy(Vehicule CableOwner)
        {
            for (int C = ListCable.Count - 1; C >= 0; --C)
            {
                if (ListCable[C].FrontSpear.CableOwner == CableOwner)
                {
                    return ListCable[C];
                }
            }

            return null;
        }

        /// <summary>
        /// Lets the back spear of each cable the ship still holds go, as a ship becoming a vampire drops its own cable.
        /// </summary>
        public void ReleaseCablesHeldBy(Vehicule CableOwner, bool IsAltFire)
        {
            foreach (Cable ActiveCable in ListCable)
            {
                if (ActiveCable.BackSpear.AttachedShip == CableOwner)
                {
                    ActiveCable.ReleaseBackSpear(IsAltFire);
                }
            }
        }

        public void Update(float DeltaTime)
        {
            for (int C = ListCable.Count - 1; C >= 0; --C)
            {
                Cable ActiveCable = ListCable[C];
                ActiveCable.Update(DeltaTime, Standings, ListCable);
                if (ActiveCable.IsFinished)
                {
                    ListCable.RemoveAt(C);
                }
            }
        }
    }
}
