using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A boarded barn with wide doors: two stalls with their mangers, and a hayloft over them.
    public sealed class WornStableLayout : VillageHouseLayout
    {
        public WornStableLayout()
            : base("Worn Stable", new Vector2(0f, -0.2f), new Vector2(3.9f, 3.95f), new Vector2(0f, -4.4f), 4.35f)
        {
            BuildShell();
            Furnish();
            AddPiece("Stalls", BuildingKind.Beam, 0, 0f);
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
            AddPiece("Back Windows", BuildingKind.Window, 0, 0f);
            AddPiece("Left Windows", BuildingKind.Window, 0, MathHelper.PiOver2);
            AddPiece("Right Windows", BuildingKind.Window, 0, -MathHelper.PiOver2);
            AddPiece("Front Gable Windows", BuildingKind.Window, 1, 0f);
        }

        private void Furnish()
        {
            AddLamp(1f, -2.1f, 2.56f);
        }
    }
}
