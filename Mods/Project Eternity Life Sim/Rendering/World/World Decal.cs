using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A mark projected on the scene: a box placed in the world, whose texture lands on every surface inside it.
    public sealed class WorldDecal
    {
        public enum Blends { Multiply, Glow }

        // The name of the texture in Content/Life Sim/Decals, without its extension.
        public string TextureName;
        // The middle of the box in absolute world coordinates; Height is the world height.
        public double WorldX;
        public double WorldZ;
        public float Height;
        // The turn around the box's projection axis, in radians.
        public float Yaw;
        // Width, depth along the projection, and length of the box.
        public Vector3 Size;
        // The projection axis; up marks the ground, a level axis marks a wall.
        public Vector3 Projection;
        public Vector3 Tint;
        public float Strength = 1f;
        public float Born;
        // Seconds before the mark is gone; 0 keeps it.
        public float Lifetime;
        public Blends Blend;

        public WorldDecal()
        {
            Size = new Vector3(1f, 0.6f, 1f);
            Projection = Vector3.Up;
            Tint = Vector3.One;
        }
    }
}
