using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A piece of a structure that stops the light in the maps of a bake. A bake draws it into hundreds of maps, so what stays the same from one to the next is
    // found once.
    public sealed class LightBlockerPiece
    {
        // A horizontal voxel slice shows only the edges of these, so it leaves them out.
        public readonly bool IsUpright;
        readonly PlacedPiece Piece;
        readonly BoxVolume Body;
        readonly Vector3 BoxTint;
        readonly bool IsOverhead;
        // Null for a piece that isn't a glTF model.
        readonly GltfModel Model;
        // From the model to the structure being baked.
        readonly Matrix ModelWorld;
        // From the piece's own structure to the one being baked.
        readonly Matrix Place;

        public LightBlockerPiece(PlacedPiece Piece, BoxVolume Body, Vector3 BoxTint, bool IsOverhead, bool IsUpright, GltfModel Model, Matrix ModelPose, Matrix Place)
        {
            this.Piece = Piece;
            this.Body = Body;
            this.BoxTint = BoxTint;
            this.IsOverhead = IsOverhead;
            this.IsUpright = IsUpright;
            this.Model = Model;
            this.Place = Place;
            ModelWorld = ModelPose * Place;
        }

        public void DrawDepth(LifeSimRenderResources Resources, Effect Depth, Matrix ViewProjection, BoundingFrustum Sight)
        {
            if (Model == null)
            {
                PlacedBoxDraw.PieceDepth(Resources, Depth, Body, Piece.Model, Piece.ModelMeters, Piece.ModelShift, IsOverhead, false, BoxTint, Place, ViewProjection);
            }
            else if (Model.IsPlacedModelVisible(Sight, ModelWorld))
            {
                Model.DrawDepth(Depth, ViewProjection, Matrix.Identity, ModelWorld);
            }
        }
    }
}
