using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class VillageHallLayout
    {
        internal const string Name = "Village Hall";
        internal const string Model = Pack + "Prefab Assemblies/House 01.glb";
        internal const float EntranceX = 1.469f;
        internal const float EntranceZ = -5.24f;
        internal const int MinimumHomes = 8;
        internal static readonly Vector2 LotHalf;
        internal static readonly Vector2 FloorPadCenter;
        internal static readonly Vector2 FloorPadHalf;

        const float Meter = PracticeMath.UnitsPerMeter;
        const float Facing = -80f * MathHelper.Pi / 180f;
        const float FoundationHeight = 1f;
        const float FloorTop = 0.025f;
        const float RoomLeft = -2.87f;
        const float RoomRight = 2.82f;
        const float RoomFront = -4.48f;
        const float RoomBack = 4.21f;
        const string Pack = "Content/Life Sim/Assets/Models/Imported/Demonic Village/";
        const string Table = Pack + "Props/Table Long.glb";
        const string Bench = Pack + "Props/Bench.glb";
        const string Candle = Pack + "Props/Candle 01.glb";

        static readonly BoundingBox ShellBounds;
        static readonly BoundingBox FloorBounds;
        static readonly BoundingBox TableBounds;
        static readonly BoundingBox BenchBounds;
        static readonly BoundingBox CandleBounds;

        internal readonly List<BuildingItem> ListBuildings;
        internal readonly List<FurnitureItem> ListFurniture;

        static VillageHallLayout()
        {
            LotHalf = new Vector2(4.43f, 5.59f);
            FloorPadCenter = new Vector2(-0.02f, -0.54f);
            FloorPadHalf = new Vector2(3.07f, 4.99f);
            ShellBounds = new BoundingBox(new Vector3(-5.86957f, 0f, -4.99845f), new Vector3(5.75328f, 8.26484f, 5.01181f));
            FloorBounds = new BoundingBox(new Vector3(-3f, -0.1f, -3f), new Vector3(0f, 0.1f, 0f));
            TableBounds = new BoundingBox(new Vector3(-2.30680f, -0.01627f, -0.72931f), new Vector3(2.35643f, 0.94775f, 0.71518f));
            BenchBounds = new BoundingBox(new Vector3(-1.03023f, -0.000085f, -0.15850f), new Vector3(0.96581f, 0.44639f, 0.14997f));
            CandleBounds = new BoundingBox(new Vector3(-0.07711f, -0.00021f, -0.07602f), new Vector3(0.07219f, 0.22753f, 0.07521f));
        }

        internal VillageHallLayout()
        {
            ListBuildings = new List<BuildingItem>();
            ListFurniture = new List<FurnitureItem>();
        }

        internal static SurfaceItem Surface()
        {
            return new SurfaceItem
            {
                ModelSize = ShellBounds.Max - ShellBounds.Min,
                CollisionYaw = -Facing,
                HasGlazing = true,
                CollisionBounds = new BoundingBox[]
                {
                    // The visible entrance clears the foundation once the floor is level with its top.
                    Wall(-3.037f, -4.811f, 0.949f, -4.460f),
                    Wall(1.989f, -4.811f, 3.135f, -4.460f),
                    new BoundingBox(new Vector3(0.949f, 3.37f, -4.811f), new Vector3(1.989f, 4.001f, -4.460f)),
                    Wall(-3.203f, -4.788f, -2.859f, 4.367f),
                    Wall(2.772f, -4.638f, 3.170f, 4.521f),
                    Wall(-3.182f, 4.190f, 2.973f, 4.541f),
                },
            };
        }

        static BoundingBox Wall(float Left, float Front, float Right, float Back)
        {
            return new BoundingBox(new Vector3(Left, 0f, Front), new Vector3(Right, 4.001f, Back));
        }

        internal bool Build()
        {
            BuildingItem Hall = new BuildingItem();
            Hall.Kind = BuildingKind.Floor;
            Hall.FitModel(Model, new Vector3(0f, -FoundationHeight, 0f), ShellBounds.Min, ShellBounds.Max, Facing, new Vector3(0.55f, 0.49f, 0.43f));
            ListBuildings.Add(Hall);

            float Width = (RoomRight - RoomLeft) * 0.5f;
            float Depth = (RoomBack - RoomFront) / 3f;
            for (int X = 0; X < 2; X++)
            {
                for (int Z = 0; Z < 3; Z++)
                {
                    AddFloor(RoomLeft + (X + 0.5f) * Width, RoomFront + (Z + 0.5f) * Depth, Width, Depth);
                }
            }
            AddFloor(EntranceX, -4.64f, 1.04f, 0.32f);

            AddFixture(Table, TableBounds, null, 0f, 2.27f, FloorTop, 0f, BoxKind.SmallCube);
            AddFixture(Bench, BenchBounds, "Tavern Bench", -2.39f, -2.34f, FloorTop, -MathHelper.PiOver2, BoxKind.SmallCube);
            AddFixture(Bench, BenchBounds, "Tavern Bench", -2.39f, 0.09f, FloorTop, -MathHelper.PiOver2, BoxKind.SmallCube);
            AddFixture(Bench, BenchBounds, "Tavern Bench", 2.40f, -0.29f, FloorTop, MathHelper.PiOver2, BoxKind.SmallCube);

            float TableTop = FloorTop + TableBounds.Max.Y - TableBounds.Min.Y;
            AddFixture(Candle, CandleBounds, null, -1.66f, 2.25f, TableTop, 0f, BoxKind.Passable);
            AddFixture(Candle, CandleBounds, null, 1.62f, 2.25f, TableTop, 0f, BoxKind.Passable);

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

        void AddFloor(float X, float Z, float Width, float Depth)
        {
            BuildingItem Floor = new BuildingItem();
            Floor.Kind = BuildingKind.Floor;
            Vector3 Origin = new Vector3(X + 1.5f, FloorTop - FloorBounds.Max.Y, Z + 1.5f);
            Floor.FitModel(SlateHouseLayout.FloorModel, Origin, FloorBounds.Min, FloorBounds.Max, 0f, new Vector3(0.61f, 0.50f, 0.38f));
            Floor.Width = Width * Meter;
            Floor.Length = Depth * Meter;
            ListBuildings.Add(Floor);
        }

        void AddFixture(string ModelPath, BoundingBox Bounds, string Interaction, float X, float Z, float Level, float Angle, BoxKind Kind)
        {
            FurnitureItem Fixture = new FurnitureItem();
            Fixture.Interaction = Interaction;
            Fixture.Kind = Kind;
            Fixture.FitModel(ModelPath, Vector3.Zero, Bounds.Min, Bounds.Max, Angle, new Vector3(0.56f, 0.46f, 0.36f));
            Fixture.Position = new Vector3(X, Z, Level) * Meter;
            ListFurniture.Add(Fixture);
        }
    }
}
