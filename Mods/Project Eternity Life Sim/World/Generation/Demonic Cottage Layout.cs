using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The modular pieces of the demonic villages: their workshops use them, and the cottages of older worlds.
    internal static class DemonicCottageLayout
    {
        internal const string Doorway = Modules + "Wall Doorway 03.glb";

        const string Modules = "Content/Life Sim/Assets/Models/Imported/Demonic Village/Modular Kit/Buildings/";
        internal const string Wall = Modules + "Wall 01.glb";
        const string WindowWall = Modules + "Wall Window Large 01.glb";
        internal const string Roof = Modules + "Roof Clean 01.glb";
        internal const string Gable = Modules + "Roof End 01.glb";
        internal static readonly BoundingBox DoorwayBounds;
        internal static readonly BoundingBox WallBounds;
        static readonly BoundingBox WindowBounds;
        internal static readonly BoundingBox RoofBounds;
        internal static readonly BoundingBox GableBounds;

        static DemonicCottageLayout()
        {
            DoorwayBounds = new BoundingBox(new Vector3(-0.167790f, -0.000691f, -0.150001f), new Vector3(0.167800f, 3.001226f, 3.001826f));
            WallBounds = new BoundingBox(new Vector3(-0.149999f, -0.010536f, -0.15f), new Vector3(0.150001f, 3.002649f, 3.003943f));
            WindowBounds = new BoundingBox(new Vector3(-0.230802f, -0.010536f, -0.15f), new Vector3(0.155152f, 3.013177f, 3.002027f));
            RoofBounds = new BoundingBox(new Vector3(-1.054719f, -0.01021f, -0.683599f), new Vector3(4.507891f, 3.546624f, 6.683601f));
            GableBounds = new BoundingBox(new Vector3(-0.233779f, -0.143663f, -6.341367f), new Vector3(0.233784f, 3.289762f, 0.341367f));
        }

        internal static void RegisterSurfaces(Dictionary<string, SurfaceItem> Cards)
        {
            Cards.TryAdd(Wall, new SurfaceItem { ModelSize = WallBounds.Max - WallBounds.Min });
            Cards.TryAdd(WindowWall, new SurfaceItem { ModelSize = WindowBounds.Max - WindowBounds.Min });
            Cards.TryAdd(Roof, new SurfaceItem { ModelSize = RoofBounds.Max - RoofBounds.Min });
            Cards.TryAdd(Gable, new SurfaceItem { ModelSize = GableBounds.Max - GableBounds.Min });
            Cards.TryAdd(Doorway, new SurfaceItem
            {
                ModelSize = DoorwayBounds.Max - DoorwayBounds.Min,
                CollisionBounds = new BoundingBox[]
                {
                    new BoundingBox(DoorwayBounds.Min, new Vector3(DoorwayBounds.Max.X, DoorwayBounds.Max.Y, 0.965f)),
                    new BoundingBox(new Vector3(DoorwayBounds.Min.X, DoorwayBounds.Min.Y, 2.035f), DoorwayBounds.Max),
                    new BoundingBox(new Vector3(DoorwayBounds.Min.X, 2.31f, 0.965f), new Vector3(DoorwayBounds.Max.X, DoorwayBounds.Max.Y, 2.035f)),
                },
            });
        }
    }
}
