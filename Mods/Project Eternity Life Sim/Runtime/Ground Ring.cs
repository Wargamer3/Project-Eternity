using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A ring the scene draws on the ground this frame, such as the reach of a Strike. The center is in absolute world space.
    public sealed class GroundRing
    {
        public readonly Vector3 Center;
        public readonly float Radius;
        public readonly float Thickness;
        public readonly Color RingColor;

        public GroundRing(Vector3 Center, float Radius, float Thickness, Color RingColor)
        {
            this.Center = Center;
            this.Radius = Radius;
            this.Thickness = Thickness;
            this.RingColor = RingColor;
        }
    }
}
