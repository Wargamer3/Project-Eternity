using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// A light at a place in the scenery's axes, its colour linear. It lights what lies within its radius by its colour times
    /// (1 - saturate(distance^2 / Radius^2))^2, as Unreal's point lights fade.
    /// </summary>
    public sealed class SceneryPointLight
    {
        public readonly Vector3 Position;
        public readonly float Radius;
        public readonly Vector3 Color;

        public SceneryPointLight(Vector3 Position, float Radius, Vector3 Color)
        {
            this.Position = Position;
            this.Radius = Radius;
            this.Color = Color;
        }

        /// <summary>
        /// The share of the light's colour that reaches a place, from 1 at the light to 0 at its radius.
        /// </summary>
        public float GetFalloff(Vector3 LitPosition)
        {
            float RadiusShare = MathHelper.Clamp(Vector3.DistanceSquared(LitPosition, Position) / (Radius * Radius), 0f, 1f);
            return (1f - RadiusShare) * (1f - RadiusShare);
        }
    }
}
