using System.Numerics;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The air blasts set off during a race, each until its blast time runs out.
    /// </summary>
    public class RaceAirBlasts
    {
        public readonly AirBlastSettings Settings;
        private readonly ShipWorld World;
        private readonly RaceStandings Standings;
        private readonly RaceMiniMapBlasts MiniMapBlasts;
        public readonly List<AirBlast> ListAirBlast;

        public RaceAirBlasts(AirBlastSettings Settings, ShipWorld World, RaceStandings Standings, RaceMiniMapBlasts MiniMapBlasts)
        {
            this.Settings = Settings;
            this.World = World;
            this.Standings = Standings;
            this.MiniMapBlasts = MiniMapBlasts;

            ListAirBlast = new List<AirBlast>();
        }

        /// <summary>
        /// The blast stays where it starts, the center of mass offset behind the ship along its nose.
        /// </summary>
        public void StartAirBlast(Vehicule BlastOwner)
        {
            ShipPhysicsState OwnerState = BlastOwner.Simulation.PhysicsState;
            Vector3 Center = OwnerState.Position - OwnerState.LocalX * Settings.CenterOfMassOffset;

            ListAirBlast.Add(new AirBlast(Settings, BlastOwner, Center));
            MiniMapBlasts.AddAirBlast(Center);
        }

        /// <summary>
        /// The opacity of the air blast's screen tint for the ship: the sum of the opacities of the blasts it set off, as the original's post-process manager
        /// adds the opacity each blast gives its owner's player (82C4895C in the Xbox 360 executable). Blasts set off by other ships do not tint its screen.
        /// </summary>
        public bool HasBlastOwnedBy(Vehicule BlastOwner)
        {
            foreach (AirBlast ActiveAirBlast in ListAirBlast)
            {
                if (ActiveAirBlast.BlastOwner == BlastOwner)
                {
                    return true;
                }
            }

            return false;
        }

        public float GetScreenOpacity(Vehicule ScreenShip)
        {
            float ScreenOpacity = 0f;
            foreach (AirBlast ActiveAirBlast in ListAirBlast)
            {
                if (ActiveAirBlast.BlastOwner == ScreenShip)
                {
                    ScreenOpacity += ActiveAirBlast.Opacity;
                }
            }

            return ScreenOpacity;
        }

        public void Update(float DeltaTime)
        {
            for (int A = ListAirBlast.Count - 1; A >= 0; --A)
            {
                AirBlast ActiveAirBlast = ListAirBlast[A];
                ActiveAirBlast.Update(DeltaTime, Standings, World);
                if (ActiveAirBlast.IsFinished)
                {
                    ListAirBlast.RemoveAt(A);
                }
            }
        }
    }
}
