using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.AnimationScreen
{
    /// <summary>
    /// Perspective camera looking at the scene origin, with its image centered on a point of the canvas.
    /// </summary>
    public static class CanvasCamera
    {
        private const float NearPlane = 1;
        private const float FarPlane = 12000;

        public static Matrix GetView(float CameraDistance)
        {
            return Matrix.CreateLookAt(new Vector3(0, 0, CameraDistance), Vector3.Zero, Vector3.Up);
        }

        /// <summary>
        /// CanvasScale is the number of canvas pixels covered by one unit at the scene origin.
        /// </summary>
        public static Matrix GetProjection(float CanvasScale, float CameraDistance, Vector2 ImageCenter, Matrix Transform, Viewport Viewport)
        {
            float HalfUnit = NearPlane / CameraDistance;
            Matrix Perspective = Matrix.CreatePerspectiveOffCenter(-HalfUnit, HalfUnit, -HalfUnit, HalfUnit, NearPlane, FarPlane);
            Matrix Canvas = Matrix.CreateScale(CanvasScale, -CanvasScale, 1) * Matrix.CreateTranslation(ImageCenter.X, ImageCenter.Y, 0) * Transform;

            // Back to clip space without the orthographic depth range, which would squeeze the perspective depth into a few buffer steps.
            Matrix CanvasToClip = Matrix.CreateScale(2f / Viewport.Width, -2f / Viewport.Height, 1) * Matrix.CreateTranslation(-1, 1, 0);
            return Perspective * Canvas * CanvasToClip;
        }
    }
}
