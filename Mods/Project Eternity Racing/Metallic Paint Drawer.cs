using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Draws the painted parts of a ship with a metallic paint, as the original's paint material: the paint darkens as the surface turns from the camera,
    /// and each light adds a highlight of the paint's color, scaled by the paint's metallic multiplier and narrowed by its exponent.
    /// It uses the default lights of the solid shape drawer, so the metallic parts sit in the same light as the others.
    /// </summary>
    public class MetallicPaintDrawer
    {
        /// <summary>
        /// Share of the color a part gives off by itself, as the solid shape drawer's.
        /// </summary>
        private const float EmissiveShare = 0.2f;

        private readonly GraphicsDevice PaintGraphicsDevice;
        private readonly Effect PaintEffect;
        private Matrix View;
        private Matrix Projection;
        private BlendState PreviousBlendState;
        private DepthStencilState PreviousDepthStencilState;
        private RasterizerState PreviousRasterizerState;

        public MetallicPaintDrawer(GraphicsDevice PaintGraphicsDevice, Effect PaintEffect)
        {
            this.PaintGraphicsDevice = PaintGraphicsDevice;
            this.PaintEffect = PaintEffect;

            BasicEffect DefaultLighting = new BasicEffect(PaintGraphicsDevice);
            DefaultLighting.EnableDefaultLighting();
            PaintEffect.Parameters["AmbientLightColor"].SetValue(DefaultLighting.AmbientLightColor);
            PaintEffect.Parameters["Light0Direction"].SetValue(DefaultLighting.DirectionalLight0.Direction);
            PaintEffect.Parameters["Light0DiffuseColor"].SetValue(DefaultLighting.DirectionalLight0.DiffuseColor);
            PaintEffect.Parameters["Light1Direction"].SetValue(DefaultLighting.DirectionalLight1.Direction);
            PaintEffect.Parameters["Light1DiffuseColor"].SetValue(DefaultLighting.DirectionalLight1.DiffuseColor);
            PaintEffect.Parameters["Light2Direction"].SetValue(DefaultLighting.DirectionalLight2.Direction);
            PaintEffect.Parameters["Light2DiffuseColor"].SetValue(DefaultLighting.DirectionalLight2.DiffuseColor);
            PaintEffect.Parameters["EmissiveShare"].SetValue(EmissiveShare);
            DefaultLighting.Dispose();
        }

        /// <summary>
        /// Sets the device up for opaque drawing with depth, with the paint's metallic settings. End puts its previous states back.
        /// </summary>
        public void Begin(Matrix View, Matrix Projection, ShipPaint Paint)
        {
            PreviousBlendState = PaintGraphicsDevice.BlendState;
            PreviousDepthStencilState = PaintGraphicsDevice.DepthStencilState;
            PreviousRasterizerState = PaintGraphicsDevice.RasterizerState;

            this.View = View;
            this.Projection = Projection;
            PaintEffect.Parameters["CameraPosition"].SetValue(Matrix.Invert(View).Translation);
            PaintEffect.Parameters["MetallicMultiplier"].SetValue(Paint.MetallicMultiplier);
            PaintEffect.Parameters["MetallicExponent"].SetValue(Paint.MetallicExponent);
            PaintGraphicsDevice.BlendState = BlendState.Opaque;
            PaintGraphicsDevice.DepthStencilState = DepthStencilState.Default;
            PaintGraphicsDevice.RasterizerState = RasterizerState.CullCounterClockwise;
        }

        /// <summary>
        /// Draws the unit shape placed by the world matrix in the part's color.
        /// The matrices are multiplied in the basic effect's order, so the decal drawer finds the same depth.
        /// </summary>
        public void Draw(ShapeMesh Shape, Matrix World, Color PartColor)
        {
            Matrix WorldView = World * View;
            PaintEffect.Parameters["World"].SetValue(World);
            PaintEffect.Parameters["WorldViewProjection"].SetValue(WorldView * Projection);
            PaintEffect.Parameters["WorldInverseTranspose"].SetValue(Matrix.Transpose(Matrix.Invert(World)));
            PaintEffect.Parameters["PaintColor"].SetValue(LinearColor.FromDisplay(PartColor.ToVector3()));
            PaintEffect.CurrentTechnique.Passes[0].Apply();

            Shape.DrawFaces(PaintGraphicsDevice);
        }

        public void End()
        {
            PaintGraphicsDevice.BlendState = PreviousBlendState;
            PaintGraphicsDevice.DepthStencilState = PreviousDepthStencilState;
            PaintGraphicsDevice.RasterizerState = PreviousRasterizerState;
        }
    }
}
