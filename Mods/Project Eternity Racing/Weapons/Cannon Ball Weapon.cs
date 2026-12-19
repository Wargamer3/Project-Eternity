namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Fire and alternate fire both shoot a cannon ball ahead of the ship. The native mass cannon aims at the locked target when it is close to the nose,
    /// but this game has no target lock.
    /// </summary>
    public class CannonBallWeapon : RacingWeapon
    {
        private readonly RaceCannonBalls CannonBalls;
        private readonly Vehicule WeaponOwner;

        public CannonBallWeapon(WeaponSettings Settings, RaceCannonBalls CannonBalls, Vehicule WeaponOwner)
            : base(WeaponTypes.CannonBall, Settings)
        {
            this.CannonBalls = CannonBalls;
            this.WeaponOwner = WeaponOwner;
        }

        protected override void Fire()
        {
            CannonBalls.LaunchCannonBall(WeaponOwner, CannonBalls.Settings.MuzzleVelocity);
        }
    }
}
