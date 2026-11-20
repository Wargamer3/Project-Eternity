using System;
using Microsoft.Xna.Framework.Content;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.Core.Graphics
{
    /// <summary>
    /// vs_4_0 skinned effect. The palette holds 256 bones because blend indices are bytes.
    /// </summary>
    sealed class SkinnedBoneEffect : IDisposable
    {
        public const int MaxBones = 256;


        private readonly Effect Compiled;
        private readonly EffectParameter WorldViewProjParameter;
        private readonly EffectParameter WorldParameter;
        private readonly EffectParameter WorldInverseTransposeParameter;
        private readonly EffectParameter EyePositionParameter;
        private readonly EffectParameter BonesParameter;
        private readonly EffectParameter UvOffsetParameter;
        private readonly EffectParameter LightingModeParameter;
        private readonly EffectParameter AlphaTestParameter;
        private readonly EffectParameter CharacterAmbientParameter;
        private readonly EffectParameter CharacterLightDirectionParameter;
        private readonly EffectParameter CharacterLightColorParameter;
        private readonly EffectParameter TwoSidedLightParameter;
        private readonly EffectParameter SelfIlluminationParameter;
        private readonly EffectParameter ModelFillColorParameter;
        private readonly EffectParameter ModelFillDirectionParameter;
        private readonly EffectParameter ModelLightColorParameter;
        private readonly EffectParameter ModelLightDirectionParameter;
        private readonly EffectParameter ModelAmbientParameter;
        private readonly EffectParameter DiffuseColorParameter;
        private readonly EffectParameter MaterialAlphaCutoffParameter;
        private readonly EffectParameter MaterialAlphaModeParameter;

        internal Effect MaterialEffect { get { return Compiled; } }

        public SkinnedBoneEffect(ContentManager Content, GraphicsDevice Device, Texture2D Texture, Vector3 Diffuse, float Alpha)
            : this(Content, Device, Texture, Diffuse, Alpha, "Shaders/SkinnedBones")
        {
        }

        internal SkinnedBoneEffect(ContentManager Content, GraphicsDevice Device, Texture2D Texture, Vector3 Diffuse, float Alpha, string EffectAsset)
        {
            Compiled = Content.Load<Effect>(EffectAsset).Clone();
            try
            {
                WorldViewProjParameter = Parameter("WorldViewProj");
                WorldParameter = Parameter("World");
                WorldInverseTransposeParameter = Parameter("WorldInverseTranspose");
                EyePositionParameter = Optional("EyePosition");
                BonesParameter = Parameter("Bones");
                UvOffsetParameter = Parameter("UvOffset");
                LightingModeParameter = Parameter("LightingMode");
                AlphaTestParameter = Parameter("AlphaTest");
                CharacterAmbientParameter = Parameter("CharacterAmbient");
                CharacterLightDirectionParameter = Parameter("CharacterLightDirection");
                CharacterLightColorParameter = Parameter("CharacterLightColor");
                TwoSidedLightParameter = Parameter("TwoSidedLight");
                SelfIlluminationParameter = Parameter("SelfIllumination");
                MaterialAlphaModeParameter = Parameter("MaterialAlphaMode");
                MaterialAlphaCutoffParameter = Parameter("MaterialAlphaCutoff");
                DiffuseColorParameter = Parameter("DiffuseColor");
                ModelAmbientParameter = Parameter("ModelAmbient");
                ModelLightDirectionParameter = Parameter("ModelLightDirection");
                ModelLightColorParameter = Parameter("ModelLightColor");
                ModelFillDirectionParameter = Parameter("ModelFillDirection");
                ModelFillColorParameter = Parameter("ModelFillColor");
                UvOffsetParameter.SetValue(Vector2.Zero);
                SetModelLight(ModelLight.Unlit);
                DiffuseColorParameter.SetValue(new Vector4(Diffuse, Alpha));
                Parameter("DiffuseTexture").SetValue(Texture);
            }
            catch
            {
                Compiled.Dispose();
                throw;
            }
        }

        public EffectPassCollection Passes
        {
            get
            {
                return Compiled.CurrentTechnique.Passes;
            }
        }

        public void Prepare(Matrix WorldMatrix, Matrix ViewMatrix, Matrix ProjectionMatrix, Matrix[] BoneMatrices)
        {
            if (BoneMatrices == null)
            {
                throw new ArgumentNullException(nameof(BoneMatrices));
            }

            if (BoneMatrices.Length > MaxBones)
            {
                throw new ArgumentException("A skinned mesh uses " + BoneMatrices.Length.ToString() + " bones. The effect holds " + MaxBones.ToString() + ".");
            }

            WorldViewProjParameter.SetValue(WorldMatrix * ViewMatrix * ProjectionMatrix);
            WorldParameter.SetValue(WorldMatrix);
            WorldInverseTransposeParameter.SetValue(Matrix.Transpose(Matrix.Invert(WorldMatrix)));
            if (EyePositionParameter != null)
            {
                EyePositionParameter.SetValue(Matrix.Invert(ViewMatrix).Translation);
            }
            BonesParameter.SetValue(BoneMatrices);
            UvOffsetParameter.SetValue(Vector2.Zero);
        }

        public void SetMaterialAlpha(int Mode, float Cutoff, Vector4 MaterialColor)
        {
            MaterialAlphaModeParameter.SetValue(Convert.ToSingle(Mode));
            MaterialAlphaCutoffParameter.SetValue(Cutoff);
            DiffuseColorParameter.SetValue(MaterialColor);
        }

        public void SetModelLight(ModelLight Light)
        {
            LightingModeParameter.SetValue(2f);
            AlphaTestParameter.SetValue(0f);
            TwoSidedLightParameter.SetValue(0f);
            SelfIlluminationParameter.SetValue(0f);
            ModelAmbientParameter.SetValue(Light.Ambient + Light.Emissive);
            ModelLightDirectionParameter.SetValue(new Vector3(Light.Direction.X, Light.Direction.Y, Light.Direction.Z));
            ModelLightColorParameter.SetValue(Light.Color);
            ModelFillDirectionParameter.SetValue(Light.FillDirection);
            ModelFillColorParameter.SetValue(Light.FillColor);
        }

        public void SetAlphaTest(float AlphaTest)
        {
            AlphaTestParameter.SetValue(AlphaTest);
        }

        // AlphaTest 1 keeps texels at 255. AlphaTest 2 keeps the softer texels.
        // SelfIllumination blends the lamp back toward the unlit texel, then the result is clamped to 1.
        public void SetCharacterLight(Vector3 Ambient, Vector4 Direction, Vector3 Color, bool TwoSided, float AlphaTest, float SelfIllumination)
        {
            LightingModeParameter.SetValue(1f);
            CharacterAmbientParameter.SetValue(Ambient);
            CharacterLightDirectionParameter.SetValue(Direction);
            CharacterLightColorParameter.SetValue(Color);
            float TwoSidedLightingEnabled = 0f;
            if (TwoSided)
            {
                TwoSidedLightingEnabled = 1f;
            }
            TwoSidedLightParameter.SetValue(TwoSidedLightingEnabled);
            AlphaTestParameter.SetValue(AlphaTest);
            SelfIlluminationParameter.SetValue(SelfIllumination);
        }

        public void SetUvOffset(Vector2 Offset)
        {
            UvOffsetParameter.SetValue(Offset);
        }

        public void Dispose()
        {
            Compiled.Dispose();
        }

        private EffectParameter Parameter(string Name)
        {
            EffectParameter Found = Compiled.Parameters[Name];
            if (Found == null)
            {
                throw new InvalidDataException("SkinnedBones.fx has no parameter \"" + Name + "\".");
            }

            return Found;
        }

        private EffectParameter Optional(string Name)
        {
            return Compiled.Parameters[Name];
        }

    }
}
