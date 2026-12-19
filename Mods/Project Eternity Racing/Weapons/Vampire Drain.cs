using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A ship's drain by a vampire spear. While the spear holds it, the ship is drained up to the drain time, then turns
    /// until the transition also reaches the drain time. Neither time goes back when the spear lets go, so a later hook resumes them.
    /// </summary>
    public class VampireDrain
    {
        /// <summary>
        /// How fast the drain time moves the drained ship's view toward the vampire post-process, the game's literal (0x82C5A650).
        /// </summary>
        private const float PostProcessShareRate = 3f;

        private float DrainTime = 0f;
        private float TransitionTime = 0f;
        /// <summary>
        /// The vampire spear holding the ship, none when the ship is not hooked.
        /// </summary>
        public CableSpear HookingSpear { get; private set; }
        /// <summary>
        /// The vampire whose spear last hooked the ship.
        /// </summary>
        public Vehicule DrainingVampire { get; private set; }

        public bool IsHooked
        {
            get
            {
                return HookingSpear != null;
            }
        }

        public void Start(CableSpear HookingSpear, Vehicule DrainingVampire)
        {
            this.HookingSpear = HookingSpear;
            this.DrainingVampire = DrainingVampire;
        }

        public void Stop()
        {
            HookingSpear = null;
        }

        /// <summary>
        /// Ends the hook once the spear has let go of the ship, then drains while the ship is still hooked.
        /// </summary>
        public void UpdateDrain(float DeltaTime, Vehicule DrainedShip, VampireCableSettings Settings)
        {
            if (!IsHooked)
            {
                return;
            }

            if (HookingSpear.State != CableSpear.SpearStates.ShipAttached || HookingSpear.AttachedShip != DrainedShip)
            {
                Stop();
                return;
            }

            DrainTime += DeltaTime;
            if (DrainTime > Settings.ConversionDrainTime)
            {
                DrainTime = Settings.ConversionDrainTime;
            }

            if (DrainTime >= Settings.ConversionDrainTime && TransitionTime < Settings.ConversionDrainTime)
            {
                TransitionTime += DeltaTime * Settings.ConversionTransitionRate;
            }
        }

        /// <summary>
        /// How far the drained ship's view goes toward the vampire post-process: the drain time times its rate, kept between 0 and 1.
        /// The game updates it while the ship is hooked, which the drain time does not outlast.
        /// </summary>
        public float GetPostProcessShare()
        {
            return MathHelper.Clamp(DrainTime * PostProcessShareRate, 0f, 1f);
        }

        public bool IsConversionComplete(VampireCableSettings Settings)
        {
            return IsHooked && DrainTime >= Settings.ConversionDrainTime && TransitionTime >= Settings.ConversionDrainTime;
        }
    }
}
