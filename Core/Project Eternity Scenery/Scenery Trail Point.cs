using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// A point of a trail's ribbon in the scenery's space: how wide the ribbon is there and its colour.
    /// </summary>
    public sealed class SceneryTrailPoint
    {
        public readonly Vector3 Location;
        public readonly float Width;
        public readonly Vector4 Color;

        public SceneryTrailPoint(Vector3 Location, float Width, Vector4 Color)
        {
            this.Location = Location;
            this.Width = Width;
            this.Color = Color;
        }
    }
}
