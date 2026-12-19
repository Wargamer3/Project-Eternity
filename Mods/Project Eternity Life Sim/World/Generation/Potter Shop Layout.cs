using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class PotterShopLayout
    {
        internal const string WorkName = "Potter's Shop";
        internal const float Front = -2.5f;
        internal static readonly Vector2 PadHalf;

        const float FloorTop = 0.03f;
        const string Props = "Content/Life Sim/Assets/Models/Imported/Demonic Village/Props/";

        static readonly BoundingBox TableBounds;
        static readonly BoundingBox ShelfBounds;
        static readonly BoundingBox BenchBounds;
        static readonly BoundingBox JarBounds;
        static readonly BoundingBox UrnBounds;
        static readonly BoundingBox PitcherBounds;
        static readonly BoundingBox CrockBounds;
        static readonly BoundingBox BowlBounds;

        internal readonly List<BuildingItem> Buildings;
        internal readonly List<FurnitureItem> Furniture;

        static PotterShopLayout()
        {
            PadHalf = new Vector2(3f, 3.25f);
            TableBounds = new BoundingBox(new Vector3(-1.40782f, -0.00155f, -0.43489f), new Vector3(1.37446f, 0.88115f, 0.42829f));
            ShelfBounds = new BoundingBox(new Vector3(-0.18886f, -0.10915f, -0.67672f), new Vector3(0.19034f, 0.10957f, 0.67687f));
            BenchBounds = new BoundingBox(new Vector3(-0.37357f, -0.00764f, -0.65103f), new Vector3(0.37357f, 0.52391f, 0.64935f));
            JarBounds = new BoundingBox(new Vector3(-0.27919f, -0.00097f, -0.32781f), new Vector3(0.27917f, 0.63504f, 0.23055f));
            UrnBounds = new BoundingBox(new Vector3(-0.22491f, -0.00125f, -0.22465f), new Vector3(0.22465f, 0.56402f, 0.22491f));
            PitcherBounds = new BoundingBox(new Vector3(-0.23770f, -0.00057f, -0.27195f), new Vector3(0.23770f, 0.53454f, 0.20344f));
            CrockBounds = new BoundingBox(new Vector3(-0.19838f, -0.00005f, -0.21105f), new Vector3(0.19780f, 0.32604f, 0.18570f));
            BowlBounds = new BoundingBox(new Vector3(-0.21060f, -0.00037f, -0.21060f), new Vector3(0.21060f, 0.10193f, 0.21060f));
        }

        internal PotterShopLayout()
        {
            Buildings = new List<BuildingItem>();
            Furniture = new List<FurnitureItem>();
        }

        internal bool Build()
        {
            DemonicWorkshop.Build(Buildings, true);
            Furnish();

            string Root = AppDomain.CurrentDomain.BaseDirectory;
            foreach (BuildingItem Building in Buildings)
            {
                if (!File.Exists(Path.Combine(Root, Building.Model)))
                {
                    return false;
                }
            }

            foreach (FurnitureItem Fixture in Furniture)
            {
                if (!File.Exists(Path.Combine(Root, Fixture.Model)))
                {
                    return false;
                }
            }

            return true;
        }

        void Furnish()
        {
            Add("Pot 01.glb", JarBounds, -1.63f, -2.91f, 0f, -0.35f);
            Add("Pot 04.glb", CrockBounds, -2.15f, -2.87f, 0f, 0.58f);
            BoundingBox BasketBounds = new BoundingBox(new Vector3(-0.30031f, 0f, -0.30010f), new Vector3(0.30024f, 0.57634f, 0.29865f));
            Add("Basket 01.glb", BasketBounds, 1.74f, -2.9f, 0f, 0.12f);

            float TableTop = FloorTop + TableBounds.Max.Y - TableBounds.Min.Y;
            Add("Table.glb", TableBounds, -1.79f, -0.54f, FloorTop, MathHelper.PiOver2);
            Add("Pot 01.glb", JarBounds, -1.75f, -1.57f, TableTop, MathHelper.PiOver2);
            Add("Pot 02.glb", UrnBounds, -1.80f, -0.95f, TableTop, 0.11f);
            Add("Pot 03.glb", PitcherBounds, -1.75f, -0.36f, TableTop, -0.34f);
            Add("Pot 04.glb", CrockBounds, -1.82f, 0.21f, TableTop, 0.31f);
            Add("Pot 05.glb", BowlBounds, -1.76f, 0.63f, TableTop, 0f);

            const float ShelfBase = 0.98f;
            float ShelfTop = ShelfBase + ShelfBounds.Max.Y - ShelfBounds.Min.Y;
            Add("Shelf 01.glb", ShelfBounds, 2.26f, -0.58f, ShelfBase, MathHelper.Pi);
            Add("Pot 04.glb", CrockBounds, 2.22f, -0.96f, ShelfTop, 0.18f);
            Add("Pot 05.glb", BowlBounds, 2.23f, -0.45f, ShelfTop, 0f);

            float BenchTop = FloorTop + BenchBounds.Max.Y - BenchBounds.Min.Y;
            Add("Workbench.glb", BenchBounds, 0.27f, 1.88f, FloorTop, MathHelper.PiOver2);
            Add("Pot 03.glb", PitcherBounds, 0.56f, 1.87f, BenchTop, MathHelper.PiOver2);
            Add("Pot 05.glb", BowlBounds, 0.03f, 1.82f, BenchTop, 0f);
            BoundingBox BucketBounds = new BoundingBox(new Vector3(-0.16373f, -0.00743f, -0.16437f), new Vector3(0.20950f, 0.35997f, 0.16373f));
            Add("Bucket.glb", BucketBounds, 1.44f, 2.04f, FloorTop, -0.16f);
            BoundingBox LanternBounds = new BoundingBox(new Vector3(-0.10239f, -0.01065f, -0.10927f), new Vector3(0.10208f, 0.49396f, 0.10882f));
            FurnitureItem Lamp = Add("Lantern.glb", LanternBounds, 2.24f, -0.06f, ShelfTop, 0f);
            Lamp.Kind = BoxKind.Passable;
            Lamp.Interaction = "Lamp";
        }

        FurnitureItem Add(string Model, BoundingBox Bounds, float X, float Z, float Level, float Angle)
        {
            FurnitureItem Fixture = new FurnitureItem();
            Fixture.Kind = BoxKind.SmallCube;
            Vector3 Origin = new Vector3(X, Level - Bounds.Min.Y, Z);
            Fixture.FitModel(Props + Model, Origin, Bounds.Min, Bounds.Max, Angle, new Vector3(0.50f, 0.44f, 0.37f));
            Furniture.Add(Fixture);
            return Fixture;
        }
    }
}
