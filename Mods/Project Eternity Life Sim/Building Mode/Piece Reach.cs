using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How far from its position, on the ground, the solids of a placed piece reach. A ray that passes farther can't meet the piece, and doesn't have to test each of its solids:
    // a dungeon is made of thousands of them.
    public sealed class PieceReach
    {
        private readonly PlacedPiece Piece;
        // What the piece was when it was measured. Its place and its angle don't count.
        private BoxVolume MeasuredBody;
        private string MeasuredModel;
        private float MeasuredModelMeters;
        private Vector3 MeasuredModelShift;
        private bool IsMeasured;
        private float Radius;

        public PieceReach(PlacedPiece Piece)
        {
            this.Piece = Piece;
        }

        // Local: a ray in the frame of the piece, with its height on Y.
        public bool IsNear(Ray Local, float MaximumDistance)
        {
            if (Piece.ChangesShape())
            {
                return true;
            }

            if (!IsMeasured || HasChanged())
            {
                Measure();
            }

            float OffsetX = Piece.Body.Position.X - Local.Position.X;
            float OffsetY = Piece.Body.Position.Y - Local.Position.Z;
            float PlanLengthSquared = Local.Direction.X * Local.Direction.X + Local.Direction.Z * Local.Direction.Z;
            if (PlanLengthSquared > 0f)
            {
                float Along = MathHelper.Clamp((OffsetX * Local.Direction.X + OffsetY * Local.Direction.Z) / PlanLengthSquared, 0f, MaximumDistance);
                OffsetX -= Local.Direction.X * Along;
                OffsetY -= Local.Direction.Z * Along;
            }

            return OffsetX * OffsetX + OffsetY * OffsetY <= Radius * Radius;
        }

        // How far from the position the box reaches on the ground.
        public static float GetPlanReach(Vector3 Position, BoxVolume Solid)
        {
            float OffsetX = Solid.Position.X - Position.X;
            float OffsetY = Solid.Position.Y - Position.Y;
            return MathF.Sqrt(OffsetX * OffsetX + OffsetY * OffsetY) + MathF.Sqrt(Solid.Width * Solid.Width + Solid.Length * Solid.Length) * .5f;
        }

        private bool HasChanged()
        {
            BoxVolume Body = Piece.Body;
            bool IsSameSize = Body.Width == MeasuredBody.Width && Body.Length == MeasuredBody.Length && Body.Height == MeasuredBody.Height;
            bool IsSameTilt = Body.Pitch == MeasuredBody.Pitch && Body.Roll == MeasuredBody.Roll;
            bool IsSameModel = Piece.Model == MeasuredModel && Piece.ModelMeters == MeasuredModelMeters && Piece.ModelShift == MeasuredModelShift;
            return !IsSameSize || !IsSameTilt || !IsSameModel;
        }

        private void Measure()
        {
            // Room for what the numbers round off.
            const float Slack = .5f;
            MeasuredBody = Piece.Body;
            MeasuredModel = Piece.Model;
            MeasuredModelMeters = Piece.ModelMeters;
            MeasuredModelShift = Piece.ModelShift;
            Radius = Piece.GetSolidReach() + Slack;
            IsMeasured = true;
        }
    }
}
