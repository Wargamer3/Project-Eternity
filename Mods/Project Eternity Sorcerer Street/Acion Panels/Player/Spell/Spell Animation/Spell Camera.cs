using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SpellCamera
    {
        private readonly Camera3D Camera;
        public readonly Vector3 StartTarget;
        public readonly Vector3 SpellTarget;
        private readonly Vector3 Offset;
        private readonly float DistanceChange;

        public SpellCamera(SorcererStreetMap Map, Vector3 SpellTarget, float DistanceChange)
        {
            this.DistanceChange = DistanceChange;
            this.SpellTarget = SpellTarget;

            Camera3D BoardCamera = Map.Camera3D;
            if (Map.Camera3DOverride != null)
            {
                BoardCamera = Map.Camera3DOverride;
            }
            StartTarget = BoardCamera.LookAtTarget;
            Offset = BoardCamera.CameraPosition3D - StartTarget;
            Camera = new DefaultCamera(GameScreen.GraphicsDevice);
            Camera.Projection = BoardCamera.Projection;
            Camera.CameraRotation = BoardCamera.CameraRotation;
            LookAt(StartTarget, 0);
            Map.Camera3DOverride = Camera;
        }

        public void LookAt(Vector3 CameraTarget, float ZoomProgress)
        {
            Camera.LookAtTarget = CameraTarget;
            Camera.CameraPosition3D = CameraTarget + Offset + Vector3.Normalize(Offset) * (DistanceChange * ZoomProgress);
            Camera.View = Matrix.CreateLookAt(Camera.CameraPosition3D, CameraTarget, Vector3.Up);
        }
    }
}
