using System.Collections.Generic;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Fire launches the ship's burst of magnets ahead of it, alternate fire drops them behind it as mines. Ships draw them in once fire is released.
    /// The magnet of a magnet race gains one ammo every reload interval once the race has started, up to MagnetMayhemMaxAmmo.
    /// </summary>
    public class MagnetWeapon : RacingWeapon
    {
        public const int MagnetMayhemMaxAmmo = 10;

        private readonly RaceMagnets Magnets;
        private readonly Vehicule WeaponOwner;
        private readonly bool IsMagnetMayhem;
        private readonly RaceCountdown Countdown;
        /// <summary>
        /// The magnets launched by the current press, armed when fire is released.
        /// </summary>
        private readonly List<Magnet> ListLastLaunchedMagnet;
        private float MagnetMayhemReloadTimer;

        public MagnetWeapon(WeaponTypes WeaponType, WeaponSettings Settings, RaceMagnets Magnets, Vehicule WeaponOwner, bool IsMagnetMayhem, RaceCountdown Countdown)
            : base(WeaponType, Settings)
        {
            this.Magnets = Magnets;
            this.WeaponOwner = WeaponOwner;
            this.IsMagnetMayhem = IsMagnetMayhem;
            this.Countdown = Countdown;

            ListLastLaunchedMagnet = new List<Magnet>();
            MagnetMayhemReloadTimer = 0f;
        }

        public override void Update(float DeltaTime)
        {
            if (IsMagnetMayhem && Countdown.IsRacing() && Ammo < MagnetMayhemMaxAmmo)
            {
                MagnetMayhemReloadTimer += DeltaTime;
                if (MagnetMayhemReloadTimer >= Magnets.Settings.MagnetMayhemReloadInterval)
                {
                    GainAmmo();
                    MagnetMayhemReloadTimer = 0f;
                }
            }

            base.Update(DeltaTime);
        }

        public override void StopFire()
        {
            foreach (Magnet LaunchedMagnet in ListLastLaunchedMagnet)
            {
                LaunchedMagnet.Arm();
            }

            ListLastLaunchedMagnet.Clear();
            base.StopFire();
        }

        protected override void Fire()
        {
            ListLastLaunchedMagnet.Clear();
            Magnets.LaunchMagnets(WeaponOwner, IsAltFire, ListLastLaunchedMagnet);
        }
    }
}
