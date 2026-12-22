using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The healing spring of a floor (CHealingPoint and its CHealingEffectMan). Its lights turn round it; used, they flare up and go out, and
    /// come back once the spring can heal again, a minute later.
    /// </summary>
    public class ActionHealingSpring
    {
        public enum Modes { Idle, Off, Spent, Recharge }

        private const int LightCount = 16;
        private const int RechargeTicks = 1800;
        private const float BrightnessStep = 1f / 30f;
        private const float BrightestFlare = 2f;
        private const float FlareAlpha = 255f;
        private const float FlareHaloAlpha = 180f;
        private const float FullAlpha = 128f;
        private const float FullHaloAlpha = 64f;
        private const float FadeStartDistance = 320f;
        private const float FadeEndDistance = 640f;

        public readonly Vector3 Position;
        public readonly List<ActionHealingLight> ListLight;
        public Modes Mode;
        public float Brightness;
        private int WaitTicks;

        public ActionHealingSpring(Vector3 Position, Random LightRandom)
        {
            this.Position = Position;
            ListLight = new List<ActionHealingLight>();
            for (int L = 0; L < LightCount; ++L)
            {
                ListLight.Add(new ActionHealingLight(LightRandom));
            }

            Mode = Modes.Idle;
            Brightness = 1f;
            WaitTicks = 0;
        }

        /// <summary>
        /// CheckHealingTime: takes the spring's healing when it has it.
        /// </summary>
        public bool Use()
        {
            if (WaitTicks > 0)
            {
                return false;
            }

            Mode = Modes.Spent;
            Brightness = 1f;
            WaitTicks = RechargeTicks;
            return true;
        }

        /// <summary>
        /// A tick of CHealingPoint and of its lights.
        /// </summary>
        public void Step()
        {
            if (WaitTicks > 0)
            {
                --WaitTicks;
                if (WaitTicks <= 0)
                {
                    Mode = Modes.Recharge;
                    Brightness = 0f;
                }
            }

            foreach (ActionHealingLight ActiveLight in ListLight)
            {
                ActiveLight.Step();
            }

            if (Mode == Modes.Spent)
            {
                Brightness += BrightnessStep;
                if (Brightness >= BrightestFlare)
                {
                    Mode = Modes.Off;
                    Brightness = 0f;
                }
            }
            else if (Mode == Modes.Recharge)
            {
                Brightness += BrightnessStep;
                if (Brightness >= 1f)
                {
                    Mode = Modes.Idle;
                    Brightness = 1f;
                }
            }
        }

        /// <summary>
        /// The alphas (128 full) of a light's glow and of the halo round it, seen from CameraPosition.
        /// </summary>
        public void GetAlpha(Vector3 CameraPosition, out float GlowAlpha, out float HaloAlpha)
        {
            float DistanceRate = MathHelper.Clamp((FadeEndDistance - Vector3.Distance(CameraPosition, Position)) / (FadeEndDistance - FadeStartDistance), 0f, 1f);
            GlowAlpha = 0f;
            HaloAlpha = 0f;
            if (Mode == Modes.Spent)
            {
                GlowAlpha = FlareAlpha * (BrightestFlare - Brightness) * DistanceRate;
                HaloAlpha = FlareHaloAlpha * (BrightestFlare - Brightness) * DistanceRate;
            }
            else if (Mode != Modes.Off)
            {
                GlowAlpha = FullAlpha * Brightness * DistanceRate;
                HaloAlpha = FullHaloAlpha * Brightness * DistanceRate;
            }
        }
    }
}
