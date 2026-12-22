using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How the sections of a spell's barrier look in the world, by the look its form names: their color, whether they glow as fire does, and how they flicker.
    public sealed class SpellBarrierLook
    {
        // The shift in the flicker from one section to the next, so the sections of a barrier don't flicker together.
        private const float SectionPhaseStep = 1.7f;

        public readonly Vector3 Swatch;
        // A glowing barrier is not lit by the sky: it adds its color to the scene as light, as fire.
        public readonly bool Glows;
        // The share of its opacity, or of its glow, a section loses at the low point of each flicker, and how fast it flickers, in radians per second.
        // 0 for a barrier that stays still, as stone.
        public readonly float Flicker;
        public readonly float FlickerSpeed;

        public SpellBarrierLook(Vector3 Swatch, bool Glows, float Flicker, float FlickerSpeed)
        {
            this.Swatch = Swatch;
            this.Glows = Glows;
            this.Flicker = Flicker;
            this.FlickerSpeed = FlickerSpeed;
        }

        // The share of its opacity, or of its glow, the section of the index given keeps at the time given, in seconds.
        public float GetFlickerShare(float Seconds, int SectionIndex)
        {
            float Wave = .5f + .5f * MathF.Sin(Seconds * FlickerSpeed + SectionIndex * SectionPhaseStep);
            return 1f - Flicker * Wave;
        }
    }
}
