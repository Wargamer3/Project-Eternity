namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Fire launches a smoke bomb ahead of the ship, alternate fire drops one that smokes at once where the ship is.
    /// </summary>
    public class SmokeScreenWeapon : RacingWeapon
    {
        private readonly RaceSmokeScreens SmokeScreens;
        private readonly Vehicule WeaponOwner;

        public SmokeScreenWeapon(WeaponSettings Settings, RaceSmokeScreens SmokeScreens, Vehicule WeaponOwner)
            : base(WeaponTypes.SmokeScreen, Settings)
        {
            this.SmokeScreens = SmokeScreens;
            this.WeaponOwner = WeaponOwner;
        }

        protected override void Fire()
        {
            if (IsAltFire)
            {
                SmokeScreens.DropSmokeBomb(WeaponOwner);
            }
            else
            {
                SmokeScreens.LaunchSmokeBomb(WeaponOwner);
            }
        }
    }
}
