using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The model of the first village halls, which older worlds still have.
    public static class VillageHallLayout
    {
        public const string Model = "Content/Life Sim/Assets/Models/Imported/Demonic Village/Prefab Assemblies/House 01.glb";

        private const float Facing = -80f * MathHelper.Pi / 180f;

        public static SurfaceItem Surface()
        {
            return new SurfaceItem
            {
                ModelSize = new Vector3(5.75328f, 8.26484f, 5.01181f) - new Vector3(-5.86957f, 0f, -4.99845f),
                CollisionYaw = -Facing,
                HasGlazing = true,
                CollisionBounds = new BoundingBox[]
                {
                    // The visible entrance clears the foundation once the floor is level with its top.
                    Wall(-3.037f, -4.811f, 0.949f, -4.460f),
                    Wall(1.989f, -4.811f, 3.135f, -4.460f),
                    new BoundingBox(new Vector3(0.949f, 3.37f, -4.811f), new Vector3(1.989f, 4.001f, -4.460f)),
                    Wall(-3.203f, -4.788f, -2.859f, 4.367f),
                    Wall(2.772f, -4.638f, 3.170f, 4.521f),
                    Wall(-3.182f, 4.190f, 2.973f, 4.541f),
                },
            };
        }

        private static BoundingBox Wall(float Left, float Front, float Right, float Back)
        {
            return new BoundingBox(new Vector3(Left, 0f, Front), new Vector3(Right, 4.001f, Back));
        }
    }
}
