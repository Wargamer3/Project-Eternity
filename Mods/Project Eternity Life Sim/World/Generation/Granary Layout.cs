using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class GranaryLayout
    {
        internal const string Name = "Granary";
        internal const float Front = -2.5f;
        internal static readonly Vector2 LotCenter;
        internal static readonly Vector2 LotHalf;

        const float Meter = PracticeMath.UnitsPerMeter;
        const float Rear = 2.5f;
        const float Eaves = 3f;
        const float HalfWidth = 2.5f;
        const float FloorTile = 2.5f;
        const float FloorTop = 0.018f;
        const string Abandoned = "Content/Life Sim/Assets/Models/Imported/Abandoned Village/Props/";
        const string Sack = Abandoned + "Sac.glb";
        const string Crate = Abandoned + "Crate 01.glb";
        const string Barrel = Abandoned + "Barrel 01.glb";
        const string Cart = Abandoned + "Cart 02.glb";
        const string Lantern = ChurchLayout.Models + "Church/Church Lantern.glb";

        static readonly BoundingBox SackBounds;
        static readonly BoundingBox CrateBounds;
        static readonly BoundingBox BarrelBounds;
        static readonly BoundingBox CartBounds;
        static readonly BoundingBox LanternBounds;

        internal readonly List<BuildingItem> ListBuildings;
        internal readonly List<FurnitureItem> ListFurniture;

        static GranaryLayout()
        {
            LotCenter = new Vector2(0f, -1.25f) * Meter;
            LotHalf = new Vector2(3.1f, 4.5f) * Meter;
            SackBounds = new BoundingBox(new Vector3(-0.26510f, 0.00378f, -0.36837f), new Vector3(0.21199f, 1.01169f, 0.35473f));
            CrateBounds = new BoundingBox(new Vector3(-0.50556f, 0f, -0.36778f), new Vector3(0.50556f, 0.74752f, 0.33979f));
            BarrelBounds = new BoundingBox(new Vector3(-0.42229f, -0.001f, -0.40165f), new Vector3(0.40165f, 1.08020f, 0.40165f));
            CartBounds = new BoundingBox(new Vector3(-0.71610f, -0.00320f, -1.68213f), new Vector3(0.71223f, 0.93456f, 0.68213f));
            LanternBounds = new BoundingBox(new Vector3(-0.08142f, 0f, -0.08142f), new Vector3(0.08142f, 0.24521f, 0.08142f));
        }

        internal GranaryLayout()
        {
            ListBuildings = new List<BuildingItem>();
            ListFurniture = new List<FurnitureItem>();
        }

        internal bool Build()
        {
            BuildBarn();
            Furnish();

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

        void BuildBarn()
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

            AddBuilding(FarmsteadLayout.ShutteredWall, FarmsteadLayout.ShutteredWallBounds, new Vector3(-HalfWidth, 0f, Front), 0f, BuildingKind.Wall);
            AddBuilding(FarmsteadLayout.ShortWall, FarmsteadLayout.ShortWallBounds, new Vector3(-HalfWidth, 0f, 0f), 0f, BuildingKind.Wall);
            AddBuilding(FarmsteadLayout.ShutteredWall, FarmsteadLayout.ShutteredWallBounds, new Vector3(HalfWidth, 0f, Rear), MathHelper.Pi, BuildingKind.Wall);
            AddBuilding(FarmsteadLayout.ShortWall, FarmsteadLayout.ShortWallBounds, new Vector3(HalfWidth, 0f, 0f), MathHelper.Pi, BuildingKind.Wall);

            AddBuilding(FarmsteadLayout.TimberGable, FarmsteadLayout.TimberGableBounds, new Vector3(0f, Eaves - 0.025f, Front), MathHelper.PiOver2, BuildingKind.Roof);
            AddBuilding(FarmsteadLayout.TimberGable, FarmsteadLayout.TimberGableBounds, new Vector3(0f, Eaves - 0.025f, Rear), -MathHelper.PiOver2, BuildingKind.Roof);
            BoundingBox RoofBounds = FarmsteadLayout.WoodRoofBounds;
            float RoofCenter = (RoofBounds.Min.X + RoofBounds.Max.X) * 0.5f;
            BuildingItem Roof = AddBuilding(FarmsteadLayout.WoodRoof, RoofBounds, new Vector3(0f, Eaves, -RoofCenter), MathHelper.PiOver2, BuildingKind.Roof);
            Roof.Width = 5.65f * Meter;
        }

        void Furnish()
        {
            // Keep the bay and the full depth of the middle aisle clear for loading.
            AddProp(Sack, SackBounds, -1.78f, -1.34f, 0f, -0.22f);
            AddProp(Sack, SackBounds, -1.84f, -0.56f, 0f, 0.51f);
            AddProp(Barrel, BarrelBounds, -1.83f, 0.43f, 0f, 0.1f);
            AddProp(Barrel, BarrelBounds, -1.78f, 1.47f, 0f, 0.25f);

            AddProp(Sack, SackBounds, 1.73f, -1.39f, 0f, -0.34f);
            AddProp(Barrel, BarrelBounds, 1.78f, -0.38f, 0f, 0f);
            AddProp(Crate, CrateBounds, 1.79f, 0.71f, 0f, 0.045f);
            FurnitureItem Light = AddProp(Lantern, LanternBounds, 1.87f, 0.74f, CrateBounds.Max.Y, 0f);
            Light.Interaction = "Tavern Lantern";
            AddProp(Crate, CrateBounds, 1.76f, 1.66f, 0f, -0.09f);
            AddProp(Sack, SackBounds, 1.92f, 1.67f, CrateBounds.Max.Y, MathHelper.PiOver2);

            AddProp(Cart, CartBounds, -1.99f, -4.24f, 0f, MathHelper.Pi);
            AddProp(Crate, CrateBounds, 2.02f, -3.51f, 0f, 0.12f);
        }

        BuildingItem AddBuilding(string Model, BoundingBox Bounds, Vector3 Origin, float Angle, BuildingKind Kind)
        {
            BuildingItem Building = new BuildingItem();
            Building.Kind = Kind;
            if (Kind == BuildingKind.Roof)
            {
                Building.Floor = 1;
            }

            Building.FitModel(Model, Origin, Bounds.Min, Bounds.Max, Angle, new Vector3(0.58f, 0.52f, 0.45f));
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

