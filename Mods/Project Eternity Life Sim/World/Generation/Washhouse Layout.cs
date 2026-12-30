using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class WashhouseLayout
    {
        internal const string Name = "Washhouse";
        internal const float AisleX = -0.58f;
        internal const float Front = -2.63f;
        internal static readonly Vector2 LotHalf;

        const float Meter = PracticeMath.UnitsPerMeter;
        const float PostX = 1.73f;
        const float PostZ = 2.43f;
        const float Eaves = 2.63f;
        const float TubX = 0.95f;
        const string Pack = "Content/Life Sim/Assets/Models/Imported/Abandoned Village/";
        const string Post = Pack + "Structure/Market Timber Post.glb";
        const string Beam = Pack + "Structure/Wood 02.glb";
        const string Brace = Pack + "Structure/Roof Frame 02.glb";
        const string SplashWall = Pack + "Props/Stone Wall 01.glb";
        const string Tub = Pack + "Props/Tub.glb";
        const string Bucket = Pack + "Props/Bucket.glb";
        const string Stool = Pack + "Residential/Stool.glb";
        const string Lantern = Pack + "Props/Lantern.glb";

        static readonly BoundingBox PostBounds;
        static readonly BoundingBox BraceBounds;
        static readonly BoundingBox BeamBounds;
        static readonly BoundingBox WallBounds;
        static readonly BoundingBox TubBounds;
        static readonly BoundingBox BucketBounds;
        static readonly BoundingBox StoolBounds;
        static readonly BoundingBox LanternBounds;

        internal readonly List<BuildingItem> Buildings;
        internal readonly List<FurnitureItem> Furniture;

        static WashhouseLayout()
        {
            LotHalf = new Vector2(2.36f, 2.98f) * Meter;
            PostBounds = new BoundingBox(new Vector3(-0.13305f, -2.26301f, -0.10416f), new Vector3(0.13305f, 2.24825f, 0.11496f));
            BraceBounds = new BoundingBox(new Vector3(-1.96899f, 0.26139f, -0.04992f), new Vector3(1.96900f, 2.33661f, 0.04993f));
            BeamBounds = new BoundingBox(new Vector3(-0.13305f, -0.10416f, -2.24825f), new Vector3(0.13305f, 0.11496f, 2.26301f));
            WallBounds = new BoundingBox(new Vector3(-0.27204f, -0.05685f, -0.02511f), new Vector3(0.26890f, 0.98374f, 4.08773f));
            TubBounds = new BoundingBox(new Vector3(-0.03285f, -0.00512f, -0.69298f), new Vector3(0.48553f, 0.57622f, 0.69175f));
            BucketBounds = new BoundingBox(new Vector3(-0.17488f, -0.01000f, -0.18760f), new Vector3(0.17488f, 0.35213f, 0.18760f));
            StoolBounds = new BoundingBox(new Vector3(-0.33763f, -0.00888f, -0.35505f), new Vector3(0.33771f, 1.36342f, 0.35505f));
            LanternBounds = new BoundingBox(new Vector3(-0.08142f, 0f, -0.08142f), new Vector3(0.08142f, 0.24521f, 0.08142f));
        }

        internal WashhouseLayout()
        {
            Buildings = new List<BuildingItem>();
            Furniture = new List<FurnitureItem>();
        }

        internal bool Build()
        {
            BuildShelter();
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

        void BuildShelter()
        {
            BuildingItem Roof = AddBuilding(FarmsteadLayout.WoodRoof, FarmsteadLayout.WoodRoofBounds, 0f, 0f, Eaves + 0.10f, MathHelper.PiOver2, BuildingKind.Roof);
            Roof.Width = 5.79f * Meter;
            Roof.Length = 4.16f * Meter;

            for (int X = -1; X <= 1; X += 2)
            {
                BuildingItem Eave = AddBuilding(Beam, BeamBounds, X * PostX, 0f, Eaves - 0.14f, 0f, BuildingKind.Beam);
                Eave.Length = 5.15f * Meter;
                for (int Z = -1; Z <= 1; Z += 2)
                {
                    BuildingItem Column = AddBuilding(Post, PostBounds, X * PostX, Z * PostZ, 0f, 0f, BuildingKind.Beam);
                    Column.Height = Eaves * Meter;
                }
            }

            for (int Z = -1; Z <= 1; Z += 2)
            {
                BuildingItem Truss = AddBuilding(Brace, BraceBounds, 0f, Z * PostZ, Eaves, 0f, BuildingKind.Roof);
                Truss.Width = 3.64f * Meter;
                Truss.Height = 1.69f * Meter;
            }
            AddBuilding(SplashWall, WallBounds, 1.65f, 0f, 0f, 0f, BuildingKind.Wall);
        }

        void Furnish()
        {
            for (int Z = -1; Z <= 1; Z++)
            {
                AddFixture(Tub, TubBounds, TubX, Z * 1.68f, 0f, 0f, 1f, BoxKind.SmallCube);
            }
            AddFixture(Bucket, BucketBounds, 1.05f, -0.84f, 0f, 0.28f, 0.72f, BoxKind.SmallCube);
            AddFixture(Bucket, BucketBounds, 1.04f, 0.84f, 0f, -0.19f, 0.72f, BoxKind.SmallCube);
            AddFixture(Stool, StoolBounds, -1.43f, -0.81f, 0f, MathHelper.PiOver2, 0.62f, BoxKind.SmallCube);
            AddFixture(Stool, StoolBounds, -1.42f, 1.41f, 0f, -MathHelper.PiOver2, 0.62f, BoxKind.SmallCube);
            FurnitureItem Lamp = AddFixture(Lantern, LanternBounds, 1.15f, 2.49f, 0f, 0f, 1f, BoxKind.Passable);
            Lamp.Interaction = FurnitureItem.LampName;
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
            Buildings.Add(Building);
            return Building;
        }

        FurnitureItem AddFixture(string Model, BoundingBox Bounds, float X, float Z, float Bottom, float Angle, float Scale, BoxKind Kind)
        {
            FurnitureItem Fixture = new FurnitureItem();
            Fixture.Kind = Kind;
            Fixture.FitModel(Model, Vector3.Zero, Bounds.Min, Bounds.Max, Angle, new Vector3(0.61f, 0.52f, 0.41f));
            Fixture.Position = new Vector3(X, Z, Bottom) * Meter;
            Fixture.Width *= Scale;
            Fixture.Length *= Scale;
            Fixture.Height *= Scale;
            Furniture.Add(Fixture);
            return Fixture;
        }
    }
}
