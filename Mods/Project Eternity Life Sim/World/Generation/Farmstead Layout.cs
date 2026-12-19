using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class FarmsteadLayout
    {
        internal const string WorkName = "Stable";
        internal const string Name = "Farmstead";
        internal const string Models = "Content/Life Sim/Assets/Models/Farmstead/";
        internal const string Doorway = Models + "Timber Doorway.glb";
        internal const string YardGate = Models + "Yard Gate.glb";
        internal const string WattleFence = Models + "Wattle Fence.glb";
        internal const float Meter = PracticeMath.UnitsPerMeter;
        internal const float EntranceX = -1.25f;
        internal const float EntranceZ = -2.3f;
        internal const float SiteRadius = 10f * Meter;

        const float Rear = 5.2f;
        const float Eaves = 3f;
        const float YardFront = -2.55f;
        const float YardSide = 5.8f;
        internal const string TimberWall = Models + "Timber Wall.glb";
        internal const string ShortWall = Models + "Short Timber Wall.glb";
        internal const string ShutteredWall = Models + "Shuttered Wall.glb";
        internal const string TimberGable = Models + "Timber Gable.glb";
        internal const string WoodRoof = Models + "Wood Roof.glb";
        internal const string PlankFloor = Models + "Plank Floor.glb";
        internal const string BarnFloor = Models + "Barn Floor.glb";
        internal const string StockFence = "Content/Life Sim/Assets/Models/Imported/Abandoned Village/Structure/Wood Fence 01.glb";
        internal static readonly BoundingBox StockFenceBounds;

        internal static readonly BoundingBox TimberWallBounds;
        internal static readonly BoundingBox ShortWallBounds;
        internal static readonly BoundingBox ShutteredWallBounds;
        internal static readonly BoundingBox TimberGableBounds;
        internal static readonly BoundingBox WoodRoofBounds;
        internal static readonly BoundingBox PlankFloorBounds;
        internal static readonly BoundingBox DoorwayBounds;
        internal static readonly BoundingBox YardGateBounds;

        const string YardPath = "Content/Life Sim/Assets/Models/Roads/Dirt Road.glb";

        internal static readonly Vector2 LotHalf = Meter * new Vector2(6.15f, 6.8f);
        internal static readonly Vector2 LotCenter = Meter * new Vector2(0.1f, 2.15f);

        internal readonly List<BuildingItem> Buildings;
        internal readonly List<FurnitureItem> Furniture;

        static FarmsteadLayout()
        {
            TimberWallBounds = new BoundingBox(new Vector3(-0.06475f, 0.00018f, -0.01329f), new Vector3(0.14098f, 2.99979f, 5f));
            ShortWallBounds = new BoundingBox(new Vector3(-0.06475f, 0.00018f, -0.01255f), new Vector3(0.14098f, 2.99979f, 2.50416f));
            ShutteredWallBounds = new BoundingBox(new Vector3(-0.29817f, -0.00348f, -0.01255f), new Vector3(0.14273f, 2.99979f, 2.50416f));
            TimberGableBounds = new BoundingBox(new Vector3(-0.06475f, -0.07051f, -2.50073f), new Vector3(0.14097f, 1.50485f, 2.49927f));
            WoodRoofBounds = new BoundingBox(new Vector3(-0.43701f, -0.09587f, -2.70296f), new Vector3(7.77162f, 1.67784f, 2.69868f));
            StockFenceBounds = new BoundingBox(new Vector3(-0.04588f, -0.10335f, -0.69131f), new Vector3(0.04887f, 0.92057f, 0.70682f));
            PlankFloorBounds = new BoundingBox(new Vector3(-3f, -0.1f, -3f), new Vector3(0f, 0.1f, 0f));
            DoorwayBounds = new BoundingBox(new Vector3(-0.06464f, 0.00018f, -2.49299f), new Vector3(0.14098f, 3.01162f, 2.49545f));
            YardGateBounds = new BoundingBox(new Vector3(0f, 0.0119f, -0.03093f), new Vector3(1.19522f, 2.1039f, 0.10388f));
        }

        internal FarmsteadLayout()
        {
            Buildings = new List<BuildingItem>();
            Furniture = new List<FurnitureItem>();
        }

        internal bool Build()
        {
            BuildBarn();
            BuildYard();
            foreach (BuildingItem Building in Buildings)
            {
                if (!File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Building.Model)))
                {
                    return false;
                }
            }

            foreach (FurnitureItem Prop in Furniture)
            {
                if (!File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Prop.Model)))
                {
                    return false;
                }
            }

            return true;
        }

        void BuildBarn()
        {
            AddBuilding(Doorway, new Vector3(EntranceX, 0f, EntranceZ), DoorwayBounds.Min, DoorwayBounds.Max,
                MathHelper.PiOver2, BuildingKind.Door);
            AddBuilding(Doorway, new Vector3(EntranceX, 0f, Rear), DoorwayBounds.Min, DoorwayBounds.Max,
                -MathHelper.PiOver2, BuildingKind.Door);
            AddBuilding(TimberWall, new Vector3(EntranceX - 2.5f, 0f, EntranceZ), TimberWallBounds.Min, TimberWallBounds.Max,
                0f, BuildingKind.Wall);
            AddShortWall(ShortWall, EntranceX - 2.5f, EntranceZ + 5f, 0f);
            AddShortWall(ShutteredWall, EntranceX + 2.5f, Rear, MathHelper.Pi);
            AddShortWall(ShortWall, EntranceX + 2.5f, Rear - 2.5f, MathHelper.Pi);
            AddShortWall(ShutteredWall, EntranceX + 2.5f, Rear - 5f, MathHelper.Pi);

            AddBuilding(TimberGable, new Vector3(EntranceX, Eaves - 0.025f, EntranceZ), TimberGableBounds.Min, TimberGableBounds.Max,
                MathHelper.PiOver2, BuildingKind.Roof);
            AddBuilding(TimberGable, new Vector3(EntranceX, Eaves - 0.025f, Rear), TimberGableBounds.Min, TimberGableBounds.Max,
                -MathHelper.PiOver2, BuildingKind.Roof);
            AddBuilding(WoodRoof, new Vector3(EntranceX, Eaves, EntranceZ), WoodRoofBounds.Min, WoodRoofBounds.Max,
                MathHelper.PiOver2, BuildingKind.Roof);

            Buildings.Add(FloorAt(-1.25f, 3.4f, 3f, 3f, 0.03f));
            AddProp("Hay Bale", new Vector3(-2.22f, 0.70865f, 3.55f), new Vector3(-0.93793f, -0.70865f, -1.41609f), new Vector3(0.93205f, 0.6817f, 1.49926f), 0f, BoxKind.Long);
            AddProp("Barn Doors", new Vector3(EntranceX, 0f, Rear - 0.08f), new Vector3(-0.62401f, 0.00593f, -1.4997f), new Vector3(0.06867f, 2.64999f, 1.45762f),
                MathHelper.PiOver2, BoxKind.Long);
            AddPath(EntranceX, -2.06f);
        }

        void AddShortWall(string Model, float X, float Z, float Angle)
        {
            BoundingBox Bounds = ShortWallBounds;
            if (Model == ShutteredWall)
            {
                Bounds = ShutteredWallBounds;
            }

            AddBuilding(Model, new Vector3(X, 0f, Z), Bounds.Min, Bounds.Max, Angle, BuildingKind.Wall);
        }

        void BuildYard()
        {
            for (int F = 0; F < 3; F++)
            {
                AddFence(new Vector3(YardSide, 0f, YardFront + 0.19462f + F * 2.5f), 0f);
            }

            FurnitureItem FrontFence = AddFence(new Vector3(4.026f, 0f, YardFront), MathHelper.PiOver2);
            FrontFence.Length = 3.335f * Meter;
            AddFence(new Vector3(3.64f, 0f, 5.02f), MathHelper.PiOver2);
            AddFence(new Vector3(5.6f, 0f, 5.02f), MathHelper.PiOver2);

            FurnitureItem Gate = AddProp("Yard Gate", new Vector3(4.605f, 0.0181f, YardFront), YardGateBounds.Min, YardGateBounds.Max,
                0f, BoxKind.DoorLeaf);
            Gate.Interaction = "Farmyard Gate";
            Gate.Height = 1.35f * Meter;
            Gate.Open = true;

            AddPath(5.18f, -2.06f);
            AddProp("Stone Well", new Vector3(1.74f, 0.03f, -3.3f), new Vector3(-1.16809f, -0.0569f, -1.1314f), new Vector3(1.10123f, 0.98518f, 1.16469f), 0f, BoxKind.SmallCube);
            AddProp("Loose Hay", new Vector3(3.2f, 0f, 3.3f), new Vector3(-1.64607f, -0.18669f, -1.4096f), new Vector3(1.50616f, 0.62746f, 1.44788f), 0f, BoxKind.Passable);
            AddProp("Handcart", new Vector3(-0.5f, 0f, 7.5f), new Vector3(-1.01147f, 0.00032f, -2.73008f), new Vector3(1.01147f, 1.83443f, 1.6852f),
                MathHelper.PiOver2, BoxKind.Long);
            AddProp("Handcart", new Vector3(-4.94f, 0f, 1.14f), new Vector3(-1.01147f, 0.00032f, -2.73008f), new Vector3(1.01147f, 1.83443f, 1.6852f), 0f, BoxKind.Long);
        }

        FurnitureItem AddFence(Vector3 Origin, float Angle)
        {
            FurnitureItem Fence = FenceAt(Origin, Angle);
            Furniture.Add(Fence);
            return Fence;
        }

        internal static FurnitureItem FenceAt(Vector3 Origin, float Angle)
        {
            float Offset = 1.08f;
            Origin.X -= MathF.Sin(Angle) * Offset;
            Origin.Z += MathF.Cos(Angle) * Offset;
            FurnitureItem Fence = new FurnitureItem();
            Fence.Kind = BoxKind.Long;
            Fence.FitModel(StockFence, Origin, StockFenceBounds.Min, StockFenceBounds.Max, Angle, new Vector3(0.6f, 0.52f, 0.39f));
            Fence.Length = 2.56642f * Meter;
            return Fence;
        }

        internal static BuildingItem FloorAt(float X, float Z, float Width, float Depth, float Top)
        {
            BoundingBox Bounds = VillageDock.DeckBounds;
            Vector3 Mid = (Bounds.Min + Bounds.Max) * 0.5f;
            Vector3 Origin = new Vector3(X - Mid.X, Top - Bounds.Max.Y, Z - Mid.Z);
            BuildingItem Floor = new BuildingItem();
            Floor.Kind = BuildingKind.Floor;
            Floor.FitModel(BarnFloor, Origin, Bounds.Min, Bounds.Max, 0f, new Vector3(0.6f, 0.52f, 0.39f));
            Floor.Width = Width * Meter;
            Floor.Length = Depth * Meter;
            return Floor;
        }

        void AddPath(float X, float Z)
        {
            AddBuilding(YardPath, new Vector3(X, 0.01f, Z), new Vector3(-1.5f, -0.04912f, -1.5f), new Vector3(1.5f, 0.07837f, 1.50821f), 0f, BuildingKind.Floor);
        }

        FurnitureItem AddProp(string Name, Vector3 Origin, Vector3 Min, Vector3 Max, float Angle, BoxKind Kind)
        {
            FurnitureItem Prop = new FurnitureItem();
            Prop.Kind = Kind;
            Prop.FitModel(Models + Name + ".glb", Origin, Min, Max, Angle, new Vector3(0.6f, 0.52f, 0.39f));
            Furniture.Add(Prop);
            return Prop;
        }

        void AddBuilding(string Model, Vector3 Origin, Vector3 Min, Vector3 Max, float Angle, BuildingKind Kind)
        {
            BuildingItem Building = new BuildingItem();
            Building.Kind = Kind;
            Building.FitModel(Model, Origin, Min, Max, Angle, new Vector3(0.6f, 0.52f, 0.39f));
            Buildings.Add(Building);
        }
    }
}

