using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class StableLayout
    {
        internal const float Front = -2.5f;
        internal static readonly Vector2 PadHalf;

        const float Meter = PracticeMath.UnitsPerMeter;
        const float HalfWidth = 2.5f;
        const float Eaves = 3f;
        const float FloorTop = 0.03f;
        const string Trough = "Content/Life Sim/Assets/Models/Stable/Feeding Trough.glb";
        const string LooseHay = FarmsteadLayout.Models + "Loose Hay.glb";

        internal readonly List<BuildingItem> Buildings;
        internal readonly List<FurnitureItem> Furniture;

        static StableLayout()
        {
            PadHalf = new Vector2(2.75f, 2.95f);
        }

        internal StableLayout()
        {
            Buildings = new List<BuildingItem>();
            Furniture = new List<FurnitureItem>();
        }

        internal bool Build()
        {
            BuildBarn();
            AddStall(-0.86f, -1.68f);
            AddStall(0.86f, 1.68f);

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

        void BuildBarn()
        {
            AddBuilding(FarmsteadLayout.Doorway, FarmsteadLayout.DoorwayBounds, new Vector3(0f, 0f, Front), MathHelper.PiOver2, BuildingKind.Door);
            AddBuilding(FarmsteadLayout.TimberWall, FarmsteadLayout.TimberWallBounds, new Vector3(HalfWidth, 0f, HalfWidth), MathHelper.PiOver2, BuildingKind.Wall);
            AddBuilding(FarmsteadLayout.ShortWall, FarmsteadLayout.ShortWallBounds, new Vector3(-HalfWidth, 0f, Front), 0f, BuildingKind.Wall);
            AddBuilding(FarmsteadLayout.ShutteredWall, FarmsteadLayout.ShutteredWallBounds, new Vector3(-HalfWidth, 0f, 0f), 0f, BuildingKind.Wall);
            AddBuilding(FarmsteadLayout.ShortWall, FarmsteadLayout.ShortWallBounds, new Vector3(HalfWidth, 0f, 0f), MathHelper.Pi, BuildingKind.Wall);
            AddBuilding(FarmsteadLayout.ShutteredWall, FarmsteadLayout.ShutteredWallBounds, new Vector3(HalfWidth, 0f, HalfWidth), MathHelper.Pi, BuildingKind.Wall);
            AddBuilding(FarmsteadLayout.TimberGable, FarmsteadLayout.TimberGableBounds, new Vector3(0f, Eaves - 0.025f, Front), MathHelper.PiOver2, BuildingKind.Roof);
            AddBuilding(FarmsteadLayout.TimberGable, FarmsteadLayout.TimberGableBounds, new Vector3(0f, Eaves - 0.025f, HalfWidth), -MathHelper.PiOver2, BuildingKind.Roof);

            BoundingBox RoofBounds = FarmsteadLayout.WoodRoofBounds;
            float RoofCenter = (RoofBounds.Min.X + RoofBounds.Max.X) * 0.5f;
            BuildingItem Roof = AddBuilding(FarmsteadLayout.WoodRoof, RoofBounds, new Vector3(0f, Eaves, -RoofCenter), MathHelper.PiOver2, BuildingKind.Roof);
            Roof.Width = 5.65f * Meter;

            for (int X = -1; X <= 1; X += 2)
            {
                for (int Z = -1; Z <= 1; Z += 2)
                {
                    Buildings.Add(FarmsteadLayout.FloorAt(HalfWidth * 0.5f * X, HalfWidth * 0.5f * Z, HalfWidth, HalfWidth, FloorTop));
                }
            }
        }

        void AddStall(float PartitionX, float TroughX)
        {
            Furniture.Add(FarmsteadLayout.FenceAt(new Vector3(PartitionX, FloorTop, -0.18f), 0f));
            AddFixture(Trough, new Vector3(TroughX, FloorTop - 0.00121f, 1.47f), new Vector3(-0.77673f, 0.00121f, -0.46233f),
                new Vector3(0.77673f, 0.46220f, 0.46233f), MathHelper.PiOver2, BoxKind.Long);

            const float HayScale = 0.34f;
            Vector3 HayMin = new Vector3(-1.64607f, -0.18669f, -1.4096f) * HayScale;
            Vector3 HayMax = new Vector3(1.50616f, 0.62746f, 1.44788f) * HayScale;
            FurnitureItem Bedding = AddFixture(LooseHay, new Vector3(TroughX, FloorTop + 0.01f, 0.42f),
                HayMin, HayMax, 0f, BoxKind.Passable);
            Bedding.ModelShift /= HayScale;
            Bedding.ModelMeters /= HayScale;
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
            Buildings.Add(Building);
            return Building;
        }

        FurnitureItem AddFixture(string Model, Vector3 Origin, Vector3 Min, Vector3 Max, float Angle, BoxKind Kind)
        {
            FurnitureItem Fixture = new FurnitureItem();
            Fixture.Kind = Kind;
            Fixture.FitModel(Model, Origin, Min, Max, Angle, new Vector3(0.55f, 0.46f, 0.35f));
            Furniture.Add(Fixture);
            return Fixture;
        }
    }
}
