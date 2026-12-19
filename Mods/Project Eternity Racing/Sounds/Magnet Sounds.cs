using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The sounds of a magnet, from the magnet itself: its arming sound as it is armed, its flying loop while it flies free armed,
    /// given its speed share for the pitch and volume, full at 20000 units per second, and its attach and detach sounds as it sticks to a ship and lets go.
    /// </summary>
    public class MagnetSounds
    {
        /// <summary>
        /// The flying loop's value per unit of speed, the original's 5e-5.
        /// </summary>
        private const float FlyingSpeedShare = 0.00005f;

        private readonly MagnetSettings Settings;
        private readonly RaceSound Flying;
        private Magnet.MagnetStates LastState;
        private bool WasArmed;
        private Vector3 LastLocation;

        public MagnetSounds(MagnetSettings Settings, Magnet ActiveMagnet, RaceSounds Sounds)
        {
            this.Settings = Settings;

            Flying = Sounds.CreateSound(Settings.FlyingSound);
            LastState = ActiveMagnet.State;
            WasArmed = ActiveMagnet.IsArmed;
            LastLocation = RaceWeaponSounds.ToSimulationUnits(ActiveMagnet.Position);
            if (WasArmed)
            {
                Sounds.PlayAt(Settings.ArmingSound, LastLocation);
            }
        }

        public void Update(Magnet ActiveMagnet, RaceSounds Sounds, float DeltaTime)
        {
            Vector3 Location = RaceWeaponSounds.ToSimulationUnits(ActiveMagnet.Position);
            Vector3 Velocity = RaceWeaponSounds.GetVelocity(LastLocation, Location, DeltaTime);
            LastLocation = Location;
            Flying.MoveTo(Location, Velocity);

            if (ActiveMagnet.IsArmed && !WasArmed)
            {
                Sounds.PlayAt(Settings.ArmingSound, Location);
            }

            WasArmed = ActiveMagnet.IsArmed;
            if (ActiveMagnet.State != LastState)
            {
                if (ActiveMagnet.State == Magnet.MagnetStates.Attached)
                {
                    Sounds.PlayAt(Settings.AttachSound, Location);
                }
                else if (LastState == Magnet.MagnetStates.Attached)
                {
                    Sounds.PlayAt(Settings.DetachSound, Location);
                }

                LastState = ActiveMagnet.State;
            }

            if (ActiveMagnet.IsArmed && ActiveMagnet.State == Magnet.MagnetStates.Flying)
            {
                float FlyingValue = Math.Clamp(Velocity.Length() * FlyingSpeedShare, 0f, 1f);
                Flying.SetParameter(Settings.FlyingPitchParameter, FlyingValue);
                Flying.SetParameter(Settings.FlyingVolumeParameter, FlyingValue);
                Flying.Play();
            }
            else
            {
                Flying.Stop();
            }
        }

        public void Remove(RaceSounds Sounds)
        {
            if (LastState == Magnet.MagnetStates.Attached)
            {
                Sounds.PlayAt(Settings.DetachSound, LastLocation);
            }

            Flying.Stop();
        }
    }
}
