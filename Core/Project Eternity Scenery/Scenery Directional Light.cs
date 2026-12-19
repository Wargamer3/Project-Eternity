using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// A light from far away, its direction pointing toward it in the scenery's axes, its colour linear.
    /// </summary>
    public sealed class SceneryDirectionalLight
    {
        public readonly Vector3 Direction;
        public readonly Vector3 Color;

        public SceneryDirectionalLight(Vector3 Direction, Vector3 Color)
        {
            this.Direction = Direction;
            this.Color = Color;
        }
    }
}
