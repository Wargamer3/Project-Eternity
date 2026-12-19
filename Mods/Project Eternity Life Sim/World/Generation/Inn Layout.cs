using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class InnLayout
    {
        internal const string WorkName = "Inn";
        internal const float Front = -2.45f;
        internal const float Rear = 2.55f;
        internal const float HalfWidth = 3f;

        const float Meter = PracticeMath.UnitsPerMeter;
        const float FloorTop = 0.02f;
        const string Wall = "Medieval Tavern Wall";
        const string Floorboards = "Medieval Tavern Floor";
        const string BedModel = "Content/Life Sim/Assets/Models/Village Cottages/Cottage Bed.glb";

        internal readonly List<BuildingItem> Buildings;
        internal readonly List<FurnitureItem> Furniture;

        readonly bool Residential;

        internal InnLayout(bool Residential = false)
        {
            this.Residential = Residential;
            Buildings = new List<BuildingItem>();
            Furniture = new List<FurnitureItem>();
        }

        internal bool Build(int Beds = 1)
        {
            return BuildStructure(false) && Furnish(Beds) && AssetsPresent();
        }

        internal bool BuildStructure(bool ShopFront)
        {
            return BuildShell(ShopFront) && BuildFloorboards() && BuildRoof();
        }

        internal bool AssetsPresent()
        {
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

        bool BuildShell(bool ShopFront)
        {
            return AddWall(-HalfWidth, Front, HalfWidth, Front)
                && AddWall(HalfWidth, Rear, -HalfWidth, Rear)
                && AddWall(-HalfWidth, Rear, -HalfWidth, Front)
                && AddWall(HalfWidth, Front, HalfWidth, Rear)
                && CutOpening("Medieval Tavern Door 1", 0f, Front)
                && CutOpening("Medieval Tavern Window 4", 2.25f, Front)
                && (!ShopFront || CutOpening("Medieval Tavern Window 4", -2.25f, Front))
                && CutOpening("Medieval Tavern Window 1", -HalfWidth, 0.05f)
                && CutOpening("Medieval Tavern Window 1", HalfWidth, 0.05f)
                && CutOpening("Medieval Tavern Window 2", 0f, Rear);
        }

        bool BuildFloorboards()
        {
            float HalfDepth = (Rear - Front) * 0.5f;
            for (int Z = 0; Z < 2; Z++)
            {
                for (int X = 0; X < 2; X++)
                {
                    float CenterX = (X - 0.5f) * HalfWidth;
                    float CenterZ = Front + (Z + 0.5f) * HalfDepth;
                    BuildingItem Floor = AddPlate(Floorboards, CenterX, CenterZ, 0, 0f);
                    if (Floor == null)
                    {
                        return false;
                    }

                    Floor.Width = HalfWidth * Meter;
                    Floor.Length = HalfDepth * Meter;
                    Floor.Height = 0.058f * Meter;
                    Floor.Position = new Vector3(Floor.Position.X, Floor.Position.Y, FloorTop * Meter - Floor.Height);
                }
            }
            return true;
        }

        bool BuildRoof()
        {
            const float Overhang = 0.25f;
            float HalfRoofDepth = (Rear - Front) * 0.5f + Overhang;
            float Ridge = (Front + Rear) * 0.5f;
            BuildingItem Roof = AddPlate("Medieval Tavern Roof End", 0f, Ridge, 1, 0f);
            BuildingItem FrontGable = AddPlate("Medieval Tavern Window Gable", 0f, Front, 1, MathHelper.Pi);
            BuildingItem RearGable = AddPlate("Medieval Tavern Gable", 0f, Rear, 1, 0f);
            if (Roof == null || FrontGable == null || RearGable == null)
            {
                return false;
            }

            float RoofWidth = (HalfWidth + Overhang) * 2f * Meter;
            Roof.Height *= RoofWidth / Roof.Width;
            Roof.Width = RoofWidth;
            Roof.Length = HalfRoofDepth * 2f * Meter;
            FrontGable.Width = HalfWidth * 2f * Meter;
            FrontGable.Height = Roof.Height;
            RearGable.Width = FrontGable.Width;
            RearGable.Height = Roof.Height;
            return true;
        }

        bool Furnish(int Beds)
        {
            if (Residential)
            {
                if (!AddBed(-1.3f, 1.48f) || !AddFurniture("Tavern Table", 1.45f, -0.48f, 0f)
                    || !AddFurniture("Tavern Chair", 1.45f, 0.55f, 0f) || !AddFurniture("Tavern Candle", 1.45f, -0.48f, 0f))
                {
                    return false;
                }
                if (Beds > 1)
                {
                    return AddBed(1.57f, 1.65f);
                }
                return AddFurniture("Tavern Barrel", 2.22f, 1.67f, 0f);
            }

            return AddFurniture("Tavern Sign", -2.2f, Front - 0.14f, 0f)
                && AddFurniture("Tavern Table with Cloth", -1.66f, -0.52f, 0f)
                && AddFurniture("Tavern Bench", -1.66f, -1.63f, 0f)
                && AddFurniture("Tavern Chair", -0.50f, -0.52f, -MathHelper.PiOver2)
                && AddFurniture("Tavern Candle", -1.73f, -0.52f, 0f)
                && AddFurniture("Tavern Mug", -1.31f, -0.52f, 0f)
                && AddFurniture("Tavern Table", 1.86f, -0.64f, 0f)
                && AddFurniture("Tavern Chair", 1.86f, -1.56f, MathHelper.Pi)
                && AddFurniture("Tavern Lantern", 1.86f, -0.64f, 0f)
                && AddBed(-1.57f, 1.65f)
                && AddBed(1.57f, 1.65f);
        }

        bool AddWall(float FromX, float FromZ, float ToX, float ToZ)
        {
            Vector3 Start = Ground(FromX, FromZ);
            Vector3 End = Ground(ToX, ToZ);
            return Apply(WallPlan.Commit(Wall, End, Start, true, 0, false, Meter, Buildings, Furniture));
        }

        bool CutOpening(string Name, float X, float Z)
        {
            Vector3 Spot = Ground(X, Z);
            return Apply(WallPlan.Commit(Name, Spot, Spot, false, 0, false, Meter, Buildings, Furniture));
        }

        BuildingItem AddPlate(string Name, float X, float Z, int Floor, float Angle)
        {
            Vector3 Spot = Ground(X, Z);
            BuildResult Placement = WallPlan.Commit(Name, Spot, Spot, false, Floor, false, Meter, Buildings, Furniture, Angle);
            if (!Apply(Placement))
            {
                return null;
            }
            return Placement.AddBuilding[0];
        }

        bool Apply(BuildResult Placement)
        {
            if (!Placement.Valid)
            {
                return false;
            }

            foreach (BuildingItem WallCut in Placement.RemoveBuilding)
            {
                Buildings.Remove(WallCut);
            }
            Buildings.AddRange(Placement.AddBuilding);
            Furniture.AddRange(Placement.AddFurniture);
            return true;
        }

        internal bool AddFurniture(string Name, float X, float Z, float Angle)
        {
            Vector3 Spot = Ground(X, Z);
            BuildResult Placement = BuildPlan.Commit(Name, Spot, Spot, false, 0, false, Meter, Furniture, Buildings, Angle);
            if (!Placement.Valid)
            {
                return false;
            }
            Furniture.AddRange(Placement.AddFurniture);
            return true;
        }

        bool AddBed(float X, float Z)
        {
            if (!AddFurniture("Single Bed", X, Z, MathHelper.PiOver2))
            {
                return false;
            }

            FurnitureItem Bed = Furniture[Furniture.Count - 1];
            Vector3 Min = new Vector3(-0.9666f, 0f, -1.97f);
            Vector3 Max = new Vector3(1.0126f, 1.3546f, 1.97f);
            Bed.FitModel(BedModel, new Vector3(X, FloorTop, Z), Min, Max, MathHelper.PiOver2, Bed.Swatch);
            float Scale = 2.1f / (Max.Z - Min.Z);
            Bed.Width *= Scale;
            Bed.Height *= Scale;
            Bed.Length *= Scale;
            Bed.Position = Ground(X, Z) + Vector3.UnitZ * (FloorTop * Meter);
            return true;
        }

        static Vector3 Ground(float X, float Z)
        {
            return new Vector3(X * Meter, Z * Meter, 0f);
        }
    }
}
