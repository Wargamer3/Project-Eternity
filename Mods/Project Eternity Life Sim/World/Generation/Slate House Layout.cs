using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class SlateHouseLayout
    {
        internal const string Model = Pack + "Prefab Assemblies/House 03.glb";
        internal const string FloorModel = Pack + "Modular Kit/Buildings/Floor 01.glb";
        internal const float Scale = 0.85f;
        internal const float Setback = 0.2f;
        internal const float EntranceX = 1.93f * Scale;
        internal const float EntranceZ = -3.9f * Scale + Setback;
        internal static readonly Vector2 PadCenter;
        internal static readonly Vector2 PadHalf;

        const float Meter = PracticeMath.UnitsPerMeter;
        const string Pack = "Content/Life Sim/Assets/Models/Imported/Demonic Village/";
        const string Props = Pack + "Props/";
        const float FloorTop = 0.03f;
        const string BedModel = Props + "Straw Pallet.glb";
        const string TableModel = Props + "Table.glb";
        const string ChairModel = Props + "Chair.glb";
        const string BenchModel = Props + "Bench.glb";
        const string CandleModel = Props + "Candle 01.glb";
        const float Facing = 80f * MathHelper.Pi / 180f;
        static readonly BoundingBox Bounds;
        static readonly BoundingBox FloorBounds;
        static readonly BoundingBox TableBounds;
        static readonly BoundingBox ChairBounds;
        static readonly BoundingBox BenchBounds;
        static readonly BoundingBox CandleBounds;
        static readonly BoundingBox BedBounds;

        internal readonly List<BuildingItem> Buildings;
        internal readonly List<FurnitureItem> Furniture;

        static SlateHouseLayout()
        {
            PadCenter = new Vector2(0f, Setback);
            PadHalf = new Vector2(4.66f, 3.52f);
            Bounds = new BoundingBox(new Vector3(-4.437971f, 0f, -5.515317f), new Vector3(4.425635f, 9.569423f, 5.556956f));
            FloorBounds = new BoundingBox(new Vector3(-3f, -0.1f, -3f), new Vector3(0f, 0.1f, 0f));
            TableBounds = new BoundingBox(new Vector3(-1.40782f, -0.001546f, -0.434887f), new Vector3(1.374463f, 0.881149f, 0.428294f));
            ChairBounds = new BoundingBox(new Vector3(-0.230554f, -0.000227f, -0.227669f), new Vector3(0.226452f, 1.03097f, 0.238212f));
            BenchBounds = new BoundingBox(new Vector3(-1.03023f, -0.000085f, -0.158505f), new Vector3(0.965805f, 0.446392f, 0.149968f));
            CandleBounds = new BoundingBox(new Vector3(-0.077107f, -0.000215f, -0.076021f), new Vector3(0.072193f, 0.227526f, 0.075212f));
            BedBounds = new BoundingBox(new Vector3(-0.5f, 0f, -1.03f), new Vector3(0.5f, 0.383f, 1.03f));
        }

        internal SlateHouseLayout()
        {
            Buildings = new List<BuildingItem>();
            Furniture = new List<FurnitureItem>();
        }

        internal static SurfaceItem Surface()
        {
            return new SurfaceItem
            {
                ModelSize = Bounds.Max - Bounds.Min,
                CollisionYaw = -Facing,
                HasGlazing = true,
                CollisionBounds = new BoundingBox[]
                {
                    // The entrance interrupts the street wall. The rear leaf is part of the source mesh.
                    Wall(-4.735f, -3.175f, 1.410f, -2.824f),
                    Wall(2.451f, -3.175f, 4.600f, -2.824f),
                    new BoundingBox(new Vector3(1.410f, 2.38f, -3.175f), new Vector3(2.451f, 3.024f, -2.824f)),
                    Wall(-4.735f, -3.002f, -4.335f, 3.170f),
                    Wall(4.261f, -3.165f, 4.605f, 2.000f),
                    Wall(-4.568f, 2.850f, -1.415f, 3.150f),
                    Wall(-1.730f, 1.835f, -1.400f, 3.000f),
                    Wall(-1.565f, 1.824f, 4.600f, 2.175f),
                },
            };
        }

        internal static SurfaceItem FloorSurface()
        {
            return new SurfaceItem { ModelSize = FloorBounds.Max - FloorBounds.Min };
        }

        static BoundingBox Wall(float Left, float Front, float Right, float Back)
        {
            return new BoundingBox(new Vector3(Left, 0f, Front), new Vector3(Right, 3.024f, Back));
        }

        internal bool Build()
        {
            string Root = AppDomain.CurrentDomain.BaseDirectory;
            if (!File.Exists(Path.Combine(Root, Model)) || !File.Exists(Path.Combine(Root, FloorModel)) || !File.Exists(Path.Combine(Root, BedModel))
                || !File.Exists(Path.Combine(Root, TableModel)) || !File.Exists(Path.Combine(Root, ChairModel))
                || !File.Exists(Path.Combine(Root, BenchModel)) || !File.Exists(Path.Combine(Root, CandleModel)))
            {
                return false;
            }

            BuildingItem House = new BuildingItem();
            House.Kind = BuildingKind.Floor;
            House.FitModel(Model, new Vector3(0f, 0f, Setback / Scale), Bounds.Min, Bounds.Max, Facing, new Vector3(0.55f, 0.49f, 0.43f));
            House.Position *= Scale;
            House.Width *= Scale;
            House.Height *= Scale;
            House.Length *= Scale;
            Buildings.Add(House);

            // The source ground floor is open beneath the shell. Lay boards along the inside faces.
            for (int X = 0; X < 3; X++)
            {
                AddFloor(-4.34f + (X + 0.5f) * 2.88f, -1.66f, 2.88f, 2.38f);
                AddFloor(-4.34f + (X + 0.5f) * 2.88f, 0.72f, 2.88f, 2.38f);
            }
            AddFloor(-2.99f, 2.43f, 2.7f, 1.04f);
            AddFurniture(Furniture, new Vector2(-1.275f, -0.667f), new Vector2(-1.275f, 0.35f), new Vector2(2.82f, 0.5f), true);
            return true;
        }

        internal static void AddFurniture(List<FurnitureItem> Furniture, Vector2 TableAt, Vector2 ChairAt, Vector2 BedAt, bool Bench)
        {
            FurnitureItem Table = AddFixture(Furniture, TableModel, "Tavern Table", TableBounds, new Vector3(TableAt, FloorTop), 0.60f, BoxKind.SmallCube, 0f);
            AddFixture(Furniture, ChairModel, "Tavern Chair", ChairBounds, new Vector3(ChairAt, FloorTop), 0.58f, BoxKind.SmallCube, MathHelper.Pi);
            if (Bench)
            {
                Vector3 BenchAt = new Vector3(TableAt.X, TableAt.Y - 0.933f, FloorTop);
                AddFixture(Furniture, BenchModel, "Tavern Bench", BenchBounds, BenchAt, 0.60f, BoxKind.SmallCube, 0f);
            }
            Vector3 CandleAt = new Vector3(TableAt.X + 0.035f, TableAt.Y, FloorTop + Table.Height / Meter);
            AddFixture(Furniture, CandleModel, null, CandleBounds, CandleAt, 0.60f, BoxKind.Passable, 0f);
            // Leave the aisle beside the bed open for its usual sleep approach.
            AddFixture(Furniture, BedModel, "Single Bed", BedBounds, new Vector3(BedAt, FloorTop), 1f, BoxKind.SmallCube, 0f);
        }

        void AddFloor(float X, float Z, float Width, float Depth)
        {
            BuildingItem Floor = new BuildingItem();
            Floor.Kind = BuildingKind.Floor;
            Vector3 Origin = new Vector3(X * Scale + 1.5f, -0.07f, Z * Scale + Setback + 1.5f);
            Floor.FitModel(FloorModel, Origin, FloorBounds.Min, FloorBounds.Max, 0f, new Vector3(0.61f, 0.50f, 0.38f));
            Floor.Width = Width * Scale * Meter;
            Floor.Length = Depth * Scale * Meter;
            Buildings.Add(Floor);
        }

        static FurnitureItem AddFixture(List<FurnitureItem> Furniture, string ModelPath, string Interaction, BoundingBox ModelBounds, Vector3 Position, float SizeScale, BoxKind Kind, float Angle)
        {
            FurnitureItem Fixture = new FurnitureItem();
            Fixture.Kind = Kind;
            Fixture.Interaction = Interaction;
            Fixture.FitModel(ModelPath, Vector3.Zero, ModelBounds.Min, ModelBounds.Max, Angle, new Vector3(0.56f, 0.46f, 0.36f));
            Fixture.Position = Position * Meter;
            Fixture.Width *= SizeScale;
            Fixture.Length *= SizeScale;
            Fixture.Height *= SizeScale;
            Furniture.Add(Fixture);
            return Fixture;
        }
    }
}
