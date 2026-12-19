namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Fire and alternate fire both start a time lapse that slows the world down around the ship.
    /// </summary>
    public class TimeLapseWeapon : RacingWeapon
    {
        private readonly RaceTimeDilators TimeDilators;
        private readonly Vehicule WeaponOwner;

        public TimeLapseWeapon(WeaponSettings Settings, RaceTimeDilators TimeDilators, Vehicule WeaponOwner)
            : base(WeaponTypes.TimeLapse, Settings)
        {
            this.TimeDilators = TimeDilators;
            this.WeaponOwner = WeaponOwner;
        }

        protected override void Fire()
        {
            TimeDilators.FireTimeDilator(WeaponOwner);
        }
    }
}
