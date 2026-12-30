using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The models of the first slate houses, which older worlds still have.
    internal static class SlateHouseLayout
    {
        internal const string Model = Pack + "Prefab Assemblies/House 03.glb";
        internal const string FloorModel = Pack + "Modular Kit/Buildings/Floor 01.glb";

        const string Pack = "Content/Life Sim/Assets/Models/Imported/Demonic Village/";
        const float Facing = 80f * MathHelper.Pi / 180f;
        static readonly BoundingBox Bounds;
        static readonly BoundingBox FloorBounds;

        static SlateHouseLayout()
        {
            Bounds = new BoundingBox(new Vector3(-4.437971f, 0f, -5.515317f), new Vector3(4.425635f, 9.569423f, 5.556956f));
            FloorBounds = new BoundingBox(new Vector3(-3f, -0.1f, -3f), new Vector3(0f, 0.1f, 0f));
        }

        internal static SurfaceItem Surface()
        {
            return new SurfaceItem
            {
                ModelSize = Bounds.Max - Bounds.Min,
                CollisionYaw = -Facing,
                HasGlazing = true,
                CollisionBounds = new BoundingBox[]
                {
                    // The entrance interrupts the street wall. The rear leaf is part of the source mesh.
                    Wall(-4.735f, -3.175f, 1.410f, -2.824f),
                    Wall(2.451f, -3.175f, 4.600f, -2.824f),
                    new BoundingBox(new Vector3(1.410f, 2.38f, -3.175f), new Vector3(2.451f, 3.024f, -2.824f)),
                    Wall(-4.735f, -3.002f, -4.335f, 3.170f),
                    Wall(4.261f, -3.165f, 4.605f, 2.000f),
                    Wall(-4.568f, 2.850f, -1.415f, 3.150f),
                    Wall(-1.730f, 1.835f, -1.400f, 3.000f),
                    Wall(-1.565f, 1.824f, 4.600f, 2.175f),
                },
            };
        }

        internal static SurfaceItem FloorSurface()
        {
            return new SurfaceItem { ModelSize = FloorBounds.Max - FloorBounds.Min };
        }

        static BoundingBox Wall(float Left, float Front, float Right, float Back)
        {
            return new BoundingBox(new Vector3(Left, 0f, Front), new Vector3(Right, 3.024f, Back));
        }
    }
}
