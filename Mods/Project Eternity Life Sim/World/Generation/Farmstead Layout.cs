using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The walls, roofs and floors of the first farmsteads. The granaries, the cottages, the warehouses and the older worlds use them.
    public static class FarmsteadLayout
    {
        public const string Doorway = Models + "Timber Doorway.glb";
        public const string YardGate = Models + "Yard Gate.glb";
        public const string WattleFence = Models + "Wattle Fence.glb";
        public const string TimberWall = Models + "Timber Wall.glb";
        public const string ShortWall = Models + "Short Timber Wall.glb";
        public const string ShutteredWall = Models + "Shuttered Wall.glb";
        public const string TimberGable = Models + "Timber Gable.glb";
        public const string WoodRoof = Models + "Wood Roof.glb";
        public const string PlankFloor = Models + "Plank Floor.glb";
        public const string BarnFloor = Models + "Barn Floor.glb";
        public const string StockFence = "Content/Life Sim/Assets/Models/Imported/Abandoned Village/Structure/Wood Fence 01.glb";

        private const string Models = "Content/Life Sim/Assets/Models/Farmstead/";

        public static readonly BoundingBox TimberWallBounds = new BoundingBox(new Vector3(-0.06475f, 0.00018f, -0.01329f), new Vector3(0.14098f, 2.99979f, 5f));
        public static readonly BoundingBox ShortWallBounds = new BoundingBox(new Vector3(-0.06475f, 0.00018f, -0.01255f), new Vector3(0.14098f, 2.99979f, 2.50416f));
        public static readonly BoundingBox ShutteredWallBounds = new BoundingBox(new Vector3(-0.29817f, -0.00348f, -0.01255f), new Vector3(0.14273f, 2.99979f, 2.50416f));
        public static readonly BoundingBox TimberGableBounds = new BoundingBox(new Vector3(-0.06475f, -0.07051f, -2.50073f), new Vector3(0.14097f, 1.50485f, 2.49927f));
        public static readonly BoundingBox WoodRoofBounds = new BoundingBox(new Vector3(-0.43701f, -0.09587f, -2.70296f), new Vector3(7.77162f, 1.67784f, 2.69868f));
        public static readonly BoundingBox StockFenceBounds = new BoundingBox(new Vector3(-0.04588f, -0.10335f, -0.69131f), new Vector3(0.04887f, 0.92057f, 0.70682f));
        public static readonly BoundingBox PlankFloorBounds = new BoundingBox(new Vector3(-3f, -0.1f, -3f), new Vector3(0f, 0.1f, 0f));
        public static readonly BoundingBox DoorwayBounds = new BoundingBox(new Vector3(-0.06464f, 0.00018f, -2.49299f), new Vector3(0.14098f, 3.01162f, 2.49545f));
        public static readonly BoundingBox YardGateBounds = new BoundingBox(new Vector3(0f, 0.0119f, -0.03093f), new Vector3(1.19522f, 2.1039f, 0.10388f));

        public static BuildingItem FloorAt(float X, float Z, float Width, float Depth, float Top)
        {
            BoundingBox Bounds = PlankFloorBounds;
            Vector3 Middle = (Bounds.Min + Bounds.Max) * 0.5f;
            Vector3 Origin = new Vector3(X - Middle.X, Top - Bounds.Max.Y, Z - Middle.Z);
            BuildingItem Floor = new BuildingItem();
            Floor.Kind = BuildingKind.Floor;
            Floor.FitModel(PlankFloor, Origin, Bounds.Min, Bounds.Max, 0f, new Vector3(0.6f, 0.52f, 0.39f));
            Floor.Width = Width * PracticeMath.UnitsPerMeter;
            Floor.Length = Depth * PracticeMath.UnitsPerMeter;
            return Floor;
        }
    }
}
