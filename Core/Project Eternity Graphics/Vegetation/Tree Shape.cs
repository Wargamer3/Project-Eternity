using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Graphics
{
    // How a kitbash reshapes the whole tree once its limbs are in place: girth, height, a turn around the trunk,
    // a bend that grows with the square of the height, and a lean.
    public sealed class TreeShape
    {
        readonly Vector3 Foot;
        readonly float Girth;
        readonly float HeightScale;
        readonly float ScaledHeight;
        readonly Vector2 BendOffset;
        readonly Matrix SpinAndLean;

        public TreeShape(Vector3 Foot, float SourceHeight, float Girth, float HeightScale, float Spin, float Bend, float BendDirection, float Lean, float LeanDirection)
        {
            this.Foot = Foot;
            this.Girth = Girth;
            this.HeightScale = HeightScale;
            ScaledHeight = Math.Max(SourceHeight * HeightScale, 0.0001f);
            BendOffset = new Vector2(MathF.Cos(BendDirection), MathF.Sin(BendDirection)) * Bend * ScaledHeight;
            Vector3 LeanAxis = new Vector3(MathF.Cos(LeanDirection), 0f, MathF.Sin(LeanDirection));
            SpinAndLean = Matrix.CreateRotationY(Spin) * Matrix.CreateFromAxisAngle(LeanAxis, Lean);
        }

        public Vector3 GetPosition(Vector3 Source)
        {
            Vector3 Local = Source - Foot;
            Local = new Vector3(Local.X * Girth, Local.Y * HeightScale, Local.Z * Girth);
            float Rise = Math.Clamp(Local.Y / ScaledHeight, 0f, 1.5f);
            Local.X += BendOffset.X * Rise * Rise;
            Local.Z += BendOffset.Y * Rise * Rise;
            return Vector3.Transform(Local, SpinAndLean);
        }

        public Vector3 GetNormal(Vector3 Source)
        {
            Vector3 Scaled = new Vector3(Source.X / Girth, Source.Y / HeightScale, Source.Z / Girth);
            Vector3 Turned = Vector3.TransformNormal(Scaled, SpinAndLean);
            if (Turned.LengthSquared() < 1e-12f)
            {
                return Vector3.UnitY;
            }
            return Vector3.Normalize(Turned);
        }
    }
}
