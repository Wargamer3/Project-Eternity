using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Scenery;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The target the race draws its scene into, linear and past the display's range, as the original draws it: the scenery's terrain layers and lights
    /// add up there. Begin draws into it until End puts the previous targets back. The scenery writes its view depth into SceneDepthTarget beside it.
    /// End first draws the screen materials over the scene. With the scenery's post-process, it then fills a quarter-size filter copy with the scene's out-of-focus and blooming light and blurs it by the
    /// original's Gaussian. DrawOnViewport then lays the scene over the current viewport, mixed with that copy, toned, raised to 1 / display gamma,
    /// and puts the device's states back.
    /// </summary>
    public class RacingSceneTarget
    {
        private const int FilterDownsampleFactor = 4;
        private const float MaxBlurKernel = 16f;
        private const float BlurReferenceWidth = 1280f;
        private const float MinBlurRadius = 0.00001f;
        private const float MaxBlurRadius = 15f;
        private const int MaxBlurSamples = 16;
        private const int SceneSlot = 0;
        private const int SceneDepthSlot = 1;
        private const int FilterSlot = 2;
        private const int SlotCount = 3;

        private readonly GraphicsDevice SceneGraphicsDevice;
        private readonly Effect DisplayEffect;
        private readonly EffectTechnique DisplayTechnique;
        private readonly EffectTechnique GatherTechnique;
        private readonly EffectTechnique BlurTechnique;
        private readonly EffectParameter SceneTextureParameter;
        private readonly EffectParameter SceneDepthTextureParameter;
        private readonly EffectParameter FilterTextureParameter;
        private readonly EffectParameter SceneSizeParameter;
        private readonly EffectParameter FilterSizeParameter;
        private readonly EffectParameter FocusParametersParameter;
        private readonly EffectParameter MaxBlurParameter;
        private readonly EffectParameter BloomScaleParameter;
        private readonly EffectParameter HasFilterParameter;
        private readonly EffectParameter BlurSampleOffsetsParameter;
        private readonly EffectParameter BlurSampleWeightsParameter;
        private readonly EffectParameter SceneShadowsAndDesaturationParameter;
        private readonly EffectParameter SceneInverseHighLightsParameter;
        private readonly EffectParameter SceneMidTonesParameter;
        private readonly EffectParameter SceneScaledLuminanceWeightsParameter;
        private readonly VertexPositionTexture[] ArrayScreenVertex;
        private readonly Vector2[] ArrayBlurOffset;
        private readonly float[] ArrayBlurWeight;
        private readonly SamplerState[] ArrayPreviousSamplerState;
        private RenderTarget2D FilterTarget;
        private RenderTarget2D BlurTarget;
        private RenderTargetBinding[] ArrayPreviousTarget;
        private Viewport PreviousViewport;
        private BlendState PreviousBlendState;
        private DepthStencilState PreviousDepthStencilState;
        private RasterizerState PreviousRasterizerState;

        public RenderTarget2D LinearTarget { get; private set; }
        public RenderTarget2D SceneDepthTarget { get; private set; }

        /// <summary>
        /// The copies of the scene the scenery's blended materials read behind them.
        /// </summary>
        public RenderTarget2D SceneColorTarget { get; private set; }

        public readonly RacingScreenMaterials ScreenMaterials;

        public RacingSceneTarget(GraphicsDevice SceneGraphicsDevice, Effect DisplayEffect, RacingScreenMaterials ScreenMaterials)
        {
            this.SceneGraphicsDevice = SceneGraphicsDevice;
            this.DisplayEffect = DisplayEffect;
            this.ScreenMaterials = ScreenMaterials;
            DisplayTechnique = DisplayEffect.Techniques["Display"];
            GatherTechnique = DisplayEffect.Techniques["Gather"];
            BlurTechnique = DisplayEffect.Techniques["Blur"];
            SceneTextureParameter = DisplayEffect.Parameters["SceneTexture"];
            SceneDepthTextureParameter = DisplayEffect.Parameters["SceneDepthTexture"];
            FilterTextureParameter = DisplayEffect.Parameters["FilterTexture"];
            SceneSizeParameter = DisplayEffect.Parameters["SceneSize"];
            FilterSizeParameter = DisplayEffect.Parameters["FilterSize"];
            FocusParametersParameter = DisplayEffect.Parameters["FocusParameters"];
            MaxBlurParameter = DisplayEffect.Parameters["MaxBlur"];
            BloomScaleParameter = DisplayEffect.Parameters["BloomScale"];
            HasFilterParameter = DisplayEffect.Parameters["HasFilter"];
            BlurSampleOffsetsParameter = DisplayEffect.Parameters["BlurSampleOffsets"];
            BlurSampleWeightsParameter = DisplayEffect.Parameters["BlurSampleWeights"];
            SceneShadowsAndDesaturationParameter = DisplayEffect.Parameters["SceneShadowsAndDesaturation"];
            SceneInverseHighLightsParameter = DisplayEffect.Parameters["SceneInverseHighLights"];
            SceneMidTonesParameter = DisplayEffect.Parameters["SceneMidTones"];
            SceneScaledLuminanceWeightsParameter = DisplayEffect.Parameters["SceneScaledLuminanceWeights"];

            ArrayScreenVertex = new VertexPositionTexture[4];
            ArrayScreenVertex[0] = new VertexPositionTexture(new Vector3(-1f, 1f, 0f), new Vector2(0f, 0f));
            ArrayScreenVertex[1] = new VertexPositionTexture(new Vector3(1f, 1f, 0f), new Vector2(1f, 0f));
            ArrayScreenVertex[2] = new VertexPositionTexture(new Vector3(-1f, -1f, 0f), new Vector2(0f, 1f));
            ArrayScreenVertex[3] = new VertexPositionTexture(new Vector3(1f, -1f, 0f), new Vector2(1f, 1f));
            ArrayBlurOffset = new Vector2[MaxBlurSamples];
            ArrayBlurWeight = new float[MaxBlurSamples];
            ArrayPreviousSamplerState = new SamplerState[SlotCount];
        }

        /// <summary>
        /// Draws into a target of the given size, cleared to the display color given, made linear.
        /// </summary>
        public void Begin(int Width, int Height, Color ClearColor)
        {
            if (LinearTarget == null || LinearTarget.Width != Width || LinearTarget.Height != Height)
            {
                Dispose();
                CreateTargets(Width, Height);
            }

            ArrayPreviousTarget = SceneGraphicsDevice.GetRenderTargets();
            PreviousViewport = SceneGraphicsDevice.Viewport;
            SceneGraphicsDevice.SetRenderTarget(LinearTarget);
            Vector3 LinearClearColor = LinearColor.FromDisplay(ClearColor.ToVector3());
            SceneGraphicsDevice.Clear(ClearOptions.Target | ClearOptions.DepthBuffer | ClearOptions.Stencil, new Vector4(LinearClearColor, 1f), 1f, 0);
        }

        /// <summary>
        /// The scene and its depth keep their contents, as the scenery binds them again between its opaque and blended parts.
        /// </summary>
        private void CreateTargets(int Width, int Height)
        {
            LinearTarget = new RenderTarget2D(SceneGraphicsDevice, Width, Height, false, SurfaceFormat.HalfVector4, DepthFormat.Depth24Stencil8, 0, RenderTargetUsage.PreserveContents);
            SceneDepthTarget = new RenderTarget2D(SceneGraphicsDevice, Width, Height, false, SurfaceFormat.Single, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            SceneColorTarget = new RenderTarget2D(SceneGraphicsDevice, Width, Height, false, SurfaceFormat.HalfVector4, DepthFormat.None);
            int FilterWidth = (Width + FilterDownsampleFactor - 1) / FilterDownsampleFactor;
            int FilterHeight = (Height + FilterDownsampleFactor - 1) / FilterDownsampleFactor;
            FilterTarget = new RenderTarget2D(SceneGraphicsDevice, FilterWidth, FilterHeight, false, SurfaceFormat.HalfVector4, DepthFormat.None);
            BlurTarget = new RenderTarget2D(SceneGraphicsDevice, FilterWidth, FilterHeight, false, SurfaceFormat.HalfVector4, DepthFormat.None);
        }

        /// <summary>
        /// Ends the scene with the screen materials and the scenery's post-process, or null, and puts the previous targets back.
        /// The screen materials copy the scene into SceneColorTarget, which the scenery's blended materials no longer read.
        /// </summary>
        public void End(SceneryPostProcess PostProcess)
        {
            ScreenMaterials.Draw(LinearTarget, SceneColorTarget);
            if (PostProcess != null)
            {
                SaveDeviceStates();
                DrawFilter(PostProcess);
                RestoreDeviceStates();
            }

            SceneGraphicsDevice.SetRenderTargets(ArrayPreviousTarget);
            SceneGraphicsDevice.Viewport = PreviousViewport;
        }

        /// <summary>
        /// Gathers the scene into the quarter-size filter target as the original's depth of field and bloom gather does, then blurs it across
        /// and down with the Gaussian the original builds for its blur kernel.
        /// </summary>
        private void DrawFilter(SceneryPostProcess PostProcess)
        {
            SceneGraphicsDevice.SetRenderTarget(FilterTarget);
            SceneTextureParameter.SetValue(LinearTarget);
            SceneDepthTextureParameter.SetValue(SceneDepthTarget);
            SceneSizeParameter.SetValue(new Vector2(LinearTarget.Width, LinearTarget.Height));
            FilterSizeParameter.SetValue(new Vector2(FilterTarget.Width, FilterTarget.Height));
            BloomScaleParameter.SetValue(PostProcess.BloomScale);
            ApplyFocus(PostProcess);
            DrawScreen(GatherTechnique);
            ReleaseTextures();

            float BlurRadius = Math.Min(PostProcess.BlurKernelSize / FilterDownsampleFactor, MaxBlurKernel) * LinearTarget.Width / BlurReferenceWidth;
            SetBlurSamples(BlurRadius, new Vector2(1f / FilterTarget.Width, 0f));
            SceneGraphicsDevice.SetRenderTarget(BlurTarget);
            FilterTextureParameter.SetValue(FilterTarget);
            DrawScreen(BlurTechnique);
            ReleaseTextures();

            SetBlurSamples(BlurRadius, new Vector2(0f, 1f / FilterTarget.Height));
            SceneGraphicsDevice.SetRenderTarget(FilterTarget);
            FilterTextureParameter.SetValue(BlurTarget);
            DrawScreen(BlurTechnique);
            ReleaseTextures();
        }

        /// <summary>
        /// The original's Gaussian blur: a variance equal to its radius in filter pixels, kept between 0.00001 and 15, sampled from minus to plus
        /// the radius rounded up, two pixels at a time at the point where the bilinear filter weighs them as the Gaussian does. The weights add up to 1.
        /// </summary>
        private void SetBlurSamples(float BlurRadius, Vector2 PixelStep)
        {
            float Radius = Math.Min(Math.Max(BlurRadius, MinBlurRadius), MaxBlurRadius);
            int SampleRadius = Convert.ToInt32(Math.Ceiling(Radius));
            float TotalWeight = 0f;
            int SampleCount = 0;
            for (int P = -SampleRadius; P <= SampleRadius; P += 2)
            {
                float FirstWeight = Convert.ToSingle(Math.Exp(-P * P / (2f * Radius)));
                float SecondWeight = Convert.ToSingle(Math.Exp(-(P + 1) * (P + 1) / (2f * Radius)));
                ArrayBlurOffset[SampleCount] = PixelStep * (P + SecondWeight / (FirstWeight + SecondWeight));
                ArrayBlurWeight[SampleCount] = FirstWeight + SecondWeight;
                TotalWeight += FirstWeight + SecondWeight;
                SampleCount++;
            }

            for (int S = 0; S < MaxBlurSamples; S++)
            {
                if (S < SampleCount)
                {
                    ArrayBlurWeight[S] /= TotalWeight;
                }
                else
                {
                    ArrayBlurOffset[S] = Vector2.Zero;
                    ArrayBlurWeight[S] = 0f;
                }
            }

            BlurSampleOffsetsParameter.SetValue(ArrayBlurOffset);
            BlurSampleWeightsParameter.SetValue(ArrayBlurWeight);
        }

        /// <summary>
        /// Lays the scene over the current viewport, with the scenery's post-process given to End, or null.
        /// </summary>
        public void DrawOnViewport(SceneryPostProcess PostProcess)
        {
            SaveDeviceStates();
            SceneTextureParameter.SetValue(LinearTarget);
            ApplyTones(PostProcess);
            if (PostProcess == null)
            {
                HasFilterParameter.SetValue(0f);
            }
            else
            {
                HasFilterParameter.SetValue(1f);
                SceneDepthTextureParameter.SetValue(SceneDepthTarget);
                FilterTextureParameter.SetValue(FilterTarget);
                ApplyFocus(PostProcess);
            }

            DrawScreen(DisplayTechnique);
            ReleaseTextures();
            RestoreDeviceStates();
        }

        private void ApplyFocus(SceneryPostProcess PostProcess)
        {
            FocusParametersParameter.SetValue(new Vector3(PostProcess.FocusDistance, 1f / PostProcess.FocusInnerRadius, PostProcess.FalloffExponent));
            MaxBlurParameter.SetValue(new Vector2(PostProcess.MaxNearBlur, PostProcess.MaxFarBlur));
        }

        /// <summary>
        /// The scene tones of the post-process, neutral without one: the shadows with 1 - desaturation in w, the inverse of the highlights,
        /// the mid-tones, and the luminance weights times the desaturation.
        /// </summary>
        private void ApplyTones(SceneryPostProcess PostProcess)
        {
            if (PostProcess == null)
            {
                SceneShadowsAndDesaturationParameter.SetValue(new Vector4(0f, 0f, 0f, 1f));
                SceneInverseHighLightsParameter.SetValue(Vector3.One);
                SceneMidTonesParameter.SetValue(Vector3.One);
                SceneScaledLuminanceWeightsParameter.SetValue(Vector3.Zero);
                return;
            }

            SceneShadowsAndDesaturationParameter.SetValue(new Vector4(PostProcess.Shadows, 1f - PostProcess.Desaturation));
            SceneInverseHighLightsParameter.SetValue(Vector3.One / PostProcess.HighLights);
            SceneMidTonesParameter.SetValue(PostProcess.MidTones);
            SceneScaledLuminanceWeightsParameter.SetValue(new Vector3(0.3f, 0.59f, 0.11f) * PostProcess.Desaturation);
        }

        private void DrawScreen(EffectTechnique ScreenTechnique)
        {
            DisplayEffect.CurrentTechnique = ScreenTechnique;
            foreach (EffectPass ActivePass in ScreenTechnique.Passes)
            {
                ActivePass.Apply();
                SceneGraphicsDevice.DrawUserPrimitives(PrimitiveType.TriangleStrip, ArrayScreenVertex, 0, 2);
            }
        }

        /// <summary>
        /// Takes the targets off the shader, so that they can be drawn into again.
        /// </summary>
        private void ReleaseTextures()
        {
            Texture2D NoTexture = null;
            SceneTextureParameter.SetValue(NoTexture);
            SceneDepthTextureParameter.SetValue(NoTexture);
            FilterTextureParameter.SetValue(NoTexture);
            for (int S = 0; S < SlotCount; S++)
            {
                SceneGraphicsDevice.Textures[S] = null;
            }
        }

        private void SaveDeviceStates()
        {
            PreviousBlendState = SceneGraphicsDevice.BlendState;
            PreviousDepthStencilState = SceneGraphicsDevice.DepthStencilState;
            PreviousRasterizerState = SceneGraphicsDevice.RasterizerState;
            for (int S = 0; S < SlotCount; S++)
            {
                ArrayPreviousSamplerState[S] = SceneGraphicsDevice.SamplerStates[S];
            }

            SceneGraphicsDevice.BlendState = BlendState.Opaque;
            SceneGraphicsDevice.DepthStencilState = DepthStencilState.None;
            SceneGraphicsDevice.RasterizerState = RasterizerState.CullNone;
            SceneGraphicsDevice.SamplerStates[SceneSlot] = SamplerState.PointClamp;
            SceneGraphicsDevice.SamplerStates[SceneDepthSlot] = SamplerState.PointClamp;
            SceneGraphicsDevice.SamplerStates[FilterSlot] = SamplerState.LinearClamp;
        }

        private void RestoreDeviceStates()
        {
            SceneGraphicsDevice.BlendState = PreviousBlendState;
            SceneGraphicsDevice.DepthStencilState = PreviousDepthStencilState;
            SceneGraphicsDevice.RasterizerState = PreviousRasterizerState;
            for (int S = 0; S < SlotCount; S++)
            {
                SceneGraphicsDevice.SamplerStates[S] = ArrayPreviousSamplerState[S];
            }
        }

        public void Dispose()
        {
            if (LinearTarget != null)
            {
                LinearTarget.Dispose();
                SceneDepthTarget.Dispose();
                SceneColorTarget.Dispose();
                FilterTarget.Dispose();
                BlurTarget.Dispose();
                LinearTarget = null;
                SceneDepthTarget = null;
                SceneColorTarget = null;
                FilterTarget = null;
                BlurTarget = null;
            }
        }
    }
}
