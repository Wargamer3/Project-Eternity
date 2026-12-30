using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A piece of an inspected building: the surface of its model, and the way from the building to that model.
    public class InspectedPiece
    {
        // Thicker pieces, such as a whole roof, have no openings of their own.
        private const float ThickestPanel = 0.7f * PracticeMath.UnitsPerMeter;
        private const float FarthestFrame = 1.5f * PracticeMath.UnitsPerMeter;

        private readonly string Model;
        private readonly BoxVolume Body;
        private readonly Matrix ToModel;
        private ModelSurface Surface;

        public InspectedPiece(string Model, BoxVolume Body, Matrix Pose)
        {
            this.Model = Model;
            this.Body = Body;
            ToModel = Matrix.Invert(Pose);
        }

        public void TakeSurface(ModelSurfaceShelf Shelf)
        {
            Surface = Shelf.GetSurface(Model);
        }

        // From and Way are in the frame of the building, where Z is the height. Models keep their height in Y.
        public bool Hides(Vector3 From, Vector3 Way, float Reach)
        {
            if (Surface == null)
            {
                return false;
            }

            Vector3 ModelFrom = Vector3.Transform(new Vector3(From.X, From.Z, From.Y), ToModel);
            Vector3 ModelWay = Vector3.TransformNormal(new Vector3(Way.X, Way.Z, Way.Y), ToModel);
            return Surface.Hides(ModelFrom, ModelWay, Reach);
        }

        // Whether the line goes through an opening made in the piece itself, such as the small window of a gable: the piece goes on around it on every side.
        // A gap between two pieces has nothing of this piece on one of its sides.
        public bool HasOpeningAt(Vector3 From, Vector3 Way, float Reach)
        {
            if (Surface == null || Math.Min(Body.Width, Body.Length) > ThickestPanel)
            {
                return false;
            }

            Vector3 Side = new Vector3(MathF.Cos(Body.Angle), MathF.Sin(Body.Angle), 0f);
            Vector3 Normal = new Vector3(-Side.Y, Side.X, 0f);
            float HalfDepth = Body.Length * 0.5f;
            float HalfLength = Body.Width * 0.5f;
            if (Body.Length > Body.Width)
            {
                Vector3 Turned = Side;
                Side = Normal;
                Normal = Turned;
                HalfDepth = Body.Width * 0.5f;
                HalfLength = Body.Length * 0.5f;
            }

            float Closing = Vector3.Dot(Way, Normal);
            if (Closing < 0f)
            {
                Normal = -Normal;
                Closing = -Closing;
            }
            if (Closing < 0.0001f)
            {
                return false;
            }

            float Distance = Vector3.Dot(Body.Position - From, Normal) / Closing;
            Vector3 Crossing = From + Way * Distance;
            bool IsInPanel = Math.Abs(Vector3.Dot(Crossing - Body.Position, Side)) <= HalfLength && Crossing.Z >= Body.Position.Z && Crossing.Z <= Body.Position.Z + Body.Height;
            if (Distance < 0f || Distance > Reach || !IsInPanel)
            {
                return false;
            }

            Vector3 Start = Crossing - Normal * (HalfDepth + 1f);
            float Depth = HalfDepth * 2f + 2f;
            return IsFramedToward(Start, Side, Normal, Depth) && IsFramedToward(Start, -Side, Normal, Depth) && IsFramedToward(Start, Vector3.UnitZ, Normal, Depth)
                && IsFramedToward(Start, -Vector3.UnitZ, Normal, Depth);
        }

        private bool IsFramedToward(Vector3 Start, Vector3 Way, Vector3 Normal, float Depth)
        {
            const float Step = 0.05f * PracticeMath.UnitsPerMeter;
            for (float Distance = Step; Distance <= FarthestFrame; Distance += Step)
            {
                if (Hides(Start + Way * Distance, Normal, Depth))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
