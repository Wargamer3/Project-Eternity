using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The sizes dungeon floors are built at, and the pieces every dungeon has. A cell is five feet, one space of the combat grid.
    public static class DungeonKit
    {
        public const float CellSize = 1.5f * PracticeMath.UnitsPerMeter;
        // How high a raised floor stands: four steps.
        public const float Rise = 0.75f * PracticeMath.UnitsPerMeter;
        public const float CourseHeight = 1.625f * PracticeMath.UnitsPerMeter;
        public const float HallHeight = CourseHeight * 2f;
        public const float WallThickness = 0.375f * PracticeMath.UnitsPerMeter;
        // How far an open gate hangs over the ground: only its spikes show under the ceiling of the hall.
        public const float GateLift = 2.85f * PracticeMath.UnitsPerMeter;
        // How far the rock under a raised floor stays behind its faces, so that only their stones show.
        public const float RockInset = 2f;
        // The rock under a flight of steps, below its highest ones, so that nobody crawls under them from the side.
        const float StepRockLength = CellSize / 3f;
        const float StepRockHeight = Rise * 0.5f;
        public const string ChestName = "Dungeon Chest";
        const string FountainFolder = "Content/Life Sim/Assets/Models/Dungeon Fountains/";
        const string OpenedChest = "Content/Life Sim/Assets/Models/Dungeon HD/Dungeon Chest Open 1.glb";
        // As dark as the joints it shows through, between the stones of the paving, and browner than them: a box without a model takes the blue of the sky's light. A color
        // any darker counts as no color at all.
        static readonly Vector3 RockColor = new Vector3(0.08f, 0.055f, 0.033f);

        internal static void RegisterSurfaces(Dictionary<string, SurfaceItem> DicFittedModels)
        {
            foreach (DungeonTheme Theme in DungeonTheme.GetThemes())
            {
                Theme.Masonry.RegisterSurfaces(DicFittedModels);
            }

            RuinPieces.RegisterSurfaces(DicFittedModels);
        }

        // The middle of a cell, in the floor's units.
        public static Vector2 GetCenter(Point Cell)
        {
            return (Cell.ToVector2() + new Vector2(0.5f)) * CellSize;
        }

        // Shows the chest with its lid up.
        public static void OpenChest(FurnitureItem Chest)
        {
            Chest.Model = OpenedChest;
        }

        // Shows the water of the fountain, which shines and is heard, or its empty basin.
        public static void ShowWater(FurnitureItem Fountain, bool IsDry)
        {
            Fountain.Model = FountainFolder + Fountain.Interaction + ".glb";
            if (IsDry)
            {
                Fountain.Model = FountainFolder + Fountain.Interaction + " Dry.glb";
            }

            DungeonSounds.GiveWater(Fountain, IsDry);
        }

        // The rock under a raised floor, which people walk on through its paving.
        public static BuildingItem CreateRaisedGround(Vector2 Center, float Width, float Length, float Height)
        {
            BuildingItem Ground = new BuildingItem();
            Ground.Kind = BuildingKind.Floor;
            Ground.Swatch = RockColor;
            Ground.Position = new Vector3(Center, 0f);
            Ground.Width = Width;
            Ground.Length = Length;
            Ground.Height = Height;
            return Ground;
        }

        // Hidden within the flight, on the side it climbs to.
        public static BuildingItem CreateStepRock(Vector2 Center, Vector2 Climb, float Level)
        {
            BuildingItem Rock = new BuildingItem();
            Rock.Kind = BuildingKind.Wall;
            Rock.Swatch = RockColor;
            Rock.Position = new Vector3(Center + Climb * (CellSize - StepRockLength) * 0.5f, Level);
            Rock.Angle = GetAngle(Climb);
            Rock.Width = CellSize - RockInset * 2f;
            Rock.Length = StepRockLength;
            Rock.Height = StepRockHeight;
            return Rock;
        }

        // The heading that turns a model's front, its Z axis, toward the direction.
        public static float GetAngle(Vector2 Facing)
        {
            return System.MathF.Atan2(-Facing.X, Facing.Y);
        }
    }
}
