using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A stone smithy open to the street: a forge with its bellows, an anvil, a workbench and a grindstone.
    public sealed class SlateSmithyLayout : VillageHouseLayout
    {
        public SlateSmithyLayout()
            : base("Slate Smithy", new Vector2(0f, -0.15f), new Vector2(3.7f, 3.55f), new Vector2(-1.15f, -4f), 4.15f)
        {
            BuildShell();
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
            AddFire(1f, 2.4f, 0f, 0.9f);
            AddStation("Anvil", "Forge", 0.55f, 0.55f, 0f);
            AddLamp(-1.15f, -1.45f, 2.42f);
            AddFixture("Hearthvale Barrel", -2.65f, 2.2f, 0f, 0);
        }
    }
}
