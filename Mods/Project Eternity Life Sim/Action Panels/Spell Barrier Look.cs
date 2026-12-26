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
        // The picture of what a solid barrier is made of, in Content/Animations/Life Sim/Textures. Empty for one with a plain color.
        public readonly string PictureName;
        // The effect that plays along a barrier made of something that moves, as Fire for Fire Wall.pea, and the light it throws. Empty for a solid one, which has a box instead.
        public readonly string EffectName;
        public readonly Vector3 LightColor;

        // A solid barrier, with its picture.
        public SpellBarrierLook(Vector3 Swatch, string PictureName)
            : this(Swatch, false, 0f, 0f, PictureName, string.Empty, Vector3.Zero)
        {
        }

        // A barrier made of flames, of light or of wind.
        public SpellBarrierLook(Vector3 Swatch, bool Glows, float Flicker, float FlickerSpeed, string EffectName, Vector3 LightColor)
            : this(Swatch, Glows, Flicker, FlickerSpeed, string.Empty, EffectName, LightColor)
        {
        }

        private SpellBarrierLook(Vector3 Swatch, bool Glows, float Flicker, float FlickerSpeed, string PictureName, string EffectName, Vector3 LightColor)
        {
            this.PictureName = PictureName;
            this.EffectName = EffectName;
            this.LightColor = LightColor;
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
