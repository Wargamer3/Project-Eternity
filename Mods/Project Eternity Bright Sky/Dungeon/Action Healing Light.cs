using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// HEALING_LIGHT: one of the lights that turn round a healing spring, bobbing as they go.
    /// </summary>
    public class ActionHealingLight
    {
        private const float RadiusRange = 80f;
        private const float RadiusHalf = 40f;
        private const float InnerRadius = 20f;
        private const float HighestBob = 8f;
        private const float PhaseRange = MathHelper.Pi / 32f;
        private const float SpinRange = MathHelper.Pi / 48f;
        private const float CenterLift = 8f;

        private readonly float Radius;
        private readonly float BobHeight;
        private readonly float BobSpeed;
        private readonly float Spin;
        private float Angle;
        private float BobPhase;

        /// <summary>
        /// CHealingEffectMan::Initialize: 20 to 60 from the center on either side.
        /// </summary>
        public ActionHealingLight(Random LightRandom)
        {
            float RolledRadius = (float)LightRandom.NextDouble() * RadiusRange - RadiusHalf;
            if (RolledRadius < 0f)
            {
                Radius = RolledRadius - InnerRadius;
            }
            else
            {
                Radius = RolledRadius + InnerRadius;
            }

            Angle = (float)LightRandom.NextDouble() * MathHelper.Pi;
            BobHeight = (float)LightRandom.NextDouble() * HighestBob;
            BobPhase = (float)LightRandom.NextDouble() * PhaseRange;
            BobSpeed = (float)LightRandom.NextDouble() * PhaseRange;
            Spin = (float)LightRandom.NextDouble() * SpinRange - SpinRange * 0.5f;
        }

        public void Step()
        {
            Angle = MathHelper.WrapAngle(Angle + Spin);
            BobPhase += BobSpeed;
            if (BobPhase > MathHelper.Pi)
            {
                BobPhase -= MathHelper.TwoPi;
            }
        }

        public Vector3 GetPosition(Vector3 Center)
        {
            return Center + new Vector3((float)Math.Sin(Angle) * Radius, CenterLift + BobHeight * (float)Math.Sin(BobPhase), (float)Math.Cos(Angle) * Radius);
        }
    }
}
