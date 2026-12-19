using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The sounds of a rocket, from the rocket itself: its flying loop while it flies free, its boosting loop while its thrust ramps up or is full,
    /// faded to a quarter over 0.75 seconds as the thrust ends, and its attach and detach sounds as it hooks a ship and lets go of it.
    /// </summary>
    public class RocketSounds
    {
        public const float BoostingFadeOutTime = 0.75f;
        public const float BoostingFadeOutVolume = 0.25f;

        private readonly RocketSettings Settings;
        private readonly RaceSound Flying;
        private readonly RaceSound Boosting;
        private Rocket.RocketStates LastState;
        private Vector3 LastLocation;

        public RocketSounds(RocketSettings Settings, Rocket ActiveRocket, RaceSounds Sounds)
        {
            this.Settings = Settings;

            Flying = Sounds.CreateSound(Settings.FlyingSound);
            Boosting = Sounds.CreateSound(Settings.BoostingSound);
            LastState = ActiveRocket.State;
            LastLocation = RaceWeaponSounds.ToSimulationUnits(ActiveRocket.Position);
        }

        public void Update(Rocket ActiveRocket, RaceSounds Sounds, float DeltaTime)
        {
            Vector3 Location = RaceWeaponSounds.ToSimulationUnits(ActiveRocket.Position);
            Vector3 Velocity = RaceWeaponSounds.GetVelocity(LastLocation, Location, DeltaTime);
            LastLocation = Location;
            Flying.MoveTo(Location, Velocity);
            Boosting.MoveTo(Location, Velocity);

            if (ActiveRocket.State != LastState)
            {
                if (ActiveRocket.State == Rocket.RocketStates.Attached)
                {
                    Sounds.PlayAt(Settings.AttachSound, Location);
                }
                else if (LastState == Rocket.RocketStates.Attached)
                {
                    Sounds.PlayAt(Settings.DetachSound, Location);
                }

                LastState = ActiveRocket.State;
            }

            if (ActiveRocket.State == Rocket.RocketStates.Flying)
            {
                Flying.Play();
            }
            else
            {
                Flying.Stop();
            }

            if (ActiveRocket.ThrustState == Rocket.ThrustStates.RampingUp || ActiveRocket.ThrustState == Rocket.ThrustStates.Thrusting)
            {
                Boosting.Play();
            }
            else
            {
                Boosting.FadeOut(BoostingFadeOutTime, BoostingFadeOutVolume);
            }
        }

        public void Remove(RaceSounds Sounds)
        {
            if (LastState == Rocket.RocketStates.Attached)
            {
                Sounds.PlayAt(Settings.DetachSound, LastLocation);
            }

            Flying.Stop();
            Boosting.Stop();
        }
    }
}
