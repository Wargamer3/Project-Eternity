using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Shows the world through the lens of a scene's camera, tilted as it is.
    /// </summary>
    public sealed class SceneViewCamera : Camera3D
    {
        // The walls between a camera and its target are left out of the picture. The target stays right in front of the lens: a scene shows every wall.
        private const float TargetDistance = 3f;

        public SceneViewCamera(GraphicsDevice g, Matrix View, Matrix Projection)
            : base(g, 2f * MathF.Atan(1f / Projection.M22), DefaultNearPlane, DefaultFarPlane)
        {
            this.View = View;
            this.Projection = Projection;
            CameraRotation = Matrix.Invert(View);
            CameraPosition3D = WorldAnchor.Absolute(CameraRotation.Translation);
            CameraRotation.Translation = Vector3.Zero;
            LookAtTarget = CameraPosition3D + CameraRotation.Forward * TargetDistance;
        }

        public override void Update(GameTime gameTime)
        {
        }
    }
}
