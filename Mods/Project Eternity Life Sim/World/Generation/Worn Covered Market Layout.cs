using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A market hall: a tiled roof on stout posts, a paved floor, and four stalls of vegetables, bread, cloth and pots.
    public sealed class WornCoveredMarketLayout : VillageHouseLayout
    {
        public WornCoveredMarketLayout()
            : base("Worn Covered Market", new Vector2(0f, 0f), new Vector2(3.95f, 4.05f), new Vector2(0f, -4.4f), 4.25f)
        {
            BuildShell();
            Furnish();
            AddPiece("Stalls", BuildingKind.Beam, 0, 0f);
        }

        private void BuildShell()
        {
            AddPiece("Ground Floor", BuildingKind.Floor, 0, 0f);
            AddPiece("Frame", BuildingKind.Beam, 0, 0f);
            AddPiece("Front Gable", BuildingKind.Wall, 1, 0f);
            AddPiece("Back Gable", BuildingKind.Wall, 1, 0f);
            AddPiece("Roof", BuildingKind.Roof, 1, 0f);
        }

        private void Furnish()
        {
            AddLamp(0f, -1.18f, 2.18f);
            AddLamp(0f, 1.3f, 2.18f);
        }
    }
}
