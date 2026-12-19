using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// The projection a planar reflection draws with: its near plane replaced by the mirror's plane, as Lengyel's oblique frustum does, so that
    /// nothing below the mirror shows in it. The depth row becomes the plane in view space, scaled so that the far plane still passes through the far
    /// corner of the frustum on the plane's side. The clip w, which the materials read as the pixel's depth, does not change.
    /// </summary>
    public static class SceneryMirrorProjection
    {
        /// <summary>
        /// The plane is (normal, -distance) in the space the view starts from, the kept side in front of it.
        /// </summary>
        public static Matrix CreateClippedProjection(Matrix Projection, Matrix View, Vector4 Plane)
        {
            Vector4 ViewPlane = Vector4.Transform(Plane, Matrix.Transpose(Matrix.Invert(View)));
            Vector4 FarCorner = Vector4.Transform(new Vector4(Math.Sign(ViewPlane.X), Math.Sign(ViewPlane.Y), 1f, 1f), Matrix.Invert(Projection));
            Vector4 ClipW = new Vector4(Projection.M14, Projection.M24, Projection.M34, Projection.M44);
            Vector4 ClipZ = ViewPlane * (Vector4.Dot(ClipW, FarCorner) / Vector4.Dot(ViewPlane, FarCorner));
            Matrix ClippedProjection = Projection;
            ClippedProjection.M13 = ClipZ.X;
            ClippedProjection.M23 = ClipZ.Y;
            ClippedProjection.M33 = ClipZ.Z;
            ClippedProjection.M43 = ClipZ.W;
            return ClippedProjection;
        }
    }
}
