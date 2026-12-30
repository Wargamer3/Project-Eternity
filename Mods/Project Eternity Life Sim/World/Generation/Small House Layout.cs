using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A small house, its gable to the street: one room with a hearth, open to the rafters.
    public sealed class SmallHouseLayout : VillageHouseLayout
    {
        public SmallHouseLayout(string Style)
            : base(Style + " Cottage", new Vector2(0f, -0.15f), new Vector2(3.2f, 3.55f), new Vector2(1.15f, -4.1f), 3.65f)
        {
            BuildShell();
            AddFrontDoor(0.666f, -3.1f);
            AddFrontGarden(2.9f, -3.2f);
            Furnish();
        }

        private void BuildShell()
        {
            AddPiece("Ground Floor", BuildingKind.Floor, 0, 0f);
            AddPiece("Front Wall", BuildingKind.Door, 0, 0f);
            AddPiece("Back Wall", BuildingKind.Wall, 0, 0f);
            AddPiece("Left Wall", BuildingKind.Wall, 0, MathHelper.PiOver2);
            AddPiece("Right Wall", BuildingKind.Wall, 0, -MathHelper.PiOver2);
            AddPiece("Hearth", BuildingKind.Wall, 0, 0f);
            AddPiece("Front Gable", BuildingKind.Wall, 1, 0f);
            AddPiece("Back Gable", BuildingKind.Wall, 1, 0f);
            AddPiece("Roof", BuildingKind.Roof, 1, 0f);
            AddPiece("Front Windows", BuildingKind.Window, 0, 0f);
            AddPiece("Back Windows", BuildingKind.Window, 0, 0f);
            AddPiece("Left Windows", BuildingKind.Window, 0, MathHelper.PiOver2);
            AddPiece("Right Windows", BuildingKind.Window, 0, -MathHelper.PiOver2);
            AddPiece("Front Gable Windows", BuildingKind.Window, 1, 0f);
        }

        private void Furnish()
        {
            AddHearthFire(-0.7f, 2.55f, 0f);
            AddFixture("Hearthvale Table", -1.7f, 0.75f, 0f, 0);
            AddFixture("Hearthvale Bench", -1.7f, -0.05f, 0f, 0);
            AddFixture("Hearthvale Chair", -0.45f, 0.7f, MathHelper.PiOver2, 0);
            AddCandle("Hearthvale Candle Stand", -1.7f, 0.75f, 0);
            AddFixture("Hearthvale Plate", -2.15f, 0.9f, 0f, 0);
            AddFixture("Hearthvale Wooden Tankard A", -1.3f, 0.95f, 0f, 0);
            AddBed(2.12f, 1.8f, 0f, 0);
            AddBed(-2.12f, -1.93f, MathHelper.Pi, 0);
            AddFixture("Hearthvale Dresser", 2.22f, -0.9f, -MathHelper.PiOver2, 0);
            AddCandle("Hearthvale Candle", 2.22f, -0.9f, 0);
            AddFixture("Hearthvale Barrel", 2.19f, -2.45f, 0f, 0);
            AddFixture("Hearthvale Rectangular Rug", 0.3f, -0.7f, 0f, 0);
            AddFixture("Hearthvale Large Basket B", 1.05f, 2.45f, 0f, 0);
        }
    }
}
