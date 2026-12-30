using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A half-timbered bakery: a wide window with a stall under its canopy, a counter, and a bread oven beside the hearth.
    public sealed class TimberBakeryLayout : VillageHouseLayout
    {
        public TimberBakeryLayout()
            : base("Timber Bakery", new Vector2(0f, -0.15f), new Vector2(3.5f, 3.7f), new Vector2(1.75f, -4.1f), 3.95f)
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
            AddPiece("Left Windows", BuildingKind.Window, 0, MathHelper.PiOver2);
            AddPiece("Right Windows", BuildingKind.Window, 0, -MathHelper.PiOver2);
            AddPiece("Front Gable Windows", BuildingKind.Window, 1, 0f);
        }

        private void Furnish()
        {
            AddHearthFire(-1f, 2.65f, 0f);
            AddFixture("Tavern Bar Counter", -1.2f, -1.15f, 0f, 0);
            AddFixture("Tavern Bread", -1.9f, -1.15f, 0f, 0);
            AddFixture("Tavern Bread", -1.25f, -1.12f, MathHelper.PiOver2, 0);
            AddFixture("Tavern Bread", -0.6f, -1.15f, 0f, 0);
            AddCandle("Tavern Lantern", -0.05f, -1.15f, 0);
            AddFixture("Tavern Bench", 2.65f, -0.9f, MathHelper.PiOver2, 0);
            AddFixture("Tavern Sack", 2.6f, 2.7f, 0f, 0);
            AddFixture("Tavern Sack", 2.05f, 2.75f, MathHelper.PiOver2, 0);
            AddFixture("Hearthvale Barrel", 2.45f, 1.95f, 0f, 0);
            AddFixture("Hearthvale Crate", -2.37f, -2.36f, 0f, 0);
            AddFixture("Hearthvale Table", -2.4f, 0.95f, MathHelper.PiOver2, 0);
            FurnitureItem WorkTable = Furniture[Furniture.Count - 1];
            AddFixture("Tavern Serving Bowl", -2.4f, 0.7f, 0f, 0);
            AddCandle("Hearthvale Candle Stand", -2.4f, 1.4f, 0);
            // Its name lets props stand on it. Then the work done at it has its own.
            WorkTable.Interaction = WorkJob.CookingCounter;
            AddFixture("Hearthvale Large Basket B", -2.5f, 2.55f, 0f, 0);
        }
    }
}
