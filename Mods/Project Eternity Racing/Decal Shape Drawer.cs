using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Draws a decal over shape meshes already drawn by the solid shape drawer, lit the same way.
    /// The decal blends over the paint by its alpha, and passes the depth test where it lies on the same triangles.
    /// </summary>
    public class DecalShapeDrawer
    {
        /// <summary>
        /// Share of the color a shape gives off by itself, as the solid shape drawer's.
        /// </summary>
        private const float EmissiveShare = 0.2f;

        private readonly GraphicsDevice DecalGraphicsDevice;
        private readonly BasicEffect DecalEffect;
        private BlendState PreviousBlendState;
        private DepthStencilState PreviousDepthStencilState;
        private RasterizerState PreviousRasterizerState;
        private SamplerState PreviousSamplerState;

        public DecalShapeDrawer(GraphicsDevice DecalGraphicsDevice)
        {
            this.DecalGraphicsDevice = DecalGraphicsDevice;

            DecalEffect = new BasicEffect(DecalGraphicsDevice);
            DecalEffect.EnableDefaultLighting();
            DecalEffect.PreferPerPixelLighting = true;
            DecalEffect.TextureEnabled = true;
        }

        /// <summary>
        /// Sets the device up to blend the decal over what is drawn, reading the depth without writing it. End puts its previous states back.
        /// </summary>
        public void Begin(Matrix View, Matrix Projection, Texture2D DecalTexture)
        {
            PreviousBlendState = DecalGraphicsDevice.BlendState;
            PreviousDepthStencilState = DecalGraphicsDevice.DepthStencilState;
            PreviousRasterizerState = DecalGraphicsDevice.RasterizerState;
            PreviousSamplerState = DecalGraphicsDevice.SamplerStates[0];

            DecalEffect.View = View;
            DecalEffect.Projection = Projection;
            DecalEffect.Texture = DecalTexture;
            DecalGraphicsDevice.BlendState = BlendState.AlphaBlend;
            DecalGraphicsDevice.DepthStencilState = DepthStencilState.DepthRead;
            DecalGraphicsDevice.RasterizerState = RasterizerState.CullCounterClockwise;
            DecalGraphicsDevice.SamplerStates[0] = SamplerState.LinearClamp;
        }

        /// <summary>
        /// Draws the decal mesh placed by the world matrix, darkened to the brightness of the paint under it.
        /// </summary>
        public void Draw(ShapeMesh DecalShape, Matrix World, float Brightness)
        {
            DecalEffect.World = World;
            float LinearBrightness = LinearColor.FromDisplay(Brightness);
            DecalEffect.DiffuseColor = new Vector3(LinearBrightness);
            DecalEffect.EmissiveColor = new Vector3(LinearBrightness * EmissiveShare);
            DecalEffect.CurrentTechnique.Passes[0].Apply();

            DecalShape.DrawFaces(DecalGraphicsDevice);
        }

        public void End()
        {
            DecalGraphicsDevice.BlendState = PreviousBlendState;
            DecalGraphicsDevice.DepthStencilState = PreviousDepthStencilState;
            DecalGraphicsDevice.RasterizerState = PreviousRasterizerState;
            DecalGraphicsDevice.SamplerStates[0] = PreviousSamplerState;
        }
    }
}
