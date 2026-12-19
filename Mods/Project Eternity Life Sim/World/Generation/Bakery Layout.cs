using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class BakeryLayout
    {
        internal const string WorkName = "Bakery";
        internal const float Front = -2.45f;
        internal const float HalfWidth = 3f;

        const float Rear = 2.55f;
        const float Meter = PracticeMath.UnitsPerMeter;
        const float FloorTop = 0.02f;
        const string Wall = "Medieval Tavern Wall";
        const string Planks = "Medieval Tavern Floor";

        internal readonly List<BuildingItem> Buildings;
        internal readonly List<FurnitureItem> Furniture;

        internal BakeryLayout()
        {
            Buildings = new List<BuildingItem>();
            Furniture = new List<FurnitureItem>();
        }

        internal bool Build()
        {
            if (!BuildShell() || !BuildFloor() || !BuildRoof() || !Furnish())
            {
                return false;
            }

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

        bool BuildShell()
        {
            return AddWall(-HalfWidth, Front, HalfWidth, Front)
                && AddWall(HalfWidth, Rear, -HalfWidth, Rear)
                && AddWall(-HalfWidth, Rear, -HalfWidth, Front)
                && AddWall(HalfWidth, Front, HalfWidth, Rear)
                && AddOpening("Medieval Tavern Door 1", 0f, Front)
                && AddOpening("Medieval Tavern Window 4", -2.24f, Front)
                && AddOpening("Medieval Tavern Window 4", 2.24f, Front)
                && AddOpening("Medieval Tavern Window 2", HalfWidth, .05f)
                && AddOpening("Medieval Tavern Window 1", -HalfWidth, .05f);
        }

        bool BuildFloor()
        {
            float HalfDepth = (Rear - Front) * 0.5f;
            for (int Z = 0; Z < 2; Z++)
            {
                for (int X = 0; X < 2; X++)
                {
                    float CenterX = (X - 0.5f) * HalfWidth;
                    float CenterZ = Front + (Z + 0.5f) * HalfDepth;
                    BuildingItem Floor = AddPlate(Planks, CenterX, CenterZ, 0, 0f);
                    if (Floor == null)
                    {
                        return false;
                    }

                    Floor.Width = HalfWidth * Meter;
                    Floor.Length = HalfDepth * Meter;
                    Floor.Position -= Vector3.UnitZ * (Floor.Height - FloorTop * Meter);
                }
            }
            return true;
        }

        bool BuildRoof()
        {
            const float Overhang = 0.25f;
            float Ridge = (Front + Rear) * 0.5f;
            float Run = (Rear - Front) * 0.5f + Overhang;
            BuildingItem Roof = AddPlate("Medieval Tavern Roof End", 0f, Ridge, 1, 0f);
            BuildingItem FrontGable = AddPlate("Medieval Tavern Gable", 0f, Front, 1, MathHelper.Pi);
            BuildingItem RearGable = AddPlate("Medieval Tavern Gable", 0f, Rear, 1, 0f);
            if (Roof == null || FrontGable == null || RearGable == null)
            {
                return false;
            }

            Roof.Width = (HalfWidth + Overhang) * 2f * Meter;
            Roof.Length = Run * 2f * Meter;
            Roof.Height = 3.15f * Meter;
            FrontGable.Width = HalfWidth * 2f * Meter;
            FrontGable.Height = Roof.Height;
            RearGable.Width = FrontGable.Width;
            RearGable.Height = Roof.Height;
            AddChimney();
            return true;
        }

        void AddChimney()
        {
            const float Scale = .24f;
            const string Model = "Content/Life Sim/Assets/Models/Imported/Medieval Tavern/Modular Parts/Chimney.glb";
            Vector3 Minimum = new Vector3(-2.1543477f, -1.0677300f, -2.1774497f);
            Vector3 Maximum = new Vector3(2.1912186f, 12.0322266f, 2.1994410f);
            Vector3 Extent = Maximum - Minimum;
            Vector3 Center = (Minimum + Maximum) * 0.5f;
            BuildingItem Chimney = new BuildingItem();
            Chimney.Kind = BuildingKind.Roof;
            Chimney.Floor = 1;
            Chimney.Model = Model;
            Chimney.ModelMeters = Extent.Y;
            Chimney.ModelShift = new Vector3(-Center.X, -Minimum.Y, -Center.Z);
            Chimney.Swatch = new Vector3(.55f, .45f, .39f);
            Chimney.Width = Extent.X * Scale * Meter;
            Chimney.Length = Extent.Z * Scale * Meter;
            Chimney.Height = Extent.Y * Scale * Meter;
            Chimney.Position = Position(-.52f, 1.7f, 4.45f);
            Buildings.Add(Chimney);
        }

        bool Furnish()
        {
            AddAwning(-2.24f);
            AddAwning(2.24f);
            if (!AddFurniture("Tavern Bar Counter", -2.16f, -0.60f, 0f, MathHelper.PiOver2)
                || !AddFurniture("Tavern Bread", -2.16f, -1.40f, 0f, .20f)
                || !AddFurniture("Tavern Bread", -2.13f, -.82f, 0f, -.30f)
                || !AddFurniture("Tavern Bread", -2.10f, -.15f, 0f, .42f)
                || !AddFurniture("Tavern Lantern", -2.19f, .52f, 0f, 0f)
                || !AddFurniture("Tavern Bench", 2.37f, -.93f, 0f, MathHelper.PiOver2)
                || !AddFurniture("Tavern Sack", -2.18f, 1.71f, 0f, .16f)
                || !AddFurniture("Tavern Sack", -1.69f, 1.76f, 0f, -.28f)
                || !AddFurniture("Tavern Barrel", -2.48f, 2.14f, 0f, 0f)
                || !AddFurniture("Tavern Fire Pit", -.19f, 1.79f, 0f, 0f)
                || !AddFurniture("Tavern Table", 1.81f, 1.8f, 0f, 0f))
            {
                return false;
            }

            FurnitureItem PrepTable = Furniture[Furniture.Count - 1];
            if (!AddFurniture("Tavern Serving Bowl", 1.65f, 1.8f, 0f, 0f))
            {
                return false;
            }

            // The existing Cook action uses the preparation counter.
            PrepTable.Interaction = "Counter";
            return true;
        }

        void AddAwning(float X)
        {
            CatalogItem Card = BuildCatalog.Find("Tavern Window Awning");
            FurnitureItem Awning = new FurnitureItem();
            Awning.Model = Card.Model;
            Awning.Kind = BoxKind.Passable;
            Awning.Interaction = Card.Name;
            Awning.Swatch = Card.Swatch;
            Awning.ModelMeters = Card.ModelMeters;
            Awning.ModelShift = Card.ModelShift;
            Awning.Width = Card.Span * Meter;
            Awning.Length = Card.Depth * Meter;
            Awning.Height = Card.Rise * Meter;
            Awning.Position = Position(X, Front - .085f - Card.Depth * .5f, 2.27f);
            Awning.Angle = MathHelper.Pi;
            Furniture.Add(Awning);
        }

        bool AddWall(float FromX, float FromZ, float ToX, float ToZ)
        {
            Vector3 Start = Position(FromX, FromZ);
            Vector3 End = Position(ToX, ToZ);
            return Apply(WallPlan.Commit(Wall, End, Start, true, 0, false, Meter, Buildings, Furniture));
        }

        bool AddOpening(string Name, float X, float Z)
        {
            Vector3 At = Position(X, Z);
            return Apply(WallPlan.Commit(Name, At, At, false, 0, false, Meter, Buildings, Furniture));
        }

        BuildingItem AddPlate(string Name, float X, float Z, int Floor, float Angle)
        {
            Vector3 At = Position(X, Z);
            BuildResult Placement = WallPlan.Commit(Name, At, At, false, Floor, false, Meter, Buildings, Furniture, Angle);
            if (!Apply(Placement))
            {
                return null;
            }
            return Placement.AddBuilding[0];
        }

        bool AddFurniture(string Name, float X, float Z, float Height, float Angle)
        {
            Vector3 At = Position(X, Z, Height);
            return Apply(BuildPlan.Commit(Name, At, At, false, 0, false, Meter, Furniture, Buildings, Angle));
        }

        bool Apply(BuildResult Placement)
        {
            if (!Placement.Valid)
            {
                return false;
            }

            foreach (BuildingItem CutWall in Placement.RemoveBuilding)
            {
                Buildings.Remove(CutWall);
            }
            Buildings.AddRange(Placement.AddBuilding);
            Furniture.AddRange(Placement.AddFurniture);
            return true;
        }

        static Vector3 Position(float X, float Z, float Height = 0f)
        {
            return new Vector3(X, Z, Height) * Meter;
        }
    }
}
