using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The sounds of a cable: its tighten sound at the back spear each time it starts retracting with both ends fixed, the vampire cable's retract sound
    /// at the front spear as its full retract starts, and each spear's sounds as it hooks a ship, sticks in the ground or lets go of either.
    /// </summary>
    public class CableSounds
    {
        private readonly CableSettings Settings;
        private readonly VampireCableSettings VampireSettings;
        private int LastTightenCount;
        private bool WasFullRetracting;
        private CableSpear.SpearStates LastFrontSpearState;
        private CableSpear.SpearStates LastBackSpearState;

        public CableSounds(CableSettings Settings, VampireCableSettings VampireSettings, Cable ActiveCable)
        {
            this.Settings = Settings;
            this.VampireSettings = VampireSettings;

            LastTightenCount = ActiveCable.TightenCount;
            WasFullRetracting = ActiveCable.IsFullRetracting;
            LastFrontSpearState = ActiveCable.FrontSpear.State;
            LastBackSpearState = ActiveCable.BackSpear.State;
        }

        public void Update(Cable ActiveCable, RaceSounds Sounds)
        {
            if (ActiveCable.TightenCount != LastTightenCount)
            {
                LastTightenCount = ActiveCable.TightenCount;
                Sounds.PlayAt(Settings.TightenSound, RaceWeaponSounds.ToSimulationUnits(ActiveCable.BackSpear.Position));
            }

            if (ActiveCable.IsFullRetracting && !WasFullRetracting && ActiveCable.IsVampireCable)
            {
                Sounds.PlayAt(VampireSettings.RetractSound, RaceWeaponSounds.ToSimulationUnits(ActiveCable.FrontSpear.Position));
            }

            WasFullRetracting = ActiveCable.IsFullRetracting;
            LastFrontSpearState = UpdateSpear(ActiveCable.FrontSpear, LastFrontSpearState, Sounds);
            LastBackSpearState = UpdateSpear(ActiveCable.BackSpear, LastBackSpearState, Sounds);
        }

        private CableSpear.SpearStates UpdateSpear(CableSpear ActiveSpear, CableSpear.SpearStates LastState, RaceSounds Sounds)
        {
            if (ActiveSpear.State == LastState)
            {
                return LastState;
            }

            Vector3 Location = RaceWeaponSounds.ToSimulationUnits(ActiveSpear.Position);
            if (ActiveSpear.State == CableSpear.SpearStates.ShipAttached)
            {
                Sounds.PlayAt(Settings.SpearShipAttachSound, Location);
            }
            else if (ActiveSpear.State == CableSpear.SpearStates.GroundAttached)
            {
                Sounds.PlayAt(Settings.SpearGroundAttachSound, Location);
            }
            else if (LastState == CableSpear.SpearStates.ShipAttached || LastState == CableSpear.SpearStates.GroundAttached)
            {
                Sounds.PlayAt(Settings.SpearDetachSound, Location);
            }

            return ActiveSpear.State;
        }
    }
}
