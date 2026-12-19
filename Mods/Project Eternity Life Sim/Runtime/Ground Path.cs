using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A line the scene draws on the ground this frame, such as the path a Stride would follow. The points are in absolute world space.
    public sealed class GroundPath
    {
        public readonly List<Vector3> ListPoint;
        public readonly float Thickness;
        public readonly Color PathColor;

        public GroundPath(List<Vector3> ListPoint, float Thickness, Color PathColor)
        {
            this.ListPoint = new List<Vector3>(ListPoint);
            this.Thickness = Thickness;
            this.PathColor = PathColor;
        }
    }
}
