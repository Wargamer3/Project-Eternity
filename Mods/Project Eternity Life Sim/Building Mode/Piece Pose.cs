using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The model of a placed piece and where it stands in its structure. A piece rarely changes, so both are kept from one picture to the next: a village is made of
    // thousands of them.
    public sealed class PiecePose
    {
        private readonly PlacedPiece Piece;
        // What the piece was when it was posed.
        private BoxVolume PosedBody;
        private string PosedModel;
        private float PosedModelMeters;
        private Vector3 PosedModelShift;
        private bool IsPosedOverhead;
        // The models it was found among, and how many of those had left by then.
        private LifeSimRenderResources PosedResources;
        private int PosedReleaseCount;
        private Matrix Local;
        private LifeSimModel Model;
        private bool IsGlazed;

        public PiecePose(PlacedPiece Piece)
        {
            this.Piece = Piece;
        }

        // Finds the model again when the piece changed. False while there is none to draw. Body: where the piece shows, which a door's leaf leaves.
        public bool FindModel(LifeSimRenderResources Resources, BoxVolume Body, bool Overhead)
        {
            if (Model != null && !HasChanged(Body, Overhead) && PosedResources == Resources && PosedReleaseCount == Resources.ReleasedModelCount)
            {
                return true;
            }

            PosedBody = Body;
            PosedModel = Piece.Model;
            PosedModelMeters = Piece.ModelMeters;
            PosedModelShift = Piece.ModelShift;
            IsPosedOverhead = Overhead;
            PosedResources = Resources;
            PosedReleaseCount = Resources.ReleasedModelCount;
            Model = PlacedBoxDraw.GetPieceModel(Resources, Piece.Model, Piece.ModelMeters);
            if (Model == null)
            {
                return false;
            }

            Local = PlacedBoxDraw.ModelPose(Piece.Model, Piece.ModelMeters, Piece.ModelShift, Body, Vector3.Zero, Overhead);
            IsGlazed = PlacedBoxDraw.LetsLightThrough(Piece.Model) || BuildCatalog.HasGlazedFurniture(Piece.Model);
            return true;
        }

        private bool HasChanged(BoxVolume Body, bool Overhead)
        {
            bool IsSamePlace = Body.Position == PosedBody.Position && Body.Angle == PosedBody.Angle && Overhead == IsPosedOverhead;
            bool IsSameSize = Body.Width == PosedBody.Width && Body.Length == PosedBody.Length && Body.Height == PosedBody.Height;
            bool IsSameTilt = Body.Pitch == PosedBody.Pitch && Body.Roll == PosedBody.Roll;
            bool IsSameModel = Piece.Model == PosedModel && Piece.ModelMeters == PosedModelMeters && Piece.ModelShift == PosedModelShift;
            return !IsSamePlace || !IsSameSize || !IsSameTilt || !IsSameModel;
        }

        // Shift: where the structure stands in the picture.
        public Matrix GetWorld(Vector3 Shift)
        {
            Matrix World = Local;
            World.M41 += Shift.X;
            World.M42 += Shift.Y;
            World.M43 += Shift.Z;
            return World;
        }

        public LifeSimModel GetModel()
        {
            return Model;
        }

        // Its glass is drawn after everything solid.
        public bool HasGlass()
        {
            return IsGlazed;
        }
    }
}
