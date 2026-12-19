using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Draws shape meshes lit and see-through, for the weapon effects that show what is in them.
    /// It writes no depth, so what is behind a shape still shows, and it draws each shape's inner faces before its outer ones,
    /// so the effect still shows from inside.
    /// </summary>
    public class TranslucentShapeDrawer
    {
        /// <summary>
        /// Share of the color a shape gives off by itself, so its side away from the lights does not go black.
        /// </summary>
        private const float EmissiveShare = 0.35f;

        private readonly GraphicsDevice ShapeGraphicsDevice;
        private readonly BasicEffect ShapeEffect;
        private BlendState PreviousBlendState;
        private DepthStencilState PreviousDepthStencilState;
        private RasterizerState PreviousRasterizerState;

        public TranslucentShapeDrawer(GraphicsDevice ShapeGraphicsDevice)
        {
            this.ShapeGraphicsDevice = ShapeGraphicsDevice;

            ShapeEffect = new BasicEffect(ShapeGraphicsDevice);
            ShapeEffect.EnableDefaultLighting();
            ShapeEffect.PreferPerPixelLighting = true;
        }

        /// <summary>
        /// Sets the device up for see-through drawing. End puts its previous states back.
        /// </summary>
        public void Begin(Matrix View, Matrix Projection)
        {
            PreviousBlendState = ShapeGraphicsDevice.BlendState;
            PreviousDepthStencilState = ShapeGraphicsDevice.DepthStencilState;
            PreviousRasterizerState = ShapeGraphicsDevice.RasterizerState;

            ShapeEffect.View = View;
            ShapeEffect.Projection = Projection;
            ShapeGraphicsDevice.BlendState = BlendState.AlphaBlend;
            ShapeGraphicsDevice.DepthStencilState = DepthStencilState.DepthRead;
        }

        /// <summary>
        /// Draws the unit shape placed by the world matrix. Opacity runs from 0, unseen, to 1, solid.
        /// </summary>
        public void Draw(ShapeMesh Shape, Matrix World, Color ShapeColor, float Opacity)
        {
            Vector3 ColorVector = LinearColor.FromDisplay(ShapeColor.ToVector3());
            ShapeEffect.World = World;
            ShapeEffect.DiffuseColor = ColorVector;
            ShapeEffect.EmissiveColor = ColorVector * EmissiveShare;
            ShapeEffect.Alpha = Opacity;
            ShapeEffect.CurrentTechnique.Passes[0].Apply();

            ShapeGraphicsDevice.RasterizerState = RasterizerState.CullClockwise;
            Shape.DrawFaces(ShapeGraphicsDevice);
            ShapeGraphicsDevice.RasterizerState = RasterizerState.CullCounterClockwise;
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
