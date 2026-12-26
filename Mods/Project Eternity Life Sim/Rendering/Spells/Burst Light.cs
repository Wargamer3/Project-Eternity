using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The light an effect throws around it while it plays: a flash that fades, or a flame that trembles.
    public sealed class BurstLight
    {
        private const float TrembleShare = .16f;
        private const float RiseSeconds = .08f;

        private readonly Vector3 LightColor;
        // How far it reaches.
        public readonly float Radius;
        // From the place of the effect to the light, in absolute space.
        private readonly Vector3 Offset;
        // How long a flash takes to fade. 0 for a light that lasts as long as the effect.
        private readonly float FadeSeconds;

        public BurstLight(Vector3 LightColor, float Radius, Vector3 Offset, float FadeSeconds)
        {
            this.LightColor = LightColor;
            this.Radius = Radius;
            this.Offset = Offset;
            this.FadeSeconds = FadeSeconds;
        }

        public Vector3 GetOffset()
        {
            return Offset;
        }

        // Its color that long after the effect started, Duration being how long the effect plays.
        public Vector3 GetColor(float Seconds, float Duration)
        {
            if (FadeSeconds > 0f)
            {
                float Left = MathHelper.Clamp(1f - Seconds / FadeSeconds, 0f, 1f);
                return LightColor * (Left * Left);
            }

            float Tremble = 1f + TrembleShare * (MathF.Sin(Seconds * 23f) + MathF.Sin(Seconds * 37f + Radius)) * .5f;
            float Rise = MathHelper.Clamp(Seconds / RiseSeconds, 0f, 1f);
            float End = MathHelper.Clamp((Duration - Seconds) / RiseSeconds, 0f, 1f);
            return LightColor * (Tremble * Math.Min(Rise, End));
        }
    }
}
