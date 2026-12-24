using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.Core.Graphics
{
    /// <summary>
    /// Shows everything at the same scale whatever its distance.
    /// </summary>
    public class OrthographicCamera : Camera3D
    {
        private readonly float ViewHeight;

        /// <param name="ViewHeight">World height seen from the bottom to the top of the screen.</param>
        public OrthographicCamera(GraphicsDevice g, float ViewHeight, float NearPlane, float FarPlane)
            : base(g, DefaultFieldOfView, NearPlane, FarPlane)
        {
            this.ViewHeight = ViewHeight;
            SetAspectRatio(g.Viewport.Width / (float)g.Viewport.Height);
        }

        public override void Update(GameTime gameTime)
        {
        }

        public override void SetAspectRatio(float AspectRatio)
        {
            Projection = Matrix.CreateOrthographic(ViewHeight * AspectRatio, ViewHeight, NearPlane, FarPlane);
        }
    }
}
