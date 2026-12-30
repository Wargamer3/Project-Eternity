using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// The camera an effect is seen by, and how the effect turns to it.
    /// </summary>
    public sealed class StageVfxView
    {
        // Camera: turned like it. Upright: standing, turned like it. Eye: toward it from its own place. UprightEye: standing, toward it from its own place.
        // OwnAxis: turned around its own height until it is toward it, as a ray of light. Lens: turned like the camera, and as big on the picture wherever it is:
        // its size counts in halves of the picture. OnCamera: it goes where the camera goes, and its place counts from it.
        public enum Facings { None, Camera, Upright, Eye, UprightEye, OwnAxis, Lens, OnCamera }

        // The game draws a spark one pixel wide in a picture of this height.
        private const float SparkPictureHeight = 720;

        private Matrix CameraTurn;
        private float PixelSize;
        // Half of what the camera sees one metre in front of it.
        private Vector3 HalfPicture;

        public Matrix ViewProjection { get; private set; }
        public Vector3 CameraPosition { get; private set; }

        /// <summary>
        /// Where the camera stands, for what goes with it.
        /// </summary>
        public Matrix CameraWorld { get; private set; }

        public void Read(Matrix View, Matrix Projection)
        {
            CameraWorld = Matrix.Invert(View);
            CameraTurn = CameraWorld;
            CameraPosition = CameraTurn.Translation;
            CameraTurn.Translation = Vector3.Zero;
            ViewProjection = View * Projection;
            PixelSize = 2 / (Projection.M22 * SparkPictureHeight);
            HalfPicture = new Vector3(1 / Projection.M11, 1 / Projection.M22, 1);
        }

        /// <summary>
        /// The turn that shows the front of something to the camera from its place in the scene.
        /// </summary>
        public Matrix GetTurn(Facings Facing, Vector3 Position)
        {
            Vector3 Front;
            switch (Facing)
            {
                case Facings.Camera:
                    return CameraTurn;

                case Facings.Lens:
                    return Matrix.CreateScale(HalfPicture * Vector3.Dot(Position - CameraPosition, CameraTurn.Forward)) * CameraTurn;

                case Facings.Eye:
                    Front = CameraPosition - Position;
                    break;

                case Facings.UprightEye:
                    Front = CameraPosition - Position;
                    Front.Y = 0;
                    break;

                default:
                    Front = CameraTurn.Backward;
                    Front.Y = 0;
                    break;
            }

            if (Front.LengthSquared() < 0.000001f)
            {
                return CameraTurn;
            }

            return Matrix.CreateWorld(Vector3.Zero, -Front, Vector3.Up);
        }

        /// <summary>
        /// The turn that keeps the height of something along an axis, and shows as much of its front as possible to the camera.
        /// </summary>
        public Matrix GetTurnAround(Vector3 Axis, Vector3 Position)
        {
            Vector3 Up = Vector3.Normalize(Axis);
            Vector3 Right = Vector3.Cross(Up, CameraPosition - Position);
            if (Right.LengthSquared() < 0.000001f)
            {
                return CameraTurn;
            }

            Matrix Turn = Matrix.Identity;
            Turn.Right = Vector3.Normalize(Right);
            Turn.Up = Up;
            Turn.Backward = Vector3.Cross(Turn.Right, Up);
            return Turn;
        }

        /// <summary>
        /// How wide the thinnest line is at a place of the scene.
        /// </summary>
        public float GetPixelSize(Vector3 Position)
        {
            return PixelSize * Vector4.Transform(Position, ViewProjection).W;
        }

        /// <summary>
        /// Where a place of the scene is on the screen, from -1 to 1. False when it is behind the camera.
        /// </summary>
        public bool TryGetScreenPlace(Vector3 Position, out Vector2 ScreenPlace)
        {
            Vector4 Projected = Vector4.Transform(Position, ViewProjection);
            ScreenPlace = Vector2.Zero;
            if (Projected.W <= 0)
            {
                return false;
            }

            ScreenPlace = new Vector2(Projected.X, Projected.Y) / Projected.W;
            return true;
        }
    }
}
