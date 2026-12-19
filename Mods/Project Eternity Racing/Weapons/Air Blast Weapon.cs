namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Fire shoots a cannon ball ahead of the ship at the air blast's muzzle velocity. Alternate fire sets off an air blast behind it,
    /// which pushes the other ships away and the ship forward. The big air blast is the same weapon with more ammo.
    /// </summary>
    public class AirBlastWeapon : RacingWeapon
    {
        private readonly RaceAirBlasts AirBlasts;
        private readonly RaceCannonBalls CannonBalls;
        private readonly Vehicule WeaponOwner;

        public AirBlastWeapon(WeaponTypes WeaponType, WeaponSettings Settings, RaceAirBlasts AirBlasts, RaceCannonBalls CannonBalls, Vehicule WeaponOwner)
            : base(WeaponType, Settings)
        {
            this.AirBlasts = AirBlasts;
            this.CannonBalls = CannonBalls;
            this.WeaponOwner = WeaponOwner;
        }

        protected override void Fire()
        {
            if (IsAltFire)
            {
                AirBlasts.StartAirBlast(WeaponOwner);
            }
            else
            {
                CannonBalls.LaunchCannonBall(WeaponOwner, AirBlasts.Settings.MuzzleVelocity);
            }
        }
    }
}
