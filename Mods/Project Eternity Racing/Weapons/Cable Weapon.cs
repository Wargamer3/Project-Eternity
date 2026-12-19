namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The first shot launches a cable and gives its ammo back. The next shot lets the back spear go from the ship:
    /// fire throws it to hook another ship, alternate fire plants it in the track. The weapon then lets go of the cable, so the shot after launches a new one
    /// (0x82C45E70). Releasing fire retracts the cable the weapon holds, which yanks once both of its ends are fixed. A reset lets the back spear go as the next shot would.
    /// An EMP that kills the held back spear takes the cable away and an ammo with it, unless the cable is fully retracting.
    /// </summary>
    public class CableWeapon : RacingWeapon
    {
        private readonly RaceCables Cables;
        private readonly Vehicule WeaponOwner;
        private Cable CurrentCable;

        public CableWeapon(WeaponSettings Settings, RaceCables Cables, Vehicule WeaponOwner)
            : base(WeaponTypes.Cable, Settings)
        {
            this.Cables = Cables;
            this.WeaponOwner = WeaponOwner;
        }

        protected override void Fire()
        {
            if (CurrentCable == null || CurrentCable.IsFinished)
            {
                CurrentCable = Cables.LaunchCable(WeaponOwner, IsAltFire, false);
                RefundAmmo();
            }
            else
            {
                CurrentCable.ReleaseBackSpear(IsAltFire);
                CurrentCable = null;
            }
        }

        public override void ReleaseForReset()
        {
            if (CurrentCable == null || CurrentCable.IsFinished || CurrentCable.BackSpear.State != CableSpear.SpearStates.OwnerAttached)
            {
                return;
            }

            SpendAmmo();
            CurrentCable.ReleaseBackSpear(IsAltFire);
            CurrentCable = null;
        }

        public override void LoseCableToEMP(Cable LostCable)
        {
            if (CurrentCable != LostCable)
            {
                return;
            }

            CurrentCable = null;
            if (!LostCable.IsFullRetracting)
            {
                SpendAmmo();
            }
        }

        public override void StopFire()
        {
            base.StopFire();

            if (CurrentCable != null)
            {
                CurrentCable.Retract();
            }
        }
    }
}
