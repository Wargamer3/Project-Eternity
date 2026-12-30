using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A stone tower with an open belfry under a tall slate roof. Its rope hangs down to the ground floor.
    public sealed class SlateBellTowerLayout : VillageHouseLayout
    {
        public SlateBellTowerLayout()
            : base("Slate Bell Tower", new Vector2(0f, -0.3f), new Vector2(2.1f, 2.4f), new Vector2(0f, -2.75f), 2.4f)
        {
            BuildShell();
            AddFrontDoor(-0.484f, -1.7f);
            Furnish();
            AddPiece("Rope and Ladder", BuildingKind.Beam, 0, 0f);
        }

        private void BuildShell()
        {
            AddPiece("Ground Floor", BuildingKind.Floor, 0, 0f);
            AddPiece("Front Wall", BuildingKind.Door, 0, 0f);
            AddPiece("Side Wall", BuildingKind.Wall, 0, -MathHelper.PiOver2);
            AddPiece("Side Wall", BuildingKind.Wall, 0, MathHelper.PiOver2);
            AddPiece("Back Wall", BuildingKind.Wall, 0, MathHelper.Pi);
            AddPiece("Ceiling", BuildingKind.Floor, 1, 0f);
            AddPiece("Belfry", BuildingKind.Wall, 2, 0f);
            AddPiece("Spire", BuildingKind.Roof, 2, 0f);
            AddPiece("Front Windows", BuildingKind.Window, 0, 0f);
            AddPiece("Side Windows", BuildingKind.Window, 0, -MathHelper.PiOver2);
            AddPiece("Side Windows", BuildingKind.Window, 0, MathHelper.PiOver2);
            AddPiece("Back Windows", BuildingKind.Window, 0, MathHelper.Pi);
        }

        private void Furnish()
        {
            AddLamp(-0.9f, 0.9f, 2.28f);
        }
    }
}
