using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// One layer of a scenery's height fog, from MinHeight to MaxHeight along the scenery's Y. The view's length inside it past StartDistance
    /// leaves exp(-Extinction * length) of what lies behind and fills the rest with Color, in linear colour; past ExtinctionDistance nothing is left.
    /// </summary>
    public sealed class SceneryFogLayer
    {
        public readonly float MinHeight;
        public readonly float MaxHeight;
        public readonly float Extinction;
        public readonly float StartDistance;
        public readonly float ExtinctionDistance;
        public readonly Vector3 Color;

        public SceneryFogLayer(float MinHeight, float MaxHeight, float Extinction, float StartDistance, float ExtinctionDistance, Vector3 Color)
        {
            this.MinHeight = MinHeight;
            this.MaxHeight = MaxHeight;
            this.Extinction = Extinction;
            this.StartDistance = StartDistance;
            this.ExtinctionDistance = ExtinctionDistance;
            this.Color = Color;
        }
    }
}
