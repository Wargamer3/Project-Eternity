using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A section of a spell's barrier the scene draws this frame, as a box standing on its foot. The foot is the middle of its base, in absolute world space.
    public sealed class BarrierBox
    {
        public readonly Vector3 Foot;
        // The size of the box along the barrier, across it and upward, and its turn around the vertical, as for a placed box.
        public readonly float Width;
        public readonly float Length;
        public readonly float Height;
        public readonly float Angle;
        public readonly Vector3 Swatch;
        // How much of the scene behind the box it hides, 1 for a solid box. A glowing box hides nothing: it adds its swatch to the scene as light, this strong.
        public readonly float Opacity;
        public readonly bool Glows;
        // What the box is covered with, as in SpellBarrierLook. Empty for its swatch alone.
        public readonly string PictureName;

        public BarrierBox(Vector3 Foot, float Width, float Length, float Height, float Angle, Vector3 Swatch, float Opacity, bool Glows, string PictureName)
        {
            this.PictureName = PictureName;
            this.Foot = Foot;
            this.Width = Width;
            this.Length = Length;
            this.Height = Height;
            this.Angle = Angle;
            this.Swatch = Swatch;
            this.Opacity = Opacity;
            this.Glows = Glows;
        }

        // True when the box hides what stands behind it, so it is drawn with the solid surfaces of the scene.
        public bool IsSolid()
        {
            return !Glows && Opacity >= 1f;
        }

        // The middle of the box, in render space.
        public Vector3 GetRenderCenter()
        {
            return WorldAnchor.Render(Foot) + new Vector3(0f, Height * .5f, 0f);
        }
    }
}
