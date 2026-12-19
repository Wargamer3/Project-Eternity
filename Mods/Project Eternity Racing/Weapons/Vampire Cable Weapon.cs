namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A vampire's weapon, whose shots all give their ammo back. The first shot launches a vampire cable,
    /// the next one fully retracts it, which also ends it after the full retract time. Releasing fire does nothing.
    /// The vampire cannot be reset while its cable is out. An EMP that kills the held spear takes the cable away and, as in the original game,
    /// the weapon's only ammo with it, unless the cable is fully retracting.
    /// </summary>
    public class VampireCableWeapon : RacingWeapon
    {
        private readonly RaceCables Cables;
        private readonly Vehicule WeaponOwner;
        private readonly VampireCableSettings VampireSettings;
        private Cable CurrentCable;

        public VampireCableWeapon(WeaponSettings Settings, RaceCables Cables, Vehicule WeaponOwner, VampireCableSettings VampireSettings)
            : base(WeaponTypes.CableVampire, Settings)
        {
            this.Cables = Cables;
            this.WeaponOwner = WeaponOwner;
            this.VampireSettings = VampireSettings;
        }

        public override bool PreventsReset()
        {
            return CurrentCable != null && !CurrentCable.IsFinished;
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

        protected override void Fire()
        {
            if (CurrentCable == null || CurrentCable.IsFinished)
            {
                CurrentCable = Cables.LaunchCable(WeaponOwner, IsAltFire, true);
            }
            else
            {
                CurrentCable.StartFullRetract(VampireSettings);
            }

            RefundAmmo();
        }
    }
}
