using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class AbandonedHouseLayout
    {
        internal const string Doorway = StructureModels + "Wall Door 300x200.glb";
        internal const float EntranceX = -1.5f;
        internal const float EntranceZ = -3f;
        internal const float DiningTableHeight = .75f;
        internal const float DiningTableWidth = 1.05f;
        internal const float DiningStoolOffset = DiningTableWidth * .5f + DiningStoolWidth * .5f + .09f;
        internal const float DiningStoolHeight = .45f;
        internal const float DiningStoolWidth = .40f;
        internal static readonly Vector2 PadCenter;
        internal static readonly Vector2 PadHalf;

        const float Meter = PracticeMath.UnitsPerMeter;
        const float Front = -2.25f;
        const float Rear = 2.75f;
        const float HalfWidth = 2.5f;
        const string Models = "Content/Life Sim/Assets/Models/Imported/Abandoned Village/";
        const string StructureModels = Models + "Structure/";
        const string ShortWall = StructureModels + "Wall 300x200 2.glb";
        const string LongWall = StructureModels + "Wall 300x300 1.glb";
        const string ShortWindow = StructureModels + "Wall Window Set A 300x200.glb";
        const string LongWindow = StructureModels + "Wall Window Set A 300x300.glb";
        const string Gable = StructureModels + "Wall Cone 250X500.glb";
        const string Roof = Models + "Roofs/Roof 04b.glb";
        const string Residential = Models + "Residential/";
        const string BedModel = Residential + "Bed.glb";
        const string StoolModel = Residential + "Stool.glb";
        const string TableModel = Residential + "Round Table.glb";
        const string Lantern = Models + "Props/Lantern.glb";

        static readonly BoundingBox DoorwayBounds;
        static readonly BoundingBox ShortWallBounds;
        static readonly BoundingBox LongWallBounds;
        static readonly BoundingBox ShortWindowBounds;
        static readonly BoundingBox LongWindowBounds;
        static readonly BoundingBox GableBounds;
        static readonly BoundingBox RoofBounds;
        static readonly BoundingBox BedBounds;
        static readonly BoundingBox StoolBounds;
        static readonly BoundingBox TableBounds;
        static readonly BoundingBox LanternBounds;

        internal readonly List<BuildingItem> Buildings;
        internal readonly List<FurnitureItem> Furniture;

        static AbandonedHouseLayout()
        {
            PadCenter = new Vector2(0f, 0.2f);
            PadHalf = new Vector2(3.05f, 3.25f);
            DoorwayBounds = new BoundingBox(new Vector3(-0.036473f, 0f, -1f), new Vector3(0.229937f, 3f, 1f));
            ShortWallBounds = new BoundingBox(Vector3.Zero, new Vector3(0.192308f, 3f, 2f));
            LongWallBounds = new BoundingBox(Vector3.Zero, new Vector3(0.192308f, 3f, 3f));
            ShortWindowBounds = new BoundingBox(new Vector3(-0.081256f, 0f, 0f), new Vector3(0.238572f, 3f, 2f));
            LongWindowBounds = new BoundingBox(new Vector3(-0.062098f, 0f, 0f), new Vector3(0.25773f, 3f, 3f));
            GableBounds = new BoundingBox(new Vector3(0f, 0f, -2.5f), new Vector3(0.2f, 1.5f, 2.5f));
            RoofBounds = new BoundingBox(new Vector3(-3.73132f, -0.202175f, -4f), new Vector3(3.731318f, 2.015501f, 0f));
            BedBounds = new BoundingBox(new Vector3(-0.9665692f, 0f, -1.97f), new Vector3(1.0125759f, 1.3545746f, 1.97f));
            StoolBounds = new BoundingBox(new Vector3(-0.3376291f, -0.0088785f, -0.3550495f), new Vector3(0.3377148f, 1.3634238f, 0.3550491f));
            TableBounds = new BoundingBox(new Vector3(-0.9704937f, -0.0026949f, -0.9704939f), new Vector3(0.9704937f, 1.1446359f, 0.9704936f));
            LanternBounds = new BoundingBox(new Vector3(-0.0814247f, 0f, -0.0814247f), new Vector3(0.0814247f, 0.2452149f, 0.0814247f));
        }

        internal AbandonedHouseLayout()
        {
            Buildings = new List<BuildingItem>();
            Furniture = new List<FurnitureItem>();
        }

        internal static void RegisterSurfaces(Dictionary<string, SurfaceItem> DicSurfaces)
        {
            DicSurfaces.Add(Doorway, DoorwaySurface());
            DicSurfaces.Add(TableModel, new SurfaceItem { ModelSize = TableBounds.Max - TableBounds.Min });
            DicSurfaces.Add(StoolModel, new SurfaceItem { ModelSize = StoolBounds.Max - StoolBounds.Min });
        }

        internal static SurfaceItem DoorwaySurface()
        {
            float Face = DoorwayBounds.Min.X;
            float Inner = DoorwayBounds.Max.X;
            // The source frame's opening is centered on local Z and reaches ground level.
            return new SurfaceItem
            {
                ModelSize = DoorwayBounds.Max - DoorwayBounds.Min,
                CollisionBounds = new BoundingBox[]
                {
                    new BoundingBox(new Vector3(Face, 0f, -1f), new Vector3(Inner, 2.04f, -0.535f)),
                    new BoundingBox(new Vector3(Face, 0f, 0.535f), new Vector3(Inner, 2.04f, 1f)),
                    new BoundingBox(new Vector3(Face, 2.04f, -1f), new Vector3(Inner, 3f, 1f)),
                },
            };
        }

        internal bool Build()
        {
            BuildShell();
            if (!Furnish(Furniture, Buildings, new Vector2(-1.48f, 1.21f), MathHelper.Pi, new Vector2(1.4f, -0.1f)))
            {
                return false;
            }

            string Base = AppDomain.CurrentDomain.BaseDirectory;
            foreach (BuildingItem Building in Buildings)
            {
                if (!File.Exists(Path.Combine(Base, Building.Model)))
                {
                    return false;
                }
            }
            foreach (FurnitureItem Fixture in Furniture)
            {
                if (!File.Exists(Path.Combine(Base, Fixture.Model)))
                {
                    return false;
                }
            }
            return true;
        }

        void BuildShell()
        {
            AddBuilding(Doorway, DoorwayBounds, EntranceX, 0f, Front, MathHelper.PiOver2, BuildingKind.Door);
            AddBuilding(LongWindow, LongWindowBounds, HalfWidth, 0f, Front, MathHelper.PiOver2, BuildingKind.Wall);
            AddBuilding(ShortWall, ShortWallBounds, -HalfWidth, 0f, Rear, -MathHelper.PiOver2, BuildingKind.Wall);
            AddBuilding(LongWall, LongWallBounds, -0.5f, 0f, Rear, -MathHelper.PiOver2, BuildingKind.Wall);
            const float SideWall = HalfWidth - 0.035f;
            AddBuilding(LongWall, LongWallBounds, -SideWall, 0f, Front, 0f, BuildingKind.Wall);
            AddBuilding(ShortWindow, ShortWindowBounds, -SideWall, 0f, Front + 3f, 0f, BuildingKind.Wall);
            AddBuilding(LongWall, LongWallBounds, SideWall, 0f, Rear, MathHelper.Pi, BuildingKind.Wall);
            AddBuilding(ShortWindow, ShortWindowBounds, SideWall, 0f, Rear - 3f, MathHelper.Pi, BuildingKind.Wall);

            AddBuilding(Gable, GableBounds, 0f, 3f, Front, MathHelper.PiOver2, BuildingKind.Roof);
            AddBuilding(Gable, GableBounds, 0f, 3f, Rear, -MathHelper.PiOver2, BuildingKind.Roof);
            float RoofSeam = (Front + Rear) * 0.5f;
            AddRoof(RoofSeam + 0.01f, 0f);
            AddRoof(RoofSeam - 0.01f, MathHelper.Pi);

            Buildings.Add(FarmsteadLayout.FloorAt(0f, (Front + Rear) * 0.5f, HalfWidth * 2f, Rear - Front, 0.03f));
        }

        void AddRoof(float Z, float Angle)
        {
            const float Scale = 0.75f;
            BuildingItem Panel = AddBuilding(Roof, RoofBounds, 0f, 3f, Z, Angle, BuildingKind.Roof);
            Vector3 Anchor = new Vector3(0f, Z, 3f) * Meter;
            Panel.Position = Anchor + (Panel.Position - Anchor) * Scale;
            Panel.Width *= Scale;
            Panel.Length *= Scale;
            Panel.Height *= Scale;
        }

        BuildingItem AddBuilding(string Model, BoundingBox Bounds, float X, float Y, float Z, float Angle, BuildingKind Kind)
        {
            BuildingItem Building = new BuildingItem();
            Building.Kind = Kind;
            if (Kind == BuildingKind.Roof)
            {
                Building.Floor = 1;
            }

            Building.FitModel(Model, new Vector3(X, Y, Z), Bounds.Min, Bounds.Max, Angle, new Vector3(0.64f, 0.58f, 0.48f));
            Buildings.Add(Building);
            return Building;
        }

        internal static bool Furnish(List<FurnitureItem> Furniture, List<BuildingItem> Buildings, Vector2 Bed, float BedAngle, Vector2 Table)
        {
            return AddBed(Furniture, Buildings, Bed, BedAngle)
                && AddFixture(Furniture, Buildings, "Small Round Table", TableModel, TableBounds, Table, 0f, DiningTableHeight, DiningTableWidth)
                && AddFixture(Furniture, Buildings, "Stool", StoolModel, StoolBounds, Table - Vector2.UnitY * DiningStoolOffset, 0f, DiningStoolHeight, DiningStoolWidth)
                && AddFixture(Furniture, Buildings, "Stool", StoolModel, StoolBounds, Table + Vector2.UnitY * DiningStoolOffset, MathHelper.Pi, DiningStoolHeight, DiningStoolWidth)
                && AddFixture(Furniture, Buildings, "Tavern Lantern", Lantern, LanternBounds, Table, 0f, 0.2452149f);
        }

        internal static bool AddBed(List<FurnitureItem> Furniture, List<BuildingItem> Buildings, Vector2 Bed, float Angle)
        {
            float BedRise = (BedBounds.Max.Y - BedBounds.Min.Y) * (2.1f / (BedBounds.Max.Z - BedBounds.Min.Z));
            return AddFixture(Furniture, Buildings, "Single Bed", BedModel, BedBounds, Bed, Angle, BedRise);
        }

        static bool AddFixture(List<FurnitureItem> Furniture, List<BuildingItem> Buildings, string Name, string Model, BoundingBox Bounds, Vector2 Place, float Angle, float Height, float Diameter = 0f)
        {
            Vector3 Position = Meter * new Vector3(Place, 0.03f);
            BuildResult Placement = BuildPlan.Commit(Name, Position, Position, false, 0, false, Meter, Furniture, Buildings, Angle);
            if (!Placement.Valid)
            {
                return false;
            }

            FurnitureItem Fixture = Placement.AddFurniture[0];
            float Elevation = Fixture.Position.Z;
            Fixture.FitModel(Model, new Vector3(Place.X, Elevation / Meter, Place.Y), Bounds.Min, Bounds.Max, Angle, Fixture.Swatch);
            Fixture.Position = new Vector3(Position.X, Position.Y, Elevation);
            float Scale = Height * Meter / Fixture.Height;
            Fixture.Width *= Scale;
            Fixture.Length *= Scale;
            Fixture.Height = Height * Meter;
            if (Diameter > 0f)
            {
                Fixture.Width = Diameter * Meter;
                Fixture.Length = Diameter * Meter;
            }
            Furniture.Add(Fixture);
            return true;
        }
    }
}
