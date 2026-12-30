using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class DemonicChapelLayout
    {
        internal const string Name = "Demonic Village Chapel";
        internal const float EntranceZ = -5.82f;
        internal const float RoadSetback = 9.5f;
        internal const float LotCenterZ = -0.35f;
        internal static readonly Vector2 LotHalf;

        const float Meter = PracticeMath.UnitsPerMeter;
        const float StoneBase = -2f;
        const float FrontSectionEnd = -3f;
        const float FloorTop = 0.025f;
        const string Pack = "Content/Life Sim/Assets/Models/Imported/Demonic Village/";
        const string Church = Pack + "Church/";
        const string FrontSection = Church + "Church 07.glb";
        const string BackGable = Church + "Church 14.glb";
        const string WindowWall = Church + "Church 02.glb";
        const string Glazing = Church + "Church 02 Glass.glb";
        const string Floor = SlateHouseLayout.FloorModel;
        const string ChandelierBeam = Pack + "Modular Kit/Buildings/Beam.glb";

        static readonly BoundingBox FrontBounds;
        static readonly BoundingBox GableBounds;
        static readonly BoundingBox WindowBounds;
        static readonly BoundingBox GlassBounds;
        static readonly BoundingBox FloorBounds;
        static readonly BoundingBox BenchBounds;
        static readonly BoundingBox BeamBounds;

        internal readonly List<BuildingItem> ListBuildings;
        internal readonly List<FurnitureItem> ListFurniture;

        static DemonicChapelLayout()
        {
            LotHalf = new Vector2(4.7f, 6.65f) * Meter;
            FrontBounds = new BoundingBox(new Vector3(-3.99790f, 0f, -4.43937f), new Vector3(0.00469f, 11.08004f, 4.43937f));
            GableBounds = new BoundingBox(new Vector3(-0.21247f, 0f, -4.26148f), new Vector3(0.56434f, 10.99993f, 4.26148f));
            WindowBounds = new BoundingBox(new Vector3(-0.15483f, 0f, -0.00279f), new Vector3(0.14839f, 6f, 2.00001f));
            GlassBounds = new BoundingBox(new Vector3(-0.00062f, 3.15101f, 0.63344f), new Vector3(0.00062f, 4.81297f, 1.36656f));
            FloorBounds = new BoundingBox(new Vector3(-3f, -0.1f, -3f), new Vector3(0f, 0.1f, 0f));
            BeamBounds = new BoundingBox(new Vector3(-0.15f, -0.15f, 0f), new Vector3(0.15f, 0.15f, 3f));
            BenchBounds = new BoundingBox(new Vector3(-1.03023f, 0f, -0.15850f), new Vector3(0.96581f, 0.44639f, 0.14997f));
        }

        internal DemonicChapelLayout()
        {
            ListBuildings = new List<BuildingItem>();
            ListFurniture = new List<FurnitureItem>();
        }

        internal static void RegisterSurfaces(Dictionary<string, SurfaceItem> DicModels)
        {
            DicModels.Add(FrontSection, new SurfaceItem
            {
                ModelSize = FrontBounds.Max - FrontBounds.Min,
                CollisionBounds = new BoundingBox[]
                {
                    // The facade and the inner wall join the two sides of the stone passage.
                    StoneWall(-2.88f, -3.35f, -2.68f, -1.20f),
                    StoneWall(-2.88f, 1.20f, -2.68f, 3.35f),
                    StoneWall(-2.80f, -1.26f, -0.18f, -0.89f),
                    StoneWall(-2.80f, 0.90f, -0.18f, 1.29f),
                    StoneWall(-0.26f, -4.11f, 0f, -1.20f),
                    StoneWall(-0.26f, 1.22f, 0f, 4.11f),
                    new BoundingBox(new Vector3(-2.80f, 5.15f, -0.89f), new Vector3(-0.18f, 6.57f, 0.90f)),
                    // The outer walls step outward near the junction with the nave.
                    StoneWall(-2.85f, -3.35f, -1.02f, -3.19f),
                    StoneWall(-2.85f, 3.19f, -1.02f, 3.35f),
                    StoneWall(-1.06f, -4.11f, -0.92f, -3.19f),
                    StoneWall(-1.06f, 3.19f, -0.92f, 4.11f),
                    StoneWall(-1.04f, -4.11f, 0f, -3.95f),
                    StoneWall(-1.04f, 3.95f, 0f, 4.11f),
                },
            });
            DicModels.Add(BackGable, new SurfaceItem
            {
                ModelSize = GableBounds.Max - GableBounds.Min,
                CollisionBounds = new BoundingBox[] { StoneWall(-0.20f, -4.11f, 0f, 4.11f) },
            });
            DicModels.Add(ChandelierBeam, new SurfaceItem { ModelSize = BeamBounds.Max - BeamBounds.Min });
            DicModels.Add(Glazing, new SurfaceItem
            {
                ModelSize = GlassBounds.Max - GlassBounds.Min,
                HasGlazing = true,
            });
        }

        static BoundingBox StoneWall(float Left, float Front, float Right, float Back)
        {
            return new BoundingBox(new Vector3(Left, 0f, Front), new Vector3(Right, 6f, Back));
        }

        internal bool Build()
        {
            BuildShell();
            Furnish();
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

        void BuildShell()
        {
            AddBuilding(FrontSection, FrontBounds, new Vector3(0f, StoneBase, FrontSectionEnd), MathHelper.PiOver2, BuildingKind.Door);
            AddBuilding(BackGable, GableBounds, new Vector3(0f, StoneBase, 5f), MathHelper.PiOver2, BuildingKind.Roof);
            BoundingBox BelfryBounds = new BoundingBox(new Vector3(-1.70194f, 7.94501f, -1.95147f), new Vector3(2.30930f, 21.09936f, 1.99854f));
            AddBuilding(Church + "Church 11.glb", BelfryBounds, new Vector3(0f, StoneBase, FrontSectionEnd), MathHelper.PiOver2, BuildingKind.Roof);

            for (int B = 0; B < 4; B++)
            {
                float Start = FrontSectionEnd + B * 2f;
                AddWindowBay(-4f, Start, 0f);
                AddWindowBay(4f, Start + 2f, MathHelper.Pi);
                string Roof = Church + "Church 05.glb";
                if (B % 2 == 0)
                {
                    Roof = Church + "Church 10.glb";
                }
                BoundingBox RoofBounds = new BoundingBox(new Vector3(-2.00010f, 5.70450f, -4.43937f), new Vector3(0.00069f, 11.08004f, 4.43937f));
                AddBuilding(Roof, RoofBounds, new Vector3(0f, StoneBase, Start + 2f), MathHelper.PiOver2, BuildingKind.Roof);
            }

            BuildingItem Beam = AddBuilding(ChandelierBeam, BeamBounds, new Vector3(1.5f, 5.20f, -0.3f), MathHelper.PiOver2, BuildingKind.OverheadBeam);
            Beam.Length = 6.14f * Meter;

            // The timber surface meets the road approach at the original stone threshold.
            AddFloor(0f, -4.415f, 1.79f, 2.83f);
            for (int X = -1; X <= 1; X++)
            {
                for (int Z = 0; Z < 3; Z++)
                {
                    float Depth = 8f / 3f;
                    AddFloor(X * Depth, FrontSectionEnd + (Z + 0.5f) * Depth, Depth, Depth);
                }
            }
        }

        void AddWindowBay(float X, float Z, float Angle)
        {
            Vector3 Origin = new Vector3(X, StoneBase, Z);
            AddBuilding(WindowWall, WindowBounds, Origin, Angle, BuildingKind.Wall);
            AddBuilding(Glazing, GlassBounds, Origin, Angle, BuildingKind.Window);
        }

        void Furnish()
        {
            BoundingBox LeftDoor = new BoundingBox(new Vector3(-0.15666f, 0.04124f, -0.09970f), new Vector3(0.09835f, 3.17837f, 0.89311f));
            BoundingBox RightDoor = new BoundingBox(new Vector3(-0.12990f, 0.04399f, -0.87613f), new Vector3(0.12322f, 3.17958f, 0.15453f));
            AddFixture(Church + "Church Door 01.glb", LeftDoor, new Vector3(0.96f, -0.025f, -5.78f), 0f, BoxKind.SmallCube, null);
            AddFixture(Church + "Church Door 02.glb", RightDoor, new Vector3(-0.96f, -0.025f, -5.78f), MathHelper.Pi, BoxKind.SmallCube, null);
            for (int B = 0; B < 3; B++)
            {
                float Row = -1.25f + B * 1.45f;
                AddFixture(Pack + "Props/Bench.glb", BenchBounds, new Vector3(-2.12f, FloorTop, Row), MathHelper.Pi, BoxKind.SmallCube, "Tavern Bench");
                AddFixture(Pack + "Props/Bench.glb", BenchBounds, new Vector3(2.12f, FloorTop, Row), MathHelper.Pi, BoxKind.SmallCube, "Tavern Bench");
            }

            BoundingBox Plinth = new BoundingBox(new Vector3(-0.80368f, 0f, -0.58607f), new Vector3(0.80368f, 2.49077f, 0.59192f));
            BoundingBox Statue = new BoundingBox(new Vector3(-0.58363f, -0.01609f, -0.57946f), new Vector3(0.50140f, 2.77542f, 0.52858f));
            AddFixture(Church + "Church 15.glb", Plinth, new Vector3(0f, FloorTop, 3.96f), MathHelper.PiOver2, BoxKind.SmallCube, null);
            AddFixture(Church + "Statue.glb", Statue, new Vector3(0f, 2.49f, 3.96f), MathHelper.PiOver2, BoxKind.SmallCube, null);
            BoundingBox Chandelier = new BoundingBox(new Vector3(-0.86836f, -0.36453f, -0.87573f), new Vector3(0.87393f, 1.54319f, 0.87111f));
            AddFixture(Pack + "Props/Chandelier.glb", Chandelier, new Vector3(0f, 3.52f, -0.3f), 0f, BoxKind.Passable, FurnitureItem.LampName);
        }

        void AddFloor(float X, float Z, float Width, float Depth)
        {
            Vector3 Origin = new Vector3(X + 1.5f, FloorTop - FloorBounds.Max.Y, Z + 1.5f);
            BuildingItem Panel = AddBuilding(Floor, FloorBounds, Origin, 0f, BuildingKind.Floor);
            Panel.Width = Width * Meter;
            Panel.Length = Depth * Meter;
        }

        BuildingItem AddBuilding(string Model, BoundingBox Bounds, Vector3 Origin, float Angle, BuildingKind Kind)
        {
            BuildingItem Piece = new BuildingItem();
            Piece.Kind = Kind;
            if (Kind == BuildingKind.Roof)
            {
                Piece.Floor = 1;
            }
            Piece.FitModel(Model, Origin, Bounds.Min, Bounds.Max, Angle, new Vector3(0.55f, 0.52f, 0.48f));
            ListBuildings.Add(Piece);
            return Piece;
        }

        void AddFixture(string Model, BoundingBox Bounds, Vector3 Origin, float Angle, BoxKind Kind, string Interaction)
        {
            FurnitureItem Fixture = new FurnitureItem();
            Fixture.Kind = Kind;
            Fixture.Interaction = Interaction;
            Fixture.FitModel(Model, Origin, Bounds.Min, Bounds.Max, Angle, new Vector3(0.51f, 0.42f, 0.34f));
            ListFurniture.Add(Fixture);
        }
    }
}
