using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>The camera of the Map Change Switch: it moves onto the turning part of the board, then back to the board's camera.</summary>
    public sealed class MapChangeSwitchCamera
    {
        private readonly SorcererStreetMap Map;
        private readonly Camera3D Camera;
        // Where the board's camera was looking when the switch started.
        public readonly Vector3 StartTarget;
        private readonly Vector3 Offset;

        public MapChangeSwitchCamera(SorcererStreetMap Map)
        {
            this.Map = Map;
            StartTarget = Map.Camera3D.LookAtTarget;
            Offset = Map.Camera3D.CameraPosition3D - StartTarget;
            Camera = new DefaultCamera(GameScreen.GraphicsDevice);
            Camera.Projection = Map.Camera3D.Projection;
            Camera.CameraRotation = Map.Camera3D.CameraRotation;
            LookAt(StartTarget);
            Map.Camera3DOverride = Camera;
        }

        public void LookAt(Vector3 CameraTarget)
        {
            Camera.LookAtTarget = CameraTarget;
            Camera.CameraPosition3D = CameraTarget + Offset;
            Camera.View = Matrix.CreateLookAt(Camera.CameraPosition3D, CameraTarget, Vector3.Up);
        }

        public void Release()
        {
            if (Map.Camera3DOverride == Camera)
            {
                Map.Camera3DOverride = null;
            }
        }
    }
}
