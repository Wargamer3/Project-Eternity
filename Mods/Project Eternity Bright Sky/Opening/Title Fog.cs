using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The title's fog (TitleDraw, title/titleloop.cpp): the background of the frame before is laid over the new one in bands that squeeze 45 rows
    /// of the 224 line field into 42, so what the clouds were smears up and down as it fades. The PS2 blurred every pass, as it copied one field of
    /// two and sampled half a texel aside: each band is drawn eight times, at the places those passes had, for the same softness.
    /// </summary>
    public class TitleFog
    {
        private const float ScreenWidth = 640f;
        private const float ScreenHeight = 448f;
        private const float FieldHeight = 224f;
        private const float FullAlpha = 128f;
        private const float LastFieldRow = FieldHeight - 0.5f;

        private const int BandCount = 6;
        private const float BandU = 1f;
        private const float BandWidth = 639f;
        private static readonly float[] ArrayBandTop = { 0f, 85f, 169f, 253f, 336f, 440f };
        private static readonly float[] ArrayBandHeight = { 85f, 84f, 84f, 84f, 105f, 8f };
        private static readonly float[] ArrayBandV = { 0f, 42f, 84f, 126f, 167f, 220f };
        private static readonly float[] ArrayBandRows = { 45f, 45f, 45f, 45f, 57f, 3f };
        private static readonly float[] ArrayBandAlpha = { 112f, 114f, 114f, 114f, 114f, 114f };

        /// <summary>
        /// Eight draws: half a texel to each side, each field's copy with its place, and half a row up and down.
        /// </summary>
        private const int TapCount = 8;
        private static readonly float[] ArrayTapU = { -0.5f, 0.5f };
        private static readonly float[] ArrayFieldOffset = { 1.125f, -1.375f };
        private static readonly float[] ArrayFieldStep = { -0.5f, 0f };
        private static readonly float[] ArrayTapV = { -0.5f, 0.5f };

        private readonly BasicEffect BandEffect;
        private readonly BlendState ColorBlend;
        private readonly VertexPositionTexture[] ArrayVertex;

        public TitleFog(GraphicsDevice g)
        {
            BandEffect = new BasicEffect(g);
            BandEffect.TextureEnabled = true;
            BandEffect.LightingEnabled = false;
            BandEffect.VertexColorEnabled = false;
            BandEffect.World = Matrix.Identity;
            BandEffect.View = Matrix.Identity;
            BandEffect.Projection = Matrix.Identity;
            ColorBlend = new BlendState();
            ColorBlend.ColorSourceBlend = Blend.BlendFactor;
            ColorBlend.ColorDestinationBlend = Blend.InverseBlendFactor;
            ColorBlend.AlphaSourceBlend = Blend.Zero;
            ColorBlend.AlphaDestinationBlend = Blend.One;
            ArrayVertex = new VertexPositionTexture[6];
        }

        /// <summary>
        /// The share of a draw so that, with those after it over it, each of the eight weighs the same.
        /// </summary>
        public static float GetTapShare(float Alpha, int Tap)
        {
            float Share = Alpha / FullAlpha / TapCount;
            return Share / (1f - (TapCount - 1 - Tap) * Share);
        }

        public void Draw(GraphicsDevice g, Texture2D PreviousBackground)
        {
            g.DepthStencilState = DepthStencilState.None;
            g.RasterizerState = RasterizerState.CullNone;
            BandEffect.Texture = PreviousBackground;
            for (int T = 0; T < TapCount; ++T)
            {
                for (int B = 0; B < BandCount; ++B)
                {
                    DrawBand(g, B, T);
                }
            }
        }

        private void DrawBand(GraphicsDevice g, int Band, int Tap)
        {
            int Field = (Tap >> 1) & 1;
            float StepU = BandWidth / ScreenWidth;
            float StepV = ArrayBandRows[Band] / ArrayBandHeight[Band];
            float OffsetU = -0.5f * StepU + ArrayTapU[Tap & 1];
            float OffsetV = ArrayFieldOffset[Field] + 2f * StepV * ArrayFieldStep[Field] + ArrayTapV[Tap >> 2];
            float Shift = -OffsetV / StepV;

            float Top = ArrayBandTop[Band];
            float Bottom = Top + ArrayBandHeight[Band];
            float FirstRow = 0f;
            if (Band > 0)
            {
                FirstRow = Top + Shift;
            }

            float LastRow = ScreenHeight;
            if (Band < BandCount - 1)
            {
                LastRow = Bottom + Shift;
            }

            if (LastRow <= FirstRow)
            {
                return;
            }

            float LeftU = (BandU + OffsetU) / ScreenWidth;
            float RightU = (BandU + BandWidth + OffsetU) / ScreenWidth;
            float TopV = (ArrayBandV[Band] + (FirstRow - Top - Shift) * StepV) / FieldHeight;
            float BottomV = Math.Min(ArrayBandV[Band] + (LastRow - Top - Shift) * StepV, LastFieldRow) / FieldHeight;
            float TopY = 1f - 2f * FirstRow / ScreenHeight;
            float BottomY = 1f - 2f * LastRow / ScreenHeight;
            VertexPositionTexture TopLeft = new VertexPositionTexture(new Vector3(-1f, TopY, 0f), new Vector2(LeftU, TopV));
            VertexPositionTexture TopRight = new VertexPositionTexture(new Vector3(1f, TopY, 0f), new Vector2(RightU, TopV));
            VertexPositionTexture BottomLeft = new VertexPositionTexture(new Vector3(-1f, BottomY, 0f), new Vector2(LeftU, BottomV));
            VertexPositionTexture BottomRight = new VertexPositionTexture(new Vector3(1f, BottomY, 0f), new Vector2(RightU, BottomV));
            ArrayVertex[0] = TopLeft;
            ArrayVertex[1] = TopRight;
            ArrayVertex[2] = BottomLeft;
            ArrayVertex[3] = BottomLeft;
            ArrayVertex[4] = TopRight;
            ArrayVertex[5] = BottomRight;

            float Share = GetTapShare(ArrayBandAlpha[Band], Tap);
            g.BlendState = ColorBlend;
            g.BlendFactor = new Color(Share, Share, Share, Share);
            foreach (EffectPass ActivePass in BandEffect.CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                g.SamplerStates[0] = SamplerState.LinearClamp;
                g.DrawUserPrimitives(PrimitiveType.TriangleList, ArrayVertex, 0, 2);
            }
        }
    }
}
