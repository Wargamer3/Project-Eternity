using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A half-timbered inn: a common room with a bar and a hearth, a kitchen behind it, stairs, and two rooms of beds under the roof.
    public sealed class TimberInnLayout : VillageHouseLayout
    {
        public TimberInnLayout()
            : base("Timber Inn", new Vector2(0f, -0.05f), new Vector2(3.8f, 5.75f), new Vector2(1.2f, -5.9f), 4.25f)
        {
            BuildShell();
            AddFrontDoor(0.716f, -4.9f);
            FurnishCommonRoom();
            FurnishKitchen();
            FurnishUpperFloor();
        }

        private void BuildShell()
        {
            AddPiece("Ground Floor", BuildingKind.Floor, 0, 0f);
            AddPiece("Front Wall", BuildingKind.Door, 0, 0f);
            AddPiece("Back Wall", BuildingKind.Wall, 0, 0f);
            AddPiece("Left Wall", BuildingKind.Wall, 0, MathHelper.PiOver2);
            AddPiece("Right Wall", BuildingKind.Wall, 0, -MathHelper.PiOver2);
            AddPiece("Hall Partition", BuildingKind.Door, 0, 0f);
            AddPiece("Hearth", BuildingKind.Wall, 0, 0f);
            AddPiece("Stairs", BuildingKind.Stairs, 0, 0f);
            AddPiece("Upper Floor", BuildingKind.Floor, 1, 0f);
            AddPiece("Front Gable", BuildingKind.Wall, 1, 0f);
            AddPiece("Back Gable", BuildingKind.Wall, 1, 0f);
            AddPiece("Left Upper Wall", BuildingKind.Wall, 1, MathHelper.PiOver2);
            AddPiece("Right Upper Wall", BuildingKind.Wall, 1, -MathHelper.PiOver2);
            AddPiece("Upper Partition", BuildingKind.Door, 1, 0f);
            AddPiece("Roof", BuildingKind.Roof, 2, 0f);
            AddPiece("Front Windows", BuildingKind.Window, 0, 0f);
            AddPiece("Back Windows", BuildingKind.Window, 0, 0f);
            AddPiece("Left Windows", BuildingKind.Window, 0, MathHelper.PiOver2);
            AddPiece("Right Windows", BuildingKind.Window, 0, -MathHelper.PiOver2);
            AddPiece("Front Gable Windows", BuildingKind.Window, 1, 0f);
            AddPiece("Back Gable Windows", BuildingKind.Window, 1, 0f);
        }

        private void FurnishCommonRoom()
        {
            AddHearthFire(-0.55f, 1.45f, 0f);
            AddFixture("Tavern Bar Counter", -1.98f, -0.6f, MathHelper.PiOver2, 0);
            AddFixture("Tavern Mug", -1.98f, -1.2f, 0f, 0);
            AddFixture("Tavern Mug with Ale", -1.98f, -0.2f, 0f, 0);
            AddCandle("Tavern Lantern", -1.98f, 0.5f, 0);
            AddFixture("Hearthvale Small Cask", -2.85f, -1.4f, 0f, 0);
            AddFixture("Hearthvale Tapped Cask", -2.7f, 1.2f, 0f, 0);
            AddFixture("Hearthvale Table", -2.2f, -3.6f, 0f, 0);
            AddFixture("Hearthvale Bench", -2.2f, -4.4f, 0f, 0);
            AddFixture("Hearthvale Bench", -2.2f, -2.75f, 0f, 0);
            AddCandle("Hearthvale Candle Stand", -2.2f, -3.6f, 0);
            AddFixture("Hearthvale Wooden Tankard A", -2.7f, -3.5f, 0f, 0);
            AddFixture("Hearthvale Plate", -1.7f, -3.5f, 0f, 0);
            AddFixture("Hearthvale Table", 0.9f, -1.3f, 0f, 0);
            AddFixture("Hearthvale Chair", 0.4f, -2.15f, 0f, 0);
            AddFixture("Hearthvale Chair", 1.4f, -2.15f, 0f, 0);
            AddFixture("Hearthvale Chair", 0.4f, -0.45f, 0f, 0);
            AddFixture("Hearthvale Chair", 1.4f, -0.45f, 0f, 0);
            AddCandle("Hearthvale Candle Stand", 0.9f, -1.3f, 0);
            AddFixture("Hearthvale Wooden Tankard C", 1.4f, -1.2f, 0f, 0);
            AddFixture("Hearthvale Barrel", 2.78f, 1.35f, 0f, 0);
        }

        private void FurnishKitchen()
        {
            AddFixture("Hearthvale Stove", -2.6f, 4.45f, 0f, 0);
            AddFixture("Hearthvale Table", 0.2f, 4.35f, 0f, 0);
            FurnitureItem WorkTable = Furniture[Furniture.Count - 1];
            AddFixture("Tavern Serving Bowl", -0.2f, 4.35f, 0f, 0);
            AddFixture("Tavern Bread", 0.6f, 4.35f, 0f, 0);
            AddCandle("Hearthvale Candle Stand", 0.2f, 4.55f, 0);
            // Its name lets props stand on it. Then the work done at it has its own.
            WorkTable.Interaction = WorkJob.CookingCounter;
            AddFixture("Hearthvale Dresser", 2.8f, 3f, -MathHelper.PiOver2, 0);
            AddFixture("Tavern Sack", 2.95f, 4.6f, 0f, 0);
            AddFixture("Hearthvale Barrel", 2.2f, 4.4f, 0f, 0);
            AddFixture("Hearthvale Heavy Cask", -2.75f, 2.6f, 0f, 0);
        }

        private void FurnishUpperFloor()
        {
            AddBed(-2.72f, -4.1f, MathHelper.Pi, 1);
            AddBed(-2.72f, -1.9f, MathHelper.Pi, 1);
            AddBed(-2.72f, 0.3f, MathHelper.Pi, 1);
            AddBed(2.7f, -4.1f, 0f, 1);
            AddFixture("Hearthvale Secretary Desk", 0f, -4.8f, MathHelper.Pi, 1);
            AddCandle("Hearthvale Candle", 0f, -4.8f, 1);
            AddFixture("Hearthvale Rectangular Rug", -0.3f, -2.4f, MathHelper.PiOver2, 1);
            AddFixture("Hearthvale Dresser", -1.36f, 1.04f, 0f, 1);
            AddCandle("Hearthvale Tall Candle", -1.36f, 1.04f, 1);
            AddFixture("Hearthvale Barrel", -1.3f, -4.65f, 0f, 1);
            AddBed(-2.72f, 3.6f, MathHelper.Pi, 1);
            AddBed(2.72f, 3.6f, 0f, 1);
            AddFixture("Hearthvale Dresser", -0.6f, 4.5f, 0f, 1);
            AddCandle("Hearthvale Tall Candle", -0.6f, 4.5f, 1);
            AddFixture("Hearthvale Round Rug", 0.2f, 3.2f, 0f, 1);
        }
    }
}
