using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moments of a climbing motion at which a hand or a foot leaves the wall and gets back to it.
    public sealed class LimbSwing
    {
        public readonly float LiftSeconds;
        public readonly float LandSeconds;

        public LimbSwing(float LiftSeconds, float LandSeconds)
        {
            this.LiftSeconds = LiftSeconds;
            this.LandSeconds = LandSeconds;
        }

        // How far it is from what it left to what it gets to, from 0 to 1.
        public float GetShare(float ClipSeconds)
        {
            return MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp((ClipSeconds - LiftSeconds) / Math.Max(LandSeconds - LiftSeconds, .001f), 0f, 1f));
        }
    }
}
