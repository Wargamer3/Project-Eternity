using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The glow a ship's paint shows, as the original's vehicle keeps its paint effect state: picking up a weapon, being EMPed, firing a barrier,
    /// being turned into a vampire or being a vampire's prey. Showing a glow (0x82C5B9A8) restarts it at a start time unless the shown one has a higher priority.
    /// Each update (0x82C5C860) moves its fade by its settings (0x82C5BEA8) and clears it once it has faded out (0x82C5B948).
    /// The prey's glow takes the converted vampire's fades but is sustained, so it stays at full.
    /// </summary>
    public class ShipEffectLayer
    {
        public enum Layers { None, WeaponPickup, EMPed, Barrier, VampireHit, VampirePrey }

        private readonly ShipEffectSettings Settings;
        private readonly Random AnimationRandom;
        public Layers ShownLayer { get; private set; }
        private ShipEffectLayerSettings.LayerPriorities ShownPriority;
        /// <summary>
        /// Seconds since the glow was shown, the original's m_fEffectEnableParam.
        /// </summary>
        private float LayerTime;
        /// <summary>
        /// How much the paint shows the glow, from 0 to 1, the original's Effect1Enabled and Effect2Enabled.
        /// </summary>
        public float Fade { get; private set; }
        /// <summary>
        /// The time the paint pans the glow's maps by, the original's EffectAnimation: a new random value each update while the ship shows its EMPed glow,
        /// the time since its barrier was fired while the barrier is up, and left where it was otherwise.
        /// </summary>
        public float Animation { get; private set; }

        public ShipEffectLayer(ShipEffectSettings Settings)
        {
            this.Settings = Settings;
            AnimationRandom = new Random();
        }

        public ShipEffectLayerSettings GetShownSettings()
        {
            return Settings.GetLayer(ShownLayer);
        }

        public void Show(Layers NewLayer, float StartTime)
        {
            ShipEffectLayerSettings NewLayerSettings = Settings.GetLayer(NewLayer);
            if (ShownPriority > NewLayerSettings.Priority)
            {
                return;
            }

            LayerTime = StartTime;
            ShownLayer = NewLayer;
            ShownPriority = NewLayerSettings.Priority;
        }

        /// <summary>
        /// Pans the glow's maps by that time, as a barrier sets EffectAnimation each update while it is up, whichever glow the paint shows.
        /// </summary>
        public void Pan(float PanTime)
        {
            Animation = PanTime;
        }

        /// <summary>
        /// A replay shows the glow as it was recorded, its fade and its map panning included.
        /// </summary>
        public void SetReplayed(Layers ReplayedLayer, float ReplayedFade, float ReplayedAnimation)
        {
            ShownLayer = ReplayedLayer;
            Fade = ReplayedFade;
            Animation = ReplayedAnimation;
        }

        public void Clear()
        {
            LayerTime = 0f;
            ShownLayer = Layers.None;
            ShownPriority = ShipEffectLayerSettings.LayerPriorities.None;
            Fade = 0f;
        }

        public void Update(float DeltaTime)
        {
            switch (ShownLayer)
            {
                case Layers.WeaponPickup:
                case Layers.Barrier:
                case Layers.VampireHit:
                    UpdateFade(Settings.GetLayer(ShownLayer), DeltaTime, false);
                    break;

                case Layers.EMPed:
                    UpdateFade(Settings.GetLayer(ShownLayer), DeltaTime, false);
                    Animation = Convert.ToSingle(AnimationRandom.NextDouble());
                    break;

                case Layers.VampirePrey:
                    UpdateFade(Settings.GetLayer(Layers.VampireHit), DeltaTime, true);
                    break;
            }
        }

        /// <summary>
        /// The fade in is the seconds since the glow was shown and the fade out the seconds left, both capped at full; which one applies is decided
        /// by the time before this update, as in the original.
        /// </summary>
        private void UpdateFade(ShipEffectLayerSettings TimedLayer, float DeltaTime, bool IsSustained)
        {
            float TotalTime = TimedLayer.FadeOutTime + TimedLayer.FadeInTime + TimedLayer.ActiveTime;
            bool IsFadingIn = LayerTime <= TimedLayer.FadeInTime;
            bool IsFadingOut = LayerTime > TimedLayer.FadeInTime + TimedLayer.ActiveTime;
            LayerTime += DeltaTime;

            Fade = 1f;
            if (IsSustained)
            {
                return;
            }

            if (IsFadingIn)
            {
                Fade = MathHelper.Clamp(LayerTime, 0f, 1f);
            }
            else if (IsFadingOut)
            {
                Fade = MathHelper.Clamp(TotalTime - LayerTime, 0f, 1f);
            }

            if (LayerTime > TotalTime)
            {
                Clear();
            }
        }
    }
}
