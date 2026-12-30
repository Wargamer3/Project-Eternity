using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A half-timbered apothecary: a wide window with a stall under its canopy, a counter, and a work table by the hearth.
    public sealed class TimberApothecaryLayout : VillageHouseLayout
    {
        public TimberApothecaryLayout()
            : base("Timber Apothecary", new Vector2(0f, -0.15f), new Vector2(3.5f, 3.7f), new Vector2(1.75f, -4.1f), 3.95f)
        {
            BuildShell();
            AddFrontDoor(1.266f, -3.1f);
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
            AddHearthFire(-1f, 2.65f, 0f);
            AddFixture("Tavern Bar Counter", -1.2f, -1.15f, 0f, 0);
            AddFixture("Hearthvale Bottle", -1.95f, -1.15f, 0f, 0);
            AddFixture("Hearthvale Bottle C", -1.65f, -1.1f, 0f, 0);
            AddFixture("Hearthvale Mortar", -1.15f, -1.15f, 0f, 0);
            AddFixture("Hearthvale Ropebound Gourd A", -0.65f, -1.15f, 0f, 0);
            AddCandle("Tavern Lantern", -0.05f, -1.15f, 0);
            AddFixture("Tavern Bench", 2.65f, -0.9f, MathHelper.PiOver2, 0);
            AddFixture("Hearthvale Large Basket B", -2.5f, 2.55f, 0f, 0);
            AddFixture("Hearthvale Large Basket A", 1.45f, 2.5f, 0f, 0);
            AddFixture("Hearthvale Barrel", 0.62f, 2.5f, 0f, 0);
            AddFixture("Hearthvale Table", 2.4f, 1.55f, -MathHelper.PiOver2, 0);
            FurnitureItem WorkTable = Furniture[Furniture.Count - 1];
            AddFixture("Hearthvale Filled Bottle A", 2.4f, 1.15f, 0f, 0);
            AddFixture("Hearthvale Filled Bottle B", 2.45f, 1.95f, 0f, 0);
            AddFixture("Tavern Small Bowl", 2.35f, 1.55f, 0f, 0);
            AddCandle("Hearthvale Candle Stand", 2.6f, 1.7f, 0);
            // Its name lets props stand on it. Then the work done at it has its own.
            WorkTable.Interaction = "Alchemy Bench";
            AddFixture("Hearthvale Dresser", -2.5f, 0.6f, MathHelper.PiOver2, 0);
            AddFixture("Hearthvale Vase A", -2.5f, 0.2f, 0f, 0);
            AddFixture("Hearthvale Vase B", -2.5f, 0.95f, 0f, 0);
            AddFixture("Hearthvale Vase C", -2.5f, 0.58f, 0f, 0);
            AddFixture("Hearthvale Crate", -2.37f, -2.36f, 0f, 0);
        }
    }
}
