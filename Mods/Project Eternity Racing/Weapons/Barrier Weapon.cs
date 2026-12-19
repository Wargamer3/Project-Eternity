namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Fire and alternate fire both raise its ship's force shield, the same one for every barrier the ship picks up.
    /// </summary>
    public class BarrierWeapon : RacingWeapon
    {
        private readonly RaceForceShields ForceShields;
        private readonly ForceShield OwnerForceShield;

        public BarrierWeapon(WeaponSettings Settings, RaceForceShields ForceShields, Vehicule WeaponOwner)
            : base(WeaponTypes.Barrier, Settings)
        {
            this.ForceShields = ForceShields;

            OwnerForceShield = ForceShields.GetShipForceShield(WeaponOwner);
        }

        protected override void Fire()
        {
            ForceShields.FireForceShield(OwnerForceShield);
        }
    }
}
