namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Fire launches a cluster bomb ahead of the ship, alternate fire drops it behind. Releasing fire arms the last bomb launched.
    /// </summary>
    public class ClusterBombWeapon : RacingWeapon
    {
        private readonly RaceClusterBombs ClusterBombs;
        private readonly Vehicule WeaponOwner;
        /// <summary>
        /// The last bomb launched, none before the first shot.
        /// </summary>
        private ClusterBomb LastLaunchedBomb;

        public ClusterBombWeapon(WeaponTypes WeaponType, WeaponSettings Settings, RaceClusterBombs ClusterBombs, Vehicule WeaponOwner)
            : base(WeaponType, Settings)
        {
            this.ClusterBombs = ClusterBombs;
            this.WeaponOwner = WeaponOwner;
        }

        public override void StopFire()
        {
            if (LastLaunchedBomb != null)
            {
                LastLaunchedBomb.Arm();
            }

            base.StopFire();
        }

        protected override void Fire()
        {
            LastLaunchedBomb = ClusterBombs.LaunchClusterBomb(WeaponOwner, IsAltFire);
        }
    }
}
