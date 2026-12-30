using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A windmill: a stone base, a boarded tower, a cap and four sails. The millstones, the flour and the grain are on the ground floor.
    public sealed class WornMillLayout : VillageHouseLayout
    {
        public WornMillLayout()
            : base("Worn Mill", new Vector2(0f, -0.2f), new Vector2(2.9f, 3.1f), new Vector2(0f, -3.5f), 4.2f)
        {
            BuildShell();
            AddFrontDoor(-0.484f, -2.5f);
            Furnish();
            AddPiece("Workshop", BuildingKind.Beam, 0, 0f);
        }

        private void BuildShell()
        {
            AddPiece("Ground Floor", BuildingKind.Floor, 0, 0f);
            AddPiece("Front Wall", BuildingKind.Door, 0, 0f);
            AddPiece("Blank Wall", BuildingKind.Wall, 0, -MathHelper.PiOver4);
            AddPiece("Blank Wall", BuildingKind.Wall, 0, -3f * MathHelper.PiOver4);
            AddPiece("Blank Wall", BuildingKind.Wall, 0, 3f * MathHelper.PiOver4);
            AddPiece("Blank Wall", BuildingKind.Wall, 0, MathHelper.PiOver4);
            AddPiece("Side Wall", BuildingKind.Wall, 0, -MathHelper.PiOver2);
            AddPiece("Side Wall", BuildingKind.Wall, 0, MathHelper.PiOver2);
            AddPiece("Back Wall", BuildingKind.Wall, 0, MathHelper.Pi);
            AddPiece("Tower", BuildingKind.Wall, 1, 0f);
            AddPiece("Cap", BuildingKind.Roof, 2, 0f);
            AddPiece("Sails", BuildingKind.Roof, 2, 0f);
            AddPiece("Side Windows", BuildingKind.Window, 0, -MathHelper.PiOver2);
            AddPiece("Side Windows", BuildingKind.Window, 0, MathHelper.PiOver2);
            AddPiece("Back Windows", BuildingKind.Window, 0, MathHelper.Pi);
        }

        private void Furnish()
        {
            AddLamp(-0.9f, -0.95f, 2.15f);
        }
    }
}
