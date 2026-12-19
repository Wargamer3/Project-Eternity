using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Draws shape meshes lit and opaque, for the weapons' projectiles.
    /// </summary>
    public class SolidShapeDrawer
    {
        /// <summary>
        /// Share of the color a shape gives off by itself, so its side away from the lights does not go black.
        /// </summary>
        private const float EmissiveShare = 0.2f;

        private readonly GraphicsDevice ShapeGraphicsDevice;
        private readonly BasicEffect ShapeEffect;
        private BlendState PreviousBlendState;
        private DepthStencilState PreviousDepthStencilState;
        private RasterizerState PreviousRasterizerState;

        public SolidShapeDrawer(GraphicsDevice ShapeGraphicsDevice)
        {
            this.ShapeGraphicsDevice = ShapeGraphicsDevice;

            ShapeEffect = new BasicEffect(ShapeGraphicsDevice);
            ShapeEffect.EnableDefaultLighting();
            ShapeEffect.PreferPerPixelLighting = true;
        }

        /// <summary>
        /// Sets the device up for opaque drawing with depth. End puts its previous states back.
        /// </summary>
        public void Begin(Matrix View, Matrix Projection)
        {
            PreviousBlendState = ShapeGraphicsDevice.BlendState;
            PreviousDepthStencilState = ShapeGraphicsDevice.DepthStencilState;
            PreviousRasterizerState = ShapeGraphicsDevice.RasterizerState;

            ShapeEffect.View = View;
            ShapeEffect.Projection = Projection;
            ShapeGraphicsDevice.BlendState = BlendState.Opaque;
            ShapeGraphicsDevice.DepthStencilState = DepthStencilState.Default;
            ShapeGraphicsDevice.RasterizerState = RasterizerState.CullCounterClockwise;
        }

        /// <summary>
        /// Draws the unit shape placed by the world matrix.
        /// </summary>
        public void Draw(ShapeMesh Shape, Matrix World, Color ShapeColor)
        {
            Vector3 ColorVector = LinearColor.FromDisplay(ShapeColor.ToVector3());
            ShapeEffect.World = World;
            ShapeEffect.DiffuseColor = ColorVector;
            ShapeEffect.EmissiveColor = ColorVector * EmissiveShare;
            ShapeEffect.CurrentTechnique.Passes[0].Apply();

            Shape.DrawFaces(ShapeGraphicsDevice);
        }

        public void End()
        {
            ShapeGraphicsDevice.BlendState = PreviousBlendState;
            ShapeGraphicsDevice.DepthStencilState = PreviousDepthStencilState;
            ShapeGraphicsDevice.RasterizerState = PreviousRasterizerState;
        }
    }
}
