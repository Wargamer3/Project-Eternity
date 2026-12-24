using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The blur of what is far (DepthOfField): the picture made half as large is drawn back over everything past a distance, then, where a second distance is given,
    /// the same made smaller again past that one.
    /// </summary>
    public class GridDepthBlur
    {
        private const int FrameWidth = 512;
        private const int FrameHeight = 416;
        private const int HalfWidth = FrameWidth / 2;
        private const int HalfHeight = FrameHeight / 2;

        /// <summary>
        /// The second blur is made from the first, two thirds as large.
        /// </summary>
        private const int SmallWidth = HalfWidth * 2 / 3;
        private const int SmallHeight = HalfHeight * 2 / 3;

        /// <summary>
        /// The blur starts along a wavy line, every other edge of its columns a tenth further, so that no straight cut shows on the ground.
        /// </summary>
        private const int ColumnCount = 16;
        private const float FarEdgeRate = 1.1f;
        private const int ColumnVertexCount = 6;

        /// <summary>
        /// DepthOfField's distances: in a dungeon, in a town, and with the option's strong blur.
        /// </summary>
        public static readonly float[] ArrayDungeonDistance = { 1800f };
        public static readonly float[] ArrayTownDistance = { 3000f };
        public static readonly float[] ArrayStrongDistance = { 1000f, 2000f };

        private RenderTarget2D ReducedTarget;
        private readonly RenderTarget2D FrameTarget;
        private readonly RenderTarget2D[] ArrayBlurTarget;
        private readonly BasicEffect Effect;
        private readonly BlendState PictureBlend;
        private readonly VertexPositionTexture[] ArrayVertex;

        public GridDepthBlur(GraphicsDevice g)
        {
            ReducedTarget = null;
            FrameTarget = CreateTarget(g, FrameWidth, FrameHeight);
            ArrayBlurTarget = new RenderTarget2D[] { CreateTarget(g, HalfWidth, HalfHeight), CreateTarget(g, SmallWidth, SmallHeight) };
            Effect = new BasicEffect(g);
            Effect.TextureEnabled = true;
            Effect.LightingEnabled = false;
            Effect.FogEnabled = false;
            Effect.World = Matrix.Identity;
            Effect.View = Matrix.Identity;
            Effect.Projection = Matrix.Identity;
            PictureBlend = new BlendState();
            PictureBlend.ColorSourceBlend = Blend.One;
            PictureBlend.ColorDestinationBlend = Blend.Zero;
            PictureBlend.AlphaSourceBlend = Blend.One;
            PictureBlend.AlphaDestinationBlend = Blend.Zero;
            PictureBlend.ColorWriteChannels = ColorWriteChannels.Red | ColorWriteChannels.Green | ColorWriteChannels.Blue;
            ArrayVertex = new VertexPositionTexture[ColumnCount * ColumnVertexCount];
        }

        private static RenderTarget2D CreateTarget(GraphicsDevice g, int Width, int Height)
        {
            return new RenderTarget2D(g, Width, Height, false, SurfaceFormat.Color, DepthFormat.None);
        }

        /// <summary>
        /// The blur in Picture, the target the scene has just been drawn in, past each of the distances.
        /// </summary>
        public void Draw(GraphicsDevice g, RenderTarget2D Picture, Matrix Projection, float[] ArrayDistance)
        {
            BlendState OldBlend = g.BlendState;
            DepthStencilState OldDepth = g.DepthStencilState;
            RasterizerState OldRasterizer = g.RasterizerState;
            SamplerState OldSampler = g.SamplerStates[0];
            g.RasterizerState = RasterizerState.CullNone;
            g.SamplerStates[0] = SamplerState.LinearClamp;
            g.BlendState = PictureBlend;
            g.DepthStencilState = DepthStencilState.None;
            PrepareReducedTarget(g, Picture);
            Reduce(g, Picture, ReducedTarget);
            Reduce(g, ReducedTarget, FrameTarget);
            RenderTarget2D Source = FrameTarget;
            for (int D = 0; D < ArrayDistance.Length; ++D)
            {
                Reduce(g, Source, ArrayBlurTarget[D]);
                Source = ArrayBlurTarget[D];
            }

            g.SetRenderTarget(Picture);
            g.DepthStencilState = DepthStencilState.DepthRead;
            for (int D = 0; D < ArrayDistance.Length; ++D)
            {
                Effect.Texture = ArrayBlurTarget[D];
                SetColumns(GetDepth(Projection, ArrayDistance[D]), GetDepth(Projection, ArrayDistance[D] * FarEdgeRate));
                DrawColumns(g);
            }

            g.BlendState = OldBlend;
            g.DepthStencilState = OldDepth;
            g.RasterizerState = OldRasterizer;
            g.SamplerStates[0] = OldSampler;
        }

        /// <summary>
        /// The step between the screen's size and the game's, which a single reduction would make flicker.
        /// </summary>
        private void PrepareReducedTarget(GraphicsDevice g, RenderTarget2D Picture)
        {
            int Width = Math.Max(FrameWidth, Picture.Width / 2);
            int Height = Math.Max(FrameHeight, Picture.Height / 2);
            if (ReducedTarget != null)
            {
                if (ReducedTarget.Width == Width && ReducedTarget.Height == Height)
                {
                    return;
                }

                ReducedTarget.Dispose();
            }

            ReducedTarget = CreateTarget(g, Width, Height);
        }

        private void Reduce(GraphicsDevice g, RenderTarget2D Source, RenderTarget2D Destination)
        {
            g.SetRenderTarget(Destination);
            Effect.Texture = Source;
            SetColumns(0f, 0f);
            DrawColumns(g);
        }

        private static float GetDepth(Matrix Projection, float Distance)
        {
            return (Projection.M43 - Distance * Projection.M33) / Distance;
        }

        /// <summary>
        /// The whole picture in columns whose edges stand at one depth and at the other in turn.
        /// </summary>
        private void SetColumns(float NearDepth, float FarDepth)
        {
            float LastDepth = NearDepth;
            float NextDepth = FarDepth;
            for (int C = 0; C < ColumnCount; ++C)
            {
                float Left = C / (float)ColumnCount;
                float Right = (C + 1) / (float)ColumnCount;
                int Start = C * ColumnVertexCount;
                SetVertex(Start, Left, 0f, LastDepth);
                SetVertex(Start + 1, Right, 0f, NextDepth);
                SetVertex(Start + 2, Left, 1f, LastDepth);
                ArrayVertex[Start + 3] = ArrayVertex[Start + 2];
                ArrayVertex[Start + 4] = ArrayVertex[Start + 1];
                SetVertex(Start + 5, Right, 1f, NextDepth);
                float KeptDepth = LastDepth;
                LastDepth = NextDepth;
                NextDepth = KeptDepth;
            }
        }

        private void SetVertex(int Vertex, float X, float Y, float Depth)
        {
            ArrayVertex[Vertex] = new VertexPositionTexture(new Vector3(X * 2f - 1f, 1f - Y * 2f, Depth), new Vector2(X, Y));
        }

        private void DrawColumns(GraphicsDevice g)
        {
            Effect.CurrentTechnique.Passes[0].Apply();
            g.DrawUserPrimitives(PrimitiveType.TriangleList, ArrayVertex, 0, ArrayVertex.Length / 3);
        }

        public void Dispose()
        {
            if (ReducedTarget != null)
            {
                ReducedTarget.Dispose();
            }

            FrameTarget.Dispose();
            foreach (RenderTarget2D ActiveTarget in ArrayBlurTarget)
            {
                ActiveTarget.Dispose();
            }

            Effect.Dispose();
            PictureBlend.Dispose();
        }
    }
}
