using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The sounds of a cluster bomb: its armed loop from the bomb once armed, and its explosion where it explodes.
    /// </summary>
    public class ClusterBombSounds
    {
        private readonly ClusterBombSettings Settings;
        private readonly RaceSound Armed;
        private ClusterBomb.ClusterBombStates LastState;

        public ClusterBombSounds(ClusterBombSettings Settings, ClusterBomb ActiveBomb, RaceSounds Sounds)
        {
            this.Settings = Settings;

            Armed = Sounds.CreateSound(Settings.ArmedSound);
            LastState = ActiveBomb.State;
        }

        public void Update(ClusterBomb ActiveBomb, RaceSounds Sounds)
        {
            Vector3 Location = RaceWeaponSounds.ToSimulationUnits(ActiveBomb.Position);
            Armed.MoveTo(Location, RaceWeaponSounds.ToSimulationUnits(ActiveBomb.Velocity));
            if (ActiveBomb.State != LastState)
            {
                LastState = ActiveBomb.State;
                if (ActiveBomb.State == ClusterBomb.ClusterBombStates.Exploded)
                {
                    Sounds.PlayAt(Settings.ExplosionSound, Location);
                }
            }

            if (ActiveBomb.IsArmed && ActiveBomb.State != ClusterBomb.ClusterBombStates.Exploded)
            {
                Armed.Play();
            }
            else
            {
                Armed.Stop();
            }
        }

        public void Remove()
        {
            Armed.Stop();
        }
    }
}
