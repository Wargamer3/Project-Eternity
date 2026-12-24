using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// No falling damage when the fall is no longer than the jump was high.
    /// </summary>
    public sealed class JumpHeightProtection : JumpLandingProtection
    {
        public override bool ProtectsLanding(float FallFeet, float JumpHeightFeet)
        {
            return MathF.Round(FallFeet - JumpHeightFeet, 2) <= 0f;
        }
    }
}
