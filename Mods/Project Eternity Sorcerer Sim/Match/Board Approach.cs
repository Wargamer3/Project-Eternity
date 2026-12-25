using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// The way the camera goes when a match starts, from where the player saw the world to where the board is played.
    /// </summary>
    public sealed class BoardApproach
    {
        private const float DurationInSeconds = 1.8f;

        // In the space of the board.
        private readonly Vector3 StartPosition;
        private readonly Quaternion StartRotation;
        private readonly float StartFieldOfView;
        private float ElapsedSeconds;

        // Between WorldAnchor.Push and Pop of the view that the camera of the world drew last.
        public BoardApproach(Camera3D WorldCamera, BoardPlace Place, float Scale)
        {
            Matrix WorldPose = Matrix.Invert(WorldCamera.View);
            StartPosition = (WorldPose.Translation - Place.GetDrawnCorner()) / Scale;
            StartRotation = Quaternion.CreateFromRotationMatrix(WorldPose);
            StartFieldOfView = WorldCamera.FieldOfView;
            ElapsedSeconds = 0f;
        }

        public void Update(GameTime gameTime)
        {
            ElapsedSeconds += (float)gameTime.ElapsedGameTime.TotalSeconds;
        }

        public bool IsOver()
        {
            return ElapsedSeconds >= DurationInSeconds;
        }

        // The camera of this moment, on its way to the one of the board.
        public Camera3D GetCamera(GraphicsDevice Device, Camera3D BoardCamera)
        {
            if (ElapsedSeconds == 0f)
            {
                // The camera of a board has no view before its first update.
                return CreateCamera(Device, BoardCamera, StartPosition, StartRotation, StartFieldOfView);
            }

            float Progress = MathHelper.SmoothStep(0f, 1f, ElapsedSeconds / DurationInSeconds);
            Matrix BoardPose = Matrix.Invert(BoardCamera.View);
            // Straight up at first: the player often stands close to a wall that the camera would go through.
            Vector3 PositionAbove = new Vector3(StartPosition.X, MathHelper.Max(StartPosition.Y, BoardPose.Translation.Y), StartPosition.Z);
            Vector3 Position = Vector3.Lerp(Vector3.Lerp(StartPosition, PositionAbove, Progress), Vector3.Lerp(PositionAbove, BoardPose.Translation, Progress), Progress);
            Quaternion Rotation = Quaternion.Slerp(StartRotation, Quaternion.CreateFromRotationMatrix(BoardPose), Progress);
            float FieldOfView = MathHelper.Lerp(StartFieldOfView, BoardCamera.FieldOfView, Progress);
            return CreateCamera(Device, BoardCamera, Position, Rotation, FieldOfView);
        }

        private static Camera3D CreateCamera(GraphicsDevice Device, Camera3D BoardCamera, Vector3 Position, Quaternion Rotation, float FieldOfView)
        {
            Camera3D ApproachCamera = new DefaultCamera(Device, FieldOfView, BoardCamera.NearPlane, BoardCamera.FarPlane);
            ApproachCamera.CameraPosition3D = Position;
            ApproachCamera.View = Matrix.Invert(Matrix.CreateFromQuaternion(Rotation) * Matrix.CreateTranslation(Position));
            return ApproachCamera;
        }
    }
}
