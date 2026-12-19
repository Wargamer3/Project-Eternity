namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Fire and alternate fire both set off an EMP blast around the ship.
    /// </summary>
    public class EMPWeapon : RacingWeapon
    {
        private readonly RaceEMPs EMPs;
        private readonly Vehicule WeaponOwner;

        public EMPWeapon(WeaponSettings Settings, RaceEMPs EMPs, Vehicule WeaponOwner)
            : base(WeaponTypes.EMP, Settings)
        {
            this.EMPs = EMPs;
            this.WeaponOwner = WeaponOwner;
        }

        protected override void Fire()
        {
            EMPs.FireEMP(WeaponOwner);
        }
    }
}
