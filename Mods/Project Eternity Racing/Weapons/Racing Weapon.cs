using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The weapon in a ship's only weapon slot. Pressing fire shoots once as soon as the shot timer runs out; holding it does not shoot again.
    /// Each shot spends one ammo and waits the auto fire delay. Releasing fire shortens the wait to the minimum fire delay for the next press.
    /// Fire shoots from the front, alternate fire from the back.
    /// </summary>
    public class RacingWeapon
    {
        public enum WeaponTypes { AirBlast, Rockets, Magnet, CannonBall, Barrier, Cluster, Cable, CableVampire, SmokeScreen, EMP, TimeLapse, Vampire, BigRockets, BigBlast, BigMagnet, BigCluster }

        public readonly WeaponTypes WeaponType;
        /// <summary>
        /// The left, top, width and height of the weapon's icon in the weapon icons picture, in shares of the picture.
        /// </summary>
        public readonly Vector4 HudIconCoordinates;
        private readonly float MinFireDelay;
        private readonly float AutoFireDelay;
        public int Ammo { get; private set; }
        public bool IsAltFire { get; private set; }
        /// <summary>
        /// How many shots the weapon fired, which the race's sounds follow.
        /// </summary>
        public int ShotCount { get; private set; } = 0;
        private float ShotTimer = 0f;
        private bool IsFiring = false;
        private bool HasFired = false;

        /// <summary>
        /// From its shot until its fire delay has passed, and while it has no ammo.
        /// </summary>
        public bool IsBusy
        {
            get
            {
                return HasFired || ShotTimer > 0f || Ammo <= 0;
            }
        }

        /// <summary>
        /// Shoots as soon as fire is pressed.
        /// </summary>
        public bool IsReady
        {
            get
            {
                return !IsBusy;
            }
        }

        public RacingWeapon(WeaponTypes WeaponType, WeaponSettings Settings)
        {
            this.WeaponType = WeaponType;

            MinFireDelay = Settings.MinFireDelay;
            AutoFireDelay = Settings.AutoFireDelay;
            HudIconCoordinates = Settings.HudIconCoordinates;
            Ammo = Settings.StartAmmo;
        }

        /// <summary>
        /// A weapon with no ammo left ignores fire.
        /// </summary>
        public void StartFire(bool IsAltFire)
        {
            if (Ammo <= 0)
            {
                return;
            }

            IsFiring = true;
            this.IsAltFire = IsAltFire;
        }

        public virtual void StopFire()
        {
            if (!IsFiring)
            {
                return;
            }

            IsFiring = false;
            HasFired = false;
            if (ShotTimer > MinFireDelay)
            {
                ShotTimer = MinFireDelay;
            }
        }

        public virtual void Update(float DeltaTime)
        {
            ShotTimer -= DeltaTime;

            if (!IsFiring || ShotTimer > 0f || HasFired)
            {
                return;
            }

            if (Ammo > 0)
            {
                HasFired = true;
                ShotTimer = AutoFireDelay;
                ++ShotCount;
                Fire();
                --Ammo;
            }
            else
            {
                IsFiring = false;
            }
        }

        /// <summary>
        /// Shoots once, before the shot's ammo is spent.
        /// </summary>
        protected virtual void Fire()
        {
        }

        /// <summary>
        /// A ship whose weapon prevents it cannot be reset.
        /// </summary>
        public virtual bool PreventsReset()
        {
            return false;
        }

        /// <summary>
        /// What the weapon lets go of when its ship is reset.
        /// </summary>
        public virtual void ReleaseForReset()
        {
        }

        /// <summary>
        /// What the weapon does when an EMP kills the spear its ship holds of the cable.
        /// </summary>
        public virtual void LoseCableToEMP(Cable LostCable)
        {
        }

        /// <summary>
        /// For a shot that does not spend ammo.
        /// </summary>
        protected void RefundAmmo()
        {
            ++Ammo;
        }

        /// <summary>
        /// For ammo gained while the weapon is held.
        /// </summary>
        protected void GainAmmo()
        {
            ++Ammo;
        }

        /// <summary>
        /// For ammo spent outside a shot.
        /// </summary>
        protected void SpendAmmo()
        {
            --Ammo;
        }
    }
}
