using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The gothic stones dungeon floors are built from, and the sizes they are built at. A cell is five feet, one space of the combat grid.
    public static class DungeonKit
    {
        public const float CellSize = 1.5f * PracticeMath.UnitsPerMeter;
        // How high a raised floor stands: four steps.
        public const float Rise = 0.75f * PracticeMath.UnitsPerMeter;
        public const float CourseHeight = 1.625f * PracticeMath.UnitsPerMeter;
        public const float HallHeight = CourseHeight * 2f;
        public const float WallThickness = 0.375f * PracticeMath.UnitsPerMeter;
        // How far the rock under a raised floor stays behind its faces, so that only their stones show.
        public const float RockInset = 2f;
        public const string ChestName = "Dungeon Chest";
        // How far down the stairs to the floor below are seen to go.
        public const float ShaftDepth = 2.2f * PracticeMath.UnitsPerMeter;

        const string ModelRoot = "Content/Life Sim/Assets/Models/Dungeon HD/";
        const string PlainWall = ModelRoot + "Dungeon Wall 2.glb";
        const string NicheWall = ModelRoot + "Dungeon Wall 1.glb";
        const string Paving = ModelRoot + "Dungeon Floor 1.glb";
        const string Doorway = ModelRoot + "Dungeon Doorway 1.glb";
        const string Steps = ModelRoot + "Dungeon Half Stair.glb";
        const string OpenedChest = ModelRoot + "Dungeon Chest Open 1.glb";
        const float PavingThickness = 0.21f * PracticeMath.UnitsPerMeter;
        // How far the paving shows above the ground that carries people.
        const float PavingLift = 0.35f;
        // The jambs go into the walls on both sides, so the opening is about a meter wide.
        const float DoorwayWidth = 2.7f * PracticeMath.UnitsPerMeter;
        const float DoorwayThickness = 0.45f * PracticeMath.UnitsPerMeter;
        // A ledge's face stands this far in front of the raised floor's own side.
        const float LedgeLift = 0.5f;
        const float ParapetHeight = 0.9f * PracticeMath.UnitsPerMeter;
        const float ParapetThickness = 0.18f * PracticeMath.UnitsPerMeter;
        // How far the stones over the way at the foot of a shaft hang into it.
        const float ShaftLintelHeight = 0.6f * PracticeMath.UnitsPerMeter;

        static readonly BoundingBox PlainWallBounds = new BoundingBox(new Vector3(-0.437256f, 0f, -0.119385f), new Vector3(0.437256f, 0.999512f, 0.119385f));
        static readonly BoundingBox NicheWallBounds = new BoundingBox(new Vector3(-0.462646f, 0f, -0.097412f), new Vector3(0.462646f, 0.999512f, 0.097412f));
        static readonly BoundingBox PavingBounds = new BoundingBox(new Vector3(-0.499756f, 0f, -0.499268f), new Vector3(0.499756f, 0.141113f, 0.499268f));
        static readonly BoundingBox DoorwayBounds = new BoundingBox(new Vector3(-0.470459f, 0f, -0.145752f), new Vector3(0.470459f, 0.999512f, 0.145752f));
        static readonly BoundingBox StepsBounds = new BoundingBox(new Vector3(-0.499756f, 0f, -0.38501f), new Vector3(0.499756f, 0.312988f, 0.38501f));
        static readonly Vector3 StoneColor = new Vector3(0.36f, 0.35f, 0.34f);

        internal static void RegisterSurfaces(Dictionary<string, SurfaceItem> DicFittedModels)
        {
            DicFittedModels.Add(PlainWall, new SurfaceItem { ModelSize = PlainWallBounds.Max - PlainWallBounds.Min });
            DicFittedModels.Add(NicheWall, new SurfaceItem { ModelSize = NicheWallBounds.Max - NicheWallBounds.Min });
            DicFittedModels.Add(Paving, new SurfaceItem { ModelSize = PavingBounds.Max - PavingBounds.Min });
            DicFittedModels.Add(Doorway, new SurfaceItem
            {
                ModelSize = DoorwayBounds.Max - DoorwayBounds.Min,
                CollisionBounds = new BoundingBox[]
                {
                    new BoundingBox(DoorwayBounds.Min, new Vector3(-0.18f, 0.999512f, 0.145752f)),
                    new BoundingBox(new Vector3(0.18f, 0f, -0.145752f), DoorwayBounds.Max),
                    new BoundingBox(new Vector3(-0.18f, 0.7f, -0.145752f), new Vector3(0.18f, 0.999512f, 0.145752f)),
                },
            });
            DicFittedModels.Add(Steps, new SurfaceItem
            {
                ModelSize = StepsBounds.Max - StepsBounds.Min,
                CollisionBounds = new BoundingBox[]
                {
                    new BoundingBox(new Vector3(-0.499756f, 0f, 0.225f), new Vector3(0.499756f, 0.083f, 0.38501f)),
                    new BoundingBox(new Vector3(-0.499756f, 0f, 0.045f), new Vector3(0.499756f, 0.16f, 0.225f)),
                    new BoundingBox(new Vector3(-0.499756f, 0f, -0.135f), new Vector3(0.499756f, 0.235f, 0.045f)),
                    new BoundingBox(StepsBounds.Min, new Vector3(0.499756f, 0.312988f, -0.135f)),
                },
            });
        }

        // One stone of a wall, on the line from the run's start, filling its share of the run's length and height.
        public static BuildingItem CreateWall(Vector2 FrontCenter, Vector2 Facing, float Level, float Width, float Height, bool HasNiche)
        {
            BuildingItem Wall;
            Vector2 Center = FrontCenter - Facing * WallThickness * 0.5f;
            if (HasNiche)
            {
                Wall = Create(BuildingKind.Wall, NicheWall, NicheWallBounds, Center, Level, GetAngle(Facing));
            }
            else
            {
                Wall = Create(BuildingKind.Wall, PlainWall, PlainWallBounds, Center, Level, GetAngle(Facing));
            }

            Wall.Width = Width;
            Wall.Length = WallThickness;
            Wall.Height = Height;
            return Wall;
        }

        // The face of a raised floor, up to the paving that covers it, so nothing bars the raised floor's edge.
        public static BuildingItem CreateLedge(Vector2 FrontCenter, Vector2 Facing, float Level, float Width, float Height)
        {
            return CreateWall(FrontCenter + Facing * LedgeLift, Facing, Level, Width, Height + PavingLift - PavingThickness, false);
        }

        // A side of the shaft that stairs go down in, under the paving around it.
        public static BuildingItem CreateShaftWall(Vector2 FrontCenter, Vector2 Facing, float Level)
        {
            return CreateWall(FrontCenter, Facing, Level - ShaftDepth, CellSize, ShaftDepth - PavingThickness, false);
        }

        // The side of the shaft the stairs lead under: open at their foot, on the dark.
        public static BuildingItem CreateShaftLintel(Vector2 FrontCenter, Vector2 Facing, float Level)
        {
            return CreateWall(FrontCenter, Facing, Level - PavingThickness - ShaftLintelHeight, CellSize, ShaftLintelHeight, false);
        }

        // A low wall along the edge of a shaft, that keeps people from falling in.
        public static BuildingItem CreateParapet(Vector2 EdgeCenter, Vector2 Facing, float Level)
        {
            BuildingItem Parapet = Create(BuildingKind.Wall, PlainWall, PlainWallBounds, EdgeCenter + Facing * ParapetThickness * 0.5f, Level, GetAngle(Facing));
            Parapet.Width = CellSize;
            Parapet.Length = ParapetThickness;
            Parapet.Height = ParapetHeight;
            return Parapet;
        }

        // Shows the chest with its lid up.
        public static void OpenChest(FurnitureItem Chest)
        {
            Chest.Model = OpenedChest;
        }

        // A pointed arch in the wall between a room and a hall one cell wide.
        public static BuildingItem CreateDoorway(Vector2 FrontCenter, Vector2 Facing, float Level)
        {
            BuildingItem Arch = Create(BuildingKind.Door, Doorway, DoorwayBounds, FrontCenter - Facing * WallThickness * 0.5f, Level, GetAngle(Facing));
            Arch.Width = DoorwayWidth;
            Arch.Length = DoorwayThickness;
            Arch.Height = HallHeight;
            return Arch;
        }

        public static BuildingItem CreatePaving(Vector2 Center, float Level, int QuarterTurns)
        {
            BuildingItem Stone = Create(BuildingKind.Floor, Paving, PavingBounds, Center, Level + PavingLift - PavingThickness, QuarterTurns * MathHelper.PiOver2);
            SizePaving(Stone);
            return Stone;
        }

        // The same paving seen from below.
        public static BuildingItem CreateCeiling(Vector2 Center, float Level, int QuarterTurns)
        {
            BuildingItem Stone = Create(BuildingKind.Roof, Paving, PavingBounds, Center, Level, QuarterTurns * MathHelper.PiOver2);
            SizePaving(Stone);
            Stone.Floor = 1;
            Stone.Roll = MathHelper.Pi;
            return Stone;
        }

        // The rock under a raised floor, which people walk on through its paving.
        public static BuildingItem CreateRaisedGround(Vector2 Center, float Width, float Length, float Height)
        {
            BuildingItem Ground = new BuildingItem();
            Ground.Kind = BuildingKind.Floor;
            Ground.Swatch = StoneColor;
            Ground.Position = new Vector3(Center, 0f);
            Ground.Width = Width;
            Ground.Length = Length;
            Ground.Height = Height;
            return Ground;
        }

        public static BuildingItem CreateSteps(Vector2 Center, Vector2 Climb, float Level)
        {
            BuildingItem Flight = Create(BuildingKind.Stairs, Steps, StepsBounds, Center, Level, GetAngle(-Climb));
            Flight.Width = CellSize;
            Flight.Length = CellSize;
            Flight.Height = Rise;
            return Flight;
        }

        static BuildingItem Create(BuildingKind Kind, string ModelPath, BoundingBox Bounds, Vector2 Center, float Level, float Angle)
        {
            BuildingItem Stone = new BuildingItem();
            Stone.Kind = Kind;
            Stone.FitModel(ModelPath, Vector3.Zero, Bounds.Min, Bounds.Max, Angle, StoneColor);
            Stone.Position = new Vector3(Center, Level);
            return Stone;
        }

        static void SizePaving(BuildingItem Stone)
        {
            Stone.Width = CellSize;
            Stone.Length = CellSize;
            Stone.Height = PavingThickness;
        }

        // The heading that turns a model's front, its Z axis, toward the direction.
        public static float GetAngle(Vector2 Facing)
        {
            return System.MathF.Atan2(-Facing.X, Facing.Y);
        }
    }
}
