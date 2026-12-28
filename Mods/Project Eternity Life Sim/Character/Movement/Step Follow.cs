using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The solid body of a character gets on a step at once. The drawn one follows it over a few frames, as a spring that never goes past it.
    public sealed class StepFollow
    {
        private const float FollowRate = 20f;
        private const float Reached = .05f;

        // From the solid body to the drawn one, as it is drawn: Y is up.
        private Vector3 Offset;
        private Vector3 Speed;
        private bool HasClearance;
        private float PreviousClearance;

        public Vector3 GetOffset()
        {
            return Offset;
        }

        public void Add(Vector3 Step)
        {
            Offset -= Step;
        }

        // The drawn body is lower than the solid one by that much, which changes at once where the ground right under its middle does.
        public void FollowClearance(float Clearance)
        {
            if (HasClearance)
            {
                Offset.Y -= PreviousClearance - Clearance;
            }

            PreviousClearance = Clearance;
            HasClearance = true;
        }

        public void ForgetClearance()
        {
            HasClearance = false;
        }

        public void Advance(float Seconds)
        {
            Vector3 Change = Speed + Offset * FollowRate;
            float Share = MathF.Exp(-FollowRate * Seconds);
            Offset = (Offset + Change * Seconds) * Share;
            Speed = (Speed - Change * (FollowRate * Seconds)) * Share;
            if (Offset.LengthSquared() < Reached * Reached && Speed.LengthSquared() < 1f)
            {
                Offset = Vector3.Zero;
                Speed = Vector3.Zero;
            }
        }
    }
}
