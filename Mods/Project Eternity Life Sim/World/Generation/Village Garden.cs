using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The fenced ground in front of a village house or behind it: one model, placed only where its whole ground is free. Sizes are in meters.
    public class VillageGarden
    {
        // The middle of its ground, from the middle of the house it belongs to.
        public readonly Vector2 Center;
        public readonly Vector2 Half;

        private readonly string Model;
        // Where its model starts, from the middle of the house.
        private readonly Vector2 ModelOrigin;

        public VillageGarden(string Model, Vector2 ModelOrigin, Vector2 Center, Vector2 Half)
        {
            this.Model = Model;
            this.ModelOrigin = ModelOrigin;
            this.Center = Center;
            this.Half = Half;
        }

        // The piece as it stands beside the house. Null when its model is missing.
        public BuildingItem CreatePiece()
        {
            SurfaceItem Surface = WallCatalog.FittedModel(Model);
            if (Surface == null)
            {
                return null;
            }

            BuildingItem Piece = new BuildingItem();
            // A railing: it stops people and hides no light.
            Piece.Kind = BuildingKind.Railing;
            Vector3 Origin = new Vector3(ModelOrigin.X, 0f, ModelOrigin.Y);
            Piece.FitModel(Model, Origin, Surface.ModelStart, Surface.ModelStart + Surface.ModelSize, 0f, new Vector3(0.42f, 0.46f, 0.30f));
            return Piece;
        }
    }
}
