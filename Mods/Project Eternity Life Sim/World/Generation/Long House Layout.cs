using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A house of two full stories, its long side to the street: a hall with a hearth, a back room, stairs, and two rooms upstairs.
    public sealed class LongHouseLayout : VillageHouseLayout
    {
        public LongHouseLayout(string Style)
            : base(Style + " Long House", new Vector2(0f, -0.2f), new Vector2(3.95f, 3.75f), new Vector2(0.62f, -4.2f), 4.25f)
        {
            BuildShell();
            AddFrontDoor(0.136f, -3.2f);
            AddFrontGarden(3.65f, -3.3f);
            FurnishGroundFloor();
            FurnishUpperFloor();
        }

        private void BuildShell()
        {
            AddPiece("Ground Floor", BuildingKind.Floor, 0, 0f);
            AddPiece("Front Wall", BuildingKind.Door, 0, 0f);
            AddPiece("Back Wall", BuildingKind.Wall, 0, 0f);
            AddPiece("Right Wall", BuildingKind.Wall, 0, -MathHelper.PiOver2);
            AddPiece("Left Wall", BuildingKind.Wall, 0, MathHelper.PiOver2);
            AddPiece("Hall Partition", BuildingKind.Door, 0, -MathHelper.PiOver2);
            AddPiece("Hearth", BuildingKind.Wall, 0, 0f);
            AddPiece("Stairs", BuildingKind.Stairs, 0, 0f);
            AddPiece("Upper Floor", BuildingKind.Floor, 1, 0f);
            AddPiece("Front Upper Wall", BuildingKind.Wall, 1, 0f);
            AddPiece("Back Upper Wall", BuildingKind.Wall, 1, 0f);
            AddPiece("Right Gable", BuildingKind.Wall, 1, -MathHelper.PiOver2);
            AddPiece("Left Gable", BuildingKind.Wall, 1, MathHelper.PiOver2);
            AddPiece("Upper Partition", BuildingKind.Door, 1, -MathHelper.PiOver2);
            AddPiece("Roof", BuildingKind.Roof, 2, 0f);
            AddPiece("Front Windows", BuildingKind.Window, 0, 0f);
            AddPiece("Back Windows", BuildingKind.Window, 0, 0f);
            AddPiece("Right Windows", BuildingKind.Window, 0, -MathHelper.PiOver2);
            AddPiece("Left Windows", BuildingKind.Window, 0, MathHelper.PiOver2);
            AddPiece("Front Upper Windows", BuildingKind.Window, 1, 0f);
            AddPiece("Back Upper Windows", BuildingKind.Window, 1, 0f);
            AddPiece("Right Gable Windows", BuildingKind.Window, 1, -MathHelper.PiOver2);
            AddPiece("Left Gable Windows", BuildingKind.Window, 1, MathHelper.PiOver2);
        }

        private void FurnishGroundFloor()
        {
            AddHearthFire(-0.75f, -0.55f, MathHelper.PiOver2);
            AddFixture("Hearthvale Table", 2.2f, -1.75f, 0f, 0);
            AddFixture("Hearthvale Bench", 2.2f, -2.6f, 0f, 0);
            AddFixture("Hearthvale Chair", 1.8f, -0.9f, 0f, 0);
            AddFixture("Hearthvale Chair", 2.65f, -0.9f, 0f, 0);
            AddCandle("Hearthvale Candle Stand", 2.2f, -1.75f, 0);
            AddFixture("Hearthvale Plate", 1.7f, -1.55f, 0f, 0);
            AddFixture("Hearthvale Wooden Tankard A", 2.6f, -1.6f, 0f, 0);
            AddFixture("Hearthvale Barrel", -0.74f, -2.5f, 0f, 0);
            AddBed(-2.88f, -1.95f, MathHelper.Pi, 0);
            AddFixture("Hearthvale Dresser", -2.5f, 2.6f, 0f, 0);
            AddCandle("Hearthvale Candle", -2.5f, 2.6f, 0);
            AddFixture("Hearthvale Round Rug", -2.1f, 0.6f, 0f, 0);
        }

        private void FurnishUpperFloor()
        {
            AddBed(2.88f, -1.95f, 0f, 1);
            AddFixture("Hearthvale Secretary Desk", 0.9f, -2.7f, MathHelper.Pi, 1);
            AddCandle("Hearthvale Candle", 0.9f, -2.7f, 1);
            AddFixture("Hearthvale Rectangular Rug", 0.9f, -0.4f, MathHelper.PiOver2, 1);
            AddFixture("Hearthvale Barrel", -0.25f, -2.5f, 0f, 1);
            AddBed(-2.88f, -1.95f, MathHelper.Pi, 1);
            AddFixture("Hearthvale Dresser", -2.5f, 2.6f, 0f, 1);
            AddCandle("Hearthvale Tall Candle", -2.5f, 2.6f, 1);
            AddFixture("Hearthvale Large Basket B", -1.8f, -2.55f, 0f, 1);
            AddFixture("Hearthvale Round Rug", -2.1f, 0.6f, 0f, 1);
        }
    }
}
