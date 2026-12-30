using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A boarded shed open in front and on one side: a log on its carriage under the frame saw, stacks of boards, and logs waiting at the back.
    public sealed class SlateSawmillLayout : VillageHouseLayout
    {
        public SlateSawmillLayout()
            : base("Slate Sawmill", new Vector2(0f, -0.15f), new Vector2(3.8f, 3.55f), new Vector2(-0.35f, -4f), 4.25f)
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
            AddPiece("Right Wall", BuildingKind.Door, 0, -MathHelper.PiOver2);
            AddPiece("Front Gable", BuildingKind.Wall, 1, 0f);
            AddPiece("Back Gable", BuildingKind.Wall, 1, 0f);
            AddPiece("Roof", BuildingKind.Roof, 1, 0f);
            AddPiece("Back Windows", BuildingKind.Window, 0, 0f);
            AddPiece("Left Windows", BuildingKind.Window, 0, MathHelper.PiOver2);
        }

        private void Furnish()
        {
            AddLamp(-1f, -1.5f, 2.62f);
        }
    }
}
