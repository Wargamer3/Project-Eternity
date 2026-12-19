using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The screen materials the watched ship sees, drawn over the linear scene before its depth of field, bloom and tones, as Fatal Inertia's
    /// FIPostProcessManager runs them: a material shown for the first time goes before the ones already shown (82CD5298 in the Xbox 360 executable),
    /// and each is drawn with the opacity last given to it. The opaque materials read a copy of the scene and replace it; the air blast's tint
    /// is blended over it.
    /// </summary>
    public class RacingScreenMaterials
    {
        public enum Materials { SpeedBlur, TimeDilator, EMPGlitch, AirBlast, Vampire, KnockoutWarning }

        private const string ScreenEffectsShaderPath = "Shaders/Racing Screen Effects";
        private const string FrameShadowPath = "Racing/Hud/Screen Frame Shadow";
        private const string FrameDarkShadowPath = "Racing/Hud/Screen Frame Dark Shadow";
        private const string GlitchNoisePath = "Racing/Hud/Screen Glitch Noise";
        private const int SceneSlot = 0;
        private const int SlotCount = 4;

        private readonly GraphicsDevice ScreenGraphicsDevice;
        private readonly Effect ScreenEffect;
        private readonly EffectTechnique CopyTechnique;
        private readonly Dictionary<Materials, EffectTechnique> DicTechniqueByMaterial;
        private readonly EffectParameter SceneTextureParameter;
        private readonly EffectParameter OpacityParameter;
        private readonly EffectParameter TimeParameter;
        private readonly Dictionary<Materials, float> DicOpacityByMaterial;
        private readonly List<Materials> ListShownMaterial;
        private readonly VertexPositionTexture[] ArrayScreenVertex;
        private readonly SamplerState[] ArrayPreviousSamplerState;

        public RacingScreenMaterials(GraphicsDevice ScreenGraphicsDevice, Effect ScreenEffect, Texture2D FrameShadow, Texture2D FrameDarkShadow, Texture2D GlitchNoise)
        {
            this.ScreenGraphicsDevice = ScreenGraphicsDevice;
            this.ScreenEffect = ScreenEffect;
            CopyTechnique = ScreenEffect.Techniques["Copy"];
            DicTechniqueByMaterial = new Dictionary<Materials, EffectTechnique>();
            DicTechniqueByMaterial.Add(Materials.SpeedBlur, ScreenEffect.Techniques["SpeedBlur"]);
            DicTechniqueByMaterial.Add(Materials.TimeDilator, ScreenEffect.Techniques["TimeDilator"]);
            DicTechniqueByMaterial.Add(Materials.EMPGlitch, ScreenEffect.Techniques["EMPGlitch"]);
            DicTechniqueByMaterial.Add(Materials.AirBlast, ScreenEffect.Techniques["AirBlast"]);
            DicTechniqueByMaterial.Add(Materials.Vampire, ScreenEffect.Techniques["Vampire"]);
            DicTechniqueByMaterial.Add(Materials.KnockoutWarning, ScreenEffect.Techniques["KnockoutWarning"]);
            SceneTextureParameter = ScreenEffect.Parameters["SceneTexture"];
            OpacityParameter = ScreenEffect.Parameters["Opacity"];
            TimeParameter = ScreenEffect.Parameters["Time"];
            ScreenEffect.Parameters["FrameShadowTexture"].SetValue(FrameShadow);
            ScreenEffect.Parameters["FrameDarkShadowTexture"].SetValue(FrameDarkShadow);
            ScreenEffect.Parameters["GlitchNoiseTexture"].SetValue(GlitchNoise);

            DicOpacityByMaterial = new Dictionary<Materials, float>();
            ListShownMaterial = new List<Materials>();
            ArrayScreenVertex = new VertexPositionTexture[4];
            ArrayScreenVertex[0] = new VertexPositionTexture(new Vector3(-1f, 1f, 0f), new Vector2(0f, 0f));
            ArrayScreenVertex[1] = new VertexPositionTexture(new Vector3(1f, 1f, 0f), new Vector2(1f, 0f));
            ArrayScreenVertex[2] = new VertexPositionTexture(new Vector3(-1f, -1f, 0f), new Vector2(0f, 1f));
            ArrayScreenVertex[3] = new VertexPositionTexture(new Vector3(1f, -1f, 0f), new Vector2(1f, 1f));
            ArrayPreviousSamplerState = new SamplerState[SlotCount];
        }

        public static RacingScreenMaterials Load(GraphicsDevice ScreenGraphicsDevice, ContentManager Content)
        {
            return new RacingScreenMaterials(ScreenGraphicsDevice, Content.Load<Effect>(ScreenEffectsShaderPath), Content.Load<Texture2D>(FrameShadowPath),
                Content.Load<Texture2D>(FrameDarkShadowPath), Content.Load<Texture2D>(GlitchNoisePath));
        }

        /// <summary>
        /// Shows the material with the opacity given, before the materials already shown when it was not.
        /// </summary>
        public void Show(Materials Material, float Opacity)
        {
            if (!ListShownMaterial.Contains(Material))
            {
                ListShownMaterial.Insert(0, Material);
            }

            DicOpacityByMaterial[Material] = Opacity;
        }

        public void Hide(Materials Material)
        {
            ListShownMaterial.Remove(Material);
        }

        /// <summary>
        /// The race's material time in seconds, which scrolls the EMP glitch's noise.
        /// </summary>
        public void SetTime(float Time)
        {
            TimeParameter.SetValue(Time);
        }

        /// <summary>
        /// Draws the shown materials over the scene in SceneTarget, bound or not, in their order. CopyTarget, of the same size, takes the copies
        /// of the scene the opaque ones read. SceneTarget is left bound.
        /// </summary>
        public void Draw(RenderTarget2D SceneTarget, RenderTarget2D CopyTarget)
        {
            if (ListShownMaterial.Count == 0)
            {
                return;
            }

            BlendState PreviousBlendState = ScreenGraphicsDevice.BlendState;
            DepthStencilState PreviousDepthStencilState = ScreenGraphicsDevice.DepthStencilState;
            RasterizerState PreviousRasterizerState = ScreenGraphicsDevice.RasterizerState;
            for (int S = 0; S < SlotCount; S++)
            {
                ArrayPreviousSamplerState[S] = ScreenGraphicsDevice.SamplerStates[S];
            }

            ScreenGraphicsDevice.DepthStencilState = DepthStencilState.None;
            ScreenGraphicsDevice.RasterizerState = RasterizerState.CullNone;
            ScreenGraphicsDevice.SamplerStates[SceneSlot] = SamplerState.LinearClamp;
            for (int S = SceneSlot + 1; S < SlotCount; S++)
            {
                ScreenGraphicsDevice.SamplerStates[S] = SamplerState.LinearWrap;
            }

            foreach (Materials ShownMaterial in ListShownMaterial)
            {
                OpacityParameter.SetValue(DicOpacityByMaterial[ShownMaterial]);
                if (ShownMaterial == Materials.AirBlast)
                {
                    ScreenGraphicsDevice.SetRenderTarget(SceneTarget);
                    ScreenGraphicsDevice.BlendState = BlendState.NonPremultiplied;
                    DrawScreen(DicTechniqueByMaterial[ShownMaterial]);
                }
                else
                {
                    ScreenGraphicsDevice.BlendState = BlendState.Opaque;
                    ScreenGraphicsDevice.SetRenderTarget(CopyTarget);
                    SceneTextureParameter.SetValue(SceneTarget);
                    DrawScreen(CopyTechnique);
                    ReleaseScene();

                    ScreenGraphicsDevice.SetRenderTarget(SceneTarget);
                    SceneTextureParameter.SetValue(CopyTarget);
                    DrawScreen(DicTechniqueByMaterial[ShownMaterial]);
                    ReleaseScene();
                }
            }

            ScreenGraphicsDevice.BlendState = PreviousBlendState;
            ScreenGraphicsDevice.DepthStencilState = PreviousDepthStencilState;
            ScreenGraphicsDevice.RasterizerState = PreviousRasterizerState;
            for (int S = 0; S < SlotCount; S++)
            {
                ScreenGraphicsDevice.SamplerStates[S] = ArrayPreviousSamplerState[S];
            }
        }

        private void DrawScreen(EffectTechnique ScreenTechnique)
        {
            ScreenEffect.CurrentTechnique = ScreenTechnique;
            foreach (EffectPass ActivePass in ScreenTechnique.Passes)
            {
                ActivePass.Apply();
                ScreenGraphicsDevice.DrawUserPrimitives(PrimitiveType.TriangleStrip, ArrayScreenVertex, 0, 2);
            }
        }

        /// <summary>
        /// Takes the scene off the shader, so that it can be drawn into again.
        /// </summary>
        private void ReleaseScene()
        {
            Texture2D NoTexture = null;
            SceneTextureParameter.SetValue(NoTexture);
            ScreenGraphicsDevice.Textures[SceneSlot] = null;
        }
    }
}
