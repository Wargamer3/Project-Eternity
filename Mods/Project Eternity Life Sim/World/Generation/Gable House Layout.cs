using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A house with its gable to the street: a hall with a hearth, a back room, stairs, and two rooms under the roof.
    public sealed class GableHouseLayout : VillageHouseLayout
    {
        public GableHouseLayout(string Style)
            : base(Style + " House", new Vector2(0f, -0.25f), new Vector2(3.6f, 4.85f), new Vector2(0.75f, -5.1f), 4.05f)
        {
            BuildShell();
            AddFrontDoor(0.266f, -4.1f);
            AddFrontGarden(3.3f, -4.2f);
            FurnishGroundFloor();
            FurnishUpperFloor();
        }

        private void BuildShell()
        {
            AddPiece("Ground Floor", BuildingKind.Floor, 0, 0f);
            AddPiece("Front Wall", BuildingKind.Door, 0, 0f);
            AddPiece("Back Wall", BuildingKind.Wall, 0, 0f);
            AddPiece("Left Wall", BuildingKind.Wall, 0, MathHelper.PiOver2);
            AddPiece("Right Wall", BuildingKind.Wall, 0, -MathHelper.PiOver2);
            AddPiece("Hearth Partition", BuildingKind.Door, 0, 0f);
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

        private void FurnishGroundFloor()
        {
            AddHearthFire(-0.55f, 0.75f, 0f);
            AddFixture("Hearthvale Table", -1.55f, -2.35f, 0f, 0);
            AddFixture("Hearthvale Bench", -1.55f, -3.2f, 0f, 0);
            AddFixture("Hearthvale Chair", -1.95f, -1.45f, 0f, 0);
            AddFixture("Hearthvale Chair", -1.1f, -1.4f, 0f, 0);
            AddCandle("Hearthvale Candle Stand", -1.55f, -2.35f, 0);
            AddFixture("Hearthvale Plate", -2.05f, -2.15f, 0f, 0);
            AddFixture("Hearthvale Wooden Tankard A", -1.15f, -2.2f, 0f, 0);
            AddFixture("Hearthvale Barrel", -2.6f, -0.35f, 0f, 0);
            AddFixture("Hearthvale Dresser", 1.95f, 3.5f, 0f, 0);
            AddFixture("Hearthvale Round Rug", 0.2f, 2.65f, 0f, 0);
            AddCandle("Hearthvale Candle", 1.95f, 3.5f, 0);
            AddBed(-1.95f, 3.35f, MathHelper.PiOver2, 0);
        }

        private void FurnishUpperFloor()
        {
            AddBed(-2.35f, -3.15f, MathHelper.Pi, 1);
            AddBed(1.9f, -3.88f, -MathHelper.PiOver2, 1);
            AddFixture("Hearthvale Rectangular Rug", 0f, -2.2f, 0f, 1);
            AddFixture("Hearthvale Secretary Desk", 0f, -4f, MathHelper.Pi, 1);
            AddCandle("Hearthvale Candle", 0f, -4f, 1);
            AddFixture("Hearthvale Barrel", -2.1f, 3.4f, 0f, 1);
            AddFixture("Hearthvale Dresser", -0.6f, 3.5f, 0f, 1);
            AddCandle("Hearthvale Tall Candle", -0.6f, 3.5f, 1);
            AddFixture("Hearthvale Large Basket B", 2.3f, 3.3f, 0f, 1);
        }
    }
}
