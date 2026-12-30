using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class DocksideWarehouseLayout
    {
        internal const string Name = "Dockside Warehouse";
        internal const float Front = -3.75f;
        internal const float LaneHalfWidth = 1.45f;
        internal static readonly Vector2 LotHalf;
        internal static readonly Vector2 LotCenter;

        const float Meter = PracticeMath.UnitsPerMeter;
        const float Rear = 3.75f;
        const float Eaves = 3f;
        const float HalfWidth = 2.5f;
        const float FloorTile = 2.5f;
        const float FloorTop = 0.018f;
        const string Pack = "Content/Life Sim/Assets/Models/Imported/Abandoned Village/Props/";
        const string Crate = Pack + "Crate 01.glb";
        const string SmallCrate = Pack + "Crate 02.glb";
        const string Barrel = Pack + "Barrel 01.glb";
        const string Cart = Pack + "Cart 02.glb";
        const string Lantern = ChurchLayout.Models + "Church/Church Lantern.glb";

        static readonly BoundingBox CrateBounds;
        static readonly BoundingBox SmallCrateBounds;
        static readonly BoundingBox BarrelBounds;
        static readonly BoundingBox CartBounds;
        static readonly BoundingBox LanternBounds;

        internal readonly List<BuildingItem> ListBuildings;
        internal readonly List<FurnitureItem> ListFurniture;

        static DocksideWarehouseLayout()
        {
            LotHalf = new Vector2(3.62f, 5.46f) * Meter;
            LotCenter = new Vector2(0f, -1.44f) * Meter;
            CrateBounds = new BoundingBox(new Vector3(-0.50556f, 0f, -0.36778f), new Vector3(0.50556f, 0.74752f, 0.33979f));
            SmallCrateBounds = new BoundingBox(new Vector3(-0.40213f, 0f, -0.26979f), new Vector3(0.40207f, 0.38451f, 0.26816f));
            BarrelBounds = new BoundingBox(new Vector3(-0.42229f, -0.001f, -0.40165f), new Vector3(0.40165f, 1.08020f, 0.40165f));
            CartBounds = new BoundingBox(new Vector3(-0.71610f, -0.00320f, -1.68213f), new Vector3(0.71223f, 0.93456f, 0.68213f));
            LanternBounds = new BoundingBox(new Vector3(-0.08142f, 0f, -0.08142f), new Vector3(0.08142f, 0.24521f, 0.08142f));
        }

        internal DocksideWarehouseLayout()
        {
            ListBuildings = new List<BuildingItem>();
            ListFurniture = new List<FurnitureItem>();
        }

        internal bool Build()
        {
            BuildShell();
            PlaceCargo();

            string Root = AppDomain.CurrentDomain.BaseDirectory;
            foreach (BuildingItem Building in ListBuildings)
            {
                if (!File.Exists(Path.Combine(Root, Building.Model)))
                {
                    return false;
                }
            }

            foreach (FurnitureItem Prop in ListFurniture)
            {
                if (!File.Exists(Path.Combine(Root, Prop.Model)))
                {
                    return false;
                }
            }

            return true;
        }

        void BuildShell()
        {
            for (float X = -FloorTile * 0.5f; X < HalfWidth; X += FloorTile)
            {
                for (float Z = Front + FloorTile * 0.5f; Z < Rear; Z += FloorTile)
                {
                    ListBuildings.Add(FarmsteadLayout.FloorAt(X, Z, FloorTile, FloorTile, FloorTop));
                }
            }

            AddBuilding(FarmsteadLayout.Doorway, FarmsteadLayout.DoorwayBounds, new Vector3(0f, 0f, Front), MathHelper.PiOver2, BuildingKind.Door);
            AddBuilding(FarmsteadLayout.TimberWall, FarmsteadLayout.TimberWallBounds, new Vector3(HalfWidth, 0f, Rear), MathHelper.PiOver2, BuildingKind.Wall);
            for (int Z = 0; Z < 3; Z++)
            {
                string Wall = FarmsteadLayout.ShortWall;
                BoundingBox Bounds = FarmsteadLayout.ShortWallBounds;
                if (Z == 1)
                {
                    Wall = FarmsteadLayout.ShutteredWall;
                    Bounds = FarmsteadLayout.ShutteredWallBounds;
                }
                AddBuilding(Wall, Bounds, new Vector3(-HalfWidth, 0f, Front + Z * 2.5f), 0f, BuildingKind.Wall);
                AddBuilding(Wall, Bounds, new Vector3(HalfWidth, 0f, Rear - Z * 2.5f), MathHelper.Pi, BuildingKind.Wall);
            }

            AddBuilding(FarmsteadLayout.TimberGable, FarmsteadLayout.TimberGableBounds, new Vector3(0f, Eaves - 0.025f, Front), MathHelper.PiOver2, BuildingKind.Roof);
            AddBuilding(FarmsteadLayout.TimberGable, FarmsteadLayout.TimberGableBounds, new Vector3(0f, Eaves - 0.025f, Rear), -MathHelper.PiOver2, BuildingKind.Roof);
            BoundingBox RoofBounds = FarmsteadLayout.WoodRoofBounds;
            float RoofCenter = (RoofBounds.Min.X + RoofBounds.Max.X) * 0.5f;
            BuildingItem Roof = AddBuilding(FarmsteadLayout.WoodRoof, RoofBounds, new Vector3(0f, Eaves, -RoofCenter), MathHelper.PiOver2, BuildingKind.Roof);
            Roof.Width = 8.06f * Meter;
        }

        void PlaceCargo()
        {
            // Keep the central loading aisle aligned with the gangway all the way to the rear.
            AddProp(Cart, CartBounds, -2.66f, -5.41f, 0f, MathHelper.Pi);
            AddProp(Cart, CartBounds, 2.66f, -5.41f, 0f, 0f);
            for (int X = -1; X <= 1; X += 2)
            {
                float Side = X * 1.91f;
                AddProp(Crate, CrateBounds, Side, -2.53f, 0f, MathHelper.PiOver2);
                AddProp(Crate, CrateBounds, Side, -1.43f, 0f, MathHelper.PiOver2);
                AddProp(SmallCrate, SmallCrateBounds, Side, -1.43f, CrateBounds.Max.Y, MathHelper.PiOver2 + 0.05f);
                AddProp(Barrel, BarrelBounds, Side, -0.46f, 0f, 0f);
                AddProp(Barrel, BarrelBounds, Side, 0.53f, 0f, 0f);
                AddProp(Crate, CrateBounds, Side, 1.60f, 0f, MathHelper.PiOver2);
                AddProp(Crate, CrateBounds, Side, 2.69f, 0f, MathHelper.PiOver2);
                AddProp(SmallCrate, SmallCrateBounds, Side, 2.69f, CrateBounds.Max.Y, MathHelper.PiOver2 - 0.06f);
                FurnitureItem Light = AddProp(Lantern, LanternBounds, Side, 1.60f, CrateBounds.Max.Y, 0f);
                Light.Interaction = "Tavern Lantern";
                Light.Kind = BoxKind.Passable;
            }
        }

        BuildingItem AddBuilding(string Model, BoundingBox Bounds, Vector3 Origin, float Angle, BuildingKind Kind)
        {
            BuildingItem Building = new BuildingItem();
            Building.Kind = Kind;
            if (Kind == BuildingKind.Roof)
            {
                Building.Floor = 1;
            }

            Building.FitModel(Model, Origin, Bounds.Min, Bounds.Max, Angle, new Vector3(0.57f, 0.49f, 0.40f));
            ListBuildings.Add(Building);
            return Building;
        }

        FurnitureItem AddProp(string Model, BoundingBox Bounds, float X, float Z, float Level, float Angle)
        {
            FurnitureItem Prop = new FurnitureItem();
            Prop.Kind = BoxKind.SmallCube;
            Prop.FitModel(Model, Vector3.Zero, Bounds.Min, Bounds.Max, Angle, new Vector3(0.58f, 0.51f, 0.43f));
            Prop.Position = new Vector3(X, Z, Level) * Meter;
            ListFurniture.Add(Prop);
            return Prop;
        }
    }
}
