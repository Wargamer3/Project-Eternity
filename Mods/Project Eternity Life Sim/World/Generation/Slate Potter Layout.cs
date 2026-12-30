using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A pottery: a wide window with pots on its stall, a round kiln, a kick wheel, and shelves of pots.
    public sealed class SlatePotterLayout : VillageHouseLayout
    {
        public SlatePotterLayout()
            : base("Slate Potter", new Vector2(0f, -0.15f), new Vector2(3.5f, 3.7f), new Vector2(1.75f, -4.1f), 3.95f)
        {
            BuildShell();
            AddFrontDoor(1.266f, -3.1f);
            Furnish();
            AddPiece("Workshop", BuildingKind.Beam, 0, 0f);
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
            AddFixture("Tavern Bar Counter", -1.2f, -1.15f, 0f, 0);
            AddCandle("Tavern Lantern", -0.05f, -1.15f, 0);
            AddFixture("Tavern Serving Bowl", -1.75f, -1.15f, 0f, 0);
            AddFixture("Hearthvale Crate", -2.37f, -2.36f, 0f, 0);
            AddFixture("Hearthvale Large Basket B", -2.42f, 2.6f, 0f, 0);
            AddFixture("Hearthvale Barrel", 2.48f, -0.55f, 0f, 0);
            AddLamp(0.5f, 1.05f, 2.24f);
        }
    }
}
