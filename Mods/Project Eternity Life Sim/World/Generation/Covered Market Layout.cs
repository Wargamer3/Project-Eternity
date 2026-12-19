using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class CoveredMarketLayout
    {
        internal const string WorkName = "Covered Market";
        internal const float Front = -2.92f;
        internal static readonly Vector2 PadHalf;

        const float Meter = PracticeMath.UnitsPerMeter;
        const float GroundClearance = 0.02f;
        const float PostX = 2.39f;
        const float PostZ = 2.40f;
        const float CrateHeight = 0.74752f;
        const float CounterThickness = 0.11f;
        const float CounterTop = GroundClearance + CrateHeight + CounterThickness;
        const string Pack = "Content/Life Sim/Assets/Models/Imported/Abandoned Village/";
        const string Post = Pack + "Structure/Market Timber Post.glb";
        const string Brace = Pack + "Structure/Roof Frame 02.glb";
        const string Beam = Pack + "Structure/Wood 02.glb";
        const string Crate = Pack + "Props/Crate 01.glb";
        const string SmallCrate = Pack + "Props/Crate 02.glb";
        const string Sack = Pack + "Props/Sac.glb";
        const string Bucket = Pack + "Props/Bucket.glb";
        const string Bottle = Pack + "Props/Bottle 02.glb";
        const string Lantern = Pack + "Props/Lantern.glb";

        static readonly BoundingBox PostBounds;
        static readonly BoundingBox BraceBounds;
        static readonly BoundingBox BeamBounds;
        static readonly BoundingBox CrateBounds;
        static readonly BoundingBox SmallCrateBounds;
        static readonly BoundingBox SackBounds;
        static readonly BoundingBox BucketBounds;
        static readonly BoundingBox BottleBounds;
        static readonly BoundingBox LanternBounds;

        internal readonly List<BuildingItem> ListBuildings;
        internal readonly List<FurnitureItem> ListFurniture;

        static CoveredMarketLayout()
        {
            PadHalf = new Vector2(3.10f, 3.15f);
            PostBounds = new BoundingBox(new Vector3(-0.13305f, -2.26301f, -0.10416f), new Vector3(0.13305f, 2.24825f, 0.11496f));
            BraceBounds = new BoundingBox(new Vector3(-1.96899f, 0.26139f, -0.04992f), new Vector3(1.96900f, 2.33661f, 0.04993f));
            BeamBounds = new BoundingBox(new Vector3(-0.13305f, -0.10416f, -2.24825f), new Vector3(0.13305f, 0.11496f, 2.26301f));
            CrateBounds = new BoundingBox(new Vector3(-0.50556f, 0f, -0.36778f), new Vector3(0.50556f, CrateHeight, 0.33979f));
            SmallCrateBounds = new BoundingBox(new Vector3(-0.40213f, 0f, -0.26979f), new Vector3(0.40207f, 0.38451f, 0.26816f));
            SackBounds = new BoundingBox(new Vector3(-0.26510f, 0.00378f, -0.36837f), new Vector3(0.21199f, 1.01169f, 0.35473f));
            BucketBounds = new BoundingBox(new Vector3(-0.17488f, -0.01000f, -0.18760f), new Vector3(0.17488f, 0.35213f, 0.18760f));
            BottleBounds = new BoundingBox(new Vector3(-0.05795f, 0f, -0.04126f), new Vector3(0.05795f, 0.26728f, 0.04126f));
            LanternBounds = new BoundingBox(new Vector3(-0.08142f, 0f, -0.08142f), new Vector3(0.08142f, 0.24521f, 0.08142f));
        }

        internal CoveredMarketLayout()
        {
            ListBuildings = new List<BuildingItem>();
            ListFurniture = new List<FurnitureItem>();
        }

        internal static void RegisterSurfaces(Dictionary<string, SurfaceItem> DicFittedModels)
        {
            DicFittedModels.Add(Post, new SurfaceItem { ModelSize = PostBounds.Max - PostBounds.Min });
            DicFittedModels.Add(Brace, new SurfaceItem { ModelSize = BraceBounds.Max - BraceBounds.Min });
            DicFittedModels.Add(Beam, new SurfaceItem { ModelSize = BeamBounds.Max - BeamBounds.Min });
        }

        internal bool Build()
        {
            BuildShelter();
            const float StallX = 1.82f;
            const float StallZ = 1.41f;
            AddStall(-StallX, -StallZ);
            AddStall(StallX, -StallZ);
            AddStall(-StallX, StallZ);
            AddStall(StallX, StallZ);

            AddGoods(Sack, SackBounds, -StallX, -StallZ - 0.29f, 0.52f, -0.1f);
            AddGoods(Sack, SackBounds, -StallX + 0.17f, -StallZ + 0.18f, 0.45f, 0.45f);
            AddGoods(Lantern, LanternBounds, -StallX - 0.18f, -StallZ + 0.39f, 1f, 0.1f);

            AddGoods(SmallCrate, SmallCrateBounds, StallX, -StallZ - 0.30f, 0.79f, MathHelper.PiOver2);
            for (int B = -1; B <= 1; B++)
            {
                AddGoods(Bottle, BottleBounds, StallX + 0.12f + B * 0.13f, -StallZ + 0.30f, 1f, B * 0.38f);
            }

            AddGoods(Bucket, BucketBounds, -StallX - 0.13f, StallZ - 0.30f, 1f, 0f);
            AddGoods(Bucket, BucketBounds, -StallX + 0.16f, StallZ + 0.23f, 0.82f, 0.9f);

            AddGoods(SmallCrate, SmallCrateBounds, StallX, StallZ - 0.25f, 0.83f, MathHelper.PiOver2);
            AddGoods(Sack, SackBounds, StallX + 0.12f, StallZ + 0.37f, 0.47f, -0.1f);
            AddGoods(Lantern, LanternBounds, StallX - 0.28f, StallZ + 0.22f, 1f, 0f);

            string Root = AppDomain.CurrentDomain.BaseDirectory;
            foreach (BuildingItem Building in ListBuildings)
            {
                if (!File.Exists(Path.Combine(Root, Building.Model)))
                {
                    return false;
                }
            }
            foreach (FurnitureItem Fixture in ListFurniture)
            {
                if (!File.Exists(Path.Combine(Root, Fixture.Model)))
                {
                    return false;
                }
            }
            return true;
        }

        void BuildShelter()
        {
            BuildingItem Roof = AddBuilding(FarmsteadLayout.WoodRoof, FarmsteadLayout.WoodRoofBounds, 0f, 0f, 2.76f, MathHelper.PiOver2, BuildingKind.Roof);
            Roof.Width = -2f * Front * Meter;
            for (int X = -1; X <= 1; X += 2)
            {
                BuildingItem Eave = AddBuilding(Beam, BeamBounds, X * PostX, 0f, 2.64f, 0f, BuildingKind.Beam);
                Eave.Length = 5.16f * Meter;
                for (int Z = -1; Z <= 1; Z += 2)
                {
                    BuildingItem Column = AddBuilding(Post, PostBounds, X * PostX, Z * PostZ, GroundClearance, 0f, BuildingKind.Beam);
                    Column.Height = 2.70f * Meter;
                }
            }
            for (int Z = -1; Z <= 1; Z++)
            {
                BuildingItem Truss = AddBuilding(Brace, BraceBounds, 0f, Z * PostZ, 2.70f, 0f, BuildingKind.Roof);
                Truss.Width = 4.90f * Meter;
                Truss.Height = 1.68f * Meter;
            }
        }

        BuildingItem AddBuilding(string Model, BoundingBox Bounds, float X, float Z, float Bottom, float Angle, BuildingKind Kind)
        {
            BuildingItem Building = new BuildingItem();
            Building.Kind = Kind;
            if (Kind == BuildingKind.Roof)
            {
                Building.Floor = 1;
            }
            Building.FitModel(Model, Vector3.Zero, Bounds.Min, Bounds.Max, Angle, new Vector3(0.59f, 0.49f, 0.37f));
            Building.Position = new Vector3(X, Z, Bottom) * Meter;
            ListBuildings.Add(Building);
            return Building;
        }

        void AddStall(float X, float Z)
        {
            AddFurniture(Crate, CrateBounds, X, Z, GroundClearance, MathHelper.PiOver2, BoxKind.SmallCube);
            FurnitureItem Tabletop = AddFurniture(Beam, BeamBounds, X, Z, GroundClearance + CrateHeight, 0f, BoxKind.SmallCube);
            Tabletop.Width = 1.04f * Meter;
            Tabletop.Length = 1.49f * Meter;
            Tabletop.Height = CounterThickness * Meter;
        }

        void AddGoods(string Model, BoundingBox Bounds, float X, float Z, float Scale, float Angle)
        {
            FurnitureItem Goods = AddFurniture(Model, Bounds, X, Z, CounterTop, Angle, BoxKind.Passable);
            Goods.Width *= Scale;
            Goods.Length *= Scale;
            Goods.Height *= Scale;
        }

        FurnitureItem AddFurniture(string Model, BoundingBox Bounds, float X, float Z, float Bottom, float Angle, BoxKind Kind)
        {
            FurnitureItem Fixture = new FurnitureItem();
            Fixture.Kind = Kind;
            Fixture.FitModel(Model, Vector3.Zero, Bounds.Min, Bounds.Max, Angle, new Vector3(0.61f, 0.52f, 0.41f));
            Fixture.Position = new Vector3(X, Z, Bottom) * Meter;
            ListFurniture.Add(Fixture);
            return Fixture;
        }
    }
}
