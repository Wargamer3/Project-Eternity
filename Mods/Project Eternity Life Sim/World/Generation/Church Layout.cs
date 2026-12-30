using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class ChurchLayout
    {
        internal const string LotName = "Wayside Church and Cemetery";
        internal const string Models = "Content/Life Sim/Assets/Models/Village Landmarks/";
        internal const string Doorway = Models + "Church/Church Doorway.glb";
        internal const string LargeWindow = Models + "Church/Church Large Window.glb";
        internal const string GableWindow = Models + "Church/Church Curved Window Wall.glb";
        internal const float HalfDepth = 9f;
        internal const float RoadSetback = 14f;
        internal const float Meter = PracticeMath.UnitsPerMeter;

        const float HalfWidth = 6f;
        const float Eaves = 9f;
        const string Abandoned = "Content/Life Sim/Assets/Models/Imported/Abandoned Village/";
        const string Altar = Abandoned + "Props/Stone Wall 01.glb";
        const string Stool = Abandoned + "Residential/Stool.glb";
        const string Lantern = Models + "Church/Church Lantern.glb";
        const string StoneFloor = "Content/Life Sim/Assets/Models/Building Mode/Hearthvale/Stone Tile Floor.glb";

        internal readonly List<BuildingItem> Buildings;
        internal readonly List<FurnitureItem> Furniture;

        internal ChurchLayout()
        {
            Buildings = new List<BuildingItem>();
            Furniture = new List<FurnitureItem>();
        }

        internal bool Build()
        {
            BuildChurch();
            BuildCemetery();

            AddFixture(Altar, null, new Vector3(0f, 0f, 7.1f), new Vector3(-0.27204f, -0.05685f, -0.02511f),
                new Vector3(0.26890f, 0.98374f, 4.08773f), MathHelper.PiOver2, 0.84f);
            BoundingBox LanternBounds = new BoundingBox(new Vector3(-0.08142f, 0f, -0.08142f), new Vector3(0.08142f, 0.24521f, 0.08142f));
            AddFixture(Lantern, "Tavern Lantern", new Vector3(-0.92f, 0.86f, 7.1f), LanternBounds.Min, LanternBounds.Max, 0f, 1f);
            AddFixture(Lantern, "Tavern Lantern", new Vector3(0.92f, 0.86f, 7.1f), LanternBounds.Min, LanternBounds.Max, 0f, 1f);
            BoundingBox StoolBounds = new BoundingBox(new Vector3(-0.3376291f, -0.0088785f, -0.3550495f), new Vector3(0.3377148f, 1.3634238f, 0.3550491f));
            for (float Z = -3.5f; Z <= 4f; Z += 2.5f)
            {
                for (float X = 2.8f; X <= 3.8f; X += 1f)
                {
                    AddFixture(Stool, "Stool", new Vector3(-X, 0.02f, Z), StoolBounds.Min, StoolBounds.Max, MathHelper.Pi, 0.58f);
                    AddFixture(Stool, "Stool", new Vector3(X, 0.02f, Z), StoolBounds.Min, StoolBounds.Max, MathHelper.Pi, 0.58f);
                }
            }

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

        void BuildChurch()
        {
            AddBuilding(Doorway, new Vector3(0f, 0f, -HalfDepth), new Vector3(0f, 0f, -6f),
                new Vector3(0.5f, Eaves, 6f), MathHelper.PiOver2, BuildingKind.Door);
            AddBuilding(Models + "Church/Church Full Wall.glb", new Vector3(0f, 0f, HalfDepth), new Vector3(0f, 0f, -6f),
                new Vector3(0.5f, Eaves, 6f), -MathHelper.PiOver2, BuildingKind.Wall);

            for (float Z = -HalfDepth; Z < HalfDepth; Z += 9f)
            {
                AddWindowBay(-HalfWidth, Z, 0f);
                AddWindowBay(HalfWidth, Z + 9f, MathHelper.Pi);
            }

            AddBuilding(GableWindow, new Vector3(0f, Eaves - 0.03f, -HalfDepth), new Vector3(-0.0654f, 0f, -7f),
                new Vector3(0.5f, 8.7797f, 7f), MathHelper.PiOver2, BuildingKind.Roof);
            AddBuilding(Models + "Church/Church Curved Wall.glb", new Vector3(0f, Eaves - 0.03f, HalfDepth), new Vector3(0f, 0f, -7f),
                new Vector3(0.5f, 8.7797f, 7f), -MathHelper.PiOver2, BuildingKind.Roof);

            // The roof kit runs along its X axis, with the ridge one meter off its pivot.
            AddRoof("Church Roof 1A", -1f, -10f, MathHelper.PiOver2, new Vector3(-1.1473f, -0.3835f, -8.3933f), new Vector3(0f, 9.201f, 6.3933f));
            for (int R = 0; R < 5; R++)
            {
                float Z = -10f + R * 4f;
                if (R % 2 == 0)
                {
                    AddRoof("Church Roof 1B", -1f, Z, MathHelper.PiOver2, new Vector3(0f, -0.3835f, -8.3933f), new Vector3(4f, 9.3251f, 6.3933f));
                }
                else
                {
                    AddRoof("Church Roof 1C", -1f, Z, MathHelper.PiOver2, new Vector3(0f, -0.393f, -8.4052f), new Vector3(4.0195f, 9.2968f, 6.4052f));
                }
            }

            AddRoof("Church Roof 1A", 1f, 10f, -MathHelper.PiOver2, new Vector3(-1.1473f, -0.3835f, -8.3933f), new Vector3(0f, 9.201f, 6.3933f));
            AddBuilding(Models + "Church/Church Roof Cross.glb", new Vector3(0f, Eaves + 8.95f, -10.1f), new Vector3(-0.1133f, 0f, -1.2588f),
                new Vector3(0.1133f, 3.4002f, 1.2588f), MathHelper.PiOver2, BuildingKind.Roof);

            for (float X = -4.5f; X < HalfWidth; X += 3f)
            {
                for (float Z = -7.5f; Z < HalfDepth; Z += 3f)
                {
                    AddBuilding(StoneFloor, new Vector3(X, 0.018f, Z), new Vector3(-1.5f, 0f, -1.5f), new Vector3(1.5f, 0.001f, 1.5f), 0f, BuildingKind.Floor);
                }
            }

            AddPath(0f, -10.5f, 0f);
            AddPath(0f, -13.5f, 0f);
            for (float X = 3f; X <= 12f; X += 3f)
            {
                AddPath(X, -11.5f, MathHelper.PiOver2);
            }
        }

        void AddWindowBay(float X, float Z, float Angle)
        {
            float Side = MathF.Cos(Angle);
            AddBuilding(Models + "Church/Church Large Window Wall.glb", new Vector3(X, 0f, Z), Vector3.Zero,
                new Vector3(0.3251f, Eaves, 9f), Angle, BuildingKind.Wall);
            AddBuilding(LargeWindow, new Vector3(X + Side * 0.045f, 2.54f, Z + Side * 4.5f), new Vector3(-0.0025f, 0.1195f, -0.979f),
                new Vector3(0.2327f, 4.9934f, 1.0002f), Angle, BuildingKind.Window);
        }

        void AddRoof(string Name, float X, float Z, float Angle, Vector3 Min, Vector3 Max)
        {
            AddBuilding(Models + "Church/" + Name + ".glb", new Vector3(X, Eaves, Z), Min, Max, Angle, BuildingKind.Roof);
        }

        void BuildCemetery()
        {
            // The paths meet at the end of the front walk. Graves face the path on either side.
            for (float Z = -8.8f; Z < 9f; Z += 3f)
            {
                AddPath(12f, Z, 0f);
            }

            AddGrave("Church/Grave Cross 01", 8.8f, -5.5f, MathHelper.PiOver2, new Vector3(-0.5185f, 0.0137f, -0.0676f), new Vector3(0.5177f, 1.2916f, 0.0568f));
            AddGrave("Church/Grave Cross 02", 8.8f, -1.5f, MathHelper.PiOver2, new Vector3(-0.4509f, 0.0082f, -0.0738f), new Vector3(0.4509f, 1.2856f, 0.0979f));
            AddGrave("Church/Grave Cross 03", 8.8f, 2.5f, MathHelper.PiOver2, new Vector3(-0.4088f, 0.0005f, -0.0297f), new Vector3(0.3662f, 1.3377f, 0.0549f));
            AddGrave("Church/Grave Cross 01", 8.8f, 6.5f, MathHelper.PiOver2, new Vector3(-0.5185f, 0.0137f, -0.0676f), new Vector3(0.5177f, 1.2916f, 0.0568f));
            AddGrave("Church/Grave Cross 03", 15.4f, -5.2f, -MathHelper.PiOver2, new Vector3(-0.4088f, 0.0005f, -0.0297f), new Vector3(0.3662f, 1.3377f, 0.0549f));
            AddGrave("Church/Grave Cross 01", 15.4f, -1.6f, -MathHelper.PiOver2, new Vector3(-0.5185f, 0.0137f, -0.0676f), new Vector3(0.5177f, 1.2916f, 0.0568f));
            AddGrave("Church/Grave Cross 02", 15.4f, 3.1f, -MathHelper.PiOver2, new Vector3(-0.4509f, 0.0082f, -0.0738f), new Vector3(0.4509f, 1.2856f, 0.0979f));
            AddGrave("Church/Grave Cross 03", 15.4f, 7.1f, -MathHelper.PiOver2, new Vector3(-0.4088f, 0.0005f, -0.0297f), new Vector3(0.3662f, 1.3377f, 0.0549f));
            AddFixture(Abandoned + "Props/Cart 02.glb", null, new Vector3(-7.9f, 0.02f, -10.5f), new Vector3(-0.71610f, -0.00320f, -1.68213f),
                new Vector3(0.71223f, 0.93456f, 0.68213f), 0.4f, 1f);
        }

        void AddPath(float X, float Z, float Angle)
        {
            AddBuilding(RoadTile.DirtModel, new Vector3(X, 0.01f, Z), new Vector3(-1.5f, -0.04912f, -1.5f), new Vector3(1.5f, 0.07837f, 1.50821f), Angle, BuildingKind.Floor);
        }

        void AddGrave(string Name, float X, float Z, float Angle, Vector3 Min, Vector3 Max)
        {
            FurnitureItem Prop = new FurnitureItem();
            Prop.Kind = BoxKind.SmallCube;
            Prop.FitModel(Models + Name + ".glb", new Vector3(X, 0f, Z), Min, Max, Angle, new Vector3(0.6f, 0.56f, 0.5f));
            Furniture.Add(Prop);
        }

        void AddBuilding(string Model, Vector3 Origin, Vector3 Min, Vector3 Max, float Angle, BuildingKind Kind)
        {
            BuildingItem Building = new BuildingItem();
            Building.Kind = Kind;
            Building.FitModel(Model, Origin, Min, Max, Angle, new Vector3(0.6f, 0.56f, 0.5f));
            Buildings.Add(Building);
        }

        void AddFixture(string Model, string Interaction, Vector3 Center, Vector3 Min, Vector3 Max, float Angle, float Scale)
        {
            FurnitureItem Fixture = new FurnitureItem();
            Fixture.Kind = BoxKind.SmallCube;
            Fixture.Interaction = Interaction;
            Fixture.FitModel(Model, Vector3.Zero, Min, Max, Angle, new Vector3(0.60f, 0.56f, 0.50f));
            Fixture.Position = new Vector3(Center.X, Center.Z, Center.Y) * Meter;
            Fixture.Width *= Scale;
            Fixture.Height *= Scale;
            Fixture.Length *= Scale;
            Furniture.Add(Fixture);
        }
    }
}
