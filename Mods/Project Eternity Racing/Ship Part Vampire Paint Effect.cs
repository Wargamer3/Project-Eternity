using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Draws the vampire's paint material as the original's VampirePaint_Mat, in place of the part's basic effect: a black paint that reflects
    /// the environment cube at grazing angles over pulsing veins, which gives way to glowing magma as the burn lowers the ship's vertex value,
    /// and the glow of the ship's effect layer. It takes the part's lights from that basic effect. The Fatal Inertia Explorer writes the material's
    /// textures in the Vampire Paint folder beside the ship types. The effect is shared by the parts, so each draw sets everything again.
    /// </summary>
    public class ShipPartVampirePaintEffect
    {
        public const string ShaderPath = "Shaders/Racing Vampire Paint";
        public const string TextureFolder = "Racing/Ships/Vampire Paint/";

        private readonly Effect VampireEffect;
        private readonly EffectParameter WorldParameter;
        private readonly EffectParameter WorldViewProjectionParameter;
        private readonly EffectParameter WorldInverseTransposeParameter;
        private readonly EffectParameter CameraPositionParameter;
        private readonly EffectParameter TimeParameter;
        private readonly EffectParameter VertexValueParameter;
        private readonly EffectParameter MagmaTextureParameter;
        private readonly EffectParameter VeinsTextureParameter;
        private readonly EffectParameter CloudTextureParameter;
        private readonly EffectParameter AmbientLightColorParameter;
        private readonly EffectParameter Light0DirectionParameter;
        private readonly EffectParameter Light0DiffuseColorParameter;
        private readonly EffectParameter Light1DirectionParameter;
        private readonly EffectParameter Light1DiffuseColorParameter;
        private readonly EffectParameter Light2DirectionParameter;
        private readonly EffectParameter Light2DiffuseColorParameter;
        private readonly EffectParameter EnvironmentTextureParameter;
        private readonly EffectParameter EnvironmentShareParameter;
        private readonly EffectParameter EffectLayerMap1Parameter;
        private readonly EffectParameter EffectLayerMap2Parameter;
        private readonly EffectParameter EffectLayerColorParameter;
        private readonly EffectParameter EffectLayerMapSharesParameter;
        private readonly Texture2D MagmaTexture;
        private readonly Texture2D VeinsTexture;
        private readonly Texture2D CloudTexture;
        /// <summary>
        /// The cube the paint reflects, set by the parts that draw the paint; null reflects nothing.
        /// </summary>
        public TextureCube Environment;
        /// <summary>
        /// The maps of the paint's glows, set by the parts that draw the paint; null shows no glow.
        /// </summary>
        public ShipEffectLayerMaps EffectLayerMaps;
        /// <summary>
        /// The glow the paint shows, its color times its fade; black shows none.
        /// </summary>
        public Vector3 EffectLayerColor;
        public string EffectLayerMap1;
        public string EffectLayerMap2;
        /// <summary>
        /// The ship's vertex value, 1 on a ship the burn has not lowered.
        /// </summary>
        public float VertexValue;
        /// <summary>
        /// The time the material's panners move its veins and its glow's maps by.
        /// </summary>
        public float Time;
        /// <summary>
        /// The last view the parts were drawn from and the camera's position in it.
        /// </summary>
        private Matrix CameraView;
        private Vector3 CameraPosition;

        public ShipPartVampirePaintEffect(ContentManager Content)
        {
            VampireEffect = Content.Load<Effect>(ShaderPath);
            WorldParameter = VampireEffect.Parameters["World"];
            WorldViewProjectionParameter = VampireEffect.Parameters["WorldViewProjection"];
            WorldInverseTransposeParameter = VampireEffect.Parameters["WorldInverseTranspose"];
            CameraPositionParameter = VampireEffect.Parameters["CameraPosition"];
            TimeParameter = VampireEffect.Parameters["Time"];
            VertexValueParameter = VampireEffect.Parameters["VertexValue"];
            MagmaTextureParameter = VampireEffect.Parameters["MagmaTexture"];
            VeinsTextureParameter = VampireEffect.Parameters["VeinsTexture"];
            CloudTextureParameter = VampireEffect.Parameters["CloudTexture"];
            AmbientLightColorParameter = VampireEffect.Parameters["AmbientLightColor"];
            Light0DirectionParameter = VampireEffect.Parameters["Light0Direction"];
            Light0DiffuseColorParameter = VampireEffect.Parameters["Light0DiffuseColor"];
            Light1DirectionParameter = VampireEffect.Parameters["Light1Direction"];
            Light1DiffuseColorParameter = VampireEffect.Parameters["Light1DiffuseColor"];
            Light2DirectionParameter = VampireEffect.Parameters["Light2Direction"];
            Light2DiffuseColorParameter = VampireEffect.Parameters["Light2DiffuseColor"];
            EnvironmentTextureParameter = VampireEffect.Parameters["EnvironmentTexture"];
            EnvironmentShareParameter = VampireEffect.Parameters["EnvironmentShare"];
            EffectLayerMap1Parameter = VampireEffect.Parameters["EffectLayerMap1"];
            EffectLayerMap2Parameter = VampireEffect.Parameters["EffectLayerMap2"];
            EffectLayerColorParameter = VampireEffect.Parameters["EffectLayerColor"];
            EffectLayerMapSharesParameter = VampireEffect.Parameters["EffectLayerMapShares"];
            MagmaTexture = Content.Load<Texture2D>(TextureFolder + "Magma_Tex");
            VeinsTexture = Content.Load<Texture2D>(TextureFolder + "VeinsNormalMap");
            CloudTexture = Content.Load<Texture2D>(TextureFolder + "RandomCloud_Tex");
            VertexValue = 1f;
            EffectLayerMap1 = "";
            EffectLayerMap2 = "";
            CameraView = new Matrix();
        }

        public EffectPassCollection GetPasses(BasicEffect PartEffect, Matrix World, Matrix View, Matrix Projection)
        {
            WorldParameter.SetValue(World);
            WorldViewProjectionParameter.SetValue(World * View * Projection);
            WorldInverseTransposeParameter.SetValue(Matrix.Transpose(Matrix.Invert(World)));
            CameraPositionParameter.SetValue(GetCameraPosition(View));
            TimeParameter.SetValue(Time);
            VertexValueParameter.SetValue(VertexValue);
            MagmaTextureParameter.SetValue(MagmaTexture);
            VeinsTextureParameter.SetValue(VeinsTexture);
            CloudTextureParameter.SetValue(CloudTexture);
            AmbientLightColorParameter.SetValue(PartEffect.AmbientLightColor);
            Light0DirectionParameter.SetValue(PartEffect.DirectionalLight0.Direction);
            Light0DiffuseColorParameter.SetValue(GetLightColor(PartEffect.DirectionalLight0));
            Light1DirectionParameter.SetValue(PartEffect.DirectionalLight1.Direction);
            Light1DiffuseColorParameter.SetValue(GetLightColor(PartEffect.DirectionalLight1));
            Light2DirectionParameter.SetValue(PartEffect.DirectionalLight2.Direction);
            Light2DiffuseColorParameter.SetValue(GetLightColor(PartEffect.DirectionalLight2));
            SetEnvironment();
            SetEffectLayer();

            return VampireEffect.CurrentTechnique.Passes;
        }

        private void SetEnvironment()
        {
            float EnvironmentShare = 0f;
            if (Environment != null)
            {
                EnvironmentShare = 1f;
                EnvironmentTextureParameter.SetValue(Environment);
            }

            EnvironmentShareParameter.SetValue(EnvironmentShare);
        }

        /// <summary>
        /// A map the folder lacks shows nothing of it.
        /// </summary>
        private void SetEffectLayer()
        {
            Texture2D Map1 = null;
            Texture2D Map2 = null;
            if (EffectLayerMaps != null)
            {
                Map1 = EffectLayerMaps.GetMap(EffectLayerMap1);
                Map2 = EffectLayerMaps.GetMap(EffectLayerMap2);
            }

            float Map1Share = 0f;
            if (Map1 != null)
            {
                Map1Share = 1f;
                EffectLayerMap1Parameter.SetValue(Map1);
            }

            float Map2Share = 0f;
            if (Map2 != null)
            {
                Map2Share = 1f;
                EffectLayerMap2Parameter.SetValue(Map2);
            }

            EffectLayerColorParameter.SetValue(EffectLayerColor);
            EffectLayerMapSharesParameter.SetValue(new Vector2(Map1Share, Map2Share));
        }

        /// <summary>
        /// The camera's position in the world, worked out again only when the view changes, as the parts of a ship are drawn from the same view.
        /// </summary>
        private Vector3 GetCameraPosition(Matrix View)
        {
            if (View != CameraView)
            {
                CameraView = View;
                CameraPosition = Matrix.Invert(View).Translation;
            }

            return CameraPosition;
        }

        private static Vector3 GetLightColor(DirectionalLight PartLight)
        {
            if (!PartLight.Enabled)
            {
                return Vector3.Zero;
            }

            return PartLight.DiffuseColor;
        }
    }
}
