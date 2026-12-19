using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Draws a SwordAfterEffect as CSWordAfterEffect::Draw does with its texture: a triangle strip from the newest smoothed point, Length x
    /// alpha points long, the first frame's curve along the top of the texture cell and the second's along its bottom, the cell's width spread
    /// over the strip. Each vertex is grey 0x80 (the texture as it is) with an alpha that starts at the trail's and falls to 0 along the strip.
    /// The GS adds the texture's colour times its alpha (MG_ALPHA_BLEND_ADD), tests depth without writing it and drops texels of alpha 0.
    /// </summary>
    public class SwordAfterEffectMesh
    {
        private readonly VertexPositionColorTexture[] ArrayVertex;
        private readonly BasicEffect TrailEffect;
        private readonly BlendState AddByAlpha;

        public SwordAfterEffectMesh(GraphicsDevice g, Texture2D TrailTexture)
        {
            ArrayVertex = new VertexPositionColorTexture[SwordAfterEffect.PointCapacity * (SwordAfterEffect.Division + 2) * 2];
            TrailEffect = new BasicEffect(g);
            TrailEffect.VertexColorEnabled = true;
            TrailEffect.LightingEnabled = false;
            TrailEffect.TextureEnabled = true;
            TrailEffect.Texture = TrailTexture;
            TrailEffect.FogEnabled = false;
            TrailEffect.World = Matrix.Identity;

            AddByAlpha = new BlendState();
            AddByAlpha.ColorSourceBlend = Blend.SourceAlpha;
            AddByAlpha.ColorDestinationBlend = Blend.One;
            AddByAlpha.AlphaSourceBlend = Blend.Zero;
            AddByAlpha.AlphaDestinationBlend = Blend.One;
        }

        public void Draw(GraphicsDevice g, Matrix View, Matrix Projection, SwordAfterEffect Trail)
        {
            if (!Trail.IsActive)
            {
                return;
            }

            float Opacity = Trail.Alpha;
            int Count = (int)(Trail.Length * Opacity);
            if (Trail.SmoothCount < Count)
            {
                Count = Trail.SmoothCount;
            }

            if (Count <= 1)
            {
                return;
            }

            Texture2D TrailTexture = TrailEffect.Texture;
            float TextureU = (float)Trail.TextureU / TrailTexture.Width;
            float TextureStep = (float)Trail.TextureWidth / TrailTexture.Width / Count;
            float TextureTop = (float)Trail.TextureV / TrailTexture.Height;
            float TextureBottom = (float)(Trail.TextureV + Trail.TextureHeight) / TrailTexture.Height;
            float AlphaStep = Opacity / Count;

            for (int P = 0; P < Count; ++P)
            {
                Color VertexColor = new Color(255, 255, 255, (int)(255 * Opacity));
                ArrayVertex[P * 2] = new VertexPositionColorTexture(Trail.GetSmooth0(P), VertexColor, new Vector2(TextureU, TextureTop));
                ArrayVertex[P * 2 + 1] = new VertexPositionColorTexture(Trail.GetSmooth1(P), VertexColor, new Vector2(TextureU, TextureBottom));
                TextureU += TextureStep;
                Opacity -= AlphaStep;
            }

            TrailEffect.View = View;
            TrailEffect.Projection = Projection;

            BlendState OldBlend = g.BlendState;
            DepthStencilState OldDepth = g.DepthStencilState;
            RasterizerState OldRasterizer = g.RasterizerState;
            SamplerState OldSampler = g.SamplerStates[0];
            g.BlendState = AddByAlpha;
            g.DepthStencilState = DepthStencilState.DepthRead;
            g.RasterizerState = RasterizerState.CullNone;
            g.SamplerStates[0] = SamplerState.LinearClamp;

            foreach (EffectPass ActivePass in TrailEffect.CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                g.DrawUserPrimitives(PrimitiveType.TriangleStrip, ArrayVertex, 0, Count * 2 - 2);
            }

            g.BlendState = OldBlend;
            g.DepthStencilState = OldDepth;
            g.RasterizerState = OldRasterizer;
            g.SamplerStates[0] = OldSampler;
        }
    }
}
