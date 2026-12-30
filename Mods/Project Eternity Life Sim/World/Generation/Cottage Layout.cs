using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class CottageLayout
    {
        internal const string FrontDoorName = "Cottage Front Door";
        internal const float Front = -1.6f;
        internal const float BroadFront = -2.35f;
        internal const float BroadPadHalfWidth = 4.15f;
        internal const float BroadPadHalfDepth = 2.85f;
        internal const float BroadCenterZ = BroadFront + 2.5f;

        const float Meter = PracticeMath.UnitsPerMeter;
        const float HalfWidth = 2.5f;
        const float WallHeight = 3f;
        const float Rear = Front + 5f;
        const string DoorModel = FarmsteadLayout.YardGate;

        internal readonly List<BuildingItem> Buildings;
        internal readonly List<FurnitureItem> Furniture;
        internal readonly float EntranceX;

        readonly float BedSide;

        internal CottageLayout()
        {
            Buildings = new List<BuildingItem>();
            Furniture = new List<FurnitureItem>();
        }

        internal CottageLayout(bool DoorLeft)
            : this()
        {
            if (DoorLeft)
            {
                EntranceX = -1.25f;
                BedSide = -1f;
            }
            else
            {
                EntranceX = 1.25f;
                BedSide = 1f;
            }
        }

        internal bool Build()
        {
            BuildShell();
            AddFrontDoor();
            float TableX = -BedSide * 1.45f;
            Vector2 Bed = new Vector2(BedSide * 1.63f, 2.22f);
            float BedAngle = BedSide < 0f ? MathHelper.Pi : 0f;
            if (!AbandonedHouseLayout.Furnish(Furniture, Buildings, Bed, BedAngle, new Vector2(TableX, 0.62f)))
            {
                return false;
            }

            return ModelsAvailable();
        }

        internal bool BuildBroadFront()
        {
            const float Bay = 2.5f;
            const float End = 1.5f * Bay;
            const float RearWall = BroadFront + 2f * Bay;
            for (int B = -1; B <= 1; B++)
            {
                float X = B * Bay;
                if (B == 0)
                {
                    AddBroadBay(FarmsteadLayout.Doorway, FarmsteadLayout.DoorwayBounds, X, BroadFront, MathHelper.PiOver2, BuildingKind.Door);
                }
                else
                {
                    AddBroadBay(FarmsteadLayout.ShutteredWall, FarmsteadLayout.ShutteredWallBounds, X, BroadFront, MathHelper.PiOver2, BuildingKind.Wall);
                }
                if (B == -1)
                {
                    AddBroadBay(FarmsteadLayout.ShutteredWall, FarmsteadLayout.ShutteredWallBounds, X, RearWall, -MathHelper.PiOver2, BuildingKind.Wall);
                }
                else
                {
                    AddBroadBay(FarmsteadLayout.ShortWall, FarmsteadLayout.ShortWallBounds, X, RearWall, -MathHelper.PiOver2, BuildingKind.Wall);
                }
                for (int R = 0; R < 2; R++)
                {
                    Vector3 Center = new Vector3(X, .005f, BroadFront + (.5f + R) * Bay);
                    BuildingItem Floor = CenteredBuilding(FarmsteadLayout.PlankFloor, FarmsteadLayout.PlankFloorBounds, Center, 0f, BuildingKind.Floor);
                    Floor.Width = Bay * Meter;
                    Floor.Length = Bay * Meter;
                    Floor.Height = .048f * Meter;
                }
            }
            AddBroadBay(FarmsteadLayout.ShutteredWall, FarmsteadLayout.ShutteredWallBounds, -End, BroadCenterZ - Bay * .5f, 0f, BuildingKind.Wall);
            AddBroadBay(FarmsteadLayout.ShortWall, FarmsteadLayout.ShortWallBounds, -End, BroadCenterZ + Bay * .5f, 0f, BuildingKind.Wall);
            AddBroadBay(FarmsteadLayout.ShortWall, FarmsteadLayout.ShortWallBounds, End, BroadCenterZ - Bay * .5f, MathHelper.Pi, BuildingKind.Wall);
            AddBroadBay(FarmsteadLayout.ShutteredWall, FarmsteadLayout.ShutteredWallBounds, End, BroadCenterZ + Bay * .5f, MathHelper.Pi, BuildingKind.Wall);
            CenteredBuilding(FarmsteadLayout.TimberGable, FarmsteadLayout.TimberGableBounds, new Vector3(-End, 3.01f, BroadCenterZ), 0f, BuildingKind.Roof);
            CenteredBuilding(FarmsteadLayout.TimberGable, FarmsteadLayout.TimberGableBounds, new Vector3(End, 3.01f, BroadCenterZ), MathHelper.Pi, BuildingKind.Roof);
            BuildingItem Roof = CenteredBuilding(FarmsteadLayout.WoodRoof, FarmsteadLayout.WoodRoofBounds, new Vector3(0f, 2.98f, BroadCenterZ), 0f, BuildingKind.Roof);
            Roof.Width = 8.05f * Meter;
            Roof.Length = 5.45f * Meter;
            Roof.Height = 1.78f * Meter;
            AddDoorLeaf(0f, BroadFront - .13f, .03f, MathHelper.Pi);
            return AbandonedHouseLayout.Furnish(Furniture, Buildings, new Vector2(-2.65f, 1.36f), MathHelper.Pi, new Vector2(2f, .30f))
                && AbandonedHouseLayout.AddBed(Furniture, Buildings, new Vector2(-.57f, 1.36f), MathHelper.Pi, 0) && ModelsAvailable();
        }

        private void AddBroadBay(string Model, BoundingBox Bounds, float X, float Z, float Angle, BuildingKind Kind)
        {
            BuildingItem Wall = CenteredBuilding(Model, Bounds, new Vector3(X, .05f, Z), Angle, Kind);
            Wall.Length = 2.5f * Meter;
        }

        private BuildingItem CenteredBuilding(string Model, BoundingBox Bounds, Vector3 Center, float Angle, BuildingKind Kind)
        {
            BuildingItem Part = AddBuilding(Model, Bounds, Vector3.Zero, Angle, Kind);
            Part.Position = new Vector3(Center.X, Center.Z, Center.Y) * Meter;
            return Part;
        }

        private bool ModelsAvailable()
        {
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

        void BuildShell()
        {
            BuildingItem Frame = AddBuilding(FarmsteadLayout.Doorway, FarmsteadLayout.DoorwayBounds, new Vector3(EntranceX, 0f, Front), MathHelper.PiOver2, BuildingKind.Door);
            Frame.Length = HalfWidth * Meter;

            float WindowEnd = -EntranceX + HalfWidth * 0.5f;
            AddBuilding(FarmsteadLayout.ShutteredWall, FarmsteadLayout.ShutteredWallBounds, new Vector3(WindowEnd, 0f, Front), MathHelper.PiOver2, BuildingKind.Wall);
            AddBuilding(FarmsteadLayout.TimberWall, FarmsteadLayout.TimberWallBounds, new Vector3(HalfWidth, 0f, Rear), MathHelper.PiOver2, BuildingKind.Wall);
            AddSide(-HalfWidth, Front, 1f, 0f);
            AddSide(HalfWidth, Rear, -1f, MathHelper.Pi);

            AddBuilding(FarmsteadLayout.TimberGable, FarmsteadLayout.TimberGableBounds, new Vector3(0f, WallHeight - 0.025f, Front), MathHelper.PiOver2, BuildingKind.Roof);
            AddBuilding(FarmsteadLayout.TimberGable, FarmsteadLayout.TimberGableBounds, new Vector3(0f, WallHeight - 0.025f, Rear), -MathHelper.PiOver2, BuildingKind.Roof);
            BoundingBox RoofBounds = FarmsteadLayout.WoodRoofBounds;
            float RoofCenter = (RoofBounds.Min.X + RoofBounds.Max.X) * 0.5f;
            BuildingItem Roof = AddBuilding(FarmsteadLayout.WoodRoof, RoofBounds, new Vector3(0f, WallHeight, (Front + Rear) * 0.5f - RoofCenter), MathHelper.PiOver2, BuildingKind.Roof);
            Roof.Width = 5.65f * Meter;

            Buildings.Add(FarmsteadLayout.FloorAt(0f, (Front + Rear) * 0.5f, HalfWidth * 2f, Rear - Front, 0.03f));
        }

        void AddSide(float X, float Z, float Direction, float Angle)
        {
            AddBuilding(FarmsteadLayout.ShortWall, FarmsteadLayout.ShortWallBounds, new Vector3(X, 0f, Z), Angle, BuildingKind.Wall);
            AddBuilding(FarmsteadLayout.ShutteredWall, FarmsteadLayout.ShutteredWallBounds, new Vector3(X, 0f, Z + HalfWidth * Direction), Angle, BuildingKind.Wall);
        }

        void AddFrontDoor()
        {
            // At half the barn frame's span the opening is 1.5 m wide under its 2.6 m header.
            // Swing toward the clear side of each layout so the latch can be reached from either room or street.
            float Angle = 0f;
            if (EntranceX > 0f)
            {
                Angle = MathHelper.Pi;
            }

            BoundingBox Bounds = FarmsteadLayout.YardGateBounds;
            float CenterZ = Front + .04f + (Bounds.Min.X + Bounds.Max.X) * .5f * MathF.Sin(Angle) + (Bounds.Min.Z + Bounds.Max.Z) * .5f * MathF.Cos(Angle);
            AddDoorLeaf(EntranceX, CenterZ, .025f, Angle);
        }

        private void AddDoorLeaf(float X, float Z, float Elevation, float Angle)
        {
            FurnitureItem Door = new FurnitureItem();
            Door.Kind = BoxKind.DoorLeaf;
            Door.Interaction = FrontDoorName;
            BoundingBox Bounds = FarmsteadLayout.YardGateBounds;
            Door.FitModel(DoorModel, Vector3.Zero, Bounds.Min, Bounds.Max, Angle, new Vector3(0.6f, 0.52f, 0.39f));
            Door.Position = new Vector3(X, Z, Elevation) * Meter;
            Door.Width = 1.49f * Meter;
            Door.Height = 2.56f * Meter;
            Furniture.Add(Door);
        }

        BuildingItem AddBuilding(string Model, BoundingBox Bounds, Vector3 Origin, float Angle, BuildingKind Kind)
        {
            BuildingItem Part = new BuildingItem();
            Part.Kind = Kind;
            if (Kind == BuildingKind.Roof)
            {
                Part.Floor = 1;
            }

            Part.FitModel(Model, Origin, Bounds.Min, Bounds.Max, Angle, new Vector3(0.6f, 0.52f, 0.39f));
            Buildings.Add(Part);
            return Part;
        }
    }
}
