using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Draws the paint material of a ship's model parts with the ship's metallic paint and decal, in place of the part's basic effect.
    /// It takes the part's texture and lights from that basic effect, so a part keeps the look of the other parts apart from its paint.
    /// The effect is shared by every ship that loads it, so each draw sets the whole paint again.
    /// With an environment cube, the paint reflects it at grazing angles as the original's MasterPaint_Mat does.
    /// It also draws a part's own paint, such as a canopy's glass, which keeps its color and has no decal.
    /// With the wear layers, the paint takes the ship's dirt, damage and crumpling by its wear color.
    /// With the effect layer maps, the ship's paint adds the glow its effect layer shows.
    /// The ship's paint may have two tones or a custom texture in place of its color; a part's own paint has neither.
    /// The effect lights in linear colours, as the original's material does: the palette's colours, picked for the display, are made linear,
    /// while a part's own paint already holds the material's linear colour. The tint and the lights are linear.
    /// </summary>
    public class ShipPartPaintEffect
    {
        /// <summary>
        /// MasterPaint_Mat's Fresnel bias for a paint that is not glass.
        /// </summary>
        public const float FresnelBias = 0.9f;
        /// <summary>
        /// MasterPaint_Mat's Fresnel bias for glass, which reflects more.
        /// </summary>
        public const float GlassFresnelBias = 0.98f;

        private readonly Effect PaintEffect;
        private readonly EffectParameter WorldParameter;
        private readonly EffectParameter WorldViewProjectionParameter;
        private readonly EffectParameter WorldInverseTransposeParameter;
        private readonly EffectParameter CameraPositionParameter;
        private readonly EffectParameter PaintColorParameter;
        private readonly EffectParameter DecalTintParameter;
        private readonly EffectParameter EmissiveColorParameter;
        private readonly EffectParameter PartTextureParameter;
        private readonly EffectParameter AmbientLightColorParameter;
        private readonly EffectParameter Light0DirectionParameter;
        private readonly EffectParameter Light0DiffuseColorParameter;
        private readonly EffectParameter Light1DirectionParameter;
        private readonly EffectParameter Light1DiffuseColorParameter;
        private readonly EffectParameter Light2DirectionParameter;
        private readonly EffectParameter Light2DiffuseColorParameter;
        private readonly EffectParameter CustomTextureParameter;
        private readonly EffectParameter CustomTextureScaleParameter;
        private readonly EffectParameter TwoToneShareParameter;
        private readonly EffectParameter PaintColor2Parameter;
        private readonly EffectParameter TwoToneExponentParameter;
        private readonly EffectParameter CustomTextureShareParameter;
        private readonly EffectParameter MetallicShareParameter;
        private readonly EffectParameter MetallicMultiplierParameter;
        private readonly EffectParameter MetallicExponentParameter;
        private readonly EffectParameter EnvironmentTextureParameter;
        private readonly EffectParameter EnvironmentShareParameter;
        private readonly EffectParameter FresnelBiasParameter;
        private readonly EffectParameter WearColorParameter;
        private readonly EffectParameter GlassShareParameter;
        private readonly EffectParameter DirtTextureParameter;
        private readonly EffectParameter DamageTextureParameter;
        private readonly EffectParameter DamageNormalTextureParameter;
        private readonly EffectParameter CrumpleTextureParameter;
        private readonly EffectParameter GlassDamageTextureParameter;
        private readonly EffectParameter GlassDamageNormalTextureParameter;
        private readonly EffectParameter EffectLayerMap1Parameter;
        private readonly EffectParameter EffectLayerMap2Parameter;
        private readonly EffectParameter EffectLayerColorParameter;
        private readonly EffectParameter EffectLayerMapSharesParameter;
        private readonly EffectParameter EffectLayerAnimationParameter;
        private readonly EffectParameter DecalOpacityParameter;
        private readonly EffectParameter DecalTextureParameter;
        private readonly EffectParameter DecalScaleParameter;
        private readonly EffectParameter DecalOffsetParameter;
        /// <summary>
        /// The ship types' environment cube, set by the parts that draw the paint; null reflects nothing.
        /// </summary>
        public TextureCube Environment;
        /// <summary>
        /// The wear layers, set by the parts that draw the paint; null leaves the paint clean.
        /// </summary>
        public ShipPartWear Wear;
        /// <summary>
        /// The ship's vertex colours, as ShipPartWear tells them; white is clean.
        /// </summary>
        public Vector3 WearColor;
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
        /// The time the paint pans the glow's maps by, the original's EffectAnimation.
        /// </summary>
        public float EffectLayerAnimation;
        private readonly ShipPaint Paint;
        /// <summary>
        /// Null when the paint has no decal or its texture is not built.
        /// </summary>
        private readonly Texture2D DecalTexture;
        /// <summary>
        /// Null when the paint has no custom texture or its texture is not built.
        /// </summary>
        private readonly Texture2D CustomTexture;
        /// <summary>
        /// The last view the parts were drawn from and the camera's position in it.
        /// </summary>
        private Matrix CameraView;
        private Vector3 CameraPosition;

        public ShipPartPaintEffect(Effect PaintEffect, ShipPaint Paint, Texture2D DecalTexture, Texture2D CustomTexture)
        {
            this.PaintEffect = PaintEffect;
            this.Paint = Paint;
            this.DecalTexture = DecalTexture;
            this.CustomTexture = CustomTexture;
            WearColor = Vector3.One;
            EffectLayerMap1 = "";
            EffectLayerMap2 = "";
            WorldParameter = PaintEffect.Parameters["World"];
            WorldViewProjectionParameter = PaintEffect.Parameters["WorldViewProjection"];
            WorldInverseTransposeParameter = PaintEffect.Parameters["WorldInverseTranspose"];
            CameraPositionParameter = PaintEffect.Parameters["CameraPosition"];
            PaintColorParameter = PaintEffect.Parameters["PaintColor"];
            DecalTintParameter = PaintEffect.Parameters["DecalTint"];
            EmissiveColorParameter = PaintEffect.Parameters["EmissiveColor"];
            PartTextureParameter = PaintEffect.Parameters["PartTexture"];
            AmbientLightColorParameter = PaintEffect.Parameters["AmbientLightColor"];
            Light0DirectionParameter = PaintEffect.Parameters["Light0Direction"];
            Light0DiffuseColorParameter = PaintEffect.Parameters["Light0DiffuseColor"];
            Light1DirectionParameter = PaintEffect.Parameters["Light1Direction"];
            Light1DiffuseColorParameter = PaintEffect.Parameters["Light1DiffuseColor"];
            Light2DirectionParameter = PaintEffect.Parameters["Light2Direction"];
            Light2DiffuseColorParameter = PaintEffect.Parameters["Light2DiffuseColor"];
            CustomTextureParameter = PaintEffect.Parameters["CustomTexture"];
            CustomTextureScaleParameter = PaintEffect.Parameters["CustomTextureScale"];
            TwoToneShareParameter = PaintEffect.Parameters["TwoToneShare"];
            PaintColor2Parameter = PaintEffect.Parameters["PaintColor2"];
            TwoToneExponentParameter = PaintEffect.Parameters["TwoToneExponent"];
            CustomTextureShareParameter = PaintEffect.Parameters["CustomTextureShare"];
            MetallicShareParameter = PaintEffect.Parameters["MetallicShare"];
            MetallicMultiplierParameter = PaintEffect.Parameters["MetallicMultiplier"];
            MetallicExponentParameter = PaintEffect.Parameters["MetallicExponent"];
            EnvironmentTextureParameter = PaintEffect.Parameters["EnvironmentTexture"];
            EnvironmentShareParameter = PaintEffect.Parameters["EnvironmentShare"];
            FresnelBiasParameter = PaintEffect.Parameters["FresnelBias"];
            WearColorParameter = PaintEffect.Parameters["WearColor"];
            GlassShareParameter = PaintEffect.Parameters["GlassShare"];
            DirtTextureParameter = PaintEffect.Parameters["DirtTexture"];
            DamageTextureParameter = PaintEffect.Parameters["DamageTexture"];
            DamageNormalTextureParameter = PaintEffect.Parameters["DamageNormalTexture"];
            CrumpleTextureParameter = PaintEffect.Parameters["CrumpleTexture"];
            GlassDamageTextureParameter = PaintEffect.Parameters["GlassDamageTexture"];
            GlassDamageNormalTextureParameter = PaintEffect.Parameters["GlassDamageNormalTexture"];
            EffectLayerMap1Parameter = PaintEffect.Parameters["EffectLayerMap1"];
            EffectLayerMap2Parameter = PaintEffect.Parameters["EffectLayerMap2"];
            EffectLayerColorParameter = PaintEffect.Parameters["EffectLayerColor"];
            EffectLayerMapSharesParameter = PaintEffect.Parameters["EffectLayerMapShares"];
            EffectLayerAnimationParameter = PaintEffect.Parameters["EffectLayerAnimation"];
            DecalOpacityParameter = PaintEffect.Parameters["DecalOpacity"];
            DecalTextureParameter = PaintEffect.Parameters["DecalTexture"];
            DecalScaleParameter = PaintEffect.Parameters["DecalScale"];
            DecalOffsetParameter = PaintEffect.Parameters["DecalOffset"];
            CameraView = new Matrix();
        }

        /// <summary>
        /// Sets the effect up for a part's paint material, whose basic effect already has the part's lights, at the world placement.
        /// The paint color is linear and already holds the tint; the decal, when the part takes it, is darkened by the tint alone.
        /// </summary>
        public EffectPassCollection GetPasses(BasicEffect PartEffect, Matrix World, Matrix View, Matrix Projection, Vector3 PaintColor, Vector3 Tint, bool HasDecal)
        {
            SetPart(PartEffect, World, View, Projection, PaintColor, Tint);
            SetTones(Paint.IsTwoTone, LinearColor.FromDisplay(Paint.GetBaseColor2().ToVector3()) * Tint, Paint.TwoToneExponent, CustomTexture);
            SetMetallic(Paint.IsMetallic, Paint.MetallicMultiplier, Paint.MetallicExponent);
            SetDecal(HasDecal);
            SetEnvironment(true, FresnelBias);
            SetWear(false);
            SetEffectLayer(true);

            return PaintEffect.CurrentTechnique.Passes;
        }

        /// <summary>
        /// Sets the effect up for a part's own paint, such as a canopy's glass, darkened by the tint.
        /// </summary>
        public EffectPassCollection GetFixedPasses(BasicEffect PartEffect, Matrix World, Matrix View, Matrix Projection, Vector3 Tint, ShipPartFixedPaint FixedPaint)
        {
            float PaintFresnelBias = FresnelBias;
            if (FixedPaint.IsGlass)
            {
                PaintFresnelBias = GlassFresnelBias;
            }

            SetPart(PartEffect, World, View, Projection, FixedPaint.Color * Tint, Tint);
            SetTones(false, Vector3.Zero, 1f, null);
            SetMetallic(FixedPaint.IsMetallic, FixedPaint.MetallicMultiplier, FixedPaint.MetallicExponent);
            SetDecal(false);
            SetEnvironment(FixedPaint.HasEnvironment, PaintFresnelBias);
            SetWear(FixedPaint.IsGlass);
            SetEffectLayer(false);

            return PaintEffect.CurrentTechnique.Passes;
        }

        private void SetPart(BasicEffect PartEffect, Matrix World, Matrix View, Matrix Projection, Vector3 PaintColor, Vector3 Tint)
        {
            WorldParameter.SetValue(World);
            WorldViewProjectionParameter.SetValue(World * View * Projection);
            WorldInverseTransposeParameter.SetValue(Matrix.Transpose(Matrix.Invert(World)));
            CameraPositionParameter.SetValue(GetCameraPosition(View));
            PaintColorParameter.SetValue(PaintColor);
            DecalTintParameter.SetValue(Tint);
            EmissiveColorParameter.SetValue(PartEffect.EmissiveColor);
            PartTextureParameter.SetValue(PartEffect.Texture);
            SetLights(PartEffect);
        }

        /// <summary>
        /// A disabled light lights nothing.
        /// </summary>
        private void SetLights(BasicEffect PartEffect)
        {
            AmbientLightColorParameter.SetValue(PartEffect.AmbientLightColor);
            Light0DirectionParameter.SetValue(PartEffect.DirectionalLight0.Direction);
            Light0DiffuseColorParameter.SetValue(GetLightColor(PartEffect.DirectionalLight0));
            Light1DirectionParameter.SetValue(PartEffect.DirectionalLight1.Direction);
            Light1DiffuseColorParameter.SetValue(GetLightColor(PartEffect.DirectionalLight1));
            Light2DirectionParameter.SetValue(PartEffect.DirectionalLight2.Direction);
            Light2DiffuseColorParameter.SetValue(GetLightColor(PartEffect.DirectionalLight2));
        }

        private void SetTones(bool IsTwoTone, Vector3 PaintColor2, float TwoToneExponent, Texture2D PaintTexture)
        {
            float TwoToneShare = 0f;
            if (IsTwoTone)
            {
                TwoToneShare = 1f;
            }

            float CustomTextureShare = 0f;
            if (PaintTexture != null)
            {
                CustomTextureShare = 1f;
                CustomTextureParameter.SetValue(PaintTexture);
                CustomTextureScaleParameter.SetValue(Paint.CustomTextureScale);
            }

            TwoToneShareParameter.SetValue(TwoToneShare);
            PaintColor2Parameter.SetValue(PaintColor2);
            TwoToneExponentParameter.SetValue(TwoToneExponent);
            CustomTextureShareParameter.SetValue(CustomTextureShare);
        }

        private void SetMetallic(bool IsMetallic, float MetallicMultiplier, float MetallicExponent)
        {
            float MetallicShare = 0f;
            if (IsMetallic)
            {
                MetallicShare = 1f;
            }

            MetallicShareParameter.SetValue(MetallicShare);
            MetallicMultiplierParameter.SetValue(MetallicMultiplier);
            MetallicExponentParameter.SetValue(MetallicExponent);
        }

        private void SetEnvironment(bool HasEnvironment, float PaintFresnelBias)
        {
            float EnvironmentShare = 0f;
            if (HasEnvironment && Environment != null)
            {
                EnvironmentShare = 1f;
                EnvironmentTextureParameter.SetValue(Environment);
            }

            EnvironmentShareParameter.SetValue(EnvironmentShare);
            FresnelBiasParameter.SetValue(PaintFresnelBias);
        }

        /// <summary>
        /// Glass takes the glass's damage instead of the paint's damage and crumpling.
        /// </summary>
        private void SetWear(bool IsGlass)
        {
            if (Wear == null)
            {
                WearColorParameter.SetValue(Vector3.One);
                return;
            }

            float GlassShare = 0f;
            if (IsGlass)
            {
                GlassShare = 1f;
            }

            WearColorParameter.SetValue(WearColor);
            GlassShareParameter.SetValue(GlassShare);
            DirtTextureParameter.SetValue(Wear.DirtTexture);
            DamageTextureParameter.SetValue(Wear.DamageTexture);
            DamageNormalTextureParameter.SetValue(Wear.DamageNormalTexture);
            CrumpleTextureParameter.SetValue(Wear.CrumpleTexture);
            GlassDamageTextureParameter.SetValue(Wear.GlassDamageTexture);
            GlassDamageNormalTextureParameter.SetValue(Wear.GlassDamageNormalTexture);
        }

        /// <summary>
        /// Only the ship's paint shows the glow, as the original sets it on the paint's and the decal's material instances alone.
        /// A map the folder lacks shows nothing of it.
        /// </summary>
        private void SetEffectLayer(bool IsShipPaint)
        {
            Texture2D Map1 = null;
            Texture2D Map2 = null;
            if (IsShipPaint && EffectLayerMaps != null)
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
            EffectLayerAnimationParameter.SetValue(EffectLayerAnimation);
        }

        private void SetDecal(bool HasDecal)
        {
            if (!HasDecal || DecalTexture == null)
            {
                DecalOpacityParameter.SetValue(0f);
                return;
            }

            DecalOpacityParameter.SetValue(1f);
            DecalTextureParameter.SetValue(DecalTexture);
            DecalScaleParameter.SetValue(Paint.GetDecalScale());
            DecalOffsetParameter.SetValue(Paint.GetDecalOffset());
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
