using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The village hall: a single great room open to the rafters, long tables, a hearth at the end, and a porch on the street.
    public sealed class SlateVillageHallLayout : VillageHouseLayout
    {
        public SlateVillageHallLayout()
            : base("Slate Village Hall", new Vector2(0f, -0.75f), new Vector2(4.05f, 6.15f), new Vector2(0f, -7.1f), 4.5f)
        {
            BuildShell();
            AddFrontDoor(-0.484f, -5f);
            Furnish();
            AddPiece("Great Room", BuildingKind.Beam, 0, 0f);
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
            AddHearthFire(0f, 4.45f, 0f);
            AddLamp(0f, -1.95f, 2.2f);
            AddLamp(0f, 2.25f, 2.2f);
            AddFixture("Hearthvale Table", -2.05f, -2.5f, 0f, 0);
            AddFixture("Hearthvale Bench", -2.05f, -3.3f, 0f, 0);
            AddFixture("Hearthvale Bench", -2.05f, -1.7f, 0f, 0);
            AddCandle("Hearthvale Candle Stand", -2.05f, -2.5f, 0);
            AddFixture("Hearthvale Plate", -2.55f, -2.35f, 0f, 0);
            AddFixture("Hearthvale Wooden Tankard A", -1.6f, -2.6f, 0f, 0);
            AddFixture("Hearthvale Table", -2.05f, 0.9f, 0f, 0);
            AddFixture("Hearthvale Bench", -2.05f, 0.1f, 0f, 0);
            AddFixture("Hearthvale Bench", -2.05f, 1.7f, 0f, 0);
            AddCandle("Hearthvale Candle Stand", -2.05f, 0.9f, 0);
            AddFixture("Hearthvale Plate", -2.55f, 1.05f, 0f, 0);
            AddFixture("Hearthvale Wooden Tankard A", -1.6f, 0.8f, 0f, 0);
            AddFixture("Hearthvale Table", 2.05f, -2.5f, 0f, 0);
            AddFixture("Hearthvale Bench", 2.05f, -3.3f, 0f, 0);
            AddFixture("Hearthvale Bench", 2.05f, -1.7f, 0f, 0);
            AddCandle("Hearthvale Candle Stand", 2.05f, -2.5f, 0);
            AddFixture("Hearthvale Plate", 1.55f, -2.35f, 0f, 0);
            AddFixture("Hearthvale Wooden Tankard A", 2.5f, -2.6f, 0f, 0);
            AddFixture("Hearthvale Table", 2.05f, 0.9f, 0f, 0);
            AddFixture("Hearthvale Bench", 2.05f, 0.1f, 0f, 0);
            AddFixture("Hearthvale Bench", 2.05f, 1.7f, 0f, 0);
            AddCandle("Hearthvale Candle Stand", 2.05f, 0.9f, 0);
            AddFixture("Hearthvale Plate", 1.55f, 1.05f, 0f, 0);
            AddFixture("Hearthvale Wooden Tankard A", 2.5f, 0.8f, 0f, 0);
            AddFixture("Hearthvale Tapped Cask", -2.95f, 4.25f, 0f, 0);
            AddFixture("Hearthvale Barrel", -2.1f, 4.4f, 0f, 0);
            AddFixture("Hearthvale Dresser", 2.5f, 4.4f, 0f, 0);
            AddFixture("Hearthvale Rectangular Rug", 0f, 2.6f, 0f, 0);
            AddFixture("Hearthvale Chair", -1.35f, 3.1f, MathHelper.PiOver2, 0);
            AddFixture("Hearthvale Chair", 1.35f, 3.1f, -MathHelper.PiOver2, 0);
        }
    }
}
