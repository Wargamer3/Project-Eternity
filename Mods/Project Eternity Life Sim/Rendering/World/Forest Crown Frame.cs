using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How the canopy roof frames one tree model, in the model's space: the crown's footprint, and the sphere its impostor views show.
    public sealed class ForestCrownFrame
    {
        public readonly float CrownRadius;
        // The crown's radius over the model's height in bands of equal height from its feet up, which the roof's crown follows.
        public readonly float[] ArrayCrownProfile;
        // The middle of the crown across the ground, from the feet, over the model's height.
        public readonly Vector2 CrownCenter;
        public readonly Vector3 ViewCenter;
        public readonly float ViewRadius;
        // The model's real height, in its own units: a placed crown's scale is its height over this one.
        public readonly float ModelHeight;

        public ForestCrownFrame(float CrownRadius, float[] ArrayCrownProfile, Vector2 CrownCenter, Vector3 ViewCenter, float ViewRadius, float ModelHeight)
        {
            this.ModelHeight = ModelHeight;
            this.CrownRadius = CrownRadius;
            this.ArrayCrownProfile = ArrayCrownProfile;
            this.CrownCenter = CrownCenter;
            this.ViewCenter = ViewCenter;
            this.ViewRadius = ViewRadius;
        }
    }
}
