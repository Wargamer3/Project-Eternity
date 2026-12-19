using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Draws the ships' view depth into the scene depth the scenery wrote, as the original's ships write the scene depth with their color,
    /// so that the depth of field and the scenery's blended materials that read it find the ships where they are drawn.
    /// The scene depth has no depth buffer of its own: a Min blend keeps the nearest of a ship's depth and of what the scene depth holds,
    /// which leaves out what the scenery hides. Begin binds the scene depth alone with the drawer's states; End binds the scene's target back
    /// and puts the previous states back.
    /// </summary>
    public class ShipSceneDepthDrawer
    {
        public const string DepthShaderPath = "Shaders/Racing Ship Depth";

        private static readonly BlendState NearestDepth = new BlendState()
        {
            ColorBlendFunction = BlendFunction.Min,
            ColorSourceBlend = Blend.One,
            ColorDestinationBlend = Blend.One,
            AlphaBlendFunction = BlendFunction.Min,
            AlphaSourceBlend = Blend.One,
            AlphaDestinationBlend = Blend.One,
        };

        private readonly GraphicsDevice DepthGraphicsDevice;
        private readonly Effect DepthEffect;
        private readonly EffectParameter WorldParameter;
        private readonly EffectParameter ViewProjectionParameter;
        private readonly EffectParameter SceneryDepthScaleParameter;
        private Matrix View;
        private Matrix Projection;
        private BlendState PreviousBlendState;
        private DepthStencilState PreviousDepthStencilState;
        private RasterizerState PreviousRasterizerState;

        public ShipSceneDepthDrawer(GraphicsDevice DepthGraphicsDevice, Effect DepthEffect)
        {
            this.DepthGraphicsDevice = DepthGraphicsDevice;
            this.DepthEffect = DepthEffect;
            WorldParameter = DepthEffect.Parameters["World"];
            ViewProjectionParameter = DepthEffect.Parameters["ViewProjection"];
            SceneryDepthScaleParameter = DepthEffect.Parameters["SceneryDepthScale"];
        }

        /// <param name="SceneryDepthScale">The scenery's units per world unit, which the scene depth is in.</param>
        public void Begin(RenderTarget2D SceneDepthTarget, Matrix View, Matrix Projection, float SceneryDepthScale)
        {
            this.View = View;
            this.Projection = Projection;
            PreviousBlendState = DepthGraphicsDevice.BlendState;
            PreviousDepthStencilState = DepthGraphicsDevice.DepthStencilState;
            PreviousRasterizerState = DepthGraphicsDevice.RasterizerState;
            DepthGraphicsDevice.SetRenderTarget(SceneDepthTarget);
            DepthGraphicsDevice.BlendState = NearestDepth;
            DepthGraphicsDevice.DepthStencilState = DepthStencilState.None;
            DepthGraphicsDevice.RasterizerState = RasterizerState.CullNone;
            ViewProjectionParameter.SetValue(View * Projection);
            SceneryDepthScaleParameter.SetValue(SceneryDepthScale);
        }

        /// <summary>
        /// Draws a model part's opaque triangles at its placement in the world, through ShipPartModel's depth.
        /// </summary>
        public void DrawModel(GltfModel PartModel, Matrix PartToWorld)
        {
            PartModel.DrawDepth(DepthEffect, View, Projection, PartToWorld);
        }

        public void DrawShape(ShapeMesh Shape, Matrix World)
        {
            WorldParameter.SetValue(World);
            DepthEffect.CurrentTechnique.Passes[0].Apply();
            Shape.DrawFaces(DepthGraphicsDevice);
        }

        public void End(RenderTarget2D SceneTarget)
        {
            DepthGraphicsDevice.SetRenderTarget(SceneTarget);
            DepthGraphicsDevice.BlendState = PreviousBlendState;
            DepthGraphicsDevice.DepthStencilState = PreviousDepthStencilState;
            DepthGraphicsDevice.RasterizerState = PreviousRasterizerState;
        }
    }
}
