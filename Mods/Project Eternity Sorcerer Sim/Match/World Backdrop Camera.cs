using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// Sees in the world exactly what the camera of a board sees around the board.
    /// </summary>
    public sealed class WorldBackdropCamera : Camera3D
    {
        // BoardCenter: in the space of the world. Scale: the length of the world that a unit of the board covers. Depths then agree between the two cameras.
        // Between WorldAnchor.Push and Pop of the view that is drawn.
        public WorldBackdropCamera(GraphicsDevice Device, Camera3D BoardCamera, BoardPlace Place, Vector3 BoardCenter, float Scale)
            : base(Device, GetFieldOfView(BoardCamera.Projection), GetNearPlane(BoardCamera.Projection) * Scale, GetFarPlane(BoardCamera.Projection) * Scale)
        {
            Projection = BoardCamera.Projection;
            Projection.M43 *= Scale;
            Matrix ScaledView = BoardCamera.View;
            ScaledView.Translation *= Scale;
            View = Matrix.CreateTranslation(-Place.GetDrawnCorner()) * ScaledView;
            CameraPosition3D = WorldAnchor.Absolute(Matrix.Invert(View).Translation);
            LookAtTarget = BoardCenter;
        }

        public override void Update(GameTime gameTime)
        {
        }

        // The overview of a board takes the projection of another camera and keeps its own default angle, so only the projection tells what is seen.
        private static float GetFieldOfView(Matrix BoardProjection)
        {
            return 2f * MathF.Atan(1f / BoardProjection.M22);
        }

        private static float GetNearPlane(Matrix BoardProjection)
        {
            return BoardProjection.M43 / BoardProjection.M33;
        }

        private static float GetFarPlane(Matrix BoardProjection)
        {
            return BoardProjection.M43 / (BoardProjection.M33 + 1f);
        }
    }
}
