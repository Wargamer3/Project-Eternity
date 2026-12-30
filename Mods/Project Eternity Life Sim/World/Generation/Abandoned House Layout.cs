using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The doorway of the first abandoned houses, which older worlds still have, and the furniture other buildings share.
    internal static class AbandonedHouseLayout
    {
        internal const string Doorway = StructureModels + "Wall Door 300x200.glb";
        internal const float DiningTableHeight = .75f;
        internal const float DiningTableWidth = 1.05f;
        internal const float DiningStoolOffset = DiningTableWidth * .5f + DiningStoolWidth * .5f + .09f;
        internal const float DiningStoolHeight = .45f;
        internal const float DiningStoolWidth = .40f;

        const float Meter = PracticeMath.UnitsPerMeter;
        const string Models = "Content/Life Sim/Assets/Models/Imported/Abandoned Village/";
        const string StructureModels = Models + "Structure/";
        const string Residential = Models + "Residential/";
        const string BedModel = Residential + "Bed.glb";
        const string StoolModel = Residential + "Stool.glb";
        const string TableModel = Residential + "Round Table.glb";
        const string Lantern = Models + "Props/Lantern.glb";

        static readonly BoundingBox DoorwayBounds;
        static readonly BoundingBox BedBounds;
        static readonly BoundingBox StoolBounds;
        static readonly BoundingBox TableBounds;
        static readonly BoundingBox LanternBounds;

        static AbandonedHouseLayout()
        {
            DoorwayBounds = new BoundingBox(new Vector3(-0.036473f, 0f, -1f), new Vector3(0.229937f, 3f, 1f));
            BedBounds = new BoundingBox(new Vector3(-0.9665692f, 0f, -1.97f), new Vector3(1.0125759f, 1.3545746f, 1.97f));
            StoolBounds = new BoundingBox(new Vector3(-0.3376291f, -0.0088785f, -0.3550495f), new Vector3(0.3377148f, 1.3634238f, 0.3550491f));
            TableBounds = new BoundingBox(new Vector3(-0.9704937f, -0.0026949f, -0.9704939f), new Vector3(0.9704937f, 1.1446359f, 0.9704936f));
            LanternBounds = new BoundingBox(new Vector3(-0.0814247f, 0f, -0.0814247f), new Vector3(0.0814247f, 0.2452149f, 0.0814247f));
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

        internal static bool Furnish(List<FurnitureItem> Furniture, List<BuildingItem> Buildings, Vector2 Bed, float BedAngle, Vector2 Table)
        {
            return AddBed(Furniture, Buildings, Bed, BedAngle, 0)
                && AddFixture(Furniture, Buildings, "Small Round Table", TableModel, TableBounds, Table, 0f, 0, DiningTableHeight, DiningTableWidth)
                && AddFixture(Furniture, Buildings, "Stool", StoolModel, StoolBounds, Table - Vector2.UnitY * DiningStoolOffset, 0f, 0, DiningStoolHeight, DiningStoolWidth)
                && AddFixture(Furniture, Buildings, "Stool", StoolModel, StoolBounds, Table + Vector2.UnitY * DiningStoolOffset, MathHelper.Pi, 0, DiningStoolHeight, DiningStoolWidth)
                && AddFixture(Furniture, Buildings, "Tavern Lantern", Lantern, LanternBounds, Table, 0f, 0, 0.2452149f);
        }

        internal static bool AddBed(List<FurnitureItem> Furniture, List<BuildingItem> Buildings, Vector2 Bed, float Angle, int Floor)
        {
            float BedRise = (BedBounds.Max.Y - BedBounds.Min.Y) * (2.1f / (BedBounds.Max.Z - BedBounds.Min.Z));
            return AddFixture(Furniture, Buildings, "Single Bed", BedModel, BedBounds, Bed, Angle, Floor, BedRise);
        }

        static bool AddFixture(List<FurnitureItem> Furniture, List<BuildingItem> Buildings, string Name, string Model, BoundingBox Bounds, Vector2 Place, float Angle, int Floor, float Height, float Diameter = 0f)
        {
            Vector3 Position = Meter * new Vector3(Place, 0.03f);
            BuildResult Placement = BuildPlan.Commit(Name, Position, Position, false, Floor, false, Meter, Furniture, Buildings, Angle);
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
