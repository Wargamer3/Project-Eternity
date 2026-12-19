namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Fire launches a rocket ahead of the ship, which ships draw in once fire is released. Alternate fire lights a boost rocket on the ship itself,
    /// or refuels the one this weapon lit while it is still attached. While the ship carries a boost rocket from another weapon, alternate fire spends its shot.
    /// </summary>
    public class RocketWeapon : RacingWeapon
    {
        private readonly RaceRockets Rockets;
        private readonly Vehicule WeaponOwner;
        /// <summary>
        /// The rocket launched by the current press, armed when fire is released.
        /// </summary>
        private Rocket LastLaunchedRocket;
        private BoostRocket LastBoostRocket;

        public RocketWeapon(WeaponTypes WeaponType, WeaponSettings Settings, RaceRockets Rockets, Vehicule WeaponOwner)
            : base(WeaponType, Settings)
        {
            this.Rockets = Rockets;
            this.WeaponOwner = WeaponOwner;
        }

        public override void StopFire()
        {
            if (LastLaunchedRocket != null)
            {
                LastLaunchedRocket.Arm();
                LastLaunchedRocket = null;
            }

            base.StopFire();
        }

        protected override void Fire()
        {
            if (IsAltFire)
            {
                if (LastBoostRocket != null && !LastBoostRocket.IsFinished)
                {
                    LastBoostRocket.Refuel();
                }
                else if (!Rockets.HasAttachedBoostRocket(WeaponOwner))
                {
                    LastBoostRocket = Rockets.LaunchBoostRocket(WeaponOwner);
                }
            }
            else
            {
                LastLaunchedRocket = Rockets.LaunchRocket(WeaponOwner);
            }
        }
    }
}
