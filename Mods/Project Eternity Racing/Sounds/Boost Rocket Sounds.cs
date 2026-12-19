using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The sounds of a boost rocket, from its ship: its attach sound as it hooks its owner, its boosting loop while its thrust ramps up or is full,
    /// faded to a quarter over 0.75 seconds as the thrust ends, and its detach sound as it lets go.
    /// </summary>
    public class BoostRocketSounds
    {
        private readonly RocketSettings Settings;
        private readonly RaceSound Boosting;
        private Vector3 LastLocation;

        public BoostRocketSounds(RocketSettings Settings, BoostRocket ActiveRocket, RaceSounds Sounds)
        {
            this.Settings = Settings;

            Boosting = Sounds.CreateSound(Settings.BoostingSound);
            LastLocation = RaceSounds.ToXna(ActiveRocket.RocketOwner.Simulation.PhysicsState.Position);
            Sounds.PlayAt(Settings.AttachSound, LastLocation);
        }

        public void Update(BoostRocket ActiveRocket)
        {
            ShipSimulation OwnerSimulation = ActiveRocket.RocketOwner.Simulation;
            LastLocation = RaceSounds.ToXna(OwnerSimulation.PhysicsState.Position);
            Boosting.MoveTo(LastLocation, RaceSounds.ToXna(OwnerSimulation.PhysicsState.LinearVelocity));

            if (ActiveRocket.State == BoostRocket.BoostRocketStates.RampUp || ActiveRocket.State == BoostRocket.BoostRocketStates.FullThrust)
            {
                Boosting.Play();
            }
            else
            {
                Boosting.FadeOut(RocketSounds.BoostingFadeOutTime, RocketSounds.BoostingFadeOutVolume);
            }
        }

        public void Remove(RaceSounds Sounds)
        {
            Sounds.PlayAt(Settings.DetachSound, LastLocation);
            Boosting.Stop();
        }
    }
}
