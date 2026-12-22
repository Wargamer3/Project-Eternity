using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// The outline of a scene's camera seen from the free view: a pyramid with the camera at its tip, open on what it films,
    /// a triangle on its upper side and a line to its target.
    /// </summary>
    public sealed class SceneCameraOutline
    {
        // The pyramid keeps about the same size on screen however far the camera is.
        private const float ScreenSize = 0.12f;
        public readonly SceneLineView Lines;

        public SceneCameraOutline(Rectangle Canvas, Matrix View, Matrix Projection, SceneCameraPose CameraPose, Matrix CameraView)
        {
            Lines = new SceneLineView(Canvas, View, Projection);
            float TargetDistance = Vector3.Distance(CameraPose.Position, CameraPose.Target);
            float ViewDistance = Vector3.Distance(Matrix.Invert(View).Translation, CameraPose.Position);
            // Looking from the camera itself, its outline would cover the picture.
            if (ViewDistance < TargetDistance * 0.01f)
            {
                return;
            }

            float Depth = ViewDistance * ScreenSize;
            if (TargetDistance > 0)
            {
                Depth = Math.Min(Depth, TargetDistance);
            }

            float HalfHeight = Depth * Convert.ToSingle(Math.Tan(MathHelper.ToRadians(Math.Clamp(CameraPose.FieldOfView, 10, 120)) / 2));
            float HalfWidth = HalfHeight * Canvas.Width / Canvas.Height;
            Matrix CameraWorld = Matrix.Invert(CameraView);
            Vector3 Eye = CameraWorld.Translation;
            Vector3 UpperLeft = Vector3.Transform(new Vector3(-HalfWidth, HalfHeight, -Depth), CameraWorld);
            Vector3 UpperRight = Vector3.Transform(new Vector3(HalfWidth, HalfHeight, -Depth), CameraWorld);
            Vector3 LowerLeft = Vector3.Transform(new Vector3(-HalfWidth, -HalfHeight, -Depth), CameraWorld);
            Vector3 LowerRight = Vector3.Transform(new Vector3(HalfWidth, -HalfHeight, -Depth), CameraWorld);
            Lines.AddLine(Eye, UpperLeft);
            Lines.AddLine(Eye, UpperRight);
            Lines.AddLine(Eye, LowerLeft);
            Lines.AddLine(Eye, LowerRight);
            Lines.AddLine(UpperLeft, UpperRight);
            Lines.AddLine(UpperRight, LowerRight);
            Lines.AddLine(LowerRight, LowerLeft);
            Lines.AddLine(LowerLeft, UpperLeft);
            Vector3 Top = Vector3.Transform(new Vector3(0, HalfHeight * 1.6f, -Depth), CameraWorld);
            Lines.AddLine(Vector3.Lerp(UpperLeft, UpperRight, 0.3f), Top);
            Lines.AddLine(Vector3.Lerp(UpperLeft, UpperRight, 0.7f), Top);
            Lines.AddLine(Eye, CameraPose.Target);
        }
    }
}
